using System;
using System.Collections.Generic;
using FotF.Data;
using FotF.Logic.Combat;
using FotF.Logic.Enemies;
using FotF.Logic.Status;
using FotF.State;

namespace FotF.Logic.Boss
{
    /// <summary>Атака босса (bosses.json → phases[].attacks[]).</summary>
    public sealed class BossAttackSpec
    {
        public string Id;
        public int Damage;
        public float WindupSeconds = 0.8f;      // калибровать (кроме fist_slam: 1.0 с по GDD)
        public AttackShape Shape;
        public int Count = 1;
    }

    public sealed class BossPhaseSpec
    {
        /// <summary>Фаза длится, пока доля HP выше этого порога.</summary>
        public float UntilHpFraction;
        public int MinionCount, MinionMaxHp;
        public readonly List<BossAttackSpec> Attacks = new List<BossAttackSpec>();
    }

    /// <summary>bosses.json. Геометрия атак в GDD не задана — дефолты ниже, калибровать.</summary>
    public sealed class BossSpec
    {
        public string Id = "boss.armor_golem";
        public int MaxHp = 1500;
        public float RageAtHpFraction = 0.15f, RageSpeedMultiplier = 1.25f;
        public readonly List<BossPhaseSpec> Phases = new List<BossPhaseSpec>();
        public float[] MoveSpeedByPhase = { 1.2f, 1.0f, 3.5f };
        public float RecoverSeconds = 1.0f;
        public float TransitionSeconds = 1.2f;
        public float FistRadius = 1.8f, StompRadius = 2.5f, ShockwaveSpeed = 6f, ShockwaveMaxRadius = 9f, ShockwaveThickness = 0.6f;
        public float HelmetSpread = 40f, HelmetSpeed = 9f, BulletSpeed = 6f, DashLength = 8f, DashSeconds = 0.45f;
        public int BulletRingCount = 16;
        public float MeleeReach = 3f, SlamReach = 7f;
        public float ColdResist = 0.75f;
    }

    public enum BossPhase { Idle, Walk, Windup, Active, Recover, Transition, Dead }

    public sealed class BossState
    {
        public int Hp, MaxHp;
        public int PhaseIndex;
        public BossPhase Phase = BossPhase.Idle;
        public float TimeLeft;
        public int AttackIndex = -1;
        public float LockedDeg;
        public Vec2 LockedPoint;
        public bool Raged;
        public readonly StatusSet Statuses = new StatusSet();
        public bool IsDead => Phase == BossPhase.Dead;
        public float HpFraction => MaxHp > 0 ? (float)Hp / MaxHp : 0f;
    }

    public enum BossAction { None, PhaseChanged, SpawnMinions, AttackStart, AttackHit, Died }

    public struct BossOutput
    {
        public Vec2 Velocity;
        public BossAction Action;
        /// <summary>В этом кадре началась ярость (15% HP): всё на 25% быстрее.</summary>
        public bool RageStarted;
        public string AttackId;
        public EnemyAttack Attack;
        public Telegraph Telegraph;
        /// <summary>Точка удара (кулак — по месту, куда целился).</summary>
        public Vec2 AttackPoint;
        /// <summary>Тело наносит урон касанием (рывок ядра).</summary>
        public bool DamagingContact;
        public int MinionCount, MinionMaxHp;
        public int PhaseIndex;
        public float[] ProjectileAngles;
        public float ProjectileSpeed;
    }

    /// <summary>
    /// Голем из доспехов (GDD §7.7, HP 1500). Фаза 1: кулак (круг, замах 1.0 с), ударная волна (кольцо — пройти рывком), 3 шлема веером.
    /// Фаза 2: сбрасывает руки → 2 щита-миньона по 150 HP (таран, прикрывают тело); тело топает. Фаза 3: ядро — быстрое, кольца пуль, рывок.
    /// На 15% — ярость: всё на 25% быстрее. Каждая смена фазы — пауза с неуязвимостью (теряет доспех).
    /// </summary>
    public static class GolemBrain
    {
        public static void Init(BossState s, BossSpec spec)
        {
            s.MaxHp = s.Hp = spec.MaxHp; s.PhaseIndex = 0; s.Phase = BossPhase.Idle; s.TimeLeft = 1f; s.Raged = false;
        }

