using System;
using FotF.Data;

namespace FotF.Logic.Economy
{
    /// <summary>
    /// Цены торговца (Docs/design/Торговец.md, GDD §7.9–7.10): скидка за репутацию — за каждую покупку в забеге,
    /// с потолком; Жадность поднимает цены; скупка оружия — доля цены, гибрид — по цене эпического.
    /// </summary>
    public static class ShopRules
    {
        /// <summary>Цена покупки: база × (1 − скидка) × множитель пассивок, не меньше 1.</summary>
        public static int BuyPrice(int basePrice, int purchasesThisRun, float discountPerPurchase, float maxDiscount, float priceMultiplier)
        {
            float discount = Math.Min(maxDiscount, Math.Max(0, purchasesThisRun) * discountPerPurchase);
            return Math.Max(1, (int)Math.Round(basePrice * (1f - discount) * priceMultiplier));
        }

        /// <summary>Цена оружия по редкости; сплав — как эпическое (решение 02.12); легендарное — как эпическое ×2.</summary>
        public static int WeaponPrice(Rarity r, int common, int rare, int epic) => r switch
        {
            Rarity.Common => common,
            Rarity.Rare => rare,
            Rarity.Epic => epic,
            Rarity.Franken => epic,
            _ => epic * 2,
        };

        public static int SellPrice(int weaponPrice, float sellbackFraction) => Math.Max(1, (int)Math.Round(weaponPrice * sellbackFraction));
    }
}
