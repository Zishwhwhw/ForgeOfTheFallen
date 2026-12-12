using System;
using System.Collections.Generic;
using FotF.Data;
using FotF.Logic;
using FotF.Logic.Fusion;
using FotF.Logic.Loot;
using FotF.Logic.Passives;
using FotF.Logic.Run;
using FotF.Logic.Save;
using FotF.State;
using FotF.View.Bridge;
using FotF.View.Cameras;
using FotF.View.Allies;
using FotF.View.Combat;
using FotF.View.Enemies;
using FotF.View.Heroes;
using FotF.View.Pickups;
using FotF.View.UI;
using FotF.View.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using FotF.Utils.Localization;
using FotF.View.UI.Localization;

namespace FotF.View.Run
{
    /// <summary>
    /// Сцена забега (GDD §3): 4 этажа Замка → Голем → итоги. Правила — RunService (Logic); здесь сборка этажа (RunBuilder),
    /// вход в комнаты, награды, сундуки, портал, выбор пассивки, сервисы (кузница, торговец, фонтан, святилище), мета.
    /// </summary>
    public sealed class RunDirector : MonoBehaviour
    {
        [Header("Сцена")]
        [SerializeField] CombatContext combat;
        [SerializeField] RunBuilder builder;
        [Tooltip("Префабы героев; выбирается по GameSession.SelectedHeroId (убежище), иначе первый")]
        [SerializeField] HeroController[] heroPrefabs = Array.Empty<HeroController>();
        [SerializeField] Transform heroParent;
        [SerializeField] AimCameraFollow cameraFollow;

        [Header("UI")]
        [SerializeField] HeroHudView hud;
        [SerializeField] MinimapView minimap;
        [SerializeField] PassiveChoiceView passiveChoice;
        [SerializeField] RunSummaryView summary;
        [SerializeField] FotF.View.UI.Menu.PauseMenuView pause;

        [Header("Префабы")]
        [SerializeField] ChestView chestPrefab;
        [SerializeField] PortalView portalPrefab;
        [SerializeField] WeaponPickupView weaponPickupPrefab;
        [SerializeField] ItemPickupView itemPickupPrefab;

        [Header("Отладка")]
        [Tooltip("0 — случайный сид забега")]
        [SerializeField] int fixedSeed;

        public RunService Run { get; private set; }
        public HeroController Hero { get; private set; }

        GameDatabase _db;
        DataBridge _bridge;
        EconomySpec _eco;
        FusionRules _fusion;
        IRandom _rng;
        RoomView _current;
        bool _finished;

        ProfileState Profile => GameSession.Profile;
        HeroModifiers Mods => combat.HeroMods;

        void Start()
        {
            _db = combat.Database;
            _bridge = combat.Bridge;
            if (_db == null || _bridge == null) { Debug.LogError("[Run] CombatContext без GameDatabase — импортируйте баланс (FotF → Данные → Импорт баланса)", this); enabled = false; return; }
            LocTables.Ensure(_db);
            _eco = _bridge.Economy();
            _fusion = DataBridge.Fusion(_db.fusion);

            string heroId = GameSession.SelectedHeroId ?? Profile.LastHeroId;
            var prefab = Array.Find(heroPrefabs, h => h && h.Definition && h.Definition.id == heroId);
            if (prefab == null) prefab = heroPrefabs.Length > 0 ? heroPrefabs[0] : null;
            if (prefab == null) { Debug.LogError("[Run] нет префаба героя", this); enabled = false; return; }

            combat.HeroMods = new HeroModifiers();
            Hero = Instantiate(prefab, Vector3.zero, Quaternion.identity, heroParent);
            Hero.RestartSceneOnDeath = false;
            Hero.Died += OnHeroDied;
            Hero.Revived += () => { Say(Loc.T("run.spare_heart")); GameFeel.Shake(2f); };
            Hero.WeaponTaken += w => MetaService.SeeWeapon(Profile, w);
            foreach (var slot in Hero.State.Weapons) MetaService.SeeWeapon(Profile, slot.Instance);
            if (cameraFollow) cameraFollow.SetTarget(Hero);
            if (hud) hud.Bind(Hero);

            int seed = fixedSeed != 0 ? fixedSeed : Environment.TickCount;
            _rng = new SeededRandom(RandomExtensions.Derive(seed, 3001));
            MetaService.OnRunStarted(Profile, Hero.Definition.id);
            Run = RunService.Start(seed, Hero.State, _bridge.RunContext(), Mods);

            GoldPickupView.Collected += OnGoldCollected;
            SecretWallView.WallBroken += OnWallBroken;
            if (pause)
            {
                pause.Abandon = () => { if (!_finished) Finish(false); };
                pause.Blocked = () => _finished || (passiveChoice && passiveChoice.Visible) || (summary && summary.Visible);
            }
            BuildFloor();
        }

