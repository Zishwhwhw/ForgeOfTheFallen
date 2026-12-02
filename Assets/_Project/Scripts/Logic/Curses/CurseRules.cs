using System.Collections.Generic;
using FotF.State;

namespace FotF.Logic.Curses
{
    /// <summary>
    /// Проклятия-сделки (Docs/design/Проклятия и святилище.md, GDD §7.8): плюс + минус на весь забег.
    /// Эффект — поле effect из curses.json (bonus/penalty), числа — values. Святилище: 2 сделки или очищение.
    /// </summary>
    public static class CurseRules
    {
        public const string ManaPerKillEffect = "ManaPerKill", PotionHeal = "PotionHealMultiplier", Gold = "GoldMultiplier",
            MimicChest = "MimicChestChance", Crit = "CritBonus", LightRadius = "LightRadiusMultiplier",
            SpeedAndFireRate = "SpeedAndFireRate", MaxHp = "MaxHpFlat";

        public static bool Has(HeroState h, string id)
        {
            foreach (var c in h.Curses) if (c.Id == id) return true;
            return false;
        }

        /// <summary>count разных сделок, которых у героя ещё нет.</summary>
        public static List<CurseInstance> Offer(IReadOnlyList<CurseInstance> pool, HeroState h, int count, IRandom rng)
        {
            var fits = new List<CurseInstance>();
            foreach (var c in pool) if (!Has(h, c.Id)) fits.Add(c);
            var result = new List<CurseInstance>();
            while (result.Count < count && fits.Count > 0)
            {
                int i = rng.NextInt(0, fits.Count);
                result.Add(fits[i]);
                fits.RemoveAt(i);
            }
            return result;
        }

        public static bool Take(HeroState h, CurseInstance c)
        {
            if (c == null || Has(h, c.Id)) return false;
            h.Curses.Add(c);
            return true;
        }

        /// <summary>Очищение: снять проклятие вместе с плюсом.</summary>
        public static bool Cleanse(HeroState h, string id) => h.Curses.RemoveAll(c => c.Id == id) > 0;

        /// <summary>Есть ли эффект у плюса или минуса какой-нибудь сделки.</summary>
        public static bool HasEffect(HeroState h, string effect)
        {
            foreach (var c in h.Curses) if (c.BonusEffect == effect || c.PenaltyEffect == effect) return true;
            return false;
        }

        /// <summary>Сумма значения key по всем сделкам с этим эффектом (плюс или минус).</summary>
        static float Sum(HeroState h, string effect, string key, float fallback)
        {
            float sum = 0f;
            foreach (var c in h.Curses)
            {
                if (c.BonusEffect == effect) sum += c.BonusValues.TryGetValue(key, out var v) ? v : fallback;
                if (c.PenaltyEffect == effect) sum += c.PenaltyValues.TryGetValue(key, out var v) ? v : fallback;
            }
            return sum;
        }

        /// <summary>Произведение множителя key по всем сделкам с этим эффектом.</summary>
        static float Product(HeroState h, string effect, string key, float fallback)
        {
            float m = 1f;
            foreach (var c in h.Curses)
            {
                if (c.BonusEffect == effect) m *= c.BonusValues.TryGetValue(key, out var v) ? v : fallback;
                if (c.PenaltyEffect == effect) m *= c.PenaltyValues.TryGetValue(key, out var v) ? v : fallback;
            }
            return m;
        }

        /// <summary>Сделка крови: мана за убийство.</summary>
        public static int ManaPerKill(HeroState h) => (int)System.Math.Round(Sum(h, ManaPerKillEffect, "mana", 1f));
        /// <summary>Сделка крови: зелья лечат слабее.</summary>
        public static float PotionHealMultiplier(HeroState h) => Product(h, PotionHeal, "multiplier", 0.5f);
        /// <summary>Сделка жадности: ×2 золото.</summary>
        public static float GoldMultiplier(HeroState h) => Product(h, Gold, "multiplier", 2f);
        /// <summary>Сделка жадности: шанс, что сундук боевой комнаты — мимик.</summary>
        public static float MimicChance(HeroState h) => System.Math.Min(1f, Sum(h, MimicChest, "chance", 0.2f));
        /// <summary>Сделка тьмы: прибавка к шансу крита.</summary>
        public static float CritBonus(HeroState h) => Sum(h, Crit, "bonus", 0.25f);
        /// <summary>Сделка тьмы: множитель радиуса света героя.</summary>
        public static float LightRadiusMultiplier(HeroState h) => Product(h, LightRadius, "multiplier", 0.5f);
        /// <summary>Сделка спешки: множитель скорости бега и скорострельности.</summary>
        public static float SpeedMultiplier(HeroState h) => 1f + Sum(h, SpeedAndFireRate, "bonus", 0.25f);
        /// <summary>Сделка спешки: прибавка к макс. HP (отрицательная).</summary>
        public static int MaxHpFlat(HeroState h) => (int)System.Math.Round(Sum(h, MaxHp, "amount", -25f));
    }
}
