using System.Collections.Generic;
using FotF.Logic;
using FotF.Logic.Curses;
using FotF.State;
using NUnit.Framework;

namespace FotF.Tests.Logic
{
    /// <summary>Проклятия (Docs/design/Проклятия и святилище.md, GDD §7.8): 2 сделки без повторов, очищение снимает плюс и минус.</summary>
    public class CurseRulesTests
    {
        static CurseInstance C(string id, string bonus, (string, float) bv, string penalty, (string, float) pv)
        {
            var c = new CurseInstance { Id = id, DisplayName = id, BonusEffect = bonus, PenaltyEffect = penalty };
            c.BonusValues[bv.Item1] = bv.Item2; c.PenaltyValues[pv.Item1] = pv.Item2;
            return c;
        }

        static readonly CurseInstance Blood = C("curse.blood", CurseRules.ManaPerKillEffect, ("mana", 1), CurseRules.PotionHeal, ("multiplier", 0.5f));
        static readonly CurseInstance Greed = C("curse.greed", CurseRules.Gold, ("multiplier", 2), CurseRules.MimicChest, ("chance", 0.2f));
        static readonly CurseInstance Dark = C("curse.darkness", CurseRules.Crit, ("bonus", 0.25f), CurseRules.LightRadius, ("multiplier", 0.5f));
        static readonly CurseInstance Haste = C("curse.haste", CurseRules.SpeedAndFireRate, ("bonus", 0.25f), CurseRules.MaxHp, ("amount", -25));
        static readonly List<CurseInstance> Pool = new List<CurseInstance> { Blood, Greed, Dark, Haste };

        [Test]
        public void Offer_TwoDistinct_NotOwned()
        {
            var h = new HeroState();
            CurseRules.Take(h, Greed);
            for (int seed = 1; seed < 50; seed++)
            {
                var offer = CurseRules.Offer(Pool, h, 2, new SeededRandom(seed));
                Assert.AreEqual(2, offer.Count);
                Assert.AreNotEqual(offer[0].Id, offer[1].Id);
                Assert.IsFalse(offer.Exists(c => c.Id == Greed.Id), "уже взятая сделка не предлагается");
            }
        }

        [Test]
        public void Take_SameDealTwice_Ignored()
        {
            var h = new HeroState();
            Assert.IsTrue(CurseRules.Take(h, Blood));
            Assert.IsFalse(CurseRules.Take(h, Blood));
            Assert.AreEqual(1, h.Curses.Count);
        }

        [Test]
        public void Effects_MatchGdd()
        {
            var h = new HeroState();
            Assert.AreEqual(1f, CurseRules.GoldMultiplier(h));
            Assert.AreEqual(0, CurseRules.MaxHpFlat(h));
            Assert.AreEqual(1f, CurseRules.SpeedMultiplier(h));
            Assert.AreEqual(1f, CurseRules.LightRadiusMultiplier(h));
            foreach (var c in Pool) CurseRules.Take(h, c);
            Assert.AreEqual(1, CurseRules.ManaPerKill(h));
            Assert.AreEqual(0.5f, CurseRules.PotionHealMultiplier(h), 1e-5);
            Assert.AreEqual(2f, CurseRules.GoldMultiplier(h), 1e-5);
            Assert.AreEqual(0.2f, CurseRules.MimicChance(h), 1e-5);
            Assert.AreEqual(0.25f, CurseRules.CritBonus(h), 1e-5);
            Assert.AreEqual(0.5f, CurseRules.LightRadiusMultiplier(h), 1e-5);
            Assert.AreEqual(1.25f, CurseRules.SpeedMultiplier(h), 1e-5);
            Assert.AreEqual(-25, CurseRules.MaxHpFlat(h));
        }

        [Test]
        public void Cleanse_RemovesBonusAndPenalty()
        {
            var h = new HeroState();
            CurseRules.Take(h, Greed);
            Assert.IsTrue(CurseRules.Cleanse(h, Greed.Id));
            Assert.AreEqual(1f, CurseRules.GoldMultiplier(h));
            Assert.AreEqual(0f, CurseRules.MimicChance(h));
            Assert.IsFalse(CurseRules.Cleanse(h, Greed.Id));
        }
    }
}
