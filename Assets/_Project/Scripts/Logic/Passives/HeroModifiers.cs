using System;
using System.Collections.Generic;
using FotF.Logic.Combat;
using FotF.State;

namespace FotF.Logic.Passives
{
    /// <summary>
    /// Сводка всех пассивок (GDD §7.2) и проклятий (§7.8) героя. Пересчитывается при получении/снятии.
    /// Плоских +статов нет: только эффекты, меняющие игру (п.128).
    /// </summary>
    public sealed class HeroModifiers
    {
        public int ExtraDashCharges;
        public bool MeleeReflectsProjectiles;
        public int BulletBounces;          // пистолет, автомат, дробовик
        public int ArrowPierce;            // лук, арбалет
        public int StaffBounces;           // посохи
        public bool BurnImmune;
        public float FreeManaChance;
        public bool CritAfterDash;
        public bool StatusSpreadOnDeath;
        public float StatusSpreadRadius = 2.5f;   // калибровать: радиус «Цепной реакции»
        public bool Magnet;
        public float MagnetRadius = 4f;           // калибровать: радиус притяжения «Магнита»
        public float ManaOrbMultiplier = 1f;
        public bool IronVow;
        public float IronVowArmorMultiplier = 1f;
        public float IronVowArmorRegenDelay;
        public float DamageMultiplier = 1f;   // «Стеклянная пушка»
        public float MaxHpMultiplier = 1f;
        public int MaxHpFlat;                 // «Сделка спешки» −25
        public float GoldMultiplier = 1f;
        public float PriceMultiplier = 1f;
        public float BerserkMaxBonus;
        public float PotionHealMultiplier = 1f;
        public bool InstantSwap;
        public float FirstShotAfterSwapMultiplier = 1f;
        public int ManaPerKill;
        public float MimicChestChance;
        public float CritBonus;
        public float LightRadiusMultiplier = 1f;
        public float MoveSpeedMultiplier = 1f;
        public float FireRateMultiplier = 1f;

        /// <summary>Эффекты, которые код не знает (опечатка в JSON или новая пассивка без кода).</summary>
        public readonly List<string> Unknown = new List<string>();
    }

    public static class ModifierService
    {
        public static HeroModifiers Build(IEnumerable<PassiveSpec> passives, IEnumerable<CurseSpec> curses)
        {
            var m = new HeroModifiers();
            if (passives != null) foreach (var p in passives) Apply(m, p.Effect);
            if (curses != null)
                foreach (var c in curses) { Apply(m, c.Bonus); Apply(m, c.Penalty); }
            return m;
        }

        static void Apply(HeroModifiers m, EffectSpec e)
        {
            if (e == null || string.IsNullOrEmpty(e.Effect)) return;
            switch (e.Effect)
            {
                // пассивки (GDD §7.2)
                case "ExtraDashCharge": m.ExtraDashCharges += (int)e.Get("charges", 1); break;
                case "MeleeReflectsProjectiles": m.MeleeReflectsProjectiles = true; break;
                case "BulletRicochet": m.BulletBounces += (int)e.Get("bounces", 2); break;
                case "ArrowPierce": m.ArrowPierce += (int)e.Get("pierce", 1); break;
                case "StaffRicochet": m.StaffBounces += (int)e.Get("bounces", 1); break;
                case "BurnImmunity": m.BurnImmune = true; break;
                case "FreeManaChance": m.FreeManaChance = 1f - (1f - m.FreeManaChance) * (1f - e.Get("chance", 0.25f)); break;
                case "CritAfterDash": m.CritAfterDash = true; break;
                case "StatusSpreadOnDeath": m.StatusSpreadOnDeath = true; m.StatusSpreadRadius = e.Get("radius", m.StatusSpreadRadius); break;
                case "Magnet": m.Magnet = true; m.MagnetRadius = e.Get("radius", m.MagnetRadius); m.ManaOrbMultiplier *= 1f + e.Get("manaOrbBonus", 0.5f); break;
                case "IronVow":
                    m.IronVow = true;
                    m.IronVowArmorMultiplier = e.Get("armorMultiplier", 2f);
                    m.IronVowArmorRegenDelay = e.Get("armorRegenSeconds", 1.5f);
                    break;
                case "GlassCannon":
                    m.DamageMultiplier *= 1f + e.Get("damageBonus", 0.4f);
                    m.MaxHpMultiplier *= 1f - e.Get("maxHpPenalty", 0.3f);
                    break;
                case "Greed":
                    m.GoldMultiplier *= 1f + e.Get("goldBonus", 0.5f);
                    m.PriceMultiplier *= 1f + e.Get("priceIncrease", 0.2f);
                    break;
                case "Berserk":
                    m.BerserkMaxBonus = Math.Max(m.BerserkMaxBonus, e.Get("maxDamageBonus", 0.6f));
                    m.PotionHealMultiplier *= e.Get("potionHealMultiplier", 0.5f);
                    break;
                case "DoubleHolster":
                    m.InstantSwap = true;
                    m.FirstShotAfterSwapMultiplier = Math.Max(m.FirstShotAfterSwapMultiplier, e.Get("firstShotMultiplier", 2f));
                    break;

                // проклятия (GDD §7.8)
                case "ManaPerKill": m.ManaPerKill += (int)e.Get("mana", 1); break;
                case "PotionHealMultiplier": m.PotionHealMultiplier *= e.Get("multiplier", 0.5f); break;
                case "GoldMultiplier": m.GoldMultiplier *= e.Get("multiplier", 2f); break;
                case "MimicChestChance": m.MimicChestChance = Math.Max(m.MimicChestChance, e.Get("chance", 0.2f)); break;
                case "CritBonus": m.CritBonus += e.Get("bonus", 0.25f); break;
                case "LightRadiusMultiplier": m.LightRadiusMultiplier *= e.Get("multiplier", 0.6f); break;
                case "SpeedAndFireRate":
                    m.MoveSpeedMultiplier *= 1f + e.Get("bonus", 0.25f);
                    m.FireRateMultiplier *= 1f + e.Get("bonus", 0.25f);
                    break;
                case "MaxHpFlat": m.MaxHpFlat += (int)e.Get("amount", -25); break;

                default: m.Unknown.Add(e.Effect); break;
            }
        }
    }