        void OnDestroy()
        {
            ProjectileView.SetWorldScale(1f, 1f);
            GoldPickupView.Collected -= OnGoldCollected;
            SecretWallView.WallBroken -= OnWallBroken;
        }

        void Update() { if (Run != null && !_finished) Run.Tick(Time.deltaTime); }

        // ── этаж ──
        void BuildFloor()
        {
            EnemyDeathView.ClearCorpses();
            HelperView.DismissAll();                          // спутник из клетки — до конца этажа (решение 13.12)
            ProjectileView.SetWorldScale(1f, 1f);
            var floor = Run.State.Floor;
            var def = FloorDef(Run.State.FloorIndex);
            builder.Build(floor, def ? def.delayBetweenWaves : 1f);
            foreach (var room in builder.Rooms.Values)
            {
                room.HeroEntered += OnRoomEntered;
                room.Cleared += OnRoomCleared;
                room.EnemyKilled += OnEnemyKilled;
                room.Announce += Say;
                SetupServices(room);
            }
            if (builder.Rooms.TryGetValue(floor.StartRoom, out var start)) Hero.transform.position = start.transform.position;
            if (cameraFollow) cameraFollow.Snap();
            _current = start;
            if (hud) hud.SetFloor(Loc.T("run.floor", Run.State.FloorIndex + 1, RunService.FloorCount));
            Say(Loc.T("run.floor_short", Run.State.FloorIndex + 1));
            RefreshMinimap();
            RefreshBuild();
        }

        FloorDefinition FloorDef(int index)
        {
            foreach (var f in _db.floors) if (f && f.index == index) return f;
            return null;
        }

        void OnRoomEntered(RoomView room)
        {
            if (_finished || room.Node == null) return;
            _current = room;
            var e = Run.EnterRoom(room.Node.Id);
            var rm = _db.constants ? _db.constants.roomModifiers : new BalanceConstants.RoomModifiers();
            if (room.Node.Modifier == RoomModifier.LowBulletGravity) ProjectileView.SetWorldScale(rm.lowGravitySpeed, rm.lowGravityLifetime);
            else ProjectileView.SetWorldScale(1f, 1f);
            if (e.LockDoors) room.StartFight();
            if (e.FirstVisit && room.Node.Modifier != RoomModifier.None) Say(ModifierName(room.Node.Modifier));
            if (e.FirstVisit && room.Node.Type == RoomType.Merchant) SetupMerchant(room);
            if (e.FirstVisit && room.Node.Type == RoomType.Landmark) Say(Loc.T("room.landmark"));
            RefreshMinimap();
        }

        void OnEnemyKilled(EnemyController e)
        {
            var r = Run.OnEnemyKilled(e.Spec != null ? e.Spec.Tier : EnemyTier.Normal, Mods);
            combat.DropGold(e.transform.position, r.Gold);
            combat.DropManaOrbs(e.transform.position, r.ManaOrbs);
        }

        void OnRoomCleared(RoomView room)
        {
            var c = Run.ClearRoom(room.Node.Id);
            PickupBase.AttractAll<ManaOrbView>();
            if (c.SpawnChest)
            {
                if (c.ChestIsMimic) SpawnMimic(room);
                else
                {
                    var chest = Instantiate(chestPrefab, room.ChestPoint, Quaternion.identity, room.transform);
                    int id = room.Node.Id;
                    chest.Opener = (ch, h) => OpenChest(id, ch.transform.position);
                }
            }
            if (c.RewardWeaponId != null)                      // тронный зал: испытание пройдено (решение владельца 13.12)
            {
                DropWeapon(room.ChestPoint, DataBridge.Weapon(_db.Weapon(c.RewardWeaponId)));
                Say(Loc.T("room.landmark_reward"));
            }
            if (c.PortalHere) SpawnPortal(room.PortalPoint, OnFloorPortal, Loc.T("run.portal_open"));
            else if (room.Node.HasFight) Say(Loc.T("room.cleared"));
            RefreshMinimap();
        }

