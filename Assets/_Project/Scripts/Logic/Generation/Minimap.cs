using System.Collections.Generic;
using FotF.State;

namespace FotF.Logic.Generation
{
    public enum MinimapIcon { None, Merchant, Fountain, MiniBoss, Shrine }

    public readonly struct MinimapCell
    {
        public readonly int RoomId;
        public readonly bool Known;      // контур виден (посещена или соседняя)
        public readonly bool Visited;
        public readonly RoomType? Type;  // тип известен только после захода
        public readonly MinimapIcon DoorIcon;
        public MinimapCell(int id, bool known, bool visited, RoomType? type, MinimapIcon icon)
        { RoomId = id; Known = known; Visited = visited; Type = type; DoorIcon = icon; }
    }

    /// <summary>
    /// Мини-карта (GDD §3.2): туман; видны посещённые и соседние комнаты. На двери — значок типа
    /// (торговец, фонтан, мини-босс, святилище), остальное скрыто до захода (п.166). Секрет не виден, пока стена цела.
    /// </summary>
    public static class Minimap
    {
        public static List<MinimapCell> Build(FloorLayout f, ISet<int> openedSecretWalls = null)
        {
            var known = new HashSet<int>();
            foreach (var r in f.Rooms)
            {
                if (r.Status == RoomStatus.Unvisited) continue;
                known.Add(r.Id);
                foreach (var e in f.Edges)
                {
                    int other = e.A == r.Id ? e.B : e.B == r.Id ? e.A : -1;
                    if (other < 0) continue;
                    if (e.Secret && (openedSecretWalls == null || !openedSecretWalls.Contains(other))) continue;
                    known.Add(other);
                }
            }
            var cells = new List<MinimapCell>();
            foreach (var r in f.Rooms)
            {
                if (!known.Contains(r.Id)) continue;
                bool visited = r.Status != RoomStatus.Unvisited;
                cells.Add(new MinimapCell(r.Id, true, visited, visited ? r.Type : (RoomType?)null, visited ? MinimapIcon.None : Icon(r.Type)));
            }
            return cells;
        }

        public static MinimapIcon Icon(RoomType t)
        {
            switch (t)
            {
                case RoomType.Merchant: return MinimapIcon.Merchant;
                case RoomType.Fountain: return MinimapIcon.Fountain;
                case RoomType.MiniBoss: return MinimapIcon.MiniBoss;
                case RoomType.Shrine: return MinimapIcon.Shrine;
                default: return MinimapIcon.None;
            }
        }
    }
}