        public static BossOutput Tick(BossState s, BossSpec spec, Vec2 self, Vec2 target, StatusRules rules, float dt, IRandom rng)
        {
            var o = new BossOutput { PhaseIndex = s.PhaseIndex };
            if (s.IsDead) return o;

            var st = StatusService.Tick(s.Statuses, rules, dt);
            if (st.Damage > 0 && s.Phase != BossPhase.Transition) { s.Hp = Math.Max(0, s.Hp - st.Damage); }
            if (s.Hp <= 0) { s.Phase = BossPhase.Dead; o.Action = BossAction.Died; return o; }

            // ярость
            if (!s.Raged && s.HpFraction <= spec.RageAtHpFraction) { s.Raged = true; o.RageStarted = true; }
            float speed = s.Raged ? spec.RageSpeedMultiplier : 1f;

            // смена фазы по порогу HP
            if (s.Phase != BossPhase.Transition && s.PhaseIndex < spec.Phases.Count - 1 && s.HpFraction <= spec.Phases[s.PhaseIndex].UntilHpFraction)
            {
                s.PhaseIndex++; s.Phase = BossPhase.Transition; s.TimeLeft = spec.TransitionSeconds; s.AttackIndex = -1;
                o.Action = BossAction.PhaseChanged; o.PhaseIndex = s.PhaseIndex;
                return o;
            }

            if (st.Incapacitated && s.Phase != BossPhase.Active) return o;   // заморозка/шок сбивает замах
            float sdt = dt * st.SpeedMultiplier * speed;
            s.TimeLeft -= sdt;
            var phase = spec.Phases[Math.Min(s.PhaseIndex, spec.Phases.Count - 1)];
            float dist = Vec2.Distance(self, target);
            var to = target - self;

            switch (s.Phase)
            {
                case BossPhase.Transition:
                    if (s.TimeLeft > 0f) return o;
                    s.Phase = BossPhase.Recover; s.TimeLeft = 0.3f;
                    if (spec.Phases[s.PhaseIndex].MinionCount > 0) { o.Action = BossAction.SpawnMinions; o.MinionCount = phase.MinionCount; o.MinionMaxHp = phase.MinionMaxHp; }
                    return o;

                case BossPhase.Idle:
                case BossPhase.Recover:
                    if (s.TimeLeft > 0f) return o;
                    s.Phase = BossPhase.Walk;
                    return o;

                case BossPhase.Walk:
                {
                    int pick = PickAttack(s, spec, phase, dist, rng);
                    if (pick < 0)
                    {
                        o.Velocity = to.Normalized * spec.MoveSpeedByPhase[Math.Min(s.PhaseIndex, spec.MoveSpeedByPhase.Length - 1)] * speed * st.SpeedMultiplier;
                        return o;
                    }
                    var a = phase.Attacks[pick];
                    s.AttackIndex = pick; s.Phase = BossPhase.Windup; s.TimeLeft = a.WindupSeconds;
                    s.LockedDeg = to.SqrLength > 1e-6f ? to.AngleDeg : 0f;
                    s.LockedPoint = a.Id == "fist_slam" ? target : self;
                    o.Action = BossAction.AttackStart; o.AttackId = a.Id;
                    o.Telegraph = TelegraphFor(s, spec, a, self, s.TimeLeft);
                    return o;
                }

                case BossPhase.Windup:
                {
                    var a = phase.Attacks[s.AttackIndex];
                    if (s.TimeLeft > 0f) { o.Telegraph = TelegraphFor(s, spec, a, self, s.TimeLeft); o.AttackId = a.Id; return o; }
                    o.Action = BossAction.AttackHit; o.AttackId = a.Id;
                    Fill(ref o, s, spec, a, self);
                    if (a.Id == "core_dash")
                    {
                        s.Phase = BossPhase.Active; s.TimeLeft = spec.DashSeconds;
                        o.Velocity = Vec2.FromAngle(s.LockedDeg) * (spec.DashLength / spec.DashSeconds);
                        o.DamagingContact = true;
                    }
                    else { s.Phase = BossPhase.Recover; s.TimeLeft = spec.RecoverSeconds; }
                    return o;
                }

                case BossPhase.Active:
                {
                    var a = phase.Attacks[s.AttackIndex];
                    if (s.TimeLeft > 0f)
                    {
                        o.Velocity = Vec2.FromAngle(s.LockedDeg) * (spec.DashLength / spec.DashSeconds);
                        o.DamagingContact = true; o.AttackId = a.Id;
                        o.Attack = new EnemyAttack { Shape = AttackShape.Line, Damage = a.Damage, AngleDeg = s.LockedDeg, Length = spec.DashLength, Radius = 1f };
                        return o;
                    }
                    s.Phase = BossPhase.Recover; s.TimeLeft = spec.RecoverSeconds;
                    return o;
                }
            }
            return o;
        }

