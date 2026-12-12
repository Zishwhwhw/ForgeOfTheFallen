using System;
using UnityEngine;

namespace FotF.Data
{
    /// <summary>Константы экономики и лута (constants.json, GDD §7.9–7.10). Поля карт названы как ключи JSON.</summary>
    [CreateAssetMenu(menuName = "FotF/Data/Balance Constants", fileName = "constants_slice")]
    public sealed class BalanceConstants : ScriptableObject
    {
        [Serializable] public sealed class WeaponPrices { public int Common = 60, Rare = 120, Epic = 220; [Tooltip("Скупка гибрида — калибровать")] public int Franken = 220; }
        [Serializable] public sealed class Gold { public int normalMin = 1, normalMax = 3, eliteMin = 8, eliteMax = 12, miniBoss = 40, chestMin = 10, chestMax = 25, expectedPerFloorMin = 150, expectedPerFloorMax = 200; }
        [Serializable] public sealed class ChestLoot { public float goldOrPotion = 0.6f, weapon = 0.3f, bombOrRare = 0.1f; public int maxWeaponsPerFloor = 2; }
        [Serializable] public sealed class Healing { public float afterBossFraction = 0.5f; public int fountainMaxHpBonus = 15; }
        [Serializable] public sealed class ManaOrbs { public int normalMin = 1, normalMax = 2, elite = 4, miniBoss = 8; }

        public string id;
        [Range(0f, 1f)] public float critChance = 0.05f;
        public float critMultiplier = 2f;
        public WeaponPrices weaponPrice = new WeaponPrices();
        [Range(0f, 1f)] public float weaponSellbackFraction = 0.5f;
        public Gold gold = new Gold();
        public ChestLoot chestLoot = new ChestLoot();
        public Healing healing = new Healing();
        [Range(0f, 1f)] public float miniBossRoomChance = 0.3f;
        public int corpseLimitPerFloor = 300;
        public int passiveChoicesPerFloor = 3;

        [Header("Калибровать (в GDD нет)")]
        public ManaOrbs manaOrbs = new ManaOrbs();
        public int manaPerOrb = 4;
        public int merchantWeaponSlots = 2;
        public float reputationDiscountPerPurchase = 0.05f;
        public float reputationDiscountMax = 0.2f;
        public int crystalsPerFloorCleared = 5;
    }
}
