using System.Collections.Generic;
using FotF.Data;

namespace FotF.Logic
{
    // Зеркала Data-описаний для Logic (Logic не видит ScriptableObject — Architecture §2).
    // View/Bridge переводит SO → Spec. Значения по умолчанию = значения SO по умолчанию;
    // все, что помечено «калибровать», в GDD не задано и подбирается на плейтесте (null в Balance/*.json).

    /// <summary>Эффект + числа (пассивки, половинки проклятий).</summary>
    public sealed class EffectSpec
    {
        public string Effect;
        public Dictionary<string, float> Values = new Dictionary<string, float>();
        public EffectSpec() { }
        public EffectSpec(string effect, params (string key, float value)[] values)
        {
            Effect = effect;
            foreach (var (k, v) in values) Values[k] = v;
        }
        public float Get(string key, float fallback) => Values != null && Values.TryGetValue(key, out var v) ? v : fallback;
    }

    public sealed class PassiveSpec
    {
        public string Id;
        public EffectSpec Effect = new EffectSpec();
        public PassiveSpec() { }
        public PassiveSpec(string id, string effect, params (string key, float value)[] values) { Id = id; Effect = new EffectSpec(effect, values); }
    }

    public sealed class CurseSpec
    {
        public string Id;
        public EffectSpec Bonus = new EffectSpec(), Penalty = new EffectSpec();
    }

    /// <summary>statuses.json (GDD §7.3).</summary>
    public sealed class StatusSpec
    {
        public Element Element;
        public float TickDamage = 4f;        // калибровать
        public float TickSeconds = 0.5f;     // калибровать
        public float DurationSeconds = 3f;   // калибровать
        public float SlowFraction = 0.3f;    // холод, калибровать
        public float StunSeconds = 0.6f;     // шок, калибровать
        public Stacking Stacking = Stacking.RefreshTimer;
        public int MaxStacks = 1;
        public int FreezeAtStacks;           // холод: 3
        public float FreezeSeconds = 1.5f;   // калибровать
        /// <summary>Доля наложений, которые босс игнорирует (0 — нет резиста, 1 — иммунитет). Калибровать.</summary>
        public float BossResist;
    }

    /// <summary>Четыре статуса среза.</summary>
    public sealed class StatusRules
    {
        public StatusSpec Burn = new StatusSpec { Element = Element.Fire, Stacking = Stacking.RefreshTimer, MaxStacks = 1 };
        public StatusSpec Cold = new StatusSpec { Element = Element.Ice, Stacking = Stacking.Accumulate, MaxStacks = 3, FreezeAtStacks = 3, BossResist = 0.75f };
        public StatusSpec Shock = new StatusSpec { Element = Element.Lightning, Stacking = Stacking.None, MaxStacks = 1 };
        public StatusSpec Poison = new StatusSpec { Element = Element.Poison, Stacking = Stacking.Accumulate, MaxStacks = 5, TickDamage = 2f, DurationSeconds = 4f };

        public StatusSpec For(Element e)
        {
            switch (e)
            {
                case Element.Fire: return Burn;
                case Element.Ice: return Cold;
                case Element.Lightning: return Shock;
                case Element.Poison: return Poison;
                default: return null;   // физический и стихии 1.0 — без статуса в срезе
            }
        }

        public static StatusRules Default => new StatusRules();
    }

    /// <summary>Базовые числа героя (heroes.json), до пассивок и проклятий.</summary>
    public sealed class HeroSpec
    {
        public string Id;
        public int MaxHp = 120, MaxArmor = 60, MaxMana = 150;
        public float ArmorRegenDelay = 3f, ArmorRegenPerSecond = 30f;
        public float MoveSpeed = 5f;
        public int DashCharges = 1;
        public float DashCooldown = 1f, DashDuration = 0.18f, DashDistance = 3f, DashInvulnerability = 0.25f;
        public float UltimateCooldown = 60f;
        /// <summary>Навык, ульта, особый рывок (GDD §4.2).</summary>
        public FotF.Logic.Heroes.AbilitySpec Abilities = new FotF.Logic.Heroes.AbilitySpec();
        public string StartWeapon;
        public bool UnlockedFromStart = true;
    }

    /// <summary>Расходник (consumables.json).</summary>
    public sealed class ItemSpec
    {
        public string Id;
        public int Heal, Mana, Price, AreaDamage;
        public bool BreaksSecretWalls;
        /// <summary>Запасное сердце: доля макс. HP после воскрешения.</summary>
        public float ReviveHpFraction;
    }
}
