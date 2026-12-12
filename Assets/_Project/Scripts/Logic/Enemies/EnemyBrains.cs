using System;
using FotF.Data;
using FotF.State;

namespace FotF.Logic.Enemies
{
    /// <summary>
    /// Мозг врага: чистая логика (Architecture §2). View каждый кадр собирает EnemySense, вызывает EnemyRuntime.Tick
    /// и исполняет EnemyOutput (движение, анимация, удар, снаряд). Числа без значения в GDD — «калибровать»:
    /// берутся из special.values с дефолтами ниже.
    /// </summary>
    public abstract class EnemyBrainBase
    {
        public readonly EnemySpec Spec;
        protected EnemyBrainBase(EnemySpec spec) { Spec = spec; }

        public virtual void Init(EnemyState s)
        {
            s.DefinitionId = Spec.Id;
            s.MaxHp = s.Hp = Spec.MaxHp;
            s.Phase = EnemyPhase.Idle; s.PhaseTimeLeft = 0f;
            s.AbilityCooldownLeft = 0f;
        }

        /// <summary>Шаг мозга; dt уже с учётом замедления.</summary>
        public abstract EnemyOutput Think(EnemyState s, in EnemySense sense, float dt, IRandom rng);

        /// <summary>Вызывается при любом попадании по врагу (мимик раскрывается, луч прерывается).</summary>
        public virtual void OnDamaged(EnemyState s) { if (s.Phase == EnemyPhase.Idle) s.Phase = EnemyPhase.Chase; }

        // ── общие куски ──
        protected static float Deg(Vec2 v, float fallback) => v.SqrLength > 1e-8f ? v.AngleDeg : fallback;

        protected EnemyOutput Move(EnemyState s, Vec2 dir, float speed)
        {
            var o = EnemyOutput.Idle(s.FacingDeg);
            if (dir.SqrLength > 1e-8f) { o.Velocity = dir.Normalized * speed; s.FacingDeg = o.FacingDeg = dir.AngleDeg; }
            return o;
        }

        protected EnemyOutput Stand(EnemyState s) => EnemyOutput.Idle(s.FacingDeg);

        protected static Telegraph Tele(AttackShape shape, float angle, float radius, float arc, float length, float left, float total) =>
            new Telegraph { Active = true, Shape = shape, AngleDeg = angle, Radius = radius, ArcDeg = arc, Length = length, Progress = total > 0f ? 1f - Math.Max(0f, left) / total : 1f };

        /// <summary>Ближний цикл: подойти → замах (зона-дуга) → удар → пауза (GDD §7.4, телеграф п.86).</summary>
        protected EnemyOutput MeleeCycle(EnemyState s, in EnemySense sense, float moveSpeed, float poisonChance = 0f)
        {
            switch (s.Phase)
            {
                case EnemyPhase.Idle:
                    if (sense.Distance <= Spec.AggroRange) s.Phase = EnemyPhase.Chase;
                    return Stand(s);
                case EnemyPhase.Chase:
                    if (sense.Distance <= Spec.AttackRange)
                    {
                        s.Phase = EnemyPhase.Windup; s.PhaseTimeLeft = Spec.WindupSeconds;
                        s.LockedDeg = s.FacingDeg = Deg(sense.ToTarget, s.FacingDeg);   // направление фиксируется в начале замаха
                        var w = Stand(s); w.Telegraph = Tele(AttackShape.Fan, s.LockedDeg, Spec.StrikeRadius, Spec.StrikeArcDegrees, 0f, s.PhaseTimeLeft, Spec.WindupSeconds);
                        return w;
                    }
                    return Move(s, sense.ToTarget, moveSpeed);
                case EnemyPhase.Windup:
                {
                    var o = Stand(s);
                    o.FacingDeg = s.LockedDeg;
                    if (s.PhaseTimeLeft > 0f) { o.Telegraph = Tele(AttackShape.Fan, s.LockedDeg, Spec.StrikeRadius, Spec.StrikeArcDegrees, 0f, s.PhaseTimeLeft, Spec.WindupSeconds); return o; }
                    s.Phase = EnemyPhase.Recover; s.PhaseTimeLeft = Spec.RecoverSeconds;
                    o.Action = EnemyAction.MeleeStrike;
                    o.Attack = new EnemyAttack { Shape = AttackShape.Fan, Damage = Spec.AttackDamage, AngleDeg = s.LockedDeg, Radius = Spec.StrikeRadius, ArcDeg = Spec.StrikeArcDegrees, PoisonChance = poisonChance };
                    return o;
                }
                case EnemyPhase.Recover:
                case EnemyPhase.Stunned:
                    if (s.PhaseTimeLeft <= 0f) s.Phase = EnemyPhase.Chase;
                    return Stand(s);
                default:
                    return Stand(s);
            }
        }

