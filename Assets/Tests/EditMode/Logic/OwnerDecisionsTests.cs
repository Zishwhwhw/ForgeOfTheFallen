using System.Collections.Generic;
using FotF.Logic;
using FotF.Logic.Enemies;
using FotF.Logic.Loot;
using FotF.State;
using NUnit.Framework;

namespace FotF.Tests.Logic
{
    /// <summary>Решения владельца 13.12: зелья в запас, торговец с 3-го удара, контакт.</summary>
    public class OwnerDecisionsTests
    {
        static ItemSpec Potion(string id, int heal, int mana = 0) => new ItemSpec { Id = id, Heal = heal, Mana = mana };

        static HeroState Hero() => new HeroState { Hp = 50, MaxHp = 100, Mana = 0, MaxMana = 100 };

        [Test]
        public void Potions_StockUpToMax_ThenDrinkImmediately()
        {
            var h = Hero();
            for (int i = 0; i < 3; i++) ItemService.Apply(h, Potion("item.potion_hp_small", 10), null, 3);
            Assert.AreEqual(3, h.Potions.Count);
            Assert.AreEqual(50, h.Hp, "в запасе — не лечит");
            ItemService.Apply(h, Potion("item.potion_hp_small", 10), null, 3);
            Assert.AreEqual(3, h.Potions.Count);
            Assert.AreEqual(60, h.Hp, "запас полон — выпито сразу");
        }

        [Test]
        public void Drink_OldestFirst_AppliesHealAndMana()
        {
            var h = Hero();
            ItemService.Apply(h, Potion("item.potion_mana", 0, 30), null, 3);
            ItemService.Apply(h, Potion("item.potion_hp_big", 40), null, 3);
            var lookup = new Dictionary<string, ItemSpec> { ["item.potion_mana"] = Potion("item.potion_mana", 0, 30), ["item.potion_hp_big"] = Potion("item.potion_hp_big", 40) };
            Assert.AreEqual("item.potion_mana", ItemService.Drink(h, id => lookup[id], null));
            Assert.AreEqual(30, h.Mana);
            Assert.AreEqual("item.potion_hp_big", ItemService.Drink(h, id => lookup[id], null));
            Assert.AreEqual(90, h.Hp);
            Assert.IsNull(ItemService.Drink(h, id => lookup[id], null));
        }

        [Test]
        public void BombAndHearts_NotStockedAsPotions()
        {
            var h = Hero();
            ItemService.Apply(h, new ItemSpec { Id = "item.bomb", AreaDamage = 40, BreaksSecretWalls = true }, null, 3);
            ItemService.Apply(h, new ItemSpec { Id = "item.chest_heart", Heal = 20 }, null, 3);
            Assert.AreEqual(0, h.Potions.Count);
            Assert.AreEqual(1, h.Bombs);
            Assert.AreEqual(120, h.MaxHp);
        }

        [Test]
        public void Merchant_ThirdCountedHit_Angers_PelletsCountOnce()
        {
            var e = new EconomySpec { MerchantHitsToAnger = 3, MerchantHitGrace = 0.4f };
            var shop = new MerchantState();
            Assert.AreEqual(MerchantService.HitResult.Warning, MerchantService.Hit(shop, e, 1.0f));
            Assert.AreEqual(MerchantService.HitResult.Ignored, MerchantService.Hit(shop, e, 1.1f), "дробь — один удар");
            Assert.AreEqual(MerchantService.HitResult.Warning, MerchantService.Hit(shop, e, 2.0f));
            Assert.False(shop.Hostile);
            Assert.AreEqual(MerchantService.HitResult.Angered, MerchantService.Hit(shop, e, 3.0f));
            Assert.True(shop.Hostile);
            Assert.AreEqual(MerchantService.HitResult.Ignored, MerchantService.Hit(shop, e, 4.0f));
        }
    
        [Test]
        public void Contact_AllEnemiesHurt_ExceptDisguisedStatueDead()
        {
            Assert.AreEqual(5, ContactDamage.Amount(EnemyPhase.Chase, false, 0, 5));
            Assert.AreEqual(14, ContactDamage.Amount(EnemyPhase.Dive, true, 14, 5), "атака-касание — урон атаки");
            Assert.AreEqual(0, ContactDamage.Amount(EnemyPhase.Disguised, false, 0, 5));
            Assert.AreEqual(0, ContactDamage.Amount(EnemyPhase.Statue, false, 0, 5));
            Assert.AreEqual(0, ContactDamage.Amount(EnemyPhase.Dead, false, 0, 5));
        }
    }
}
