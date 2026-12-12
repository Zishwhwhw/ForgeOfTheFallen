using System.Collections.Generic;

namespace FotF.State
{
    /// <summary>Типы комнат среза (GDD §8.3). Босс — отдельная сцена после 4-го этажа.</summary>
    public enum RoomType { Start, Combat, Elite, Treasure, Forge, Merchant, MiniBoss, Secret, Fountain, HelperCage, Shrine, Landmark }

    /// <summary>Модификаторы боевой комнаты (GDD §8.1, шанс 10–15%).</summary>
    public enum RoomModifier { None, Darkness, LowBulletGravity, LavaFloor, DoubleElites }

    /// <summary>Подсказка размера для выбора шаблона комнаты (GDD п.39: разные размеры, длинные залы, непрямоугольные арены).</summary>
    public enum RoomSize { Small, Medium, Large, Long }

    public enum RoomStatus { Unvisited, Visited, Cleared }

    /// <summary>Стороны двери (сетка этажа: X вправо, Y вверх).</summary>
    [System.Flags]
    public enum DoorSides { None = 0, North = 1, East = 2, South = 4, West = 8 }

    public sealed class WaveGroup
    {
        public string EnemyId;
        public int Count;
        public WaveGroup() { }
        public WaveGroup(string id, int count) { EnemyId = id; Count = count; }
    }

    public sealed class Wave
    {
        public readonly List<WaveGroup> Groups = new List<WaveGroup>();
        public int TotalCount { get { int n = 0; foreach (var g in Groups) n += g.Count; return n; } }
    }

    public sealed class RoomNode
    {
        public int Id;
        public int X, Y;                 // клетка сетки этажа
        public RoomType Type;
        public RoomSize Size;
        public RoomModifier Modifier;
        public DoorSides Doors;
        /// <summary>Дверь к этой комнате — секретная стена (ломается бомбой).</summary>
        public bool BehindSecretWall;
        /// <summary>Волны боя (пусто — комната без боя).</summary>
        public readonly List<Wave> Waves = new List<Wave>();
        /// <summary>Сундук после зачистки — мимик (жадность, этажная вероятность).</summary>
        public bool ChestIsMimic;

        // runtime
        public RoomStatus Status;
        public bool ChestOpened;
        public bool HasFight => Waves.Count > 0;
    }

    public sealed class RoomEdge
    {
        public int A, B;
        public bool Secret;
        public RoomEdge() { }
        public RoomEdge(int a, int b, bool secret) { A = a; B = b; Secret = secret; }
    }

    /// <summary>Граф этажа (Architecture §4): комнаты на сетке + рёбра-коридоры.</summary>
    public sealed class FloorLayout
    {
        public int Seed;
        public int FloorIndex;           // 0..3
        public readonly List<RoomNode> Rooms = new List<RoomNode>();
        public readonly List<RoomEdge> Edges = new List<RoomEdge>();
        public int StartRoom;

        public RoomNode Room(int id) => Rooms[id];

        public IEnumerable<int> Neighbors(int id, bool includeSecret = true)
        {
            foreach (var e in Edges)
            {
                if (e.Secret && !includeSecret) continue;
                if (e.A == id) yield return e.B;
                else if (e.B == id) yield return e.A;
            }
        }

        public int Degree(int id, bool includeSecret = true) { int n = 0; foreach (var _ in Neighbors(id, includeSecret)) n++; return n; }

        public RoomNode At(int x, int y)
        {
            foreach (var r in Rooms) if (r.X == x && r.Y == y) return r;
            return null;
        }
    }
}