        void SpawnMimic(RoomView room)
        {
            var prefab = combat.EnemyPrefab("enemy.mimic");
            if (prefab == null) { Debug.LogWarning("[Run] нет префаба мимика — сундук обычный", this); OpenChest(room.Node.Id, room.ChestPoint); return; }
            var m = Instantiate(prefab, room.ChestPoint, Quaternion.identity, room.transform);
            m.SetTarget(Hero);
            m.Died += OnEnemyKilled;                       // мимик: награда как с врага, без лута сундука (GDD §7.4)
        }

        void OpenChest(int roomId, Vector3 at)
        {
            var loot = Run.OpenChest(roomId, Mods);
            switch (loot.Kind)
            {
                case ChestKind.Gold: combat.DropGold(at, loot.Gold); break;
                case ChestKind.Weapon: DropWeapon(at + Vector3.down * 0.8f, DataBridge.Weapon(_db.Weapon(loot.ItemId))); break;
                default: DropItem(at + Vector3.down * 0.8f, _db.Item(loot.ItemId)); break;
            }
        }

        void DropWeapon(Vector3 at, WeaponInstance w)
        {
            if (w == null || weaponPickupPrefab == null) return;
            Instantiate(weaponPickupPrefab, at, Quaternion.identity, builder.transform).Init(w);
        }

        void DropItem(Vector3 at, ConsumableDefinition item)
        {
            if (item == null || itemPickupPrefab == null) return;
            Instantiate(itemPickupPrefab, at, Quaternion.identity, builder.transform).Init(item);
        }

        void SpawnPortal(Vector3 at, Action used, string say)
        {
            if (portalPrefab == null) { Debug.LogError("[Run] нет префаба портала", this); return; }
            var p = Instantiate(portalPrefab, at, Quaternion.identity, builder.transform);
            p.Used += used;
            Say(say);
        }

        void OnWallBroken(SecretWallView w)
        {
            if (Run == null || w.SecretRoomId < 0) return;
            if (Run.RevealSecret(w.SecretRoomId)) { Say(Loc.T("run.secret")); RefreshMinimap(); }
        }

        void OnGoldCollected(int gold) { if (Run != null) Run.State.GoldCollected += gold; }

        // ── портал и пассивки ──
        void OnFloorPortal()
        {
            var offer = Run.UsePortal();
            ChoosePassive(Loc.T("run.pick_passive"), offer, id =>
            {
                Run.ChoosePassiveAndAdvance(id, ModsWith(id));
                RebuildMods();
                if (Run.State.Stage == RunStage.Boss) EnterBoss();
                else BuildFloor();
            });
        }

        void ChoosePassive(string title, IReadOnlyList<string> ids, Action<string> done)
        {
            var defs = new List<PassiveDefinition>();
            foreach (var id in ids) { var d = _db.Passive(id); if (d) defs.Add(d); }
            if (defs.Count == 0 || passiveChoice == null) { done(null); return; }
            Hero.InputLocked = true;
            passiveChoice.Show(title, defs, id => { Hero.InputLocked = false; done(id); });
        }

        HeroModifiers ModsWith(string extraPassive)
        {
            var passives = new List<string>(Hero.State.Passives);
            if (extraPassive != null && !passives.Contains(extraPassive)) passives.Add(extraPassive);
            return ModifierService.Build(_bridge.Passives(passives), _bridge.Curses(Hero.State.Curses));
        }

        void RebuildMods()
        {
            var m = ModifierService.Build(_bridge.Passives(Hero.State.Passives), _bridge.Curses(Hero.State.Curses));
            foreach (var u in m.Unknown) Debug.LogWarning("[Run] неизвестный эффект пассивки/проклятия: " + u);
            combat.HeroMods = m;
            Hero.RecomputeStats();
            RefreshBuild();
        }