        /// <summary>Атаки тела. Таран щитов — у миньонов (ShieldMinionBrain), тело его не делает.</summary>
        static int PickAttack(BossState s, BossSpec spec, BossPhaseSpec phase, float dist, IRandom rng)
        {
            var options = new List<int>();
            for (int i = 0; i < phase.Attacks.Count; i++)
            {
                var id = phase.Attacks[i].Id;
                if (id == "shield_ram") continue;
                if (id == "stomp" && dist > spec.MeleeReach) continue;
                if (id == "fist_slam" && dist > spec.SlamReach) continue;
                if (i == s.AttackIndex && phase.Attacks.Count > 2) continue;   // не повторять одно и то же подряд
                options.Add(i);
            }
            return options.Count == 0 ? -1 : options[rng.NextInt(0, options.Count)];
        }

        static Telegraph TelegraphFor(BossState s, BossSpec spec, BossAttackSpec a, Vec2 self, float left)
        {
            float p = a.WindupSeconds > 0f ? 1f - Math.Max(0f, left) / a.WindupSeconds : 1f;
            switch (a.Id)
            {
                case "fist_slam": return new Telegraph { Active = true, Shape = AttackShape.Circle, Radius = spec.FistRadius, ArcDeg = 360f, Progress = p };
                case "stomp": return new Telegraph { Active = true, Shape = AttackShape.Circle, Radius = spec.StompRadius, ArcDeg = 360f, Progress = p };
                case "shockwave": return new Telegraph { Active = true, Shape = AttackShape.Ring, Radius = spec.ShockwaveMaxRadius, Progress = p };
                case "helmet_throw": return new Telegraph { Active = true, Shape = AttackShape.Fan, AngleDeg = s.LockedDeg, ArcDeg = spec.HelmetSpread, Radius = 6f, Progress = p };
                case "bullet_ring": return new Telegraph { Active = true, Shape = AttackShape.Ring, Radius = 1.5f, Progress = p };
                case "core_dash": return new Telegraph { Active = true, Shape = AttackShape.Line, AngleDeg = s.LockedDeg, Length = spec.DashLength, Radius = 1f, Progress = p };
                default: return new Telegraph { Active = true, Shape = a.Shape, AngleDeg = s.LockedDeg, Radius = 2f, Progress = p };
            }
        }

        static void Fill(ref BossOutput o, BossState s, BossSpec spec, BossAttackSpec a, Vec2 self)
        {
            switch (a.Id)
            {
                case "fist_slam":
                    o.AttackPoint = s.LockedPoint;
                    o.Attack = new EnemyAttack { Shape = AttackShape.Circle, Damage = a.Damage, Radius = spec.FistRadius, ArcDeg = 360f };
                    break;
                case "stomp":
                    o.AttackPoint = self;
                    o.Attack = new EnemyAttack { Shape = AttackShape.Circle, Damage = a.Damage, Radius = spec.StompRadius, ArcDeg = 360f };
                    break;
                case "shockwave":
                    o.AttackPoint = self;   // View растит кольцо со скоростью ShockwaveSpeed до MaxRadius; рывок сквозь — i-frames
                    o.Attack = new EnemyAttack { Shape = AttackShape.Ring, Damage = a.Damage, Radius = 0f, Length = spec.ShockwaveThickness, ProjectileSpeed = spec.ShockwaveSpeed };
                    break;
                case "helmet_throw":
                    o.ProjectileAngles = Geometry.Fan(s.LockedDeg, Math.Max(1, a.Count), spec.HelmetSpread);
                    o.ProjectileSpeed = spec.HelmetSpeed;
                    o.Attack = new EnemyAttack { Shape = AttackShape.Fan, Damage = a.Damage, Count = a.Count, AngleDeg = s.LockedDeg, SpreadDeg = spec.HelmetSpread, ProjectileSpeed = spec.HelmetSpeed };
                    break;
                case "bullet_ring":
                    o.ProjectileAngles = Geometry.Fan(s.LockedDeg, spec.BulletRingCount, 360f);
                    o.ProjectileSpeed = spec.BulletSpeed;
                    o.Attack = new EnemyAttack { Shape = AttackShape.Ring, Damage = a.Damage, Count = spec.BulletRingCount, ProjectileSpeed = spec.BulletSpeed };
                    break;
                case "core_dash":
                    o.Attack = new EnemyAttack { Shape = AttackShape.Line, Damage = a.Damage, AngleDeg = s.LockedDeg, Length = spec.DashLength, Radius = 1f };
                    break;
            }
        }

