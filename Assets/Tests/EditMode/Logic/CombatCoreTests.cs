using System.Collections.Generic;
using FotF.Data;
using FotF.Logic;
using FotF.Logic.Combat;
using FotF.Logic.Passives;
using FotF.Logic.Status;
using FotF.State;
using NUnit.Framework;

namespace FotF.Tests.Logic
{
    public class StatusTests
    {
        static readonly StatusRules R = StatusRules.Default;
        static readonly FixedRandom Rng = new FixedRandom(0.99f);

        [Test]
        public void Burn_RefreshesTimer_AndTicks()
        {
            var s = new StatusSet();
            StatusService.Apply(s, Element.Fire, R, Rng);
            Assert.AreEqual(R.Burn.DurationSeconds, s.BurnLeft, 1e-4);
            var t = StatusService.Tick(s, R, 1.0f);                   // 0.5 с тик → 2 тика
            Assert.AreEqual((int)(2 * R.Burn.TickDamage), t.Damage);
            StatusService.Apply(s, Element.Fire, R, Rng);
            Assert.AreEqual(R.Burn.DurationSeconds, s.BurnLeft, 1e-4, "повторное наложение обновляет таймер, не копит");
        }

        [Test]
        public void Cold_ThreeStacks_Freeze()
        {
            var s = new StatusSet();
            StatusService.Apply(s, Element.Ice, R, Rng);
            StatusService.Apply(s, Element.Ice, R, Rng);
            Assert.IsFalse(s.Frozen); Assert.AreEqual(2, s.ColdStacks);
            Assert.Less(StatusService.Speed(s, R), 1f, "холод замедляет");
            StatusService.Apply(s, Element.Ice, R, Rng);
            Assert.IsTrue(s.Frozen); Assert.AreEqual(0f, StatusService.Speed(s, R));
            StatusService.Tick(s, R, R.Cold.FreezeSeconds + 0.01f);
            Assert.IsFalse(s.Frozen);
        }

        [Test]
        public void Poison_StacksUpToFive_DamageScales()
        {
            var s = new StatusSet();
            for (int i = 0; i < 7; i++) StatusService.Apply(s, Element.Poison, R, Rng);
            Assert.AreEqual(5, s.PoisonStacks);
            var t = StatusService.Tick(s, R, R.Poison.TickSeconds);
            Assert.AreEqual((int)(5 * R.Poison.TickDamage), t.Damage);
        }

        [Test]
        public void Shock_Incapacitates()
        {
            var s = new StatusSet();
            StatusService.Apply(s, Element.Lightning, R, Rng);
            Assert.IsTrue(s.Incapacitated);
            StatusService.Tick(s, R, R.Shock.StunSeconds + 0.01f);
            Assert.IsFalse(s.Incapacitated);
        }

        [Test]
        public void Boss_ResistsCold_ByChance_PhysicalHasNoStatus()
        {
            var s = new StatusSet();
            Assert.IsFalse(StatusService.Apply(s, Element.Ice, R, new FixedRandom(0.1f), isBoss: true));
            Assert.IsTrue(StatusService.Apply(s, Element.Ice, R, new FixedRandom(0.9f), isBoss: true));
            Assert.IsFalse(StatusService.Apply(s, Element.Physical, R, Rng));
        }

        [Test]
        public void Fireproof_IgnoresBurn()
        {
            var s = new StatusSet();
            Assert.IsFalse(StatusService.Apply(s, Element.Fire, R, Rng, burnImmune: true));
        }

        [Test]
        public void HeroArmor_AbsorbsStatusDamage()
        {
            var h = new HeroState(); var cfg = new VitalsConfig(120, 60, 150, 3f, 30f);
            Vitals.Init(h, cfg);
            StatusService.Apply(h.Statuses, Element.Poison, R, Rng);
            FotF.Logic.Enemies.HeroDefense.TickStatuses(h, cfg, R, R.Poison.TickSeconds, false);
            Assert.AreEqual(120, h.Hp); Assert.Less(h.Armor, 60);
        }
    }

    public class WeaponDriverTests
    {
        static HeroState Hero(int mana = 150)
        {
            var h = new HeroState();
            Vitals.Init(h, new VitalsConfig(120, 60, mana, 3f, 30f));
            return h;
        }
        static WeaponSlotState Slot(WeaponInstance w) => new WeaponSlotState { WeaponId = w.DefinitionId, Instance = w };
        static readonly TriggerInput Fire = new TriggerInput(true, true, false, 0f);
        static readonly TriggerInput None = new TriggerInput(false, false, false, 0f);
        static readonly TriggerInput Release = new TriggerInput(false, false, true, 0f);

