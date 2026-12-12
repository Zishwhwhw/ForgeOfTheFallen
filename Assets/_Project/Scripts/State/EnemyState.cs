namespace FotF.State
{
    public enum EnemyPhase { Idle, Chase, Windup, Strike, Recover, Stunned, Dead, Disguised, Statue, Dive, Channel, Hop, Lunge }

    /// <summary>Runtime-состояние врага.</summary>
    public sealed class EnemyState
    {
        public int Hp, MaxHp;
        public EnemyPhase Phase = EnemyPhase.Idle;
        /// <summary>Секунд до конца текущей фазы (замах, восстановление, оглушение).</summary>
        public float PhaseTimeLeft;
        public bool IsDead => Phase == EnemyPhase.Dead;

        public string DefinitionId;
        public readonly StatusSet Statuses = new StatusSet();
        /// <summary>Временный щит (дал культист): поглощает урон первым.</summary>
        public int Shield;
        /// <summary>Неуязвим (гаргулья-статуя, щит химеры при живых союзниках).</summary>
        public bool Invulnerable;
        /// <summary>Куда смотрит (градусы): щит спереди, направление удара, зафиксированное в начале замаха.</summary>
        public float FacingDeg;
        public float LockedDeg;
        /// <summary>Номер выбранной атаки (у мини-босса/химер).</summary>
        public int AttackIndex;
        /// <summary>Второй таймер: перезарядка особой способности (пикирование, луч, выстрел статуи).</summary>
        public float AbilityCooldownLeft;
        /// <summary>Время до смены направления хаотичного полёта.</summary>
        public float WanderLeft;
        public float WanderDeg;
        /// <summary>Стадия деления (слизень: 0 → 1 → 2).</summary>
        public int Stage;
        /// <summary>Разовые события: мимик раскрылся, капитан позвал подмогу, гаргулья ожила.</summary>
        public bool Revealed, Summoned, Awakened;
    }

    public enum EncounterPhase { NotStarted, Fighting, BetweenWaves, Cleared }

    /// <summary>Runtime-состояние боевой встречи комнаты.</summary>
    public sealed class EncounterState
    {
        public EncounterPhase Phase = EncounterPhase.NotStarted;
        public int WaveIndex = -1;
        public int Alive;
        public float DelayLeft;
    }
}
