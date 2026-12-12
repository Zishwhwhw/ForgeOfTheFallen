using System.Collections.Generic;
using FotF.Data;
using FotF.Logic;
using FotF.Logic.Combat;
using FotF.Logic.Enemies;
using FotF.State;
using NUnit.Framework;

namespace FotF.Tests.Logic
{
    public class EnemyBehaviourTests
    {
        static readonly StatusRules R = StatusRules.Default;
        static readonly FixedRandom Rng = new FixedRandom(0.5f);

        static EnemySense At(float heroX, int others = 0, bool visible = true, IReadOnlyList<AllyInfo> allies = null) =>
            new EnemySense { Self = Vec2.Zero, Target = new Vec2(heroX, 0f), TargetVisible = visible, OthersAlive = others, Allies = allies };

        static (EnemyState s, EnemyBrainBase b) Make(EnemySpec spec)
        {
            var b = EnemyBrains.Create(spec, Lookup); var s = new EnemyState(); b.Init(s); return (s, b);
        }

        static readonly Dictionary<string, EnemySpec> Catalog = new Dictionary<string, EnemySpec>
        {
            ["enemy.rat"] = new EnemySpec { Id = "enemy.rat", MaxHp = 12, AttackDamage = 6, Behavior = "Pack", Values = { ["poisonChance"] = 0.2f } },
            ["enemy.bat"] = new EnemySpec { Id = "enemy.bat", MaxHp = 15, AttackDamage = 8, Behavior = "Dive" },
            ["enemy.skeleton_shieldbearer"] = new EnemySpec { Id = "enemy.skeleton_shieldbearer", MaxHp = 70, AttackDamage = 14, Behavior = "FrontShield" },
            ["enemy.gargoyle"] = new EnemySpec { Id = "enemy.gargoyle", MaxHp = 80, AttackDamage = 10, Behavior = "StatueUntilLast", Values = { ["diveDamage"] = 18f } },
            ["enemy.skeleton_archer"] = new EnemySpec { Id = "enemy.skeleton_archer", MaxHp = 30, AttackDamage = 10, Behavior = "KeepDistance" },
            ["enemy.cultist"] = new EnemySpec { Id = "enemy.cultist", MaxHp = 35, AttackDamage = 10, Behavior = "HealBeam" },
        };
        static EnemySpec Lookup(string id) => Catalog.TryGetValue(id, out var s) ? s : null;

        static EnemyOutput Run(EnemyState s, EnemyBrainBase b, EnemySense sense, float seconds, System.Predicate<EnemyOutput> until, float dt = 0.05f)
        {
            for (float t = 0; t < seconds; t += dt) { var o = EnemyRuntime.Tick(s, b, sense, R, dt, Rng); if (until(o)) return o; }
            Assert.Fail("событие не наступило за " + seconds + " с");
            return default;
        }

        [Test]
        public void Swordsman_TelegraphsThenStrikesOnce()
        {
            var (s, b) = Make(new EnemySpec { Id = "enemy.skeleton_swordsman" });
            var o = EnemyRuntime.Tick(s, b, At(5f), R, 0.05f, Rng);
            Assert.AreEqual(EnemyPhase.Chase, s.Phase);
            o = EnemyRuntime.Tick(s, b, At(5f), R, 0.05f, Rng);
            Assert.Greater(o.Velocity.X, 0f, "идёт к герою");
            o = EnemyRuntime.Tick(s, b, At(1f), R, 0.05f, Rng);
            Assert.IsTrue(o.Telegraph.Active, "замах с красной зоной");
            var strike = Run(s, b, At(1f), 1f, x => x.Action == EnemyAction.MeleeStrike);
            Assert.AreEqual(12, strike.Attack.Damage);
            Assert.IsTrue(HeroDefense.Hits(strike.Attack, Vec2.Zero, new Vec2(1f, 0f)));
        }

        [Test]
        public void Shock_InterruptsWindup()
        {
            var (s, b) = Make(new EnemySpec { Id = "enemy.skeleton_swordsman" });
            EnemyRuntime.Tick(s, b, At(1f), R, 0.05f, Rng); EnemyRuntime.Tick(s, b, At(1f), R, 0.05f, Rng);
            Assert.AreEqual(EnemyPhase.Windup, s.Phase);
            EnemyCombat.ApplyHit(s, b, new HitPayload { Damage = 1, Elements = new[] { Element.Lightning }, StatusChance = 1f }, new Vec2(-1, 0), true, false, R, new FixedRandom(0.1f));
            var o = EnemyRuntime.Tick(s, b, At(1f), R, 0.05f, Rng);
            Assert.AreNotEqual(EnemyPhase.Windup, s.Phase); Assert.AreEqual(EnemyAction.None, o.Action);
        }

