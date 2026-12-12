using System;
using System.Collections.Generic;
using FotF.Data;
using FotF.Logic.Combat;
using FotF.Logic.Status;
using FotF.State;

namespace FotF.Logic.Enemies
{
    /// <summary>Шаг врага за кадр: статусы (урон, замедление, оглушение) → таймеры → мозг.</summary>
    public static class EnemyRuntime
    {
        public static EnemyOutput Tick(EnemyState s, EnemyBrainBase brain, in EnemySense sense, StatusRules rules, float dt, IRandom rng)
        {
            if (s.IsDead) return EnemyOutput.Idle(s.FacingDeg);
            var st = StatusService.Tick(s.Statuses, rules, dt);
            int statusDamage = 0; bool died = false;
            if (st.Damage > 0 && !s.Invulnerable)
            {
                statusDamage = ApplyToHp(s, st.Damage);
                died = s.IsDead;
            }
            if (died) { var d = EnemyOutput.Idle(s.FacingDeg); d.StatusDamage = statusDamage; d.DiedFromStatus = true; return d; }

            if (st.Incapacitated)
            {
                // заморозка/шок: стоит, замах сбит
                if (s.Phase == EnemyPhase.Windup || s.Phase == EnemyPhase.Channel || s.Phase == EnemyPhase.Lunge || s.Phase == EnemyPhase.Dive)
                { s.Phase = EnemyPhase.Recover; s.PhaseTimeLeft = 0.2f; }
                var o = EnemyOutput.Idle(s.FacingDeg); o.StatusDamage = statusDamage; return o;
            }

            float sdt = dt * st.SpeedMultiplier;               // холод замедляет и движение, и замахи
            if (s.PhaseTimeLeft > 0f) s.PhaseTimeLeft -= sdt;
            if (s.AbilityCooldownLeft > 0f) s.AbilityCooldownLeft -= sdt;
            var outp = brain.Think(s, sense, sdt, rng);
            outp.Velocity = outp.Velocity * st.SpeedMultiplier;
            outp.StatusDamage = statusDamage;
            return outp;
        }

        /// <summary>Урон мимо щита (статусы). Возвращает снятое HP.</summary>
        static int ApplyToHp(EnemyState s, int amount)
        {
            int before = s.Hp;
            EnemyBrain.ApplyDamage(s, amount);
            return before - s.Hp;
        }
    }

    public enum HitOutcome { Ignored, Blocked, Hit }

    public readonly struct EnemyHitResult
    {
        public readonly HitOutcome Outcome;
        public readonly int Dealt, Absorbed;
        public readonly bool Killed;
        public readonly int StatusesApplied;
        public EnemyHitResult(HitOutcome o, int dealt, int absorbed, bool killed, int statuses)
        { Outcome = o; Dealt = dealt; Absorbed = absorbed; Killed = killed; StatusesApplied = statuses; }
    }

    /// <summary>Попадание героя по врагу: неуязвимость, щит спереди, временный щит, HP, оглушение, статусы.</summary>
    public static class EnemyCombat
    {
        /// <param name="toSource">Вектор от врага к источнику удара (для щита спереди).</param>
        /// <param name="isProjectile">Снаряд (щит щитоносца блокирует только снаряды).</param>
        /// <param name="isArea">Взрыв/площадь — щит не спасает (GDD §7.4: контригра «взрыв»).</param>
        public static EnemyHitResult ApplyHit(EnemyState s, EnemyBrainBase brain, in HitPayload hit, Vec2 toSource, bool isProjectile, bool isArea,
                                              StatusRules rules, IRandom rng, bool isBoss = false)
        {
            if (s.IsDead) return new EnemyHitResult(HitOutcome.Ignored, 0, 0, false, 0);
            if (s.Invulnerable) return new EnemyHitResult(HitOutcome.Blocked, 0, 0, false, 0);
            var spec = brain?.Spec;
            if (spec != null && spec.Behavior == "FrontShield" && isProjectile && !isArea
                && Geometry.FromFront(s.FacingDeg, toSource, spec.Get("shieldArc", 120f)))
                return new EnemyHitResult(HitOutcome.Blocked, 0, 0, false, 0);

            int dmg = Math.Max(0, hit.Damage);
            int absorbed = Math.Min(s.Shield, dmg);
            s.Shield -= absorbed; dmg -= absorbed;
            int before = s.Hp;
            bool killed = dmg > 0 && EnemyBrain.ApplyDamage(s, dmg);
            brain?.OnDamaged(s);
            int statuses = 0;
            if (!s.IsDead)
            {
                if (hit.StunSeconds > 0f) EnemyBrain.Stun(s, hit.StunSeconds);
                statuses = ApplyStatuses(s.Statuses, hit, rules, rng, isBoss);
                if (s.Statuses.Shocked) brain?.OnDamaged(s);      // шок прерывает луч (культист)
            }
            return new EnemyHitResult(HitOutcome.Hit, before - s.Hp, absorbed, killed, statuses);
        }

