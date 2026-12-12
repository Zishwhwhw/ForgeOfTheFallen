using System;

namespace FotF.Logic.World
{
    public enum HazardPhase { Idle, Telegraph, Active, Done }

    /// <summary>
    /// Опасность пола с честным телеграфом (GDD §1.3 принцип 2, §8.1 «пол — лава» 10 с, §8.4 ловушки):
    /// Idle → Telegraph → Active → (повтор: Idle | разовая: Done). Урон наносится тиками только в Active.
    /// </summary>
    public sealed class HazardCycle
    {
        public readonly float TelegraphSeconds, ActiveSeconds, IdleSeconds, TickSeconds;
        public readonly bool Loop;

        public HazardPhase Phase { get; private set; } = HazardPhase.Idle;
        public float PhaseLeft { get; private set; }
        float _tickLeft;

        /// <param name="idleSeconds">для разовой — задержка до телеграфа; для цикла — пауза между срабатываниями</param>
        public HazardCycle(float telegraph, float active, float idle, float tick, bool loop)
        {
            TelegraphSeconds = Math.Max(0f, telegraph); ActiveSeconds = Math.Max(0f, active);
            IdleSeconds = Math.Max(0f, idle); TickSeconds = tick > 0f ? tick : float.MaxValue; Loop = loop;
            PhaseLeft = IdleSeconds;
        }

        /// <summary>Разовая лава: телеграф, затем activeSeconds горит, потом Done.</summary>
        public static HazardCycle Once(float telegraph, float active, float tick) => new HazardCycle(telegraph, active, 0f, tick, false);

        /// <summary>Шаг времени. Возвращает число тиков урона за шаг (для стоящих в зоне).</summary>
        public int Tick(float dt)
        {
            int ticks = 0;
            int guard = 0;
            while (dt > 0f && Phase != HazardPhase.Done && guard++ < 64)
            {
                float step = Math.Min(dt, PhaseLeft);
                if (Phase == HazardPhase.Active)
                {
                    float t = step;
                    while (t > 0f && _tickLeft <= t) { t -= _tickLeft; ticks++; _tickLeft = TickSeconds; }
                    _tickLeft -= t;
                }
                dt -= step; PhaseLeft -= step;
                if (PhaseLeft <= 1e-6f) Next();
                else break;
            }
            return ticks;
        }

        /// <summary>Сразу в активную фазу засчитывается первый тик (встал в лаву — обжёгся сразу).</summary>
        void Next()
        {
            switch (Phase)
            {
                case HazardPhase.Idle: Phase = HazardPhase.Telegraph; PhaseLeft = TelegraphSeconds; break;
                case HazardPhase.Telegraph: Phase = HazardPhase.Active; PhaseLeft = ActiveSeconds; _tickLeft = 0f; break;
                case HazardPhase.Active:
                    if (Loop) { Phase = HazardPhase.Idle; PhaseLeft = IdleSeconds; }
                    else { Phase = HazardPhase.Done; PhaseLeft = 0f; }
                    break;
            }
        }

        public bool Dangerous => Phase == HazardPhase.Active;
        public bool Warning => Phase == HazardPhase.Telegraph;
    }
}
