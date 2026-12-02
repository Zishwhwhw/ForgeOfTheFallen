using System.Collections.Generic;
using FotF.Data;
using FotF.State;

namespace FotF.Logic.Passives
{
    /// <summary>
    /// Пассивки (Docs/design/Пассивки.md, GDD §7.2): выбор 1 из 3 после этажа и правила эффектов.
    /// Эффект определяется полем effect из passives.json, числа — values. Только эффекты, без плоских +статов.
    /// </summary>
    public static class PassiveRules
    {
        public const string ExtraDashCharge = "ExtraDashCharge", MeleeReflects = "MeleeReflectsProjectiles", BulletRicochet = "BulletRicochet",
            ArrowPierce = "ArrowPierce", StaffRicochet = "StaffRicochet", BurnImmunity = "BurnImmunity", FreeManaChance = "FreeManaChance",
            CritAfterDash = "CritAfterDash", StatusSpread = "StatusSpreadOnDeath", Magnet = "Magnet", IronVow = "IronVow",
            GlassCannon = "GlassCannon", Greed = "Greed", Berserk = "Berserk", DoubleHolster = "DoubleHolster";

        /// <summary>«Сильные» пассивки после босса (решение 02.12).</summary>
        public static readonly HashSet<string> Strong = new HashSet<string> { IronVow, GlassCannon, Berserk, DoubleHolster, StatusSpread };

        /// <summary>Предложить count разных пассивок, которых у героя ещё нет. strongOnly — после босса.</summary>
        public static List<PassiveInstance> Offer(IReadOnlyList<PassiveInstance> pool, HeroState hero, int count, bool strongOnly, IRandom rng)
        {
            var fits = new List<PassiveInstance>();
            foreach (var p in pool)
                if (!Has(hero, p.Effect) && (!strongOnly || Strong.Contains(p.Effect))) fits.Add(p);
            if (strongOnly && fits.Count < count)                       // сильных не хватает — добираем обычными
                foreach (var p in pool) if (!Has(hero, p.Effect) && !fits.Contains(p)) fits.Add(p);
            var result = new List<PassiveInstance>();
            while (result.Count < count && fits.Count > 0)
            {
                int i = rng.NextInt(0, fits.Count);
                result.Add(fits[i]);
                fits.RemoveAt(i);
            }
            return result;
        }

        public static bool Has(HeroState h, string effect)
        {
            foreach (var p in h.Passives) if (p.Effect == effect) return true;
            return false;
        }

        public static PassiveInstance Get(HeroState h, string effect)
        {
            foreach (var p in h.Passives) if (p.Effect == effect) return p;
            return null;
        }

        static float V(HeroState h, string effect, string key, float fallback)
        {
            var p = Get(h, effect);
            return p != null && p.Values.TryGetValue(key, out var v) ? v : fallback;
        }

        /// <summary>Множитель урона героя: Стеклянная пушка +40%, Берсерк до +60% по недостающему HP.</summary>
        public static float DamageMultiplier(HeroState h)
        {
            float m = 1f;
            if (Has(h, GlassCannon)) m += V(h, GlassCannon, "damageBonus", 0.4f);
            if (Has(h, Berserk) && h.MaxHp > 0) m += V(h, Berserk, "maxDamageBonus", 0.6f) * (1f - (float)h.Hp / h.MaxHp);
            return m;
        }

        public static float GoldMultiplier(HeroState h) => 1f + (Has(h, Greed) ? V(h, Greed, "goldBonus", 0.5f) : 0f);
        public static float PriceMultiplier(HeroState h) => 1f + (Has(h, Greed) ? V(h, Greed, "priceIncrease", 0.2f) : 0f);
        public static float PotionHealMultiplier(HeroState h) => Has(h, Berserk) ? V(h, Berserk, "potionHealMultiplier", 0.5f) : 1f;
        public static float ManaOrbMultiplier(HeroState h) => 1f + (Has(h, Magnet) ? V(h, Magnet, "manaOrbBonus", 0.5f) : 0f);
        public static int ExtraDashCharges(HeroState h) => Has(h, ExtraDashCharge) ? (int)V(h, ExtraDashCharge, "charges", 1f) : 0;
        public static bool ImmuneTo(HeroState h, Element e) => e == Element.Fire && Has(h, BurnImmunity);

        /// <summary>Бережливость: шанс выстрела без маны.</summary>
        public static bool FreeShot(HeroState h, IRandom rng) => Has(h, FreeManaChance) && rng.NextFloat() < V(h, FreeManaChance, "chance", 0.25f);

        /// <summary>Пробитие и рикошеты снаряда по семейству оружия.</summary>
        public static int ExtraPierce(HeroState h, WeaponFamily f) =>
            Has(h, ArrowPierce) && (f == WeaponFamily.Bow || f == WeaponFamily.Crossbow) ? (int)V(h, ArrowPierce, "pierce", 1f) : 0;

        public static int Bounces(HeroState h, WeaponFamily f)
        {
            if (Has(h, BulletRicochet) && (f == WeaponFamily.Pistol || f == WeaponFamily.Rifle || f == WeaponFamily.Shotgun)) return (int)V(h, BulletRicochet, "bounces", 2f);
            if (Has(h, StaffRicochet) && f == WeaponFamily.Staff) return (int)V(h, StaffRicochet, "bounces", 1f);
            return 0;
        }

        /// <summary>Макс. HP, броня и задержка восстановления брони с учётом Железного обета и Стеклянной пушки.</summary>
        public static (int maxHp, int maxArmor, float armorRegenDelay) Vitals(HeroState h, int baseHp, int baseArmor, float baseRegenDelay)
        {
            int hp = baseHp, armor = baseArmor; float delay = baseRegenDelay;
            if (Has(h, GlassCannon)) hp = System.Math.Max(1, (int)System.Math.Round(hp * (1f - V(h, GlassCannon, "maxHpPenalty", 0.3f))));
            if (Has(h, IronVow))
            {
                hp = (int)V(h, IronVow, "hpSetTo", 1f);
                armor = (int)System.Math.Round(armor * V(h, IronVow, "armorMultiplier", 2f));
                delay = V(h, IronVow, "armorRegenSeconds", 1.5f);
            }
            return (hp, armor, delay);
        }

        /// <summary>Двойная кобура: первый выстрел после смены — ×firstShotMultiplier.</summary>
        public static float FirstShotAfterSwap(HeroState h) => Has(h, DoubleHolster) ? V(h, DoubleHolster, "firstShotMultiplier", 2f) : 1f;
    }
}