        /// <summary>Пикирование (мышь, гаргулья, химеры): замах-линия → рывок по прямой с уроном касанием.</summary>
        protected EnemyOutput DiveCycle(EnemyState s, in EnemySense sense, float damage, ref bool handled)
        {
            float windup = Spec.Get("diveWindup", 0.5f), duration = Spec.Get("diveSeconds", 0.4f), speed = Spec.Get("diveSpeed", 9f);
            float length = speed * duration;
            handled = true;
            switch (s.Phase)
            {
                case EnemyPhase.Windup:
                {
                    var o = Stand(s); o.Flying = true; o.FacingDeg = s.LockedDeg;
                    if (s.PhaseTimeLeft > 0f) { o.Telegraph = Tele(AttackShape.Line, s.LockedDeg, 0.6f, 0f, length, s.PhaseTimeLeft, windup); return o; }
                    s.Phase = EnemyPhase.Dive; s.PhaseTimeLeft = duration;
                    o.Action = EnemyAction.Dive;
                    o.Velocity = Vec2.FromAngle(s.LockedDeg) * speed;
                    o.DamagingContact = true; o.Attack = new EnemyAttack { Shape = AttackShape.Line, Damage = (int)damage, AngleDeg = s.LockedDeg, Length = length };
                    return o;
                }
                case EnemyPhase.Dive:
                {
                    var o = Stand(s); o.Flying = true; o.FacingDeg = s.LockedDeg;
                    if (s.PhaseTimeLeft > 0f)
                    {
                        o.Velocity = Vec2.FromAngle(s.LockedDeg) * speed;
                        o.DamagingContact = true; o.Attack = new EnemyAttack { Shape = AttackShape.Line, Damage = (int)damage, AngleDeg = s.LockedDeg, Length = length };
                        return o;
                    }
                    s.Phase = EnemyPhase.Recover; s.PhaseTimeLeft = Spec.Get("diveRecover", 0.6f);
                    s.AbilityCooldownLeft = Spec.Get("diveCooldown", 2.5f);
                    o.Action = EnemyAction.Land;
                    return o;
                }
            }
            handled = false;
            return default;
        }

        protected void StartDive(EnemyState s, in EnemySense sense)
        {
            s.Phase = EnemyPhase.Windup; s.PhaseTimeLeft = Spec.Get("diveWindup", 0.5f);
            s.LockedDeg = s.FacingDeg = Deg(sense.ToTarget, s.FacingDeg);
        }

        protected bool DiveReady(EnemyState s, in EnemySense sense) =>
            s.AbilityCooldownLeft <= 0f && sense.Distance <= Spec.Get("diveRange", 6f);

        /// <summary>Хаотичный полёт: случайный курс со смещением к цели.</summary>
        protected EnemyOutput Wander(EnemyState s, in EnemySense sense, float dt, IRandom rng, float speed)
        {
            s.WanderLeft -= dt;
            if (s.WanderLeft <= 0f)
            {
                s.WanderLeft = rng.Range(Spec.Get("wanderMin", 0.4f), Spec.Get("wanderMax", 0.8f));
                s.WanderDeg = rng.Range(0f, 360f);
            }
            var dir = Vec2.FromAngle(s.WanderDeg) + sense.ToTarget.Normalized * Spec.Get("chaseBias", 0.6f);
            var o = Move(s, dir, speed);
            o.Flying = true;
            return o;
        }

        /// <summary>Выстрел с прицельной линией (лучник, статуя, химера): замах — линия на полу, затем снаряд.</summary>
        protected EnemyOutput AimedShot(EnemyState s, in EnemySense sense, float windup, int damage, float speed, ref bool fired)
        {
            fired = false;
            float length = speed * Spec.Get("arrowLifetime", 1.2f);
            if (s.Phase != EnemyPhase.Windup)
            {
                s.Phase = EnemyPhase.Windup; s.PhaseTimeLeft = windup;
                s.LockedDeg = s.FacingDeg = Deg(sense.ToTarget, s.FacingDeg);
            }
            var o = Stand(s); o.FacingDeg = s.LockedDeg;
            if (s.PhaseTimeLeft > Spec.Get("aimLockSeconds", 0.2f))
                s.LockedDeg = o.FacingDeg = Deg(sense.ToTarget, s.LockedDeg);   // ведёт цель до последних 0.2 с, затем фиксирует
            if (s.PhaseTimeLeft > 0f) { o.Telegraph = Tele(AttackShape.Line, s.LockedDeg, 0.15f, 0f, length, s.PhaseTimeLeft, windup); return o; }
            fired = true;
            o.Action = EnemyAction.Shoot;
            o.Attack = new EnemyAttack { Shape = AttackShape.Line, Damage = damage, AngleDeg = s.LockedDeg, Count = 1, ProjectileSpeed = speed, Length = length };
            return o;
        }
    }

