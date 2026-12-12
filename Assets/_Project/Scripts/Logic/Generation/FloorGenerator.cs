using System;
using System.Collections.Generic;
using FotF.State;

namespace FotF.Logic.Generation
{
    /// <summary>Правила этажа (floors.json). Числа без значения в GDD — черновик для плейтеста.</summary>
    public sealed class FloorSpec
    {
        public string Id;
        public int Index;
        public int CombatRoomsMin = 5, CombatRoomsMax = 7;
        public int WavesMin = 2, WavesMax = 3;                 // GDD §3.1
        /// <summary>Бюджет волны — сумма HP врагов.</summary>
        public int WaveHpBudgetMin = 60, WaveHpBudgetMax = 100;
        public float ForgeChance = 0.4f;                       // GDD §6.1: 30–50% этажей
        public float MerchantChance = 0.5f;
        public float MiniBossChance;                            // GDD §7.6: ~30% этажей
        public float EliteRoomChance;
        public float TreasureChance = 0.3f;
        public float FountainChance = 0.15f;                    // «редкая»
        public float ShrineChance = 0.25f;
        public float SecretChance = 0.5f;
        public float HelperCageChance = 0.15f;
        public float LandmarkChance = 0.1f;
        public float RoomModifierChance = 0.125f;               // GDD §8.1: 10–15%
        public float MimicChestChance;
        public List<string> EnemyPool = new List<string>();
        public List<string> ElitePool = new List<string>();
        public string MiniBossId = "enemy.captain_of_the_guard";
    }

    /// <summary>Что генератору нужно знать о врагах (из EnemySpec).</summary>
    public interface IEnemyInfo
    {
        int MaxHp(string id);
        /// <summary>Крысы — стаей: (min, max) или (1, 1).</summary>
        (int min, int max) PackSize(string id);
    }

    /// <summary>
    /// Генератор графа этажа (GDD §8, Architecture §4): основной путь от старта + боевые ответвления + спец-комнаты листьями.
    /// Без random walk по тайлам и BSP: комнаты стоят в клетках сетки, рёбра — коридоры между соседними клетками.
    /// Детерминирован от seed. Гарантии §8.2 проверяет FloorValidator; при нарушении — повтор с производным seed.
    /// </summary>
    public static class FloorGenerator
    {
        static readonly (int dx, int dy, DoorSides side, DoorSides back)[] Dirs =
        {
            (0, 1, DoorSides.North, DoorSides.South), (1, 0, DoorSides.East, DoorSides.West),
            (0, -1, DoorSides.South, DoorSides.North), (-1, 0, DoorSides.West, DoorSides.East),
        };

        public static FloorLayout Generate(int seed, FloorSpec spec, IEnemyInfo enemies, float extraMimicChance = 0f)
        {
            for (int attempt = 0; attempt < 64; attempt++)
            {
                int s = attempt == 0 ? seed : RandomExtensions.Derive(seed, attempt);
                var layout = TryBuild(s, spec, enemies, extraMimicChance);
                if (layout != null && FloorValidator.Validate(layout, spec).Count == 0) { layout.Seed = seed; return layout; }
            }
            throw new InvalidOperationException($"Этаж {spec.Id}: не удалось собрать граф с гарантиями §8.2 за 64 попытки (seed {seed})");
        }

