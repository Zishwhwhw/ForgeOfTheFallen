using System.Collections.Generic;
using FotF.State;
using UnityEngine;

namespace FotF.View.Run
{
    /// <summary>
    /// Собирает этаж из FloorLayout (Logic): шаблон комнаты по типу и размеру на клетку сетки, коридоры между дверями,
    /// секретные стены. Только инстанцирует готовые префабы (п.141); старый этаж удаляется целиком.
    /// </summary>
    public sealed class RunBuilder : MonoBehaviour
    {
        [Tooltip("Шаг сетки этажа, юниты (больше самой большой комнаты + коридор)")]
        [SerializeField] float cellSize = 28f;
        [Tooltip("Шаблоны комнат: тип(ы) + размер. Для каждого RoomType нужен хотя бы один")]
        [SerializeField] RoomView[] templates = System.Array.Empty<RoomView>();
        [SerializeField] CorridorView corridorPrefab;
        [Tooltip("Арена босса (с BossGolemController внутри)")]
        [SerializeField] BossArenaView bossArenaPrefab;
        [SerializeField] Transform root;

        public readonly Dictionary<int, RoomView> Rooms = new Dictionary<int, RoomView>();
        public BossArenaView Arena { get; private set; }

        public void Clear()
        {
            var r = root ? root : transform;
            for (int i = r.childCount - 1; i >= 0; i--) Destroy(r.GetChild(i).gameObject);
            Rooms.Clear();
            Arena = null;
        }

        public void Build(FloorLayout floor, float waveDelay)
        {
            Clear();
            var parent = root ? root : transform;
            foreach (var node in floor.Rooms)
            {
                var t = Pick(node.Type, node.Size);
                if (t == null) { Debug.LogError($"[RunBuilder] нет шаблона для {node.Type}/{node.Size}", this); continue; }
                var room = Instantiate(t, new Vector3(node.X * cellSize, node.Y * cellSize, 0f), Quaternion.identity, parent);
                room.Setup(node, waveDelay);
                Rooms[node.Id] = room;
            }
            if (corridorPrefab == null) { Debug.LogError("[RunBuilder] нет префаба коридора", this); return; }
            foreach (var e in floor.Edges)
            {
                if (!Rooms.TryGetValue(e.A, out var a) || !Rooms.TryGetValue(e.B, out var b)) continue;
                var na = floor.Room(e.A); var nb = floor.Room(e.B);
                DoorSides sa = Side(nb.X - na.X, nb.Y - na.Y), sb = Side(na.X - nb.X, na.Y - nb.Y);
                // секретная стена — со стороны обычной комнаты, проход ведёт в секрет
                bool aIsSecret = na.Type == RoomType.Secret;
                Vector2 from = aIsSecret ? b.Anchor(sb) : a.Anchor(sa), to = aIsSecret ? a.Anchor(sa) : b.Anchor(sb);
                int secretId = e.Secret ? (aIsSecret ? na.Id : nb.Id) : -1;
                Instantiate(corridorPrefab, parent).Connect(from, to, secretId);
            }
        }

        public BossArenaView BuildBoss()
        {
            Clear();
            if (bossArenaPrefab == null) { Debug.LogError("[RunBuilder] нет префаба арены босса", this); return null; }
            Arena = Instantiate(bossArenaPrefab, Vector3.zero, Quaternion.identity, root ? root : transform);
            return Arena;
        }

        RoomView Pick(RoomType type, RoomSize size)
        {
            RoomView anySize = null, combat = null;
            foreach (var t in templates)
            {
                if (t == null) continue;
                if (t.Fits(type) && t.size == size) return t;
                if (t.Fits(type) && anySize == null) anySize = t;
                if (t.Fits(RoomType.Combat) && combat == null) combat = t;
            }
            return anySize ? anySize : combat;
        }

        static DoorSides Side(int dx, int dy) =>
            dx > 0 ? DoorSides.East : dx < 0 ? DoorSides.West : dy > 0 ? DoorSides.North : DoorSides.South;
    }
}