        static WeaponInstance Gun(int dmg = 10, int mana = 1, float aps = 5f) => new WeaponInstance
        { DefinitionId = "weapon.test", Family = WeaponFamily.Pistol, AttackType = AttackType.Projectile, Damage = dmg, ManaCost = mana, AttacksPerSecond = aps, Elements = { Element.Physical } };

        [Test]
        public void Shot_SpendsMana_StartsCooldown()
        {
            var h = Hero(); var s = Slot(Gun());
            var p = WeaponDriver.Tick(h, s, new HeroModifiers(), Fire, 0.016f, new FixedRandom(0.99f));
            Assert.NotNull(p); Assert.AreEqual(1, p.Shots.Count); Assert.AreEqual(149, h.Mana);
            Assert.IsNull(WeaponDriver.Tick(h, s, new HeroModifiers(), Fire, 0.016f, new FixedRandom(0.99f)), "перезарядка");
        }

        [Test]
        public void NoMana_NoShot()
        {
            var h = Hero(0); var s = Slot(Gun());
            Assert.IsNull(WeaponDriver.Tick(h, s, new HeroModifiers(), Fire, 0.016f, new FixedRandom(0.99f)));
        }

        [Test]
        public void Shotgun_FanOfPellets_Even()
        {
            var w = Gun(6, 3); w.Family = WeaponFamily.Shotgun; w.ProjectilesPerShot = 5; w.SpreadDegrees = 40f;
            var p = WeaponDriver.Tick(Hero(), Slot(w), null, new TriggerInput(true, true, false, 90f), 0.016f, new FixedRandom(0.99f));
            Assert.AreEqual(5, p.Shots.Count);
            Assert.AreEqual(70f, p.Shots[0].AngleDeg, 1e-3); Assert.AreEqual(110f, p.Shots[4].AngleDeg, 1e-3);
        }

        [Test]
        public void Overheat_LocksUntilCooled_NoMana()
        {
            var w = Gun(6, 0, 12f); w.Specials.Add(new WeaponSpecial(SpecialType.Overheat, ("heatPerShot", 0.25f), ("coolPerSecond", 1f)));
            var h = Hero(); var s = Slot(w); var rng = new FixedRandom(0.99f);
            int shots = 0;
            for (int i = 0; i < 200 && !s.Overheated; i++) if (WeaponDriver.Tick(h, s, null, Fire, 0.1f, rng) != null) shots++;
            Assert.AreEqual(4, shots); Assert.IsTrue(s.Overheated); Assert.AreEqual(150, h.Mana);
            Assert.IsNull(WeaponDriver.Tick(h, s, null, Fire, 0.5f, rng), "перегрето — не стреляет даже с зажатым курком");
            WeaponDriver.Tick(h, s, null, None, 1.0f, rng);
            Assert.IsFalse(s.Overheated);
        }

        [Test]
        public void Bow_ChargeScalesDamage_PierceAtFull()
        {
            var w = Gun(10, 1, 2f); w.Family = WeaponFamily.Bow;
            w.Specials.Add(new WeaponSpecial(SpecialType.Charge, ("minDamage", 10f), ("maxDamage", 30f), ("chargeSeconds", 1f), ("pierceAtFull", 1f)));
            var h = Hero(); var s = Slot(w); var rng = new FixedRandom(0.99f);
            Assert.IsNull(WeaponDriver.Tick(h, s, null, Fire, 0.5f, rng));
            Assert.IsNull(WeaponDriver.Tick(h, s, null, Fire, 0.0f, rng));
            var half = WeaponDriver.Tick(h, s, null, Release, 0.0f, rng);
            Assert.AreEqual(20, half.Shots[0].Hit.Damage); Assert.AreEqual(0, half.Shots[0].Pierce);

            WeaponDriver.Tick(h, s, null, None, 1f, rng);      // перезарядка прошла
            WeaponDriver.Tick(h, s, null, Fire, 0.0f, rng);
            WeaponDriver.Tick(h, s, null, Fire, 2.0f, rng);
            var full = WeaponDriver.Tick(h, s, null, Release, 0.0f, rng);
            Assert.AreEqual(30, full.Shots[0].Hit.Damage); Assert.Greater(full.Shots[0].Pierce, 0);
        }

        [Test]
        public void Crossbow_BurstOfThree_OneManaCharge()
        {
            var w = Gun(12, 2, 1f); w.Family = WeaponFamily.Crossbow;
            w.Specials.Add(new WeaponSpecial(SpecialType.Burst, ("shots", 3f), ("pierce", 0f)));
            var h = Hero(); var s = Slot(w); var rng = new FixedRandom(0.99f);
            int shots = 0;
            for (int i = 0; i < 20; i++) { var p = WeaponDriver.Tick(h, s, null, i == 0 ? Fire : None, 0.05f, rng); if (p != null) shots += p.Shots.Count; }
            Assert.AreEqual(3, shots); Assert.AreEqual(148, h.Mana);
        }

