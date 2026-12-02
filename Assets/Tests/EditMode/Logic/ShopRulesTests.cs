using FotF.Data;
using FotF.Logic.Economy;
using NUnit.Framework;

namespace FotF.Tests.Logic
{
    /// <summary>Торговец: цены GDD §7.9, скидка −10% за покупку до −30%, Жадность +20%, скупка 50%.</summary>
    public class ShopRulesTests
    {
        [Test]
        public void Discount_GrowsPerPurchase_CappedAt30()
        {
            Assert.AreEqual(70, ShopRules.BuyPrice(70, 0, 0.1f, 0.3f, 1f));
            Assert.AreEqual(63, ShopRules.BuyPrice(70, 1, 0.1f, 0.3f, 1f));
            Assert.AreEqual(49, ShopRules.BuyPrice(70, 3, 0.1f, 0.3f, 1f));
            Assert.AreEqual(49, ShopRules.BuyPrice(70, 10, 0.1f, 0.3f, 1f), "не больше −30%");
        }

        [Test]
        public void Greed_RaisesPrice()
        {
            Assert.AreEqual(144, ShopRules.BuyPrice(120, 0, 0.1f, 0.3f, 1.2f));
        }

        [Test]
        public void WeaponPrices_And_Sellback()
        {
            Assert.AreEqual(60, ShopRules.WeaponPrice(Rarity.Common, 60, 120, 220));
            Assert.AreEqual(220, ShopRules.WeaponPrice(Rarity.Franken, 60, 120, 220), "гибрид — как эпическое");
            Assert.AreEqual(60, ShopRules.SellPrice(120, 0.5f));
            Assert.AreEqual(1, ShopRules.BuyPrice(1, 5, 0.1f, 0.3f, 0.1f), "не дешевле 1");
        }
    }
}