    /// <summary>Скелет-мечник (и призванные Капитаном): подходит, замах 0.5 с, рубит.</summary>
    public sealed class SwordsmanBrain : EnemyBrainBase
    {
        public SwordsmanBrain(EnemySpec spec) : base(spec) { }
        public override EnemyOutput Think(EnemyState s, in EnemySense sense, float dt, IRandom rng) => MeleeCycle(s, sense, Spec.MoveSpeed);
    }

    /// <summary>Крыса: стая, быстрые укусы, яд 20%.</summary>
    public sealed class RatBrain : EnemyBrainBase
    {
        public RatBrain(EnemySpec spec) : base(spec) { }
        public override EnemyOutput Think(EnemyState s, in EnemySense sense, float dt, IRandom rng) => MeleeCycle(s, sense, Spec.MoveSpeed, Spec.Get("poisonChance", 0.2f));
    }

    /// <summary>Скелет-щитоносец: медленный, щит спереди блокирует снаряды, разворачивается не мгновенно (можно обойти).</summary>
    public sealed class ShieldbearerBrain : EnemyBrainBase
    {
        public ShieldbearerBrain(EnemySpec spec) : base(spec) { }
        public override EnemyOutput Think(EnemyState s, in EnemySense sense, float dt, IRandom rng)
        {
            float before = s.FacingDeg;
            var o = MeleeCycle(s, sense, Spec.MoveSpeed);
            if (s.Phase != EnemyPhase.Windup && s.Phase != EnemyPhase.Recover)
            {
                // медленный поворот щита к герою
                float target = Deg(sense.ToTarget, before);
                float turned = Combat.Geometry.SteerDeg(before, Vec2.FromAngle(target), Spec.Get("turnRate", 90f), dt);
                s.FacingDeg = o.FacingDeg = turned;
            }
            return o;
        }
    }

    /// <summary>Скелет-лучник: держит дистанцию, стреляет с прицельной линией.</summary>
    public class ArcherBrain : EnemyBrainBase
    {
        public ArcherBrain(EnemySpec spec) : base(spec) { }

        protected virtual EnemyOutput Decorate(EnemyOutput o) => o;

        public override EnemyOutput Think(EnemyState s, in EnemySense sense, float dt, IRandom rng)
        {
            float min = Spec.Get("keepMin", 4f), max = Spec.Get("keepMax", 7f);
            switch (s.Phase)
            {
                case EnemyPhase.Idle:
                    if (sense.Distance <= Spec.AggroRange) s.Phase = EnemyPhase.Chase;
                    return Stand(s);
                case EnemyPhase.Windup:
                {
                    bool fired = false;
                    var o = AimedShot(s, sense, Spec.WindupSeconds, Spec.AttackDamage, Spec.Get("arrowSpeed", 10f), ref fired);
                    if (fired) { s.Phase = EnemyPhase.Recover; s.PhaseTimeLeft = Spec.RecoverSeconds; o = Decorate(o); }
                    return o;
                }
                case EnemyPhase.Recover:
                case EnemyPhase.Stunned:
                    if (s.PhaseTimeLeft <= 0f) s.Phase = EnemyPhase.Chase;
                    return Stand(s);
                case EnemyPhase.Chase:
                {
                    float d = sense.Distance;
                    if (d < min) return Move(s, -sense.ToTarget, Spec.MoveSpeed);                   // отступает
                    if (d > max || !sense.TargetVisible) return Move(s, sense.ToTarget, Spec.MoveSpeed);
                    if (s.AbilityCooldownLeft <= 0f)
                    {
                        s.AbilityCooldownLeft = Spec.Get("shotCooldown", 1.6f);
                        bool fired = false;
                        return AimedShot(s, sense, Spec.WindupSeconds, Spec.AttackDamage, Spec.Get("arrowSpeed", 10f), ref fired);
                    }
                    // в своей полосе — смещается боком, иногда меняя сторону
                    s.WanderLeft -= dt;
                    if (s.WanderLeft <= 0f) { s.WanderLeft = rng.Range(1f, 2f); s.WanderDeg = rng.Chance(0.5f) ? 1f : -1f; }
                    var side = sense.ToTarget.Perp * (s.WanderDeg >= 0f ? 1f : -1f);
                    var mv = Move(s, side, Spec.MoveSpeed * 0.5f); mv.FacingDeg = s.FacingDeg = Deg(sense.ToTarget, s.FacingDeg);
                    return mv;
                }
                default: return Stand(s);
            }
        }
    }