        [Test]
        public void Shieldbearer_BlocksFrontProjectiles_NotBackOrExplosion()
        {
            var (s, b) = Make(Catalog["enemy.skeleton_shieldbearer"]);
            s.FacingDeg = 0f;
            var hit = new HitPayload { Damage = 10 };
            Assert.AreEqual(HitOutcome.Blocked, EnemyCombat.ApplyHit(s, b, hit, new Vec2(1, 0), true, false, R, Rng).Outcome);
            Assert.AreEqual(HitOutcome.Hit, EnemyCombat.ApplyHit(s, b, hit, new Vec2(-1, 0), true, false, R, Rng).Outcome, "сзади");
            Assert.AreEqual(HitOutcome.Hit, EnemyCombat.ApplyHit(s, b, hit, new Vec2(1, 0), false, false, R, Rng).Outcome, "ближний бой");
            Assert.AreEqual(HitOutcome.Hit, EnemyCombat.ApplyHit(s, b, hit, new Vec2(1, 0), true, true, R, Rng).Outcome, "взрыв");
        }

        [Test]
        public void Archer_KeepsDistance_ShootsWithAimLine()
        {
            var (s, b) = Make(Catalog["enemy.skeleton_archer"]);
            EnemyRuntime.Tick(s, b, At(2f), R, 0.05f, Rng);
            var o = EnemyRuntime.Tick(s, b, At(2f), R, 0.05f, Rng);
            Assert.Less(o.Velocity.X, 0f, "слишком близко — отступает");
            o = EnemyRuntime.Tick(s, b, At(5f), R, 0.05f, Rng);
            Assert.IsTrue(o.Telegraph.Active); Assert.AreEqual(AttackShape.Line, o.Telegraph.Shape);
            var shot = Run(s, b, At(5f), 2f, x => x.Action == EnemyAction.Shoot);
            Assert.AreEqual(10, shot.Attack.Damage); Assert.Greater(shot.Attack.ProjectileSpeed, 0f);
        }

        [Test]
        public void Bat_DivesWithContactDamage_Flying()
        {
            var (s, b) = Make(Catalog["enemy.bat"]);
            var dive = Run(s, b, At(4f), 2f, x => x.Action == EnemyAction.Dive);
            Assert.IsTrue(dive.DamagingContact); Assert.IsTrue(dive.Flying); Assert.Greater(dive.Velocity.X, 5f);
        }

        [Test]
        public void Slime_Splits_50_2x20_4x8()
        {
            var spec = new EnemySpec { Id = "enemy.slime", MaxHp = 50, Behavior = "Split" };
            spec.SplitStages.Add((2, 20)); spec.SplitStages.Add((4, 8));
            Assert.AreEqual((2, 20), SlimeSplit.Children(spec, 0));
            Assert.AreEqual((2, 8), SlimeSplit.Children(spec, 1));      // каждый из 2 рождает 2 → всего 4
            Assert.AreEqual((0, 0), SlimeSplit.Children(spec, 2));
            var (s, b) = Make(spec);
            var land = Run(s, b, At(2f), 3f, x => x.Action == EnemyAction.Land);
            Assert.AreEqual(AttackShape.Circle, land.Attack.Shape);
        }

        [Test]
        public void Cultist_BeamsWoundedAlly_InterruptedByHit()
        {
            var (s, b) = Make(Catalog["enemy.cultist"]);
            var allies = new[] { new AllyInfo(new Vec2(2, 0), 0.5f, false) };
            var beam = Run(s, b, At(8f, 1, true, allies), 1f, x => x.Action == EnemyAction.Beam);
            Assert.AreEqual(0, beam.BeamTarget); Assert.Greater(beam.BeamShield, 0);
            EnemyCombat.ApplyHit(s, b, new HitPayload { Damage = 1 }, new Vec2(1, 0), true, false, R, Rng);
            Assert.AreEqual(EnemyPhase.Recover, s.Phase);
            var ally = new EnemyState { Hp = 10, MaxHp = 20 };
            EnemyCombat.Support(ally, 4f, 15);
            Assert.AreEqual(14, ally.Hp); Assert.AreEqual(15, ally.Shield);
            var r = EnemyCombat.ApplyHit(ally, null, new HitPayload { Damage = 20 }, Vec2.Right, false, false, R, Rng);
            Assert.AreEqual(15, r.Absorbed); Assert.AreEqual(5, r.Dealt);
        }

        [Test]
        public void Mimic_DisguisedUntilClose_OrHit()
        {
            var (s, b) = Make(new EnemySpec { Id = "enemy.mimic", MaxHp = 90, AttackDamage = 20, Behavior = "Mimic" });
            var o = EnemyRuntime.Tick(s, b, At(5f), R, 0.05f, Rng);
            Assert.AreEqual(EnemyPhase.Disguised, s.Phase); Assert.AreEqual(Vec2.Zero, o.Velocity);
            o = EnemyRuntime.Tick(s, b, At(1f), R, 0.05f, Rng);
            Assert.AreEqual(EnemyAction.Reveal, o.Action); Assert.IsTrue(s.Revealed);

            var (s2, b2) = Make(new EnemySpec { Id = "enemy.mimic", MaxHp = 90, Behavior = "Mimic" });
            EnemyCombat.ApplyHit(s2, b2, new HitPayload { Damage = 5 }, Vec2.Right, true, false, R, Rng);
            Assert.IsTrue(s2.Revealed, "удар по сундуку издалека раскрывает");
        }

