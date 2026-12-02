namespace FotF.State
{
    /// <summary>Слот оружия в руках героя (runtime).</summary>
    public sealed class WeaponSlotState
    {
        public string WeaponId;
        /// <summary>Экземпляр в руке (статы для атаки; у гибрида — свои).</summary>
        public WeaponInstance Instance;
        /// <summary>Секунд до следующей атаки.</summary>
        public float CooldownLeft;
        public bool IsEmpty => string.IsNullOrEmpty(WeaponId);
    }

    /// <summary>Runtime-состояние героя в забеге (A3: отдельно от Data). Меняется только через Logic.</summary>
    public sealed class HeroState
    {
        public int Hp, MaxHp;
        public int Armor, MaxArmor;
        public int Mana, MaxMana;
        /// <summary>Секунд до начала восстановления брони.</summary>
        public float ArmorRegenDelayLeft;
        /// <summary>Накопитель дробной брони при восстановлении.</summary>
        public float ArmorRegenAccumulator;

        public int DashCharges, MaxDashCharges;
        /// <summary>Секунд до восстановления следующего заряда рывка.</summary>
        public float DashRechargeLeft;
        /// <summary>Секунд до конца текущего рывка (0 — не в рывке).</summary>
        public float DashTimeLeft;
        public float InvulnerableLeft;

        /// <summary>Золото забега (GDD §9.3: только внутри забега).</summary>
        public int Gold;
        /// <summary>Бомбы в запасе (GDD §7.9).</summary>
        public int Bombs;

        public readonly WeaponSlotState[] Weapons = { new WeaponSlotState(), new WeaponSlotState() };
        public int ActiveSlot;
        /// <summary>Пассивки забега (GDD §7.2).</summary>
        public readonly System.Collections.Generic.List<PassiveInstance> Passives = new System.Collections.Generic.List<PassiveInstance>();
        /// <summary>Тень рывка: следующая атака — крит.</summary>
        public bool CritReady;
        /// <summary>Двойная кобура: первый выстрел после смены.</summary>
        public bool SwapShotReady;
        /// <summary>Покупок у торговцев в этом забеге (скидка за репутацию).</summary>
        public int ShopPurchases;
        /// <summary>Проклятия-сделки забега (GDD §7.8).</summary>
        public readonly System.Collections.Generic.List<CurseInstance> Curses = new System.Collections.Generic.List<CurseInstance>();
        /// <summary>Прибавка к макс. HP за забег (фонтан «Крепость»).</summary>
        public int BonusMaxHp;
        /// <summary>Убийств за забег (экран итогов).</summary>
        public int Kills;

        public bool IsDead => Hp <= 0;
        public bool IsDashing => DashTimeLeft > 0f;
        public bool IsInvulnerable => InvulnerableLeft > 0f;
        public WeaponSlotState ActiveWeapon => Weapons[ActiveSlot];
    }

    /// <summary>Пассивка в забеге: id, эффект и числа (из PassiveDefinition).</summary>
    public sealed class PassiveInstance
    {
        public string Id, Effect, DisplayName;
        public System.Collections.Generic.Dictionary<string, float> Values = new System.Collections.Generic.Dictionary<string, float>();
    }

    /// <summary>Проклятие в забеге: плюс и минус (из CurseDefinition).</summary>
    public sealed class CurseInstance
    {
        public string Id, DisplayName, BonusEffect, PenaltyEffect;
        public System.Collections.Generic.Dictionary<string, float> BonusValues = new System.Collections.Generic.Dictionary<string, float>();
        public System.Collections.Generic.Dictionary<string, float> PenaltyValues = new System.Collections.Generic.Dictionary<string, float>();
    }
}