        // ── босс ──
        void EnterBoss()
        {
            if (minimap) minimap.Hide();
            if (hud) hud.SetFloor(Names.Of("boss.armor_golem"));
            ProjectileView.SetWorldScale(1f, 1f);
            HelperView.DismissAll();
            var arena = builder.BuildBoss();
            if (arena == null) return;
            Hero.transform.position = arena.HeroEntry;
            if (cameraFollow) cameraFollow.Snap();
            arena.Boss.PhaseChanged += i => Say(Loc.T("run.boss_phase", i + 1));
            arena.Boss.RageStarted += () => Say(Loc.T("run.boss_rage"));
            arena.Boss.Died += _ => OnBossDefeated(arena);
            Say(Names.Of("boss.armor_golem"));
            FotF.View.Audio.AudioDirector.PlayMusic("boss_golem");
        }

        void OnBossDefeated(BossArenaView arena)
        {
            var reward = Run.OnBossDefeated();
            FotF.View.Audio.AudioDirector.PlayMusic("castle");
            arena.Unlock();
            if (reward.GolemFist) DropWeapon(arena.RewardPoint, DataBridge.Weapon(_db.Weapon("weapon.golem_fist")));
            Say(Loc.T("run.boss_win", reward.Healed, reward.Crystals) + (reward.GolemFist ? Loc.T("run.boss_fist") : "") + (reward.SpareHeart ? Loc.T("run.boss_heart") : ""));
            ChoosePassive(Loc.T("run.boss_passive"), reward.PassiveChoice, id =>
            {
                if (id != null && !Hero.State.Passives.Contains(id)) Hero.State.Passives.Add(id);
                RebuildMods();
                SpawnPortal(arena.RewardPoint + Vector3.up * 2f, () => Finish(true), Loc.T("run.portal_home"));
            });
        }

        // ── конец забега ──
        void OnHeroDied()
        {
            if (_finished) return;
            Finish(false);
        }

        void Finish(bool victory)
        {
            if (_finished) return;
            _finished = true;
            Hero.InputLocked = true;
            var s = Run.End(victory);
            MetaService.ApplyRunSummary(Profile, s);
            GameSession.SaveProfile();
            if (summary) summary.Show(s, NameOf, () => SceneManager.LoadScene(GameSession.HubScene));
            else SceneManager.LoadScene(GameSession.HubScene);
        }

        string NameOf(string id)
        {
            var p = _db.Passive(id); if (p) return Names.Of(id, p.displayName);
            var c = _db.Curse(id); if (c) return Names.Of(id, c.displayName);
            return Names.Of(id);
        }

        // ── сервисы ──
        void SetupServices(RoomView room)
        {
            int id = room.Node.Id;
            switch (room.Node.Type)
            {
                case RoomType.Forge:
                    foreach (var forge in room.GetComponentsInChildren<ForgeView>(true)) SetupForge(forge, id);
                    break;
                case RoomType.Fountain:
                    foreach (var f in room.GetComponentsInChildren<FountainView>(true)) SetupFountain(f, id);
                    break;
                case RoomType.Shrine:
                    foreach (var s in room.GetComponentsInChildren<ShrineView>(true)) SetupShrine(s, id);
                    break;
            }
        }

        void SetupForge(ForgeView forge, int roomId)
        {
            forge.FuseOverride = (a, b) => ForgeService.Fuse(Run.State, roomId, a, b, _rng, _fusion);
            if (_eco.ReforgeLimit > 0)                       // перековки нет в срезе (решение владельца 13.12): reforgeLimit 0
            forge.Reforge = () =>
            {
                var r = ForgeService.Reforge(Run.State, roomId, Hero.State, _eco, _rng, _fusion, out var res);
                switch (r)
                {
                    case ForgeService.ReforgeResult.Ok: return (true, res, null);
                    case ForgeService.ReforgeResult.LimitReached: return (false, res, Loc.T("forge.reforge_limit"));
                    case ForgeService.ReforgeResult.NotEnoughGold: return (false, res, Loc.T("forge.reforge_gold", _eco.ReforgePrice));
                    default: return (false, res, Loc.T("forge.reforge_none"));
                }
            };
            forge.JournalHint = (a, b) =>
            {
                var e = MetaService.Find(Profile, a.DefinitionId, b.DefinitionId);
                if (e == null) return null;
                return Loc.T("forge.journal", e.Times, e.LastName, string.Join("/", e.SeenDominances), e.JackpotSeen ? Loc.T("forge.journal_jackpot") : "");
            };
            forge.Fused += (r, a, b) => MetaService.Record(Profile, a.DefinitionId, b.DefinitionId, r.Dominance, r.Jackpot, r.Weapon.DisplayName);
        }