        static FloorLayout TryBuild(int seed, FloorSpec spec, IEnemyInfo enemies, float extraMimicChance)
        {
            var rng = new SeededRandom(seed);
            var f = new FloorLayout { Seed = seed, FloorIndex = spec.Index };
            int combat = rng.RangeInclusive(spec.CombatRoomsMin, spec.CombatRoomsMax);

            var start = Add(f, 0, 0, RoomType.Start);
            f.StartRoom = start.Id;

            // 1) основной путь: ~60% боевых комнат цепочкой
            int mainLen = Math.Max(1, (int)Math.Ceiling(combat * 0.6f));
            var path = new List<RoomNode> { start };
            for (int i = 0; i < mainLen; i++)
            {
                var next = Attach(f, path[path.Count - 1], RoomType.Combat, rng, false);
                if (next == null) return null;
                path.Add(next);
            }

            // 2) остальные боевые — ответвлениями от пути (могут ветвиться дальше)
            var combats = new List<RoomNode>(path.GetRange(1, path.Count - 1));
            for (int i = mainLen; i < combat; i++)
            {
                RoomNode r = null;
                for (int t = 0; t < 8 && r == null; t++) r = Attach(f, rng.Pick(combats.Count > 0 ? (IReadOnlyList<RoomNode>)combats : path), RoomType.Combat, rng, false);
                if (r == null) return null;
                combats.Add(r);
            }

            // 3) спец-комнаты — только листья (сервис не перекрывает маршрут, элита опциональна, секрет не обязателен — §8.2)
            var specials = new List<RoomType>();
            if (rng.Chance(spec.ForgeChance)) specials.Add(RoomType.Forge);
            if (rng.Chance(spec.MerchantChance)) specials.Add(RoomType.Merchant);
            if (rng.Chance(spec.MiniBossChance)) specials.Add(RoomType.MiniBoss);
            if (rng.Chance(spec.EliteRoomChance) && spec.ElitePool.Count > 0) specials.Add(RoomType.Elite);
            if (rng.Chance(spec.TreasureChance)) specials.Add(RoomType.Treasure);
            if (rng.Chance(spec.FountainChance)) specials.Add(RoomType.Fountain);
            if (rng.Chance(spec.ShrineChance)) specials.Add(RoomType.Shrine);
            if (rng.Chance(spec.HelperCageChance)) specials.Add(RoomType.HelperCage);
            if (rng.Chance(spec.LandmarkChance)) specials.Add(RoomType.Landmark);
            bool secret = rng.Chance(spec.SecretChance);

            var anchors = new List<RoomNode>(path); anchors.AddRange(combats);
            foreach (var type in specials)
                if (AttachAnywhere(f, anchors, type, rng, false) == null) return null;
            if (secret) AttachAnywhere(f, anchors, RoomType.Secret, rng, true);   // секрет необязателен: нет места — этаж без секрета

            // 4) бой, размеры, модификаторы
            foreach (var room in f.Rooms)
            {
                room.Size = PickSize(room.Type, rng);
                switch (room.Type)
                {
                    case RoomType.Combat:
                        FillWaves(room, spec, enemies, rng, elite: false);
                        if (rng.Chance(spec.RoomModifierChance)) room.Modifier = PickModifier(spec, rng);
                        if (room.Modifier == RoomModifier.DoubleElites) AddElites(room, spec, rng, 2);
                        room.ChestIsMimic = rng.Chance(Math.Min(1f, spec.MimicChestChance + extraMimicChance));
                        break;
                    case RoomType.Elite:
                        FillWaves(room, spec, enemies, rng, elite: true);
                        room.ChestIsMimic = false;   // элита — «лучшая награда», без подвоха
                        break;
                    case RoomType.MiniBoss:
                        var w = new Wave(); w.Groups.Add(new WaveGroup(spec.MiniBossId, 1)); room.Waves.Add(w);
                        break;
                    case RoomType.Landmark:              // тронный зал — испытание: волна элиты → редкое оружие (решение владельца 13.12)
                        if (spec.ElitePool.Count > 0) { room.Waves.Add(new Wave()); AddElites(room, spec, rng, 2); }
                        break;
                }
            }
            return f;
        }

        static RoomNode Add(FloorLayout f, int x, int y, RoomType type)
        {
            var r = new RoomNode { Id = f.Rooms.Count, X = x, Y = y, Type = type };
            f.Rooms.Add(r);
            return r;
        }

        /// <summary>Перебрать якоря в случайном порядке: сначала «чистые» клетки, затем любые свободные.</summary>
        static RoomNode AttachAnywhere(FloorLayout f, List<RoomNode> anchors, RoomType type, IRandom rng, bool secret)
        {
            var order = new List<RoomNode>(anchors);
            rng.Shuffle(order);
            foreach (bool strict in new[] { true, false })
                foreach (var a in order)
                {
                    var r = Attach(f, a, type, rng, secret, strict);
                    if (r != null) return r;
                }
            return null;
        }

        /// <summary>
        /// Новая комната в свободной соседней клетке anchor. strict: у клетки нет других занятых соседей (без «случайных» смежностей).
        /// Коридоры — только явные рёбра, так что соседство клеток без ребра на граф не влияет.
        /// </summary>
        static RoomNode Attach(FloorLayout f, RoomNode anchor, RoomType type, IRandom rng, bool secret, bool strict = true)
        {
            var order = new List<int> { 0, 1, 2, 3 };
            rng.Shuffle(order);
            foreach (int d in order)
            {
                var (dx, dy, side, back) = Dirs[d];
                int x = anchor.X + dx, y = anchor.Y + dy;
                if (f.At(x, y) != null) continue;
                int occupied = 0;
                foreach (var (ex, ey, _, _) in Dirs) if (f.At(x + ex, y + ey) != null) occupied++;
                if (strict && occupied > 1) continue;
                var r = Add(f, x, y, type);
                r.BehindSecretWall = secret;
                anchor.Doors |= side; r.Doors |= back;
                f.Edges.Add(new RoomEdge(anchor.Id, r.Id, secret));
                return r;
            }
            return null;
        }

        static RoomSize PickSize(RoomType t, IRandom rng)
        {
            switch (t)
            {
                case RoomType.Combat:
                {
                    int i = rng.PickWeighted(new[] { 0.25f, 0.4f, 0.2f, 0.15f });
                    return (RoomSize)Math.Max(0, i);
                }
                case RoomType.Elite:
                case RoomType.MiniBoss:
                case RoomType.Landmark: return RoomSize.Large;
                default: return RoomSize.Small;
            }
        }

        static RoomModifier PickModifier(FloorSpec spec, IRandom rng)
        {
            var list = new List<RoomModifier> { RoomModifier.Darkness, RoomModifier.LowBulletGravity, RoomModifier.LavaFloor };
            if (spec.ElitePool.Count > 0) list.Add(RoomModifier.DoubleElites);
            return rng.Pick(list);
        }

