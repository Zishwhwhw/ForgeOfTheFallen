using FotF.Data;
using FotF.Logic;
using FotF.Logic.Boss;
using FotF.Logic.Combat;
using FotF.Logic.Enemies;
using FotF.State;
using NUnit.Framework;

namespace FotF.Tests.Logic
{
    public class GolemBossTests
    {
        static BossSpec Spec()
        {
            var s = new BossSpec();
            var p1 = new BossPhaseSpec { UntilHpFraction = 0.66f };
            p1.Attacks.Add(new BossAttackSpec { Id = "fist_slam", Damage = 30, WindupSeconds = 1.0f, Shape = AttackShape.Circle });
            p1.Attacks.Add(new BossAttackSpec { Id = "shockwave", Damage = 20, Shape = AttackShape.Ring });
            p1.Attacks.Add(new BossAttackSpec { Id = "helmet_throw", Damage = 15, Shape = AttackShape.Fan, Count = 3 });
            var p2 = new BossPhaseSpec { UntilHpFraction = 0.33f, MinionCount = 2, MinionMaxHp = 150 };
            p2.Attacks.Add(new BossAttackSpec { Id = "shield_ram", Damage = 20, Shape = AttackShape.Line });
            p2.Attacks.Add(new BossAttackSpec { Id = "stomp", Damage = 25, Shape = AttackShape.Circle });
            var p3 = new BossPhaseSpec { UntilHpFraction = 0f };
            p3.Attacks.Add(new BossAttackSpec { Id = "bullet_ring", Damage = 10, Shape = AttackShape.Ring });
            p3.Attacks.Add(new BossAttackSpec { Id = "core_dash", Damage = 35, Shape = AttackShape.Line });
            s.Phases.Add(p1); s.Phases.Add(p2); s.Phases.Add(p3);
            return s;
        }

        static readonly StatusRules R = StatusRules.Default;

        [Test]
        public void Phase1_AttacksAreTelegraphed_Then_Hit()
        {
            var spec = Spec(); var b = new BossState(); GolemBrain.Init(b, spec);
            var rng = new SeededRandom(1);
            bool sawTelegraph = false; int hits = 0;
            for (int i = 0; i < 400; i++)
            {
                var o = GolemBrain.Tick(b, spec, Vec2.Zero, new Vec2(2, 0), R, 0.05f, rng);
                if (o.Telegraph.Active) sawTelegraph = true;
                if (o.Action == BossAction.AttackHit)
                {
                    Assert.IsTrue(sawTelegraph, "нечестных атак без телеграфа нет");
                    Assert.That(new[] { "fist_slam", "shockwave", "helmet_throw" }, Does.Contain(o.AttackId));
                    if (o.AttackId == "helmet_throw") Assert.AreEqual(3, o.ProjectileAngles.Length);
                    hits++; sawTelegraph = false;
                }
            }
            Assert.Greater(hits, 3);
        }

        [Test]
        public void HpThresholds_SwitchPhases_SpawnMinions_Invulnerable_InTransition()
        {
            var spec = Spec(); var b = new BossState(); GolemBrain.Init(b, spec); var rng = new SeededRandom(2);
            GolemBrain.ApplyHit(b, new HitPayload { Damage = 520 }, R, rng);                      // 980/1500 = 65%
            var o = GolemBrain.Tick(b, spec, Vec2.Zero, new Vec2(2, 0), R, 0.05f, rng);
            Assert.AreEqual(BossAction.PhaseChanged, o.Action); Assert.AreEqual(1, b.PhaseIndex);
            Assert.AreEqual(0, GolemBrain.ApplyHit(b, new HitPayload { Damage = 100 }, R, rng), "в паузе смены фазы неуязвим");
            BossOutput spawn = default;
            for (int i = 0; i < 60 && spawn.Action != BossAction.SpawnMinions; i++) spawn = GolemBrain.Tick(b, spec, Vec2.Zero, new Vec2(2, 0), R, 0.05f, rng);
            Assert.AreEqual(BossAction.SpawnMinions, spawn.Action); Assert.AreEqual(2, spawn.MinionCount); Assert.AreEqual(150, spawn.MinionMaxHp);
        }

        [Test]
        public void Phase3_Rage_At15Percent_CoreDashHasContactDamage()
        {
            var spec = Spec(); var b = new BossState(); GolemBrain.Init(b, spec); var rng = new SeededRandom(3);
            b.PhaseIndex = 2; b.Hp = 300; b.Phase = BossPhase.Walk;
            bool rage = false, dash = false, ring = false;
            for (int i = 0; i < 600; i++)
            {
                var o = GolemBrain.Tick(b, spec, Vec2.Zero, new Vec2(5, 0), R, 0.05f, rng);
                if (b.HpFraction > 0.15f && i == 10) b.Hp = 200;
                rage |= o.RageStarted;
                if (o.Action == BossAction.AttackHit && o.AttackId == "core_dash") { dash = true; Assert.IsTrue(o.DamagingContact); Assert.AreEqual(35, o.Attack.Damage); }
                if (o.Action == BossAction.AttackHit && o.AttackId == "bullet_ring") { ring = true; Assert.AreEqual(spec.BulletRingCount, o.ProjectileAngles.Length); }
            }
            Assert.IsTrue(rage); Assert.IsTrue(b.Raged); Assert.IsTrue(dash); Assert.IsTrue(ring);
        }

        [Test]
        public void Death_And_ColdResist()
        {
            var spec = Spec(); var b = new BossState(); GolemBrain.Init(b, spec);
            GolemBrain.ApplyHit(b, new HitPayload { Damage = 10, Elements = new[] { Element.Ice }, StatusChance = 1f }, R, new FixedRandom(0.5f));
            Assert.AreEqual(0, b.Statuses.ColdStacks, "резист босса к холоду");
            b.Hp = 1; b.Phase = BossPhase.Walk; b.PhaseIndex = 2;
            GolemBrain.ApplyHit(b, new HitPayload { Damage = 5 }, R, new FixedRandom(0.5f));
            Assert.AreEqual(BossAction.Died, GolemBrain.Tick(b, spec, Vec2.Zero, Vec2.Right, R, 0.05f, new FixedRandom()).Action);
        }

        [Test]
        public void ShieldMinion_GuardsBetween_ThenRams()
        {
            var m = new EnemyState { Hp = 150, MaxHp = 150, AbilityCooldownLeft = 5f };
            var o = ShieldMinionBrain.Tick(m, new Vec2(0, 0), new Vec2(0, 0), new Vec2(10, 0), 0, 20, 0.05f);
            Assert.Greater(o.Velocity.X, 0f, "идёт на линию тело→герой");
            m.AbilityCooldownLeft = 0f;
            ShieldMinionBrain.Tick(m, new Vec2(2, 0), Vec2.Zero, new Vec2(5, 0), 0, 20, 0.05f);
            Assert.AreEqual(EnemyPhase.Windup, m.Phase);
            EnemyOutput ram = default;
            for (int i = 0; i < 30 && ram.Action != EnemyAction.Lunge; i++) ram = ShieldMinionBrain.Tick(m, new Vec2(2, 0), Vec2.Zero, new Vec2(5, 0), 0, 20, 0.05f);
            Assert.IsTrue(ram.DamagingContact); Assert.AreEqual(20, ram.Attack.Damage);
        }
    }
}
