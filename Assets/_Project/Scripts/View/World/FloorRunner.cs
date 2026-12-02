using System.Collections.Generic;
using FotF.Data;
using FotF.Logic;
using FotF.Logic.Generation;
using FotF.View.Combat;
using FotF.View.Enemies;
using FotF.View.Heroes;
using FotF.View.UI;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace FotF.View.World
{
    /// <summary>
    /// Сборщик этажа в сцене Run (ARCHITECTURE §4): FloorGenerator строит граф → для каждой комнаты
    /// ставится шаблон-префаб на сетке, коридоры между связанными комнатами, стены рисует DualGridPainter.
    /// Портал — в последней зачищенной обязательной боевой комнате (GDD §3.1); через него — следующий этаж.
    /// </summary>
    public sealed class FloorRunner : MonoBehaviour
    {
        [Header("Данные")]
        [SerializeField] FloorDefinition floor;
        [SerializeField] BalanceConstants constants;
        [SerializeField] RoomTemplate[] templates = System.Array.Empty<RoomTemplate>();
        [Tooltip("Оружие для сундуков и поиска по id")]
        [SerializeField] WeaponCatalog catalog;
        [Tooltip("Зелья, сердце, бомба (id из consumables.json)")]
        [SerializeField] ConsumableDefinition[] consumables = System.Array.Empty<ConsumableDefinition>();
        [Tooltip("Встречи Замка (пул и этажи — в данных)")]
        [SerializeField] EncounterDefinition[] encounters = System.Array.Empty<EncounterDefinition>();
        [Tooltip("Префабы всех врагов: встреча находит префаб по EnemyDefinition")]
        [SerializeField] EnemyController[] enemyPrefabs = System.Array.Empty<EnemyController>();

        [Header("Сцена")]
        [SerializeField] HeroController hero;
        [SerializeField] HeroHudView hud;
        [SerializeField] Tilemap floorMap;
        [SerializeField] Tilemap collisionMap;
        [SerializeField] TerrainTileset tileset;
        [SerializeField] Transform contentRoot;

        [Header("Пассивки (выбор 1 из 3 после этажа)")]
        [SerializeField] PassiveDefinition[] passives = System.Array.Empty<PassiveDefinition>();
        [SerializeField] PassiveChoiceView passiveChoice;

        [Header("Проклятия (Docs/design/Проклятия и святилище.md)")]
        [SerializeField] CurseDefinition[] curses = System.Array.Empty<CurseDefinition>();

        [Header("Босс Голем (после последнего этажа)")]
        [SerializeField] GolemController golemPrefab;
        [SerializeField] BossHudView bossHud;
        [SerializeField] WeaponDefinition golemFist;

        [Header("Префабы")]
        [SerializeField] DoorView doorPrefab;
        [SerializeField] PortalView portalPrefab;
        [Tooltip("Стена с трещиной перед секретной комнатой")]
        [SerializeField] SecretWallView secretWallPrefab;

        [Header("Сетка (клеток-тайлов на комнату)")]
        [SerializeField] Vector2Int pitch = new Vector2Int(30, 24);
        [Tooltip("Ширина коридора = 2·N+1 клеток")]
        [SerializeField] int corridorHalfWidth = 1;
        [Tooltip("0 — случайный seed на каждый этаж")]
        [SerializeField] int fixedSeed;

        public int FloorNumber { get; private set; } = 1;
        public int Seed { get; private set; }
        public FloorPlan Plan { get; private set; }
        public IReadOnlyDictionary<FloorRoom, RoomTemplate> Rooms => _rooms;
        public event System.Action<FloorRunner> FloorBuilt;
        public WeaponCatalog Catalog => catalog;
        public BalanceConstants Constants => constants;
        /// <summary>Экран выбора карточек (пассивка, фонтан, святилище).</summary>
        public PassiveChoiceView Choice => passiveChoice;
        public HeroController Hero => hero;
        public IRandom LootRng => _lootRng ?? (_lootRng = new SeededRandom(Seed));

        /// <summary>Все сделки святилища как экземпляры для забега.</summary>
        public List<FotF.State.CurseInstance> CursePool()
        {
            var list = new List<FotF.State.CurseInstance>();
            foreach (var d in curses) if (d) list.Add(ToInstance(d));
            return list;
        }

        public CurseDefinition CurseDef(string id)
        {
            foreach (var d in curses) if (d && d.id == id) return d;
            return null;
        }

        static FotF.State.CurseInstance ToInstance(CurseDefinition d)
        {
            var c = new FotF.State.CurseInstance { Id = d.id, DisplayName = string.IsNullOrEmpty(d.displayName) ? d.id : d.displayName,
                BonusEffect = d.bonus != null ? d.bonus.effect : null, PenaltyEffect = d.penalty != null ? d.penalty.effect : null };
            if (d.bonus != null) foreach (var e in d.bonus.values.entries) if (e.kind == ValueMap.Kind.Number) c.BonusValues[e.key] = e.number;
            if (d.penalty != null) foreach (var e in d.penalty.values.entries) if (e.kind == ValueMap.Kind.Number) c.PenaltyValues[e.key] = e.number;
            return c;
        }

        /// <summary>Расходники для прилавка торговца (без сердца — оно только из сундука).</summary>
        public List<ConsumableDefinition> ShopItems()
        {
            var list = new List<ConsumableDefinition>();
            foreach (var c in consumables) if (c && c.id != "item.chest_heart") list.Add(c);
            return list;
        }
        public int WeaponsFromChestsThisFloor { get; private set; }
        IRandom _lootRng;

        public ConsumableDefinition Consumable(string id)
        {
            foreach (var c in consumables) if (c && c.id == id) return c;
            return null;
        }

        /// <summary>Содержимое сундука (GDD §7.9) с учётом лимита оружия на этаж.</summary>
        public FotF.Logic.Loot.LootRoll RollChest()
        {
            var pool = new List<(string, Rarity)>();
            if (catalog) foreach (var w in catalog.weapons)
                if (w && FotF.Logic.Loot.ChestLoot.InChestPool(w.rarity)) pool.Add((w.id, w.rarity));
            var roll = FotF.Logic.Loot.ChestLoot.Roll(LootTable(), pool, WeaponsFromChestsThisFloor, _lootRng ?? new SeededRandom(1));
            if (roll.Kind == FotF.Logic.Loot.LootKind.Weapon) WeaponsFromChestsThisFloor++;
            return roll;
        }

        /// <summary>Сундук секрета: с шансом secretWeaponChance — оружие редкое+, иначе secretGoldMin–Max золота.</summary>
        public FotF.Logic.Loot.LootRoll RollSecretChest()
        {
            var l = constants ? constants.chestLoot : new ValueMap();
            var rng = _lootRng ?? new SeededRandom(1);
            if (rng.NextFloat() < l.Number("secretWeaponChance", 0.5f) && catalog)
            {
                var pool = new List<WeaponDefinition>();
                foreach (var w in catalog.weapons) if (w && (w.rarity == Rarity.Rare || w.rarity == Rarity.Epic)) pool.Add(w);
                if (pool.Count > 0) return new FotF.Logic.Loot.LootRoll { Kind = FotF.Logic.Loot.LootKind.Weapon, ItemId = pool[rng.NextInt(0, pool.Count)].id };
            }
            return new FotF.Logic.Loot.LootRoll { Kind = FotF.Logic.Loot.LootKind.Gold, Amount = rng.NextInt(l.Int("secretGoldMin", 40), l.Int("secretGoldMax", 60) + 1) };
        }

        public FotF.Logic.Loot.ChestLootTable LootTable()
        {
            var l = constants ? constants.chestLoot : new ValueMap(); var g = constants ? constants.gold : new ValueMap();
            return new FotF.Logic.Loot.ChestLootTable
            {
                GoldOrPotion = l.Number("goldOrPotion", 0.6f), Weapon = l.Number("weapon", 0.3f), BombOrRare = l.Number("bombOrRare", 0.1f),
                MaxWeaponsPerFloor = l.Int("maxWeaponsPerFloor", 2), ChestGoldMin = g.Int("chestMin", 10), ChestGoldMax = g.Int("chestMax", 25),
                PotionShare = l.Number("potionShareOfGoldOrPotion", 0.5f), PotionSmall = l.Number("potionSmall", 0.5f), PotionMana = l.Number("potionMana", 0.25f),
                PotionMixed = l.Number("potionMixed", 0.15f), PotionBig = l.Number("potionBig", 0.1f),
                RareBomb = l.Number("rareBomb", 0.4f), RareHeart = l.Number("rareHeart", 0.3f), RareWeapon = l.Number("rareWeapon", 0.3f),
                WeaponCommon = l.Number("weaponCommon", 0.55f), WeaponRare = l.Number("weaponRare", 0.35f), WeaponEpic = l.Number("weaponEpic", 0.1f),
            };
        }

        readonly Dictionary<FloorRoom, RoomTemplate> _rooms = new Dictionary<FloorRoom, RoomTemplate>();
        readonly HashSet<RoomController> _required = new HashSet<RoomController>();
        PortalView _portal;
        FloorLayout _layout;
        /// <summary>Комната, где открыт портал (для мини-карты); null — ещё нет.</summary>
        public FloorRoom PortalRoom { get; private set; }

        /// <summary>Комната, в границах которой точка (коридоры — null).</summary>
        public FloorRoom RoomAt(Vector3 world)
        {
            if (_layout == null) return null;
            var c = new Vector3Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y), 0);
            foreach (var kv in _layout.Rooms) if (kv.Value.Bounds.Contains(c)) return kv.Key;
            return null;
        }

        void Start() => Build(1);

        public FloorRules Rules() => new FloorRules
        {
            CombatMin = floor.combatRoomsMin, CombatMax = floor.combatRoomsMax, MaxBranches = floor.maxBranches,
            Forge = floor.forgeChance, Merchant = floor.merchantChance, Fountain = floor.fountainChance, Shrine = floor.shrineChance,
            Cage = floor.cageChance, Secret = floor.secretChance, Elite = floor.eliteChance, ChestRoom = floor.chestRoomChance,
            MiniBoss = constants ? constants.miniBossRoomChance : 0.3f,
        };

        public void Build(int floorNumber)
        {
            Clear();
            FloorNumber = floorNumber;
            Seed = fixedSeed != 0 ? fixedSeed + floorNumber : System.Environment.TickCount ^ (floorNumber * 7919);
            var rng = new SeededRandom(Seed);
            _lootRng = new SeededRandom(Seed ^ 0x5bd1e995);
            WeaponsFromChestsThisFloor = 0;
            Plan = FloorGenerator.Generate(Rules(), rng);

            var layout = _layout = FloorLayout.Compute(Plan, r => Pick(r.Kind, rng), pitch, corridorHalfWidth);
            foreach (var room in Plan.Rooms)
                if (!layout.Rooms.ContainsKey(room)) Debug.LogError($"[Этаж] нет шаблона для {room.Kind}", this);
            foreach (var kv in layout.Rooms)
            {
                var inst = Instantiate(kv.Value.Template, new Vector3(kv.Value.Offset.x, kv.Value.Offset.y, 0f), Quaternion.identity, contentRoot);
                inst.name = $"{kv.Key.Kind}_{kv.Key.Index}";
                inst.shape.GetComponent<TilemapRenderer>().enabled = false;
                _rooms[kv.Key] = inst;
            }
            var walk = layout.Walk;
            var doors = new Dictionary<FloorRoom, List<DoorView>>();
            foreach (var d in layout.Doors)
            {
                // вход в секрет: стена с трещиной на стороне соседней комнаты (GDD п.27)
                var other = OtherEnd(d);
                if (other != null && other.Hidden && secretWallPrefab)
                {
                    var wall = Instantiate(secretWallPrefab, d.Position, d.Sideways ? Quaternion.Euler(0, 0, 90f) : Quaternion.identity, _rooms[d.Room].transform);
                    wall.transform.localScale = new Vector3((corridorHalfWidth * 2 + 1), 1f, 1f);
                    continue;
                }
                AddDoor(d.Room, d.Position, d.Sideways, doors);
            }

            var missing = DualGridPainter.Paint(walk, floorMap, collisionMap, tileset);
            if (missing.Count > 0) Debug.LogWarning($"[Этаж] в тайлсете нет тайлов для углов: {string.Join(", ", missing)}", this);

            foreach (var kv in _rooms)
            {
                var fight = kv.Value.fight;
                if (fight == null) continue;
                fight.Configure(PickEncounter(kv.Key.Kind, rng), enemyPrefabs);
                fight.SetDoors(doors.TryGetValue(kv.Key, out var list) ? list.ToArray() : System.Array.Empty<DoorView>());
                if (hud) fight.Announce += hud.ShowAnnouncement;
                if (kv.Key.RequiredForPortal) { _required.Add(fight); fight.Cleared += OnRoomCleared; }
            }

            var start = _rooms[Plan.Start];
            hero.transform.position = start.heroSpawn ? start.heroSpawn.position : start.transform.position;
            if (hud) hud.ShowAnnouncement($"Этаж {FloorNumber} / {floor.floorsPerBiome}");
            FloorBuilt?.Invoke(this);
        }

        /// <summary>Встреча по типу комнаты и номеру этажа; нет подходящей — оставляем ту, что в шаблоне.</summary>
        EncounterDefinition PickEncounter(RoomKind kind, IRandom rng)
        {
            var pool = kind == RoomKind.Elite ? EncounterPool.Elite : kind == RoomKind.MiniBoss ? EncounterPool.MiniBoss : EncounterPool.Combat;
            var fits = new List<EncounterDefinition>();
            foreach (var e in encounters)
                if (e && e.pool == pool && FloorNumber >= e.minFloor && FloorNumber <= e.maxFloor && e.id != "encounter.greybox") fits.Add(e);
            return fits.Count == 0 ? null : fits[rng.NextInt(0, fits.Count)];
        }

        /// <summary>Комната на другом конце коридора, у которого стоит дверь.</summary>
        FloorRoom OtherEnd(FloorLayout.Door d)
        {
            FloorRoom best = null; float bestD = float.MaxValue;
            foreach (var i in d.Room.Links)
            {
                var o = Plan.Rooms[i];
                if (!_rooms.ContainsKey(o)) continue;
                var c = new Vector2(o.Cell.X * pitch.x, o.Cell.Y * pitch.y);
                float dist = (c - d.Position).sqrMagnitude;
                if (dist < bestD) { bestD = dist; best = o; }
            }
            return best;
        }

        RoomTemplate Pick(RoomKind kind, IRandom rng)
        {
            var fits = new List<RoomTemplate>();
            foreach (var t in templates) if (t && t.Serves(kind)) fits.Add(t);
            return fits.Count == 0 ? null : fits[rng.NextInt(0, fits.Count)];
        }

        void AddDoor(FloorRoom room, Vector2 at, bool sideways, Dictionary<FloorRoom, List<DoorView>> doors)
        {
            var fight = _rooms[room].fight;
            if (fight == null || doorPrefab == null) return;
            var d = Instantiate(doorPrefab, at, sideways ? Quaternion.Euler(0, 0, 90f) : Quaternion.identity, _rooms[room].transform);
            d.transform.localScale = new Vector3(1.5f * (corridorHalfWidth * 2 + 1) / 3f, 1f, 1f);
            if (!doors.TryGetValue(room, out var list)) doors[room] = list = new List<DoorView>();
            list.Add(d);
        }

        void OnRoomCleared(RoomController room)
        {
            _required.Remove(room);
            if (_required.Count > 0) { if (hud) hud.ShowAnnouncement($"Комната зачищена · осталось {_required.Count}"); return; }
            RoomTemplate t = null;
            foreach (var kv in _rooms) if (kv.Value.fight == room) { t = kv.Value; PortalRoom = kv.Key; }
            var at = t && t.portalPoint ? t.portalPoint.position : room.transform.position;
            _portal = Instantiate(portalPrefab, at, Quaternion.identity, contentRoot);
            _portal.Used += _ => OfferPassiveThenNext();
            if (hud) hud.ShowAnnouncement("Открылся портал вниз");
        }

        /// <summary>После этажа — пассивка 1 из 3 (Docs/design/Пассивки.md), потом следующий этаж.</summary>
        void OfferPassiveThenNext()
        {
            if (passiveChoice == null || passives.Length == 0) { Next(); return; }
            var pool = new List<FotF.State.PassiveInstance>();
            foreach (var p in passives) if (p) pool.Add(ToInstance(p));
            int count = constants ? constants.passiveChoicesPerFloor : 3;
            var offer = FotF.Logic.Passives.PassiveRules.Offer(pool, hero.State, count, false, _lootRng ?? new SeededRandom(Seed));
            passiveChoice.Show(offer, Look, chosen =>
            {
                hero.AddPassive(chosen);
                if (chosen != null && hud) hud.ShowAnnouncement("Пассивка: " + chosen.DisplayName);
                Next();
            });
        }

        (Sprite, string) Look(string id)
        {
            foreach (var p in passives) if (p && p.id == id) return (p.icon, p.description);
            return (null, "");
        }

        static FotF.State.PassiveInstance ToInstance(PassiveDefinition d)
        {
            var p = new FotF.State.PassiveInstance { Id = d.id, Effect = d.effect, DisplayName = string.IsNullOrEmpty(d.displayName) ? d.id : d.displayName };
            foreach (var e in d.values.entries)
                if (e.kind == ValueMap.Kind.Number || e.kind == ValueMap.Kind.Bool) p.Values[e.key] = e.number;
            return p;
        }

        public bool InBossArena { get; private set; }

        /// <summary>
        /// Арена Голема (Docs/design/Босс Голем.md): одна комната-шаблон Boss в той же сцене — герой сохраняет билд.
        /// Победа: лечение, сильная пассивка 1 из 3, шанс «Кулака Голема», кристаллы в профиль, портал → новый забег.
        /// </summary>
        public void BuildBossArena()
        {
            Clear();
            InBossArena = true;
            FloorNumber = floor.floorsPerBiome + 1;
            Plan = new FloorPlan();
            var room = new FloorRoom { Index = 0, Kind = RoomKind.Boss, Cell = new Cell(0, 0), OnMainPath = true };
            Plan.Rooms.Add(room);
            var rng = new SeededRandom(Seed + 99);
            var layout = _layout = FloorLayout.Compute(Plan, r => Pick(r.Kind, rng), pitch, corridorHalfWidth);
            if (!layout.Rooms.TryGetValue(room, out var placed)) { Debug.LogError("[Этаж] нет шаблона арены босса", this); return; }
            var arena = Instantiate(placed.Template, new Vector3(placed.Offset.x, placed.Offset.y, 0f), Quaternion.identity, contentRoot);
            arena.name = "BossArena";
            arena.shape.GetComponent<TilemapRenderer>().enabled = false;
            _rooms[room] = arena;
            DualGridPainter.Paint(layout.Walk, floorMap, collisionMap, tileset);
            var b = placed.Bounds;
            Vector3 center = new Vector3(b.center.x, b.center.y + 0.5f, 0f);       // Голем в кадре с героем
            hero.transform.position = new Vector3(b.center.x, b.center.y - 2.5f, 0f);
            var golem = Instantiate(golemPrefab, center, Quaternion.identity, arena.transform);
            golem.SetTarget(hero);
            golem.Defeated += OnGolemDefeated;
            if (bossHud) bossHud.Show(golem);
            if (hud) hud.ShowAnnouncement("Голем из доспехов");
            FloorBuilt?.Invoke(this);
        }

        void OnGolemDefeated(GolemController g)
        {
            var r = g.Definition.reward;
            FotF.Logic.Combat.Vitals.Heal(hero.State, Mathf.RoundToInt(hero.State.MaxHp * r.healFraction));
            var rng = _lootRng ?? new SeededRandom(Seed);
            if (golemFist && rng.NextFloat() < r.fistDropChance && catalog)
            {
                var pickupPrefab = FindPickupPrefab();
                if (pickupPrefab) Instantiate(pickupPrefab, g.transform.position, Quaternion.identity, contentRoot).Init(WeaponFactory.Create(golemFist));
            }
            SaveVictory(r.crystals);
            if (hud) hud.ShowAnnouncement($"Победа! +{r.crystals} кристаллов");
            void OpenPortal()
            {
                _portal = Instantiate(portalPrefab, g.transform.position + Vector3.down * 2f, Quaternion.identity, contentRoot);
                _portal.Used += _ => UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.buildIndex >= 0 ? gameObject.scene.buildIndex : 0);   // экран итогов и убежище — позже
            }
            if (passiveChoice && passives.Length > 0)
            {
                var pool = new List<FotF.State.PassiveInstance>();
                foreach (var p in passives) if (p) pool.Add(ToInstance(p));
                var offer = FotF.Logic.Passives.PassiveRules.Offer(pool, hero.State, r.passiveChoices, true, rng);
                passiveChoice.Show(offer, Look, chosen => { hero.AddPassive(chosen); OpenPortal(); });
            }
            else OpenPortal();
        }

        WeaponPickupView FindPickupPrefab() => pickupPrefab;

        [SerializeField] WeaponPickupView pickupPrefab;

        /// <summary>Кристаллы и победа — в profile.json (поля уже есть в save-structure).</summary>
        static void SaveVictory(int crystals)
        {
            var load = FotF.View.Save.GameSaves.LoadProfile();
            var profile = load.Data;
            profile.crystals += crystals;
            profile.stats.victories++;
            FotF.View.Save.GameSaves.Save(profile);
        }

        /// <summary>Дебаг: сразу следующий этаж.</summary>
        public void DebugNextFloor() => Next();

        void Next()
        {
            int next = FloorNumber + 1;
            if (next > floor.floorsPerBiome && golemPrefab) { BuildBossArena(); return; }
            if (next > floor.floorsPerBiome) next = 1;
            Build(next);
        }

        public void Clear()
        {
            _required.Clear(); _rooms.Clear(); _portal = null; PortalRoom = null; _layout = null; InBossArena = false;
            if (bossHud) bossHud.Show(null);
            if (contentRoot) for (int i = contentRoot.childCount - 1; i >= 0; i--) Destroy(contentRoot.GetChild(i).gameObject);
            foreach (var p in FindObjectsByType<WeaponPickupView>(FindObjectsInactive.Exclude)) Destroy(p.gameObject);
            foreach (var p in FindObjectsByType<ProjectileView>(FindObjectsInactive.Exclude)) Destroy(p.gameObject);
            CorpseRegistry.ClearFloor();
            if (floorMap) floorMap.ClearAllTiles();
            if (collisionMap) collisionMap.ClearAllTiles();
        }
    }
}