        void SetupFountain(FountainView f, int roomId)
        {
            f.SetUsed(Run.State.UsedRooms.Contains(roomId));
            if (f.fullHeal)
            {
                f.fullHeal.PromptText = () => Loc.T("prompt.fountain_heal");
                f.fullHeal.OnUse = h => { if (FountainService.Use(Run.State, roomId, h.State, FountainChoice.FullHeal, _eco)) { f.SetUsed(true); Say(Loc.T("fountain.healed")); } };
            }
            if (f.maxHp)
            {
                f.maxHp.PromptText = () => Loc.T("prompt.fountain_maxhp", _eco.FountainMaxHpBonus);
                f.maxHp.OnUse = h => { if (FountainService.Use(Run.State, roomId, h.State, FountainChoice.MaxHp, _eco)) { f.SetUsed(true); Hero.RecomputeStats(); Say(Loc.T("fountain.maxhp", _eco.FountainMaxHpBonus)); } };
            }
        }

        void SetupShrine(ShrineView s, int roomId)
        {
            if (!s.altar) return;
            // ◆ допущение: святилище и предлагает сделку (если проклятий нет), и снимает последнее взятое (GDD §7.8). Один раз.
            var offered = new List<string>();
            foreach (var c in _db.curses) if (c && !Hero.State.Curses.Contains(c.id)) offered.Add(c.id);
            string deal = offered.Count > 0 ? offered[_rng.NextInt(0, offered.Count)] : null;
            s.altar.Enabled = !Run.State.UsedRooms.Contains(roomId);
            s.altar.PromptText = () =>
            {
                if (Hero.State.Curses.Count > 0) return Loc.T("prompt.shrine_remove", NameOf(Hero.State.Curses[Hero.State.Curses.Count - 1]));
                return deal == null ? "" : Loc.T("prompt.shrine_deal", NameOf(deal), CurseText(deal));
            };
            s.altar.OnUse = h =>
            {
                if (Hero.State.Curses.Count > 0)
                {
                    var last = Hero.State.Curses[Hero.State.Curses.Count - 1];
                    if (!CurseService.RemoveAtShrine(Run.State, roomId, Hero.State, last)) return;
                    Say(Loc.T("shrine.removed", NameOf(last)));
                }
                else
                {
                    if (deal == null || !CurseService.Take(Hero.State, deal)) return;
                    Run.State.UsedRooms.Add(roomId);
                    Say(Loc.T("shrine.taken", NameOf(deal)));
                }
                s.altar.Enabled = false;
                RebuildMods();
            };
        }

        string CurseText(string id)
        {
            var c = _db.Curse(id);
            return c ? Loc.T(id + ".desc") : id;
        }

