using System.Collections.Generic;
using System.Linq;
using FotF.Data;
using FotF.Logic;
using FotF.Logic.Passives;
using FotF.State;
using NUnit.Framework;

namespace FotF.Tests.Logic
{
    /// <summary>Пассивки (Docs/design/Пассивки.md): предложение 3 разных, без повторов, эффекты по числам GDD §7.2.</summary>
    public class PassiveRulesTests
    {
        static PassiveInstance P(string effect, params (string, float)[] v)
        {
            var p = new PassiveInstance { Id = "passive." + effect, Effect = effect };
            foreach (var (k, x) in v) p.Values[k] = x;
            return p;
        }

        static readonly List<PassiveInstance> Pool = new List<PassiveInstance>
        {
            P(PassiveRules.ExtraDashCharge, ("charges", 1)), P(PassiveRules.GlassCannon, ("damageBonus", 0.4f), ("maxHpPenalty", 0.3f)),
            P(PassiveRules.Berserk, ("maxDamageBonus", 0.6f), ("potionHealMultiplier", 0.5f)), P(PassiveRules.Greed, ("goldBonus", 0.5f), ("priceIncrease", 0.2f)),
            P(PassiveRules.IronVow, ("hpSetTo", 1), ("armorMultiplier", 2), ("armorRegenSeconds", 1.5f)), P(PassiveRules.BulletRicochet, ("bounces", 2)),
            P(PassiveRules.ArrowPierce, ("pierce", 1)), P(PassiveRules.StaffRicochet, ("bounces", 1)), P(PassiveRules.BurnImmunity),
        };

        [Test]
        public void Offer_ThreeDistinct_NotOwned()
        {
            var hero = new HeroState();
            hero.Passives.Add(Pool[0]);
            for (int seed = 0; seed < 200; seed++)
            {
                var offer = PassiveRules.Offer(Pool, hero, 3, false, new SeededRandom(seed));
                Assert.AreEqual(3, offer.Count);
                Assert.AreEqual(3, offer.Select(o => o.Effect).Distinct().Count());
                Assert.IsFalse(offer.Any(o => o.Effect == PassiveRules.ExtraDashCharge), "уже взятая не предлагается");
            }
        }

        [Test]
        public void Offer_AfterBoss_PrefersStrong()
        {
            var offer = PassiveRules.Offer(Pool, new HeroState(), 3, true, new SeededRandom(1));
            Assert.IsTrue(offer.All(o => PassiveRules.Strong.Contains(o.Effect)));
        }

        [Test]
        public void Offer_FewLeft_ReturnsWhatRemains()
        {
            var hero = new HeroState();
            foreach (var p in Pool.Skip(1)) hero.Passives.Add(p);
            Assert.AreEqual(1, PassiveRules.Offer(Pool, hero, 3, false, new SeededRandom(1)).Count);
        }

        [Test]
        public void GlassCannon_And_Berserk_Damage()
        {
            var h = new HeroState { MaxHp = 100, Hp = 100 };
            h.Passives.Add(Pool[1]);
            Assert.AreEqual(1.4f, PassiveRules.DamageMultiplier(h), 1e-4f);
            h.Passives.Add(Pool[2]); h.Hp = 25;
            Assert.AreEqual(1.4f + 0.6f * 0.75f, PassiveRules.DamageMultiplier(h), 1e-4f, "берсерк растёт с недостающим HP");
            Assert.AreEqual(0.5f, PassiveRules.PotionHealMultiplier(h));
        }

        [Test]
        public void IronVow_And_GlassCannon_Vitals()
        {
            var h = new HeroState(); h.Passives.Add(Pool[1]);
            Assert.AreEqual((84, 60, 3f), PassiveRules.Vitals(h, 120, 60, 3f));
            h.Passives.Add(Pool[4]);
            Assert.AreEqual((1, 120, 1.5f), PassiveRules.Vitals(h, 120, 60, 3f));
        }

        [Test]
        public void Projectile_Mods_ByFamily()
        {
            var h = new HeroState(); h.Passives.Add(Pool[5]); h.Passives.Add(Pool[6]); h.Passives.Add(Pool[7]);
            Assert.AreEqual(2, PassiveRules.Bounces(h, WeaponFamily.Pistol));
            Assert.AreEqual(1, PassiveRules.Bounces(h, WeaponFamily.Staff));
            Assert.AreEqual(0, PassiveRules.Bounces(h, WeaponFamily.Bow));
            Assert.AreEqual(1, PassiveRules.ExtraPierce(h, WeaponFamily.Crossbow));
            Assert.AreEqual(0, PassiveRules.ExtraPierce(h, WeaponFamily.Pistol));
        }

        [Test]
        public void Greed_Gold_And_Prices_FireImmunity()
        {
            var h = new HeroState(); h.Passives.Add(Pool[3]); h.Passives.Add(Pool[8]);
            Assert.AreEqual(1.5f, PassiveRules.GoldMultiplier(h), 1e-4f);
            Assert.AreEqual(1.2f, PassiveRules.PriceMultiplier(h), 1e-4f);
            Assert.IsTrue(PassiveRules.ImmuneTo(h, Element.Fire));
            Assert.IsFalse(PassiveRules.ImmuneTo(h, Element.Poison));
        }
    }
}
