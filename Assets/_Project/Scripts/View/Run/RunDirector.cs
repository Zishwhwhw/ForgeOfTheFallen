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
using FotF.View.Combat;
using FotF.View.Enemies;
using FotF.View.Heroes;
using FotF.View.Pickups;
using FotF.View.UI;
using FotF.View.World;
using UnityEngine;
using UnityEngine.SceneManagement;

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
            if (cameraFollow) cameraFollow.SetTarget(Hero);
            if (hud) hud.Bind(Hero);

            int seed = fixedSeed != 0 ? fixedSeed : Environment.TickCount;
            _rng = new SeededRandom(RandomExtensions.Derive(seed, 3001));
            MetaService.OnRunStarted(Profile, Hero.Definition.id);
            Run = RunService.Start(seed, Hero.State, _bridge.RunContext(), Mods);

            GoldPickupView.Collected += OnGoldCollected;
            SecretWallView.WallBroken += OnWallBroken;
            BuildFloor();
        }

        void OnDestroy()
        {
            GoldPickupView.Collected -= OnGoldCollected;
            SecretWallView.WallBroken -= OnWallBroken;
        }

        void Update() { if (Run != null && !_finished) Run.Tick(Time.deltaTime); }

        // ── этаж ──
        void BuildFloor()
        {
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
            if (hud) hud.SetFloor($"Замок — этаж {Run.State.FloorIndex + 1}/{RunService.FloorCount}");
            Say($"Этаж {Run.State.FloorIndex + 1}");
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
            if (e.LockDoors) room.StartFight();
            if (e.FirstVisit && room.Node.Modifier != RoomModifier.None) Say(ModifierName(room.Node.Modifier));
            if (e.FirstVisit && room.Node.Type == RoomType.Merchant) SetupMerchant(room);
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
            if (c.PortalHere) SpawnPortal(room.PortalPoint, OnFloorPortal, "Портал открыт");
            else if (room.Node.HasFight) Say("Комната зачищена");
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
            if (Run.RevealSecret(w.SecretRoomId)) { Say("Тайный проход!"); RefreshMinimap(); }
        }

        void OnGoldCollected(int gold) { if (Run != null) Run.State.GoldCollected += gold; }

        // ── портал и пассивки ──
        void OnFloorPortal()
        {
            var offer = Run.UsePortal();
            ChoosePassive("Этаж пройден — выбери пассивку", offer, id =>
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
            if (hud) hud.SetFloor("Голем из доспехов");
            var arena = builder.BuildBoss();
            if (arena == null) return;
            Hero.transform.position = arena.HeroEntry;
            if (cameraFollow) cameraFollow.Snap();
            arena.Boss.PhaseChanged += i => Say($"Фаза {i + 1}");
            arena.Boss.RageStarted += () => Say("Голем в ярости!");
            arena.Boss.Died += _ => OnBossDefeated(arena);
            Say("Голем из доспехов");
        }

        void OnBossDefeated(BossArenaView arena)
        {
            var reward = Run.OnBossDefeated();
            arena.Unlock();
            if (reward.GolemFist) DropWeapon(arena.RewardPoint, DataBridge.Weapon(_db.Weapon("weapon.golem_fist")));
            Say($"Победа! +{reward.Healed} HP, +{reward.Crystals} кристаллов{(reward.GolemFist ? ", Кулак Голема!" : "")}");
            ChoosePassive("Награда Голема — выбери пассивку", reward.PassiveChoice, id =>
            {
                if (id != null && !Hero.State.Passives.Contains(id)) Hero.State.Passives.Add(id);
                RebuildMods();
                SpawnPortal(arena.RewardPoint + Vector3.up * 2f, () => Finish(true), "Портал в убежище открыт");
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
            var p = _db.Passive(id); if (p) return string.IsNullOrEmpty(p.displayName) ? id : p.displayName;
            var c = _db.Curse(id); if (c) return string.IsNullOrEmpty(c.displayName) ? id : c.displayName;
            return id;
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
            forge.Reforge = () =>
            {
                var r = ForgeService.Reforge(Run.State, roomId, Hero.State, _eco, _rng, _fusion, out var res);
                switch (r)
                {
                    case ForgeService.ReforgeResult.Ok: return (true, res, null);
                    case ForgeService.ReforgeResult.LimitReached: return (false, res, "…Хватит. Дважды не перекую.");
                    case ForgeService.ReforgeResult.NotEnoughGold: return (false, res, $"…Перековка — {_eco.ReforgePrice} золота.");
                    default: return (false, res, "…Нечего перековывать.");
                }
            };
            forge.JournalHint = (a, b) =>
            {
                var e = MetaService.Find(Profile, a.DefinitionId, b.DefinitionId);
                if (e == null) return null;
                return $"Дневник: эта пара — {e.Times}×, последний «{e.LastName}», доминанты: {string.Join("/", e.SeenDominances)}{(e.JackpotSeen ? ", был идеальный" : "")}";
            };
            forge.Fused += (r, a, b) => MetaService.Record(Profile, a.DefinitionId, b.DefinitionId, r.Dominance, r.Jackpot, r.Weapon.DisplayName);
        }

        void SetupFountain(FountainView f, int roomId)
        {
            f.SetUsed(Run.State.UsedRooms.Contains(roomId));
            if (f.fullHeal)
            {
                f.fullHeal.PromptText = () => "E — полное лечение";
                f.fullHeal.OnUse = h => { if (FountainService.Use(Run.State, roomId, h.State, FountainChoice.FullHeal, _eco)) { f.SetUsed(true); Say("Раны затянулись"); } };
            }
            if (f.maxHp)
            {
                f.maxHp.PromptText = () => $"E — +{_eco.FountainMaxHpBonus} к макс. HP";
                f.maxHp.OnUse = h => { if (FountainService.Use(Run.State, roomId, h.State, FountainChoice.MaxHp, _eco)) { f.SetUsed(true); Hero.RecomputeStats(); Say($"+{_eco.FountainMaxHpBonus} макс. HP"); } };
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
                if (Hero.State.Curses.Count > 0) return $"E — снять проклятие «{NameOf(Hero.State.Curses[Hero.State.Curses.Count - 1])}» (уйдёт и его плюс)";
                return deal == null ? "" : $"E — сделка: {CurseText(deal)}";
            };
            s.altar.OnUse = h =>
            {
                if (Hero.State.Curses.Count > 0)
                {
                    var last = Hero.State.Curses[Hero.State.Curses.Count - 1];
                    if (!CurseService.RemoveAtShrine(Run.State, roomId, Hero.State, last)) return;
                    Say($"Проклятие «{NameOf(last)}» снято");
                }
                else
                {
                    if (deal == null || !CurseService.Take(Hero.State, deal)) return;
                    Run.State.UsedRooms.Add(roomId);
                    Say($"Сделка: {NameOf(deal)}");
                }
                s.altar.Enabled = false;
                RebuildMods();
            };
        }

        string CurseText(string id)
        {
            var c = _db.Curse(id);
            return c ? $"«{NameOf(id)}»: {c.bonus?.effect} / {c.penalty?.effect}" : id;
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
                    point.PromptText = () => slot.Sold ? "" : $"E — купить: {Name(slot)} за {Price(slot)}";
                    point.OnUse = h =>
                    {
                        var r = MerchantService.Buy(Run.State, shop, slot, h.State, _eco, Mods);
                        if (r == MerchantService.BuyResult.NotEnoughGold) { m.Say("Не хватает золота."); return; }
                        if (r != MerchantService.BuyResult.Ok) return;
                        if (slot.IsWeapon) { DropWeapon(point.Position + Vector3.down, DataBridge.Weapon(wdef)); point.gameObject.SetActive(false); }
                        else ItemUse.Apply(h, idef);
                        m.Say("Хороший выбор.");
                        Relabel();
                    };
                }
                Relabel();
                if (m.sellCounter)
                {
                    m.sellCounter.PromptText = () =>
                    {
                        var w = Hero.State.ActiveWeapon.Instance;
                        return w == null ? "" : $"E — продать «{w.DisplayName}» за {(int)Math.Round(_eco.WeaponPrice(w.Rarity) * _eco.SellbackFraction)}";
                    };
                    m.sellCounter.OnUse = h =>
                    {
                        var w = h.TakeActiveWeapon();
                        if (w == null) return;
                        int g = MerchantService.Sell(w, h.State, _eco);
                        m.Say($"+{g} золота.");
                    };
                }
                m.Attacked += _ =>
                {
                    shop.Hostile = true;
                    var fd = FloorDef(Run.State.FloorIndex);
                    var captain = combat.EnemyPrefab(fd && fd.miniBoss ? fd.miniBoss.id : "enemy.captain_of_the_guard");
                    if (captain == null) { Debug.LogWarning("[Run] нет префаба мини-босса", this); return; }
                    var e = Instantiate(captain, m.transform.position, Quaternion.identity, room.transform);
                    room.StartAdHocFight(e);
                    Say("Стража!");
                };
            }
        }

        string NameOfItem(string id) => id.Replace("item.", "").Replace('_', ' ');

        string WeaponName(string id)
        {
            var w = _db.Weapon(id);
            return w && !string.IsNullOrEmpty(w.displayName) ? w.displayName : id;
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
                case RoomModifier.Darkness: return "Тьма";
                case RoomModifier.LowBulletGravity: return "Тяжёлый воздух";
                case RoomModifier.LavaFloor: return "Пол — лава!";
                case RoomModifier.DoubleElites: return "Двойные элиты";
                default: return "";
            }
        }
    }
}
