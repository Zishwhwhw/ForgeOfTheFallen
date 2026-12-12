using System;
using FotF.Data;
using FotF.State;

namespace FotF.Logic.Status
{
    /// <summary>Итог шага статусов за кадр.</summary>
    public readonly struct StatusTick
    {
        /// <summary>Урон от горения и яда за этот шаг (идёт через броню у героя — GDD §4.1).</summary>
        public readonly int Damage;
        /// <summary>Множитель скорости: холод замедляет, заморозка/шок — 0.</summary>
        public readonly float SpeedMultiplier;
        public readonly bool Incapacitated;
        public StatusTick(int damage, float speed, bool incapacitated)
        { Damage = damage; SpeedMultiplier = speed; Incapacitated = incapacitated; }
    }

    /// <summary>
    /// Статусы среза (GDD §7.3): горение (обновляет таймер), холод (3 стака → заморозка), шок (оглушение), яд (до 5 стаков).
    /// Реакций между статусами нет (п.23), реакций с окружением в срезе нет (п.120).
    /// </summary>
    public static class StatusService
    {
        /// <summary>Наложить статус стихии. false — у стихии нет статуса, иммунитет или резист босса.</summary>
        public static bool Apply(StatusSet s, Element element, StatusRules rules, IRandom rng, bool isBoss = false, bool burnImmune = false)
        {
            var spec = rules.For(element);
            if (spec == null) return false;
            if (element == Element.Fire && burnImmune) return false;
            if (isBoss && spec.BossResist > 0f && rng.Chance(spec.BossResist)) return false;

            switch (element)
            {
                case Element.Fire:
                    if (s.BurnLeft <= 0f) s.BurnTick = spec.TickSeconds;
                    s.BurnLeft = spec.DurationSeconds;
                    return true;
                case Element.Ice:
                    if (s.Frozen) return true;                         // заморозка уже идёт: стаки не копятся
                    s.ColdStacks = Math.Min(Math.Max(1, spec.MaxStacks), s.ColdStacks + 1);
                    s.ColdLeft = spec.DurationSeconds;
                    if (spec.FreezeAtStacks > 0 && s.ColdStacks >= spec.FreezeAtStacks)
                    {
                        s.FrozenLeft = spec.FreezeSeconds;
                        s.ColdStacks = 0; s.ColdLeft = 0f;
                    }
                    return true;
                case Element.Lightning:
                    s.ShockLeft = Math.Max(s.ShockLeft, spec.StunSeconds);
                    return true;
                case Element.Poison:
                    if (s.PoisonStacks <= 0) s.PoisonTick = spec.TickSeconds;
                    s.PoisonStacks = Math.Min(Math.Max(1, spec.MaxStacks), s.PoisonStacks + 1);
                    s.PoisonLeft = spec.DurationSeconds;
                    return true;
            }
            return false;
        }

        public static StatusTick Tick(StatusSet s, StatusRules rules, float dt)
        {
            if (dt <= 0f) return new StatusTick(0, Speed(s, rules), s.Incapacitated);
            float damage = 0f;

            if (s.BurnLeft > 0f)
            {
                damage += Ticks(ref s.BurnTick, Math.Min(dt, s.BurnLeft), rules.Burn.TickSeconds) * rules.Burn.TickDamage;
                s.BurnLeft -= dt;
                if (s.BurnLeft <= 0f) { s.BurnLeft = 0f; s.BurnTick = 0f; }
            }
            if (s.PoisonStacks > 0)
            {
                damage += Ticks(ref s.PoisonTick, Math.Min(dt, s.PoisonLeft), rules.Poison.TickSeconds) * rules.Poison.TickDamage * s.PoisonStacks;
                s.PoisonLeft -= dt;
                if (s.PoisonLeft <= 0f) { s.PoisonLeft = 0f; s.PoisonStacks = 0; s.PoisonTick = 0f; }
            }
            if (s.ColdStacks > 0)
            {
                s.ColdLeft -= dt;
                if (s.ColdLeft <= 0f) { s.ColdLeft = 0f; s.ColdStacks = 0; }
            }
            if (s.FrozenLeft > 0f) s.FrozenLeft = Math.Max(0f, s.FrozenLeft - dt);
            if (s.ShockLeft > 0f) s.ShockLeft = Math.Max(0f, s.ShockLeft - dt);

            return new StatusTick((int)Math.Round(damage), Speed(s, rules), s.Incapacitated);
        }

        /// <summary>Множитель скорости движения и атак от статусов.</summary>
        public static float Speed(StatusSet s, StatusRules rules)
        {
            if (s.Incapacitated) return 0f;
            if (s.Chilled) return Math.Max(0f, 1f - rules.Cold.SlowFraction);
            return 1f;
        }

        /// <summary>Сколько тиков сработало за dt (таймер до следующего тика уменьшается).</summary>
        static int Ticks(ref float untilNext, float dt, float period)
        {
            if (period <= 0f) return 0;
            int n = 0;
            untilNext -= dt;
            while (untilNext <= 1e-5f) { n++; untilNext += period; }
            return n;
        }

        /// <summary>«Цепная реакция» (GDD §7.2): какие статусы передать ближайшему врагу при смерти.</summary>
        public static Element[] SpreadableOnDeath(StatusSet s)
        {
            var list = new System.Collections.Generic.List<Element>(4);
            if (s.Burning) list.Add(Element.Fire);
            if (s.Chilled || s.Frozen) list.Add(Element.Ice);
            if (s.Shocked) list.Add(Element.Lightning);
            if (s.Poisoned) list.Add(Element.Poison);
            return list.ToArray();
        }
    }
}