    /// <summary>Летучая мышь: хаотичный полёт и пикирование.</summary>
    public sealed class BatBrain : EnemyBrainBase
    {
        public BatBrain(EnemySpec spec) : base(spec) { }
        public override EnemyOutput Think(EnemyState s, in EnemySense sense, float dt, IRandom rng)
        {
            bool handled = false;
            var d = DiveCycle(s, sense, Spec.AttackDamage, ref handled);
            if (handled) return d;
            if (s.Phase == EnemyPhase.Recover || s.Phase == EnemyPhase.Stunned)
            {
                if (s.PhaseTimeLeft <= 0f) s.Phase = EnemyPhase.Chase;
                var r = Wander(s, sense, dt, rng, Spec.MoveSpeed * 0.5f); return r;
            }
            if (s.Phase == EnemyPhase.Idle) { if (sense.Distance <= Spec.AggroRange) s.Phase = EnemyPhase.Chase; else return Stand(s); }
            if (DiveReady(s, sense)) { StartDive(s, sense); var o = Stand(s); o.Flying = true; return o; }
            return Wander(s, sense, dt, rng, Spec.MoveSpeed);
        }
    }

    /// <summary>Слизень: прыжки к герою, удар при приземлении; делится при смерти (SlimeSplit).</summary>
    public sealed class SlimeBrain : EnemyBrainBase
    {
        public SlimeBrain(EnemySpec spec) : base(spec) { }
        public override EnemyOutput Think(EnemyState s, in EnemySense sense, float dt, IRandom rng)
        {
            float rest = Spec.Get("hopInterval", 1.0f), windup = Spec.Get("hopWindup", 0.3f), hop = Spec.Get("hopSeconds", 0.35f);
            float radius = Spec.Get("landRadius", 0.8f) * (1f - 0.25f * s.Stage);
            switch (s.Phase)
            {
                case EnemyPhase.Idle:
                    if (sense.Distance <= Spec.AggroRange) { s.Phase = EnemyPhase.Recover; s.PhaseTimeLeft = rest * 0.5f; }
                    return Stand(s);
                case EnemyPhase.Recover:
                case EnemyPhase.Stunned:
                case EnemyPhase.Chase:
                    if (s.PhaseTimeLeft > 0f) return Stand(s);
                    s.Phase = EnemyPhase.Windup; s.PhaseTimeLeft = windup;
                    s.LockedDeg = s.FacingDeg = Deg(sense.ToTarget, s.FacingDeg);
                    return Stand(s);
                case EnemyPhase.Windup:
                {
                    var o = Stand(s);
                    if (s.PhaseTimeLeft > 0f) { o.Telegraph = Tele(AttackShape.Circle, 0f, radius, 360f, 0f, s.PhaseTimeLeft, windup); return o; }
                    s.Phase = EnemyPhase.Hop; s.PhaseTimeLeft = hop;
                    return Move(s, Vec2.FromAngle(s.LockedDeg), Math.Min(Spec.Get("hopSpeed", 5f), sense.Distance / Math.Max(0.05f, hop)));
                }
                case EnemyPhase.Hop:
                {
                    if (s.PhaseTimeLeft > 0f) { var o = Move(s, Vec2.FromAngle(s.LockedDeg), Spec.Get("hopSpeed", 5f)); o.Flying = true; return o; }
                    s.Phase = EnemyPhase.Recover; s.PhaseTimeLeft = rest;
                    var land = Stand(s);
                    land.Action = EnemyAction.Land;
                    land.Attack = new EnemyAttack { Shape = AttackShape.Circle, Damage = Spec.AttackDamage, Radius = radius, ArcDeg = 360f };
                    return land;
                }
                default: return Stand(s);
            }
        }
    }