        /// <summary>Попадание по боссу: неуязвим в паузе смены фазы; статусы — с резистом босса.</summary>
        public static int ApplyHit(BossState s, in HitPayload hit, StatusRules rules, IRandom rng)
        {
            if (s.IsDead || s.Phase == BossPhase.Transition) return 0;
            int before = s.Hp;
            s.Hp = Math.Max(0, s.Hp - Math.Max(0, hit.Damage));
            EnemyCombat.ApplyStatuses(s.Statuses, hit, rules, rng, isBoss: true);
            return before - s.Hp;
        }
    }

    /// <summary>Щит-миньон фазы 2: держится между телом и героем (прикрывает от снарядов), периодически таранит по линии.</summary>
    public static class ShieldMinionBrain
    {
        public static EnemyOutput Tick(EnemyState s, Vec2 self, Vec2 golem, Vec2 hero, int index, int ramDamage, float dt, float speedMult = 1f,
                                       float guardDistance = 1.8f, float ramCooldown = 3f, float ramWindup = 0.7f, float ramLength = 5f, float ramSeconds = 0.4f, float moveSpeed = 3f)
        {
            if (s.IsDead) return EnemyOutput.Idle(s.FacingDeg);
            dt *= speedMult;
            if (s.PhaseTimeLeft > 0f) s.PhaseTimeLeft -= dt;
            if (s.AbilityCooldownLeft > 0f) s.AbilityCooldownLeft -= dt;
            var o = EnemyOutput.Idle(s.FacingDeg);
            var toHero = hero - self;
            switch (s.Phase)
            {
                case EnemyPhase.Windup:
                    o.FacingDeg = s.LockedDeg;
                    if (s.PhaseTimeLeft > 0f)
                    {
                        o.Telegraph = new Telegraph { Active = true, Shape = AttackShape.Line, AngleDeg = s.LockedDeg, Length = ramLength, Radius = 0.7f, Progress = 1f - s.PhaseTimeLeft / ramWindup };
                        return o;
                    }
                    s.Phase = EnemyPhase.Lunge; s.PhaseTimeLeft = ramSeconds;
                    o.Action = EnemyAction.Lunge;
                    goto case EnemyPhase.Lunge;
                case EnemyPhase.Lunge:
                    if (s.PhaseTimeLeft > 0f)
                    {
                        o.Velocity = Vec2.FromAngle(s.LockedDeg) * (ramLength / ramSeconds) * speedMult;
                        o.DamagingContact = true;
                        o.Attack = new EnemyAttack { Shape = AttackShape.Line, Damage = ramDamage, AngleDeg = s.LockedDeg, Length = ramLength, Radius = 0.7f };
                        return o;
                    }
                    s.Phase = EnemyPhase.Recover; s.PhaseTimeLeft = 0.6f; s.AbilityCooldownLeft = ramCooldown;
                    return o;
                case EnemyPhase.Recover:
                    if (s.PhaseTimeLeft > 0f) return o;
                    s.Phase = EnemyPhase.Chase;
                    return o;
                default:
                {
                    if (s.AbilityCooldownLeft <= 0f && toHero.Length <= ramLength)
                    {
                        s.Phase = EnemyPhase.Windup; s.PhaseTimeLeft = ramWindup;
                        s.LockedDeg = s.FacingDeg = toHero.AngleDeg;
                        return o;
                    }
                    // точка охраны: на линии тело→герой, два щита — по бокам
                    var dir = (hero - golem).Normalized;
                    var guard = golem + dir * guardDistance + dir.Perp * (index % 2 == 0 ? 0.9f : -0.9f);
                    var move = guard - self;
                    if (move.Length > 0.15f) o.Velocity = move.Normalized * moveSpeed * speedMult;
                    s.FacingDeg = o.FacingDeg = toHero.AngleDeg;
                    return o;
                }
            }
        }
    }
}