        [Test]
        public void Gargoyle_InvulnerableStatue_UntilLastDies_ThenDives()
        {
            var (s, b) = Make(Catalog["enemy.gargoyle"]);
            EnemyRuntime.Tick(s, b, At(4f, 2), R, 0.05f, Rng);
            Assert.AreEqual(HitOutcome.Blocked, EnemyCombat.ApplyHit(s, b, new HitPayload { Damage = 50 }, Vec2.Right, true, false, R, Rng).Outcome);
            var stone = Run(s, b, At(4f, 2), 3f, x => x.Action == EnemyAction.Shoot);
            Assert.AreEqual(Vec2.Zero, stone.Velocity, "статуя не двигается");
            var awake = EnemyRuntime.Tick(s, b, At(4f, 0), R, 0.05f, Rng);
            Assert.AreEqual(EnemyAction.Awaken, awake.Action); Assert.IsFalse(s.Invulnerable);
            var dive = Run(s, b, At(4f, 0), 3f, x => x.Action == EnemyAction.Dive);
            Assert.AreEqual(18, dive.Attack.Damage);
        }

        [Test]
        public void Chimeras_UseParents()
        {
            var ratBat = new EnemySpec { Id = "enemy.chimera_rat_bat", Tier = EnemyTier.Elite, MaxHp = 22, Parents = new[] { "enemy.rat", "enemy.bat" } };
            var (s, b) = Make(ratBat);
            Assert.IsInstanceOf<RatBatChimeraBrain>(b); Assert.AreEqual(22, s.MaxHp); Assert.AreEqual(6, b.Spec.AttackDamage);
            var leap = Run(s, b, At(5f, 0, false), 2f, x => x.Action == EnemyAction.Dive);
            Assert.IsTrue(leap.Flying, "перепрыгивает укрытия");

            var sg = new EnemySpec { Id = "enemy.chimera_shield_gargoyle", MaxHp = 120, Parents = new[] { "enemy.skeleton_shieldbearer", "enemy.gargoyle" } };
            var (s2, b2) = Make(sg);
            EnemyRuntime.Tick(s2, b2, At(3f, 1), R, 0.05f, Rng);
            Assert.IsTrue(s2.Invulnerable);
            EnemyRuntime.Tick(s2, b2, At(3f, 0), R, 0.05f, Rng);
            Assert.IsFalse(s2.Invulnerable); Assert.IsTrue(s2.Awakened);

            var ac = new EnemySpec { Id = "enemy.chimera_archer_cultist", MaxHp = 52, Parents = new[] { "enemy.skeleton_archer", "enemy.cultist" } };
            var (s3, b3) = Make(ac);
            var shot = Run(s3, b3, At(5f), 3f, x => x.Action == EnemyAction.Shoot);
            Assert.IsTrue(shot.Attack.HealAlliesOnHit);
        }

        [Test]
        public void Captain_SummonsOnceAtHalf_LungeAndSweep()
        {
            var spec = new EnemySpec { Id = "enemy.captain_of_the_guard", Tier = EnemyTier.MiniBoss, MaxHp = 400, AttackDamage = 18, Behavior = "Captain", SummonId = "enemy.skeleton_swordsman",
                Values = { ["maxDamage"] = 25f, ["summonAtHpFraction"] = 0.5f, ["summonCount"] = 2f } };
            var (s, b) = Make(spec);
            var lunge = Run(s, b, At(3.5f), 3f, x => x.Action == EnemyAction.Lunge);
            Assert.AreEqual(25, lunge.Attack.Damage); Assert.IsTrue(lunge.DamagingContact);
            var (s2, b2) = Make(spec);
            var sweep = Run(s2, b2, At(1f), 3f, x => x.Action == EnemyAction.MeleeStrike);
            Assert.AreEqual(18, sweep.Attack.Damage); Assert.AreEqual(AttackShape.Circle, sweep.Attack.Shape);
            s2.Hp = 190;
            var call = EnemyRuntime.Tick(s2, b2, At(1f), R, 0.05f, Rng);
            Assert.AreEqual(EnemyAction.Summon, call.Action); Assert.AreEqual(2, call.SummonCount);
            Assert.AreNotEqual(EnemyAction.Summon, EnemyRuntime.Tick(s2, b2, At(1f), R, 0.05f, Rng).Action, "только один раз");
        }

        [Test]
        public void Burning_EnemyDies_FromStatus()
        {
            var (s, b) = Make(new EnemySpec { Id = "enemy.rat", MaxHp = 4, Behavior = "Pack" });
            StatusService_Apply(s);
            var o = Run(s, b, At(5f), 5f, x => x.DiedFromStatus);
            Assert.IsTrue(s.IsDead); Assert.Greater(o.StatusDamage, 0);
        }

        static void StatusService_Apply(EnemyState s) => FotF.Logic.Status.StatusService.Apply(s.Statuses, Element.Fire, R, Rng);
    }
}
