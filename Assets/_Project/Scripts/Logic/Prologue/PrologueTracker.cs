using System;
using System.Collections.Generic;

namespace FotF.Logic.Prologue
{
    /// <summary>Шаги обучения (GDD §2.5, минуты 0–5): ходьба, прицел, стрельба, смена оружия, dash, бой, первый сплав.</summary>
    public enum PrologueStep { Move, Shoot, Swap, Dash, Fight, Fuse, Done }

    public enum PrologueEvent { Moved, HitDummy, Swapped, Dashed, RoomCleared, Fused }

    /// <summary>
    /// Пролог — 5 комнат без сюжета (GDD §2.2, п.140): 1 — ходьба и прицел, 2 — стрельба и смена оружия, 3 — dash, 4 — бой, 5 — первый сплав.
    /// Комната открывает дверь дальше, когда все её шаги выполнены. Сколько раз повторить действие — Need (данные сцены, по умолчанию 1).
    /// </summary>
    public sealed class PrologueTracker
    {
        public static readonly PrologueStep[][] Rooms =
        {
            new[] { PrologueStep.Move },
            new[] { PrologueStep.Shoot, PrologueStep.Swap },
            new[] { PrologueStep.Dash },
            new[] { PrologueStep.Fight },
            new[] { PrologueStep.Fuse },
        };

        readonly Dictionary<PrologueStep, int> _need = new Dictionary<PrologueStep, int>();
        readonly Dictionary<PrologueStep, int> _done = new Dictionary<PrologueStep, int>();

        public int Room { get; private set; }
        public bool Finished => Room >= Rooms.Length;
        public event Action<int> RoomCompleted;

        public PrologueTracker(IReadOnlyDictionary<PrologueStep, int> need = null)
        {
            foreach (PrologueStep s in Enum.GetValues(typeof(PrologueStep))) { _need[s] = 1; _done[s] = 0; }
            if (need != null) foreach (var kv in need) _need[kv.Key] = Math.Max(1, kv.Value);
        }

        /// <summary>Текущий невыполненный шаг комнаты (для подсказки) или Done.</summary>
        public PrologueStep Current
        {
            get
            {
                if (Finished) return PrologueStep.Done;
                foreach (var s in Rooms[Room]) if (_done[s] < _need[s]) return s;
                return PrologueStep.Done;
            }
        }

        public int Progress(PrologueStep s) => _done[s];
        public int Need(PrologueStep s) => _need[s];

        /// <summary>Событие засчитывается только для шагов текущей комнаты (нельзя «пройти» dash в первой комнате).</summary>
        public bool Report(PrologueEvent e)
        {
            if (Finished) return false;
            var step = StepOf(e);
            if (Array.IndexOf(Rooms[Room], step) < 0 || _done[step] >= _need[step]) return false;
            _done[step]++;
            if (Current == PrologueStep.Done)
            {
                int completed = Room++;
                RoomCompleted?.Invoke(completed);
            }
            return true;
        }

        static PrologueStep StepOf(PrologueEvent e)
        {
            switch (e)
            {
                case PrologueEvent.Moved: return PrologueStep.Move;
                case PrologueEvent.HitDummy: return PrologueStep.Shoot;
                case PrologueEvent.Swapped: return PrologueStep.Swap;
                case PrologueEvent.Dashed: return PrologueStep.Dash;
                case PrologueEvent.RoomCleared: return PrologueStep.Fight;
                default: return PrologueStep.Fuse;
            }
        }
    }
}