    /// <summary>Культист-ритуалист: держится позади, видимым лучом лечит и даёт щит ближайшим; луч прерывается ударом или шоком.</summary>
    public sealed class CultistBrain : EnemyBrainBase
    {
        public CultistBrain(EnemySpec spec) : base(spec) { }

        public override void OnDamaged(EnemyState s)
        {
            base.OnDamaged(s);
            if (s.Phase == EnemyPhase.Channel) Interrupt(s);
        }

        void Interrupt(EnemyState s)
        {
            s.Phase = EnemyPhase.Recover; s.PhaseTimeLeft = Spec.Get("interruptRecover", 1.0f);
            s.AbilityCooldownLeft = Spec.Get("beamCooldown", 4f);
        }

        public override EnemyOutput Think(EnemyState s, in EnemySense sense, float dt, IRandom rng)
        {
            float keep = Spec.Get("keepDistance", 7f), range = Spec.Get("beamRange", 6f);
            switch (s.Phase)
            {
                case EnemyPhase.Idle:
                    if (sense.Distance <= Spec.AggroRange) s.Phase = EnemyPhase.Chase;
                    return Stand(s);
                case EnemyPhase.Recover:
                case EnemyPhase.Stunned:
                    if (s.PhaseTimeLeft <= 0f) s.Phase = EnemyPhase.Chase;
                    return Stand(s);
                case EnemyPhase.Channel:
                {
                    int target = PickAlly(sense, range);
                    if (s.PhaseTimeLeft <= 0f || target < 0) { s.Phase = EnemyPhase.Recover; s.PhaseTimeLeft = Spec.RecoverSeconds; s.AbilityCooldownLeft = Spec.Get("beamCooldown", 4f); return Stand(s); }
                    var o = Stand(s);
                    o.FacingDeg = s.FacingDeg = Deg(sense.Allies[target].Position - sense.Self, s.FacingDeg);
                    o.Action = EnemyAction.Beam; o.BeamTarget = target;
                    o.BeamHeal = Spec.Get("healPerSecond", 8f) * dt;
                    o.BeamShield = sense.Allies[target].HasShield ? 0 : (int)Spec.Get("shield", 15f);
                    return o;
                }
                case EnemyPhase.Windup:
                {
                    bool fired = false;
                    var o = AimedShot(s, sense, Spec.WindupSeconds, Spec.AttackDamage, Spec.Get("boltSpeed", 8f), ref fired);
                    if (fired) { s.Phase = EnemyPhase.Recover; s.PhaseTimeLeft = Spec.RecoverSeconds; }
                    return o;
                }
                default:
                {
                    if (s.AbilityCooldownLeft <= 0f && PickAlly(sense, range) >= 0)
                    {
                        s.Phase = EnemyPhase.Channel; s.PhaseTimeLeft = Spec.Get("channelSeconds", 2f);
                        return Stand(s);
                    }
                    // никого лечить — слабый выстрел, держась позади
                    if (sense.Distance < keep) return Move(s, -sense.ToTarget, Spec.MoveSpeed);
                    if (s.AbilityCooldownLeft <= 0f && sense.TargetVisible)
                    {
                        s.AbilityCooldownLeft = Spec.Get("shotCooldown", 2.5f);
                        bool fired = false;
                        return AimedShot(s, sense, Spec.WindupSeconds, Spec.AttackDamage, Spec.Get("boltSpeed", 8f), ref fired);
                    }
                    if (sense.Distance > keep + 2f) return Move(s, sense.ToTarget, Spec.MoveSpeed);
                    return Stand(s);
                }
            }
        }

        /// <summary>Ближайший союзник в радиусе луча, которому нужна помощь (ранен или без щита).</summary>
        static int PickAlly(in EnemySense sense, float range)
        {
            if (sense.Allies == null) return -1;
            int best = -1; float bestD = range * range;
            for (int i = 0; i < sense.Allies.Count; i++)
            {
                var a = sense.Allies[i];
                if (a.HpFraction >= 1f && a.HasShield) continue;
                float d = (a.Position - sense.Self).SqrLength;
                if (d <= bestD) { bestD = d; best = i; }
            }
            return best;
        }
    }

    /// <summary>Мимик: притворяется сундуком (дышит), раскрывается вблизи или от удара. Дроп без награды сундука.</summary>
    public sealed class MimicBrain : EnemyBrainBase
    {
        public MimicBrain(EnemySpec spec) : base(spec) { }
        public override void Init(EnemyState s) { base.Init(s); s.Phase = EnemyPhase.Disguised; }

        public override void OnDamaged(EnemyState s)
        {
            if (s.Phase == EnemyPhase.Disguised) Reveal(s);
        }