        static void FillWaves(RoomNode room, FloorSpec spec, IEnemyInfo enemies, IRandom rng, bool elite)
        {
            int waves = rng.RangeInclusive(spec.WavesMin, spec.WavesMax);
            for (int i = 0; i < waves; i++)
            {
                var w = new Wave();
                int budget = rng.RangeInclusive(spec.WaveHpBudgetMin, spec.WaveHpBudgetMax);
                if (elite && i == waves - 1 && spec.ElitePool.Count > 0)
                {
                    var e = rng.Pick(spec.ElitePool);
                    Add(w, e, 1);
                    budget -= enemies.MaxHp(e);
                }
                int guard = 0;
                while (budget > 0 && spec.EnemyPool.Count > 0 && guard++ < 32)
                {
                    var id = rng.Pick(spec.EnemyPool);
                    var (pmin, pmax) = enemies.PackSize(id);
                    int count = Math.Max(1, rng.RangeInclusive(pmin, pmax));
                    int hp = Math.Max(1, enemies.MaxHp(id));
                    if (w.TotalCount > 0 && hp * count > budget * 2) continue;   // не перебирать бюджет сильно
                    Add(w, id, count);
                    budget -= hp * count;
                }
                if (w.TotalCount == 0 && spec.EnemyPool.Count > 0) Add(w, spec.EnemyPool[0], 1);
                room.Waves.Add(w);
            }
        }

        static void AddElites(RoomNode room, FloorSpec spec, IRandom rng, int count)
        {
            if (spec.ElitePool.Count == 0 || room.Waves.Count == 0) return;
            for (int i = 0; i < count; i++) Add(room.Waves[room.Waves.Count - 1], rng.Pick(spec.ElitePool), 1);
        }

        static void Add(Wave w, string id, int count)
        {
            foreach (var g in w.Groups) if (g.EnemyId == id) { g.Count += count; return; }
            w.Groups.Add(new WaveGroup(id, count));
        }
    }

    /// <summary>Проверка гарантий генератора (GDD §8.2). Пустой список — всё в порядке.</summary>
    public static class FloorValidator
    {
        public static List<string> Validate(FloorLayout f, FloorSpec spec = null)
        {
            var errors = new List<string>();
            if (f.Rooms.Count == 0) { errors.Add("пустой этаж"); return errors; }

            // достижимость без секретных стен: все комнаты, кроме секретных
            var seen = new HashSet<int>();
            var q = new Queue<int>(); q.Enqueue(f.StartRoom); seen.Add(f.StartRoom);
            while (q.Count > 0) { int r = q.Dequeue(); foreach (int n in f.Neighbors(r, includeSecret: false)) if (seen.Add(n)) q.Enqueue(n); }
            int combat = 0;
            foreach (var r in f.Rooms)
            {
                bool reachable = seen.Contains(r.Id);
                if (r.Type == RoomType.Secret)
                {
                    if (reachable) errors.Add($"секрет {r.Id} доступен без бомбы");
                    if (!r.BehindSecretWall) errors.Add($"секрет {r.Id} не за секретной стеной");
                    if (f.Degree(r.Id) != 1) errors.Add($"секрет {r.Id} — не тупик (секрет не может быть обязательным)");
                    continue;
                }
                if (!reachable) errors.Add($"комната {r.Id} ({r.Type}) недостижима");
                if (r.Type == RoomType.Combat) combat++;

                bool leafOnly = r.Type != RoomType.Start && r.Type != RoomType.Combat;
                if (leafOnly && f.Degree(r.Id, includeSecret: false) != 1)
                    errors.Add($"{r.Type} {r.Id} стоит на проходе (сервис/элита — только тупиком)");
                if ((r.Type == RoomType.Forge || r.Type == RoomType.Shrine || r.Type == RoomType.Merchant || r.Type == RoomType.Fountain) && r.HasFight)
                    errors.Add($"{r.Type} {r.Id} с обязательной волной");
                if ((r.Type == RoomType.Combat || r.Type == RoomType.Elite) && spec != null && (r.Waves.Count < spec.WavesMin || r.Waves.Count > spec.WavesMax))
                    errors.Add($"бой {r.Id}: волн {r.Waves.Count}, нужно {spec.WavesMin}–{spec.WavesMax}");
                foreach (var w in r.Waves) if (w.TotalCount <= 0) errors.Add($"бой {r.Id}: пустая волна");
            }
            if (combat == 0) errors.Add("нет боевых комнат");
            // одна клетка — одна комната, рёбра только между соседними клетками
            var cells = new HashSet<(int, int)>();
            foreach (var r in f.Rooms) if (!cells.Add((r.X, r.Y))) errors.Add($"две комнаты в клетке {r.X},{r.Y}");
            foreach (var e in f.Edges)
            {
                var a = f.Room(e.A); var b = f.Room(e.B);
                if (Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) != 1) errors.Add($"коридор {e.A}-{e.B} между несоседними клетками");
            }
            return errors;
        }
    }
}