    /// <summary>Итоговые числа героя = база (HeroSpec) + бонусы забега + модификаторы.</summary>
    public readonly struct HeroStats
    {
        public readonly VitalsConfig Vitals;
        public readonly DashConfig Dash;
        public readonly float MoveSpeed;
        public HeroStats(VitalsConfig v, DashConfig d, float moveSpeed) { Vitals = v; Dash = d; MoveSpeed = moveSpeed; }

        /// <param name="maxHpBonusFlat">Постоянные бонусы забега: фонтан +15, сердце из сундука +20 (HeroState.MaxHpBonus).</param>
        public static HeroStats Compute(HeroSpec b, HeroModifiers m, int maxHpBonusFlat = 0)
        {
            int maxHp = Math.Max(1, (int)Math.Round((b.MaxHp + maxHpBonusFlat) * m.MaxHpMultiplier) + m.MaxHpFlat);
            int maxArmor = b.MaxArmor;
            float regenDelay = b.ArmorRegenDelay;
            if (m.IronVow)
            {
                maxHp = 1;
                maxArmor = (int)Math.Round(b.MaxArmor * m.IronVowArmorMultiplier);
                regenDelay = m.IronVowArmorRegenDelay;
            }
            var vitals = new VitalsConfig(maxHp, maxArmor, b.MaxMana, regenDelay, b.ArmorRegenPerSecond);
            var dash = new DashConfig(b.DashCharges + m.ExtraDashCharges, b.DashCooldown, b.DashDuration, b.DashInvulnerability);
            return new HeroStats(vitals, dash, b.MoveSpeed * m.MoveSpeedMultiplier);
        }
    }

    public static class HeroSetup
    {
        /// <summary>Новый герой в начале забега: полные HP/броня/мана, заряды рывка, стартовое оружие кладёт View.</summary>
        public static void InitNew(HeroState s, HeroSpec spec, in HeroStats stats)
        {
            s.HeroId = spec.Id;
            Vitals.Init(s, stats.Vitals);
            Dash.Init(s, stats.Dash);
            s.UltimateCooldownLeft = 0f;
        }

        /// <summary>
        /// Применить новые максимумы после пассивки/проклятия/фонтана. HP не лечится от роста максимума
        /// (кроме явного бонуса maxHpGain — фонтан, сердце); при падении максимума HP обрезается.
        /// </summary>
        public static void ApplyStats(HeroState s, in HeroStats stats, int maxHpGain = 0)
        {
            s.MaxHp = stats.Vitals.MaxHp;
            s.Hp = Math.Min(s.MaxHp, Math.Max(s.IsDead ? 0 : 1, s.Hp + Math.Max(0, maxHpGain)));
            s.MaxArmor = stats.Vitals.MaxArmor;
            s.Armor = Math.Min(s.Armor, s.MaxArmor);
            s.MaxMana = stats.Vitals.MaxMana;
            s.Mana = Math.Min(s.Mana, s.MaxMana);
            int oldMax = s.MaxDashCharges;
            s.MaxDashCharges = stats.Dash.Charges;
            if (s.MaxDashCharges > oldMax) s.DashCharges += s.MaxDashCharges - oldMax;
            s.DashCharges = Math.Min(s.DashCharges, s.MaxDashCharges);
        }

        /// <summary>«Берсерк»: чем меньше HP, тем больше урона (линейно до maxBonus при 0 HP).</summary>
        public static float BerserkMultiplier(HeroState s, HeroModifiers m)
        {
            if (m.BerserkMaxBonus <= 0f || s.MaxHp <= 0) return 1f;
            float missing = 1f - (float)s.Hp / s.MaxHp;
            return 1f + m.BerserkMaxBonus * Math.Max(0f, Math.Min(1f, missing));
        }

        public static float OutgoingDamageMultiplier(HeroState s, HeroModifiers m) => m.DamageMultiplier * BerserkMultiplier(s, m);
    }
}