        [Test]
        public void Passives_GlassCannon_DashShadow_DoubleHolster()
        {
            var mods = ModifierService.Build(new[]
            {
                new PassiveSpec("passive.glass_cannon", "GlassCannon", ("damageBonus", 0.4f), ("maxHpPenalty", 0.3f)),
                new PassiveSpec("passive.dash_shadow", "CritAfterDash"),
                new PassiveSpec("passive.double_holster", "DoubleHolster", ("firstShotMultiplier", 2f)),
            }, null);
            var h = Hero();
            h.Weapons[0].WeaponId = "a"; h.Weapons[0].Instance = Gun(10);
            h.Weapons[1].WeaponId = "b"; h.Weapons[1].Instance = Gun(10);
            WeaponDriver.OnDash(h, mods);
            var p = WeaponDriver.Tick(h, h.Weapons[0], mods, Fire, 0.016f, new FixedRandom(0.99f));
            Assert.IsTrue(p.Shots[0].Hit.Crit); Assert.AreEqual(28, p.Shots[0].Hit.Damage);   // 10 × 1.4 × крит 2
            Assert.IsFalse(h.CritPrimed);
            Assert.IsTrue(WeaponDriver.Swap(h, mods)); Assert.IsTrue(h.SwapPrimed);
            p = WeaponDriver.Tick(h, h.Weapons[1], mods, Fire, 0.016f, new FixedRandom(0.99f));
            Assert.AreEqual(28, p.Shots[0].Hit.Damage);                                          // 10 × 1.4 × кобура 2
        }

        [Test]
        public void Thrift_FreeMana_ByChance()
        {
            var mods = ModifierService.Build(new[] { new PassiveSpec("passive.thrift", "FreeManaChance", ("chance", 0.25f)) }, null);
            var h = Hero();
            WeaponDriver.Tick(h, Slot(Gun()), mods, Fire, 0.016f, new FixedRandom(0.1f));
            Assert.AreEqual(150, h.Mana);
        }

        [Test]
        public void Ricochet_AndPierce_ByFamily()
        {
            var mods = ModifierService.Build(new[] { new PassiveSpec("p1", "BulletRicochet", ("bounces", 2f)), new PassiveSpec("p2", "ArrowPierce", ("pierce", 1f)) }, null);
            var gun = Gun(); var bow = Gun(); bow.Family = WeaponFamily.Bow; var staff = Gun(); staff.Family = WeaponFamily.Staff;
            Assert.AreEqual(2, ProjectileMods.Bounces(gun, mods)); Assert.AreEqual(0, ProjectileMods.Bounces(staff, mods));
            Assert.AreEqual(1, ProjectileMods.Pierce(bow, mods)); Assert.AreEqual(0, ProjectileMods.Pierce(gun, mods));
        }

        [Test]
        public void MeleeCrit_HasHitStop_Shockwave_CostsMana()
        {
            var fist = new WeaponInstance { DefinitionId = "weapon.golem_fist", Family = WeaponFamily.Sledgehammer, AttackType = AttackType.Melee, Damage = 60, CritChance = 0.05f, AttacksPerSecond = 1f, MeleeRadius = 1.5f, MeleeArcDegrees = 140f, Elements = { Element.Physical } };
            fist.Specials.Add(new WeaponSpecial(SpecialType.Shockwave, ("manaCost", 3f)));
            var h = Hero();
            var p = WeaponDriver.Tick(h, Slot(fist), null, Fire, 0.016f, new FixedRandom(0.0f));
            Assert.IsTrue(p.IsMelee); Assert.IsTrue(p.Swing.Hit.Crit); Assert.IsTrue(p.Swing.Hit.HitStop);
            Assert.Greater(p.Swing.ShockwaveRadius, 0f); Assert.AreEqual(147, h.Mana);
        }
    }

    public class ModifierTests
    {
        static HeroSpec Knight => new HeroSpec { Id = "hero.knight", MaxHp = 120, MaxArmor = 60, MaxMana = 150 };

        [Test]
        public void IronVow_HpOne_ArmorDoubled_FastRegen()
        {
            var m = ModifierService.Build(new[] { new PassiveSpec("passive.iron_vow", "IronVow", ("hpSetTo", 1f), ("armorMultiplier", 2f), ("armorRegenSeconds", 1.5f)) }, null);
            var st = HeroStats.Compute(Knight, m);
            Assert.AreEqual(1, st.Vitals.MaxHp); Assert.AreEqual(120, st.Vitals.MaxArmor); Assert.AreEqual(1.5f, st.Vitals.ArmorRegenDelay);
        }