        void Reveal(EnemyState s) { s.Revealed = true; s.Phase = EnemyPhase.Recover; s.PhaseTimeLeft = Spec.Get("revealSeconds", 0.6f); }

        public override EnemyOutput Think(EnemyState s, in EnemySense sense, float dt, IRandom rng)
        {
            if (s.Phase == EnemyPhase.Disguised)
            {
                if (sense.Distance > Spec.Get("revealRange", 1.8f)) return Stand(s);
                Reveal(s);
                var o = Stand(s); o.Action = EnemyAction.Reveal; return o;
            }
            return MeleeCycle(s, sense, Spec.MoveSpeed);
        }
    }

    /// <summary>Гаргулья: пока в комнате есть враги — неуязвимая статуя, плюётся камнями; потом оживает и пикирует.</summary>
    public class GargoyleBrain : EnemyBrainBase
    {
        public GargoyleBrain(EnemySpec spec) : base(spec) { }
        public override void Init(EnemyState s) { base.Init(s); s.Phase = EnemyPhase.Statue; s.Invulnerable = true; s.AbilityCooldownLeft = Spec.Get("stoneCooldown", 2.5f) * 0.5f; }

        protected virtual EnemyOutput WhileGuarded(EnemyState s, in EnemySense sense, float dt, IRandom rng)
        {
            // статуя: стоит, плюётся камнями
            if (s.Phase == EnemyPhase.Windup)
            {
                bool fired = false;
                var o = AimedShot(s, sense, Spec.Get("stoneWindup", 0.6f), Spec.AttackDamage, Spec.Get("stoneSpeed", 8f), ref fired);
                if (fired) { s.Phase = EnemyPhase.Statue; s.AbilityCooldownLeft = Spec.Get("stoneCooldown", 2.5f); }
                return o;
            }
            if (s.AbilityCooldownLeft <= 0f && sense.TargetVisible && sense.Distance <= Spec.AggroRange)
            {
                bool fired = false;
                return AimedShot(s, sense, Spec.Get("stoneWindup", 0.6f), Spec.AttackDamage, Spec.Get("stoneSpeed", 8f), ref fired);
            }
            return Stand(s);
        }

        public override EnemyOutput Think(EnemyState s, in EnemySense sense, float dt, IRandom rng)
        {
            if (!s.Awakened)
            {
                if (sense.OthersAlive > 0) { s.Invulnerable = true; return WhileGuarded(s, sense, dt, rng); }
                s.Awakened = true; s.Invulnerable = false;
                s.Phase = EnemyPhase.Recover; s.PhaseTimeLeft = Spec.Get("awakenSeconds", 0.8f);
                s.AbilityCooldownLeft = 0f;
                var a = Stand(s); a.Action = EnemyAction.Awaken; return a;
            }
            bool handled = false;
            var d = DiveCycle(s, sense, Spec.Get("diveDamage", Spec.AttackDamage), ref handled);
            if (handled) return d;
            if (s.Phase == EnemyPhase.Recover || s.Phase == EnemyPhase.Stunned)
            {
                if (s.PhaseTimeLeft <= 0f) s.Phase = EnemyPhase.Chase;
                return Wander(s, sense, dt, rng, Spec.MoveSpeed * 0.5f);
            }
            if (DiveReady(s, sense)) { StartDive(s, sense); var o = Stand(s); o.Flying = true; return o; }
            return Wander(s, sense, dt, rng, Spec.MoveSpeed);
        }
    }

    /// <summary>Химера Крыса+Мышь: стая (укусы крысы) + перепрыгивает укрытия и пикирует (способность мыши).</summary>
    public sealed class RatBatChimeraBrain : EnemyBrainBase
    {
        public RatBatChimeraBrain(EnemySpec spec) : base(spec) { }
        public override EnemyOutput Think(EnemyState s, in EnemySense sense, float dt, IRandom rng)
        {
            bool handled = false;
            var d = DiveCycle(s, sense, Spec.AttackDamage, ref handled);
            if (handled) return d;
            if (s.Phase == EnemyPhase.Chase && sense.Distance > Spec.AttackRange && DiveReady(s, sense) && (!sense.TargetVisible || sense.Distance > Spec.Get("leapMinDistance", 3f)))
            {
                StartDive(s, sense); var o = Stand(s); o.Flying = true; return o;
            }
            return MeleeCycle(s, sense, Spec.MoveSpeed, Spec.Get("poisonChance", 0.2f));
        }
    }