        public static int ApplyStatuses(StatusSet set, in HitPayload hit, StatusRules rules, IRandom rng, bool isBoss = false, bool burnImmune = false)
        {
            if (hit.Elements == null || hit.StatusChance <= 0f) return 0;
            int n = 0;
            foreach (var e in hit.Elements)
                if (rules.For(e) != null && rng.Chance(hit.StatusChance) && StatusService.Apply(set, e, rules, rng, isBoss, burnImmune)) n++;
            return n;
        }

        /// <summary>Лечение и щит от культиста (луч или стрела химеры). Щит не копится выше значения.</summary>
        public static void Support(EnemyState s, float heal, int shield)
        {
            if (s.IsDead) return;
            if (heal > 0f) s.Hp = Math.Min(s.MaxHp, s.Hp + (int)Math.Ceiling(heal));
            if (shield > 0) s.Shield = Math.Max(s.Shield, shield);
        }
    }

    /// <summary>Деление слизня (GDD §7.4: 50 → 2×20 → 4×8): при смерти стадии stage рождаются дети стадии stage+1.</summary>
    public static class SlimeSplit
    {
        /// <summary>Сколько детей и с каким HP; (0,0) — делиться больше некуда.</summary>
        public static (int count, int maxHp) Children(EnemySpec spec, int stage)
        {
            if (spec?.SplitStages == null || stage < 0 || stage >= spec.SplitStages.Count) return (0, 0);
            var next = spec.SplitStages[stage];
            // в JSON количество задано суммарно на стадию (2, затем 4): каждый родитель рождает свою долю
            int parents = stage == 0 ? 1 : Math.Max(1, spec.SplitStages[stage - 1].count);
            return (Math.Max(1, next.count / parents), next.maxHp);
        }

        /// <summary>Инициализировать ребёнка: своя стадия и HP.</summary>
        public static void InitChild(EnemyState child, int parentStage, int maxHp)
        {
            child.Stage = parentStage + 1;
            child.MaxHp = child.Hp = maxHp;
        }
    }

    /// <summary>Удары врага по герою.</summary>
    public static class HeroDefense
    {
        public readonly struct Result
        {
            public readonly DamageResult Damage; public readonly bool StatusApplied;
            public Result(DamageResult d, bool s) { Damage = d; StatusApplied = s; }
        }

        /// <summary>Урон герою: броня-щит (Vitals) + статус (яд крысы 20%, горение…); «Огнеупорность» — иммунитет к горению.</summary>
        public static Result TakeHit(HeroState hero, in VitalsConfig cfg, int damage, Element element, float statusChance, StatusRules rules, IRandom rng, bool burnImmune)
        {
            var d = Vitals.ApplyDamage(hero, damage, cfg);
            bool status = false;
            if (!d.Blocked && !hero.IsDead && statusChance > 0f && rules.For(element) != null && rng.Chance(statusChance))
                status = StatusService.Apply(hero.Statuses, element, rules, rng, false, burnImmune);
            return new Result(d, status);
        }

        /// <summary>Статусы героя за кадр: урон через броню (GDD §4.1: броня защищает и от яда/горения).</summary>
        public static StatusTick TickStatuses(HeroState hero, in VitalsConfig cfg, StatusRules rules, float dt, bool burnImmune)
        {
            if (burnImmune) { hero.Statuses.BurnLeft = 0f; }
            var t = StatusService.Tick(hero.Statuses, rules, dt);
            if (t.Damage > 0) Vitals.ApplyDamage(hero, t.Damage, cfg);
            return t;
        }

        /// <summary>Попадает ли атака врага по точке героя (для View, когда физика не нужна: взмах, круг, линия).</summary>
        public static bool Hits(in EnemyAttack a, Vec2 origin, Vec2 heroPos, float heroRadius = 0.3f)
        {
            switch (a.Shape)
            {
                case AttackShape.Circle: return Vec2.Distance(origin, heroPos) <= a.Radius + heroRadius;
                case AttackShape.Fan: return Geometry.InArc(origin, a.AngleDeg, a.ArcDeg, a.Radius + heroRadius, heroPos);
                case AttackShape.Line:
                {
                    var end = origin + Vec2.FromAngle(a.AngleDeg) * a.Length;
                    return Geometry.DistanceToSegment(origin, end, heroPos) <= Math.Max(0.3f, a.Radius) + heroRadius;
                }
                case AttackShape.Ring:
                {
                    float d = Vec2.Distance(origin, heroPos);
                    return Math.Abs(d - a.Radius) <= Math.Max(0.3f, a.Length * 0.5f) + heroRadius;
                }
            }
            return false;
        }
    }
}