        void SetupMerchant(RoomView room)
        {
            int roomId = room.Node.Id;
            if (!Run.State.Merchants.TryGetValue(roomId, out var shop)) return;
            foreach (var m in room.GetComponentsInChildren<MerchantView>(true))
            {
                var bound = new List<(ServicePointView point, ShopSlot slot)>();
                int Price(ShopSlot sl) => MerchantService.Price(sl.BasePrice, _eco, Run.State.MerchantReputation, Mods);
                string Name(ShopSlot sl) => sl.IsWeapon ? WeaponName(sl.ItemId) : NameOfItem(sl.ItemId);
                void Relabel() { foreach (var (p, sl) in bound) if (p && !sl.Sold) p.SetLabel($"{Name(sl)}\n{Price(sl)}"); }   // скидка за репутацию меняет все цены
                for (int i = 0; i < m.slots.Length; i++)
                {
                    var point = m.slots[i];
                    if (!point) continue;
                    if (i >= shop.Stock.Count) { point.gameObject.SetActive(false); continue; }
                    var slot = shop.Stock[i];
                    bound.Add((point, slot));
                    var wdef = slot.IsWeapon ? _db.Weapon(slot.ItemId) : null;
                    var idef = slot.IsWeapon ? null : _db.Item(slot.ItemId);
                    point.SetIcon(wdef ? wdef.sprite : idef ? idef.icon : null);
                    point.PromptText = () => slot.Sold ? "" : Loc.T("prompt.buy", Name(slot), Price(slot));
                    point.OnUse = h =>
                    {
                        var r = MerchantService.Buy(Run.State, shop, slot, h.State, _eco, Mods);
                        if (r == MerchantService.BuyResult.NotEnoughGold) { m.Say(Loc.T("merchant.no_gold")); return; }
                        if (r != MerchantService.BuyResult.Ok) return;
                        if (slot.IsWeapon) { DropWeapon(point.Position + Vector3.down, DataBridge.Weapon(wdef)); point.gameObject.SetActive(false); }
                        else ItemUse.Apply(h, idef);
                        m.Say(Loc.T("merchant.thanks"));
                        Relabel();
                    };
                }
                Relabel();
                if (m.sellCounter)
                {
                    m.sellCounter.PromptText = () =>
                    {
                        var w = Hero.State.ActiveWeapon.Instance;
                        return w == null ? "" : Loc.T("prompt.sell", Names.Weapon(w), (int)Math.Round(_eco.WeaponPrice(w.Rarity) * _eco.SellbackFraction));
                    };
                    m.sellCounter.OnUse = h =>
                    {
                        var w = h.TakeActiveWeapon();
                        if (w == null) return;
                        int g = MerchantService.Sell(w, h.State, _eco);
                        m.Say(Loc.T("merchant.sold", g));
                    };
                }
                m.Judge = () => MerchantService.Hit(shop, _eco, Time.time);   // враждебен с 3-го удара (решение владельца 13.12)
                m.Attacked += _ =>
                {
                    var fd = FloorDef(Run.State.FloorIndex);
                    var captain = combat.EnemyPrefab(fd && fd.miniBoss ? fd.miniBoss.id : "enemy.captain_of_the_guard");
                    if (captain == null) { Debug.LogWarning("[Run] нет префаба мини-босса", this); return; }
                    var e = Instantiate(captain, m.transform.position, Quaternion.identity, room.transform);
                    room.StartAdHocFight(e);
                    Say(Loc.T("run.guards"));
                };
            }
        }

        string NameOfItem(string id) => Names.Of(id, id.Replace("item.", "").Replace('_', ' '));

        string WeaponName(string id)
        {
            var w = _db.Weapon(id);
            return Names.Of(id, w ? w.displayName : null);
        }

        // ── UI ──
        void Say(string text) { if (hud) hud.Announce(text); }

        void RefreshMinimap()
        {
            if (minimap && Run.State.Stage == RunStage.Floor)
                minimap.Show(Run.State.Floor, Run.State.OpenedSecretWalls, _current && _current.Node != null ? _current.Node.Id : -1, Run.State.PortalOpen ? Run.State.PortalRoom : -1);
        }

        void RefreshBuild()
        {
            if (hud == null) return;
            var parts = new List<string>();
            foreach (var p in Hero.State.Passives) parts.Add(NameOf(p));
            foreach (var c in Hero.State.Curses) parts.Add("☠ " + NameOf(c));
            hud.SetBuild(string.Join(" · ", parts));
        }

        static string ModifierName(RoomModifier m)
        {
            switch (m)
            {
                case RoomModifier.Darkness: return Loc.T("room.mod.Darkness");
                case RoomModifier.LowBulletGravity: return Loc.T("room.mod.LowBulletGravity");
                case RoomModifier.LavaFloor: return Loc.T("room.mod.LavaFloor");
                case RoomModifier.DoubleElites: return Loc.T("room.mod.DoubleElites");
                default: return "";
            }
        }
    }
}