        [Test]
        public void GlassCannon_And_Haste_ReduceMaxHp_ClampCurrent()
        {
            var curse = new CurseSpec { Id = "curse.haste", Bonus = new EffectSpec("SpeedAndFireRate", ("bonus", 0.25f)), Penalty = new EffectSpec("MaxHpFlat", ("amount", -25f)) };
            var m = ModifierService.Build(new[] { new PassiveSpec("p", "GlassCannon", ("damageBonus", 0.4f), ("maxHpPenalty", 0.3f)) }, new[] { curse });
            var st = HeroStats.Compute(Knight, m);
            Assert.AreEqual(59, st.Vitals.MaxHp);                 // 120×0.7 − 25
            Assert.AreEqual(5f * 1.25f, st.MoveSpeed, 1e-4);
            var h = new HeroState(); HeroSetup.InitNew(h, Knight, HeroStats.Compute(Knight, new HeroModifiers()));
            HeroSetup.ApplyStats(h, st);
            Assert.AreEqual(59, h.Hp);
        }

        [Test]
        public void Berserk_ScalesWithMissingHp()
        {
            var m = ModifierService.Build(new[] { new PassiveSpec("p", "Berserk", ("maxDamageBonus", 0.6f), ("potionHealMultiplier", 0.5f)) }, null);
            var h = new HeroState { Hp = 50, MaxHp = 100 };
            Assert.AreEqual(1.3f, HeroSetup.BerserkMultiplier(h, m), 1e-4);
            Assert.AreEqual(0.5f, m.PotionHealMultiplier, 1e-4);
        }

        [Test]
        public void SecondDash_AddsCharge_Unknown_IsReported()
        {
            var m = ModifierService.Build(new[] { new PassiveSpec("p", "ExtraDashCharge", ("charges", 1f)), new PassiveSpec("x", "Typo") }, null);
            Assert.AreEqual(2, HeroStats.Compute(Knight, m).Dash.Charges);
            CollectionAssert.AreEqual(new List<string> { "Typo" }, m.Unknown);
        }
    }

    public class GeometryTests
    {
        [Test]
        public void Arc_Chain_Knockback()
        {
            Assert.IsTrue(Geometry.InArc(Vec2.Zero, 0f, 90f, 2f, new Vec2(1f, 0.5f)));
            Assert.IsFalse(Geometry.InArc(Vec2.Zero, 0f, 90f, 2f, new Vec2(-1f, 0f)));
            var pts = new[] { new Vec2(0, 0), new Vec2(3, 0), new Vec2(6, 0), new Vec2(20, 0) };
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, Geometry.Chain(0, pts, 3, 4f));
            Assert.AreEqual(Vec2.Zero, Geometry.Knockback(Vec2.Zero, new Vec2(5, 0), 6f, 2.5f), "Обрез: отбрасывание только вблизи");
            Assert.AreEqual(6f, Geometry.Knockback(Vec2.Zero, new Vec2(1, 0), 6f, 2.5f).X, 1e-4);
            Assert.AreEqual(90f, Geometry.SteerDeg(0f, new Vec2(0, 1), 360f, 1f), 1e-3);
            Assert.AreEqual(180f, Geometry.RicochetDeg(0f, new Vec2(-1, 0)), 1e-3);
        }
    }
}

namespace FotF.Tests.Logic
{
    public class FusionSpecialsTests
    {
        [Test]
        public void SawedOff_Plus_EmberStaff_FireFanWithBurn_NoExplosion()
        {
            var shotgun = new WeaponInstance { DefinitionId = "weapon.sawed_off", Rarity = Rarity.Rare, Family = WeaponFamily.Shotgun, AttackType = AttackType.Projectile,
                Damage = 6, ProjectilesPerShot = 5, AttacksPerSecond = 1.5f, ManaCost = 3, Elements = { Element.Physical } };
            shotgun.Specials.Add(new WeaponSpecial(SpecialType.Knockback, ("closeRangeOnly", 1f)));
            var ember = new WeaponInstance { DefinitionId = "weapon.ember_staff", Rarity = Rarity.Rare, Family = WeaponFamily.Staff, AttackType = AttackType.Projectile,
                Damage = 16, AttacksPerSecond = 1.5f, ManaCost = 4, StatusChance = 1f, Elements = { Element.Fire } };
            ember.Specials.Add(new WeaponSpecial(SpecialType.Explosion));
            var r = FotF.Logic.Fusion.FusionService.Fuse(shotgun, ember, new FixedRandom(0.5f, 2), FotF.Logic.Fusion.FusionRules.Default);
            Assert.AreEqual(5, r.Weapon.ProjectilesPerShot);
            CollectionAssert.AreEqual(new[] { Element.Fire }, r.Weapon.Elements);
            Assert.AreEqual(1f, r.Weapon.StatusChance);
            Assert.IsTrue(r.Weapon.Has(SpecialType.Knockback)); Assert.IsFalse(r.Weapon.Has(SpecialType.Explosion));
        }
    }
}
