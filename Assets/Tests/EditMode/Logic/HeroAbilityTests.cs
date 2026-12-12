using System.Collections.Generic;
using FotF.Logic;
using FotF.Logic.Heroes;
using FotF.State;
using NUnit.Framework;

namespace FotF.Tests.Logic
{
    /// <summary>Навыки и ульты героев (GDD §4.2, трактовка ◆): кулдауны, блок спереди, бастион, цели молнии и сферы.</summary>
    public class HeroAbilityTests
    {
        static AbilitySpec Knight => new AbilitySpec { Skill = SkillKind.Block, Ultimate = UltimateKind.Bastion };
        static AbilitySpec Mage => new AbilitySpec { Skill = SkillKind.ChainLightning, Ultimate = UltimateKind.StormSphere };

        [Test]
        public void Skill_Cooldown_IsFree_AndBlocksOnlyFront()
        {
            var s = new HeroState { Hp = 100, MaxHp = 100, Mana = 0 };
            var a = Knight;
            Assert.True(HeroAbilities.TryUseSkill(s, a), "навык бесплатный — маны 0, но работает");
            Assert.False(HeroAbilities.TryUseSkill(s, a), "кулдаун");
            Assert.True(HeroAbilities.Blocks(s, a, Vec2.Right, new Vec2(2f, 0.5f)));
            Assert.False(HeroAbilities.Blocks(s, a, Vec2.Right, new Vec2(-2f, 0f)), "со спины не блокирует");
            HeroAbilities.Tick(s, a.BlockSeconds + 0.01f);
            Assert.False(HeroAbilities.Blocks(s, a, Vec2.Right, Vec2.Right), "окно блока закрылось");
            HeroAbilities.Tick(s, a.SkillCooldown);
            Assert.True(HeroAbilities.SkillReady(s));
        }

        [Test]
        public void Bastion_HalvesDamage_ForTenSeconds_AndArmorRegenNoDelay()
        {
            var s = new HeroState { Hp = 100, MaxHp = 100, ArmorRegenDelayLeft = 3f };
            var a = Knight;
            Assert.AreEqual(20, HeroAbilities.IncomingDamage(s, a, 20));
            Assert.True(HeroAbilities.TryUseUltimate(s, a, 60f));
            Assert.AreEqual(10, HeroAbilities.IncomingDamage(s, a, 20));
            HeroAbilities.Tick(s, 0.1f);
            Assert.AreEqual(0f, s.ArmorRegenDelayLeft);
            Assert.False(HeroAbilities.TryUseUltimate(s, a, 60f), "ульта на кулдауне");
            HeroAbilities.Tick(s, 10f);
            Assert.AreEqual(20, HeroAbilities.IncomingDamage(s, a, 20));
            HeroAbilities.Tick(s, 50f);
            Assert.True(HeroAbilities.UltimateReady(s));
        }

        [Test]
        public void ChainLightning_StartsNearAim_JumpsToNearest_RespectsLimits()
        {
            var a = Mage; a.ChainTargets = 3; a.ChainJump = 3f; a.ChainRange = 7f;
            var enemies = new List<Vec2> { new Vec2(5, 0), new Vec2(6.5f, 1), new Vec2(20, 0), new Vec2(4, 2.5f), new Vec2(-3, 0) };
            var t = HeroAbilities.ChainTargets(Vec2.Zero, new Vec2(5, 0.2f), enemies, a);
            CollectionAssert.AreEqual(new[] { 0, 1, 3 }, t);
            Assert.IsEmpty(HeroAbilities.ChainTargets(Vec2.Zero, new Vec2(20, 0), new List<Vec2> { new Vec2(20, 0) }, a), "вне дальности");
        }

        [Test]
        public void StormSphere_NearestFirst_LimitedCount()
        {
            var a = Mage; a.SphereRadius = 3f; a.SphereTargets = 2;
            var enemies = new List<Vec2> { new Vec2(2.5f, 0), new Vec2(1, 0), new Vec2(0, 2), new Vec2(10, 0) };
            CollectionAssert.AreEqual(new[] { 1, 2 }, HeroAbilities.SphereTargets(Vec2.Zero, enemies, a));
        }

        [Test]
        public void DeadHero_CannotUseAbilities()
        {
            var s = new HeroState { Hp = 0, MaxHp = 100 };
            Assert.False(HeroAbilities.TryUseSkill(s, Knight));
            Assert.False(HeroAbilities.TryUseUltimate(s, Knight, 60f));
        }
    }
}
