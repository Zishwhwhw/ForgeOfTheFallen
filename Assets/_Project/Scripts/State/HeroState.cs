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

        // Перегрев (Тарахтелка): 0..1, при 1 — блок до полного остывания
        public float Heat;
        public bool Overheated;
        // Натяжение (лук): сколько секунд держим
        public bool Charging;
        public float ChargeTime;
        // Очередь (арбалет): сколько выстрелов осталось и пауза до следующего
        public int BurstLeft;
        public float BurstTimer;

        public void ResetTransient() { Heat = 0f; Overheated = false; Charging = false; ChargeTime = 0f; BurstLeft = 0; BurstTimer = 0f; }

        public bool IsEmpty => string.IsNullOrEmpty(WeaponId);
    }

    /// <summary>Runtime-состояние героя в забеге (A3: отдельно от Data). Меняется только через Logic.</summary>
    public sealed class HeroState
    {
        public string HeroId;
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

        /// <summary>Постоянная прибавка к макс. HP в забеге (фонтан +15, сердце из сундука +20).</summary>
        public int MaxHpBonus;
        /// <summary>Бомбы в кармане (ломают секретные стены, GDD §7.9).</summary>
        public int Bombs;
        /// <summary>Зелья в запасе (id item.*), пьются клавишей H (решение владельца 13.12).</summary>
        public readonly System.Collections.Generic.List<string> Potions = new System.Collections.Generic.List<string>();
        /// <summary>«Запасное сердце» (GDD §3.1): автоматическое воскрешение.</summary>
        public int SpareHearts;
        /// <summary>Секунд до готовности ульты (GDD §4.1: ~60 с).</summary>
        public float UltimateCooldownLeft;
        /// <summary>Навык героя (GDD §4.2): секунд до готовности; окно блока Рыцаря; остаток бастиона.</summary>
        public float SkillCooldownLeft, BlockLeft, BastionLeft;

        /// <summary>id пассивок забега (passive.*), порядок получения.</summary>
        public readonly System.Collections.Generic.List<string> Passives = new System.Collections.Generic.List<string>();
        /// <summary>id активных проклятий (curse.*).</summary>
        public readonly System.Collections.Generic.List<string> Curses = new System.Collections.Generic.List<string>();
        public readonly StatusSet Statuses = new StatusSet();

        /// <summary>«Тень рывка»: следующая атака — гарантированный крит.</summary>
        public bool CritPrimed;
        /// <summary>«Двойная кобура»: первый выстрел после смены — двойной.</summary>
        public bool SwapPrimed;

        public readonly WeaponSlotState[] Weapons = { new WeaponSlotState(), new WeaponSlotState() };
        public int ActiveSlot;

        public bool IsDead => Hp <= 0;
        public bool IsDashing => DashTimeLeft > 0f;
        public bool IsInvulnerable => InvulnerableLeft > 0f;
        public WeaponSlotState ActiveWeapon => Weapons[ActiveSlot];
    }
}