    /// <summary>Химера Щитоносец+Гаргулья: щит неуязвим, пока в комнате есть другие враги; потом оживает и пикирует.</summary>
    public sealed class ShieldGargoyleChimeraBrain : GargoyleBrain
    {
        readonly ShieldbearerBrain _shield;
        public ShieldGargoyleChimeraBrain(EnemySpec spec) : base(spec) { _shield = new ShieldbearerBrain(spec); }
        public override void Init(EnemyState s) { base.Init(s); s.Phase = EnemyPhase.Idle; }
        protected override EnemyOutput WhileGuarded(EnemyState s, in EnemySense sense, float dt, IRandom rng) => _shield.Think(s, sense, dt, rng);
    }

    /// <summary>Химера Лучник+Культист: стрелы с лучом — попадание лечит и даёт щит союзным врагам рядом с целью.</summary>
    public sealed class ArcherCultistChimeraBrain : ArcherBrain
    {
        public ArcherCultistChimeraBrain(EnemySpec spec) : base(spec) { }
        protected override EnemyOutput Decorate(EnemyOutput o)
        {
            o.Attack.HealAlliesOnHit = true;
            o.Attack.HealAmount = Spec.Get("healOnHit", 10f);
            o.Attack.ShieldAmount = (int)Spec.Get("shield", 15f);
            o.Attack.HealRadius = Spec.Get("healRadius", 3f);
            return o;
        }
    }

    /// <summary>Мини-босс Капитан стражи (GDD §7.6): выпад по линии, круговой взмах, на 50% HP зовёт 2 мечников.</summary>
    public sealed class CaptainBrain : EnemyBrainBase
    {
        public CaptainBrain(EnemySpec spec) : base(spec) { }

        const int Lunge = 0, Sweep = 1;

        public override EnemyOutput Think(EnemyState s, in EnemySense sense, float dt, IRandom rng)
        {
            int maxDamage = (int)Spec.Get("maxDamage", Spec.AttackDamage);
            float lungeLen = Spec.Get("lungeLength", 4f), sweepR = Spec.Get("sweepRadius", 2.5f);
            float lungeWindup = Spec.Get("lungeWindup", 0.7f), sweepWindup = Spec.Get("sweepWindup", 0.8f), lungeSecs = Spec.Get("lungeSeconds", 0.3f);

            if (!s.Summoned && s.Hp <= s.MaxHp * Spec.Get("summonAtHpFraction", 0.5f) && s.Phase != EnemyPhase.Lunge)
            {
                s.Summoned = true;
                var o = Stand(s); o.Action = EnemyAction.Summon; o.SummonId = Spec.SummonId; o.SummonCount = (int)Spec.Get("summonCount", 2);
                return o;
            }

            switch (s.Phase)
            {
                case EnemyPhase.Idle:
                    if (sense.Distance <= Spec.AggroRange) s.Phase = EnemyPhase.Chase;
                    return Stand(s);
                case EnemyPhase.Chase:
                {
                    // взмах — если герой рядом, выпад — с середины дистанции
                    if (sense.Distance <= sweepR * 0.9f) s.AttackIndex = Sweep;
                    else if (sense.Distance <= lungeLen) s.AttackIndex = Lunge;
                    else return Move(s, sense.ToTarget, Spec.MoveSpeed);
                    s.Phase = EnemyPhase.Windup;
                    s.PhaseTimeLeft = s.AttackIndex == Lunge ? lungeWindup : sweepWindup;
                    s.LockedDeg = s.FacingDeg = Deg(sense.ToTarget, s.FacingDeg);
                    return Stand(s);
                }
                case EnemyPhase.Windup:
                {
                    var o = Stand(s); o.FacingDeg = s.LockedDeg;
                    bool lunge = s.AttackIndex == Lunge;
                    float total = lunge ? lungeWindup : sweepWindup;
                    if (s.PhaseTimeLeft > 0f)
                    {
                        o.Telegraph = lunge ? Tele(AttackShape.Line, s.LockedDeg, 0.7f, 0f, lungeLen, s.PhaseTimeLeft, total)
                                            : Tele(AttackShape.Circle, 0f, sweepR, 360f, 0f, s.PhaseTimeLeft, total);
                        return o;
                    }
                    if (lunge)
                    {
                        s.Phase = EnemyPhase.Lunge; s.PhaseTimeLeft = lungeSecs;
                        o.Action = EnemyAction.Lunge;
                        o.Velocity = Vec2.FromAngle(s.LockedDeg) * (lungeLen / lungeSecs);
                        o.DamagingContact = true;
                        o.Attack = new EnemyAttack { Shape = AttackShape.Line, Damage = maxDamage, AngleDeg = s.LockedDeg, Length = lungeLen, Radius = 0.7f };
                        return o;
                    }
                    s.Phase = EnemyPhase.Recover; s.PhaseTimeLeft = Spec.RecoverSeconds;
                    o.Action = EnemyAction.MeleeStrike;
                    o.Attack = new EnemyAttack { Shape = AttackShape.Circle, Damage = Spec.AttackDamage, Radius = sweepR, ArcDeg = 360f };
                    return o;
                }
                case EnemyPhase.Lunge:
                {
                    var o = Stand(s); o.FacingDeg = s.LockedDeg;
                    if (s.PhaseTimeLeft > 0f)
                    {
                        o.Velocity = Vec2.FromAngle(s.LockedDeg) * (lungeLen / lungeSecs);
                        o.DamagingContact = true;
                        o.Attack = new EnemyAttack { Shape = AttackShape.Line, Damage = maxDamage, AngleDeg = s.LockedDeg, Length = lungeLen, Radius = 0.7f };
                        return o;
                    }
                    s.Phase = EnemyPhase.Recover; s.PhaseTimeLeft = Spec.RecoverSeconds;
                    return o;
                }
                case EnemyPhase.Recover:
                case EnemyPhase.Stunned:
                    if (s.PhaseTimeLeft <= 0f) s.Phase = EnemyPhase.Chase;
                    return Stand(s);
                default: return Stand(s);
            }
        }
    }

    public static class EnemyBrains
    {
        /// <summary>
        /// Мозг по special.type (enemies.json). Химеры — по паре родителей: поведение основного + способность второго (GDD §7.5);
        /// числа поведения (скорость, замах, дальность, урон) берутся у основного родителя, HP и золото — свои.
        /// </summary>
        public static EnemyBrainBase Create(EnemySpec spec, Func<string, EnemySpec> lookup = null)
        {
            if (spec.IsChimera)
            {
                var main = lookup?.Invoke(spec.Parents[0]);
                var second = lookup?.Invoke(spec.Parents[1]);
                var merged = MergeChimera(spec, main, second);
                string pair = spec.Parents[0] + "+" + spec.Parents[1];
                switch (pair)
                {
                    case "enemy.rat+enemy.bat": return new RatBatChimeraBrain(merged);
                    case "enemy.skeleton_shieldbearer+enemy.gargoyle": return new ShieldGargoyleChimeraBrain(merged);
                    case "enemy.skeleton_archer+enemy.cultist": return new ArcherCultistChimeraBrain(merged);
                }
            }
            switch (spec.Behavior)
            {
                case "KeepDistance": return new ArcherBrain(spec);
                case "FrontShield": return new ShieldbearerBrain(spec);
                case "Pack": return new RatBrain(spec);
                case "Dive": return new BatBrain(spec);
                case "Split": return new SlimeBrain(spec);
                case "HealBeam": return new CultistBrain(spec);
                case "Mimic": return new MimicBrain(spec);
                case "StatueUntilLast": return new GargoyleBrain(spec);
                case "Captain": return new CaptainBrain(spec);
                default: return new SwordsmanBrain(spec);
            }
        }

        static EnemySpec MergeChimera(EnemySpec chimera, EnemySpec main, EnemySpec second)
        {
            if (main == null) return chimera;
            var m = new EnemySpec
            {
                Id = chimera.Id, Tier = chimera.Tier, MaxHp = chimera.MaxHp, GoldMin = chimera.GoldMin, GoldMax = chimera.GoldMax,
                Parents = chimera.Parents, Behavior = main.Behavior,
                AttackDamage = main.AttackDamage, WindupSeconds = main.WindupSeconds, MoveSpeed = main.MoveSpeed,
                AttackRange = main.AttackRange, StrikeRadius = main.StrikeRadius, StrikeArcDegrees = main.StrikeArcDegrees,
                RecoverSeconds = main.RecoverSeconds, AggroRange = main.AggroRange,
            };
            if (second != null) foreach (var kv in second.Values) m.Values[kv.Key] = kv.Value;   // способность второго
            foreach (var kv in main.Values) m.Values[kv.Key] = kv.Value;                          // поведение основного важнее
            foreach (var kv in chimera.Values) m.Values[kv.Key] = kv.Value;                       // своё — важнее всего
            return m;
        }
    }
}
