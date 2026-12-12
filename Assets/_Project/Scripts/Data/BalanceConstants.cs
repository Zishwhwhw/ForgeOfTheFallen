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
        [Serializable] public sealed class Healing
        {
            public float afterBossFraction = 0.5f; public int fountainMaxHpBonus = 15;
            [Tooltip("Зелий в запасе (H — выпить), решение владельца 13.12")] public int potionStockMax = 3;
        }
        [Serializable] public sealed class Contact
        {
            [Tooltip("Урон от касания любого врага (решение владельца 13.12; калибровать)")] public int damage = 5;
            public float cooldownSeconds = 0.5f;
        }
        [Serializable] public sealed class Merchant
        {
            [Tooltip("Торговец враждебен с N-го удара; удары в пределах grace — один удар")] public int hitsToAnger = 3;
            public float hitGraceSeconds = 0.4f;
        }
        [Serializable] public sealed class Landmark
        {
            [Tooltip("Тронный зал: редкость оружия за испытание (Common/Rare/Epic)")] public string rewardRarity = "Rare";
        }
        [Serializable] public sealed class ManaOrbs { public int normalMin = 1, normalMax = 2, elite = 4, miniBoss = 8; }
        [Serializable] public sealed class SpareHeart
        {
            [Tooltip("Шанс «Запасного сердца» в товарах торговца (GDD §3.1; калибровать)")] [Range(0f, 1f)] public float merchantChance = 0.15f;
            [Tooltip("Шанс с босса (калибровать)")] [Range(0f, 1f)] public float bossChance = 0.25f;
        }
        [Serializable] public sealed class RoomModifiers
        {
            [Tooltip("«Пол — лава» (GDD §8.1): сколько горит, с")] public float lavaSeconds = 10f;
            [Tooltip("Телеграф до лавы, с (калибровать)")] public float lavaTelegraphSeconds = 1.5f;
            [Tooltip("Урон лавы за тик (калибровать)")] public int lavaDamage = 6;
            public float lavaTickSeconds = 0.5f;
            [Tooltip("«Низкая гравитация пуль» (решение владельца 13.12): скорость и время жизни всех снарядов в комнате")]
            public float lowGravitySpeed = 0.6f, lowGravityLifetime = 1.6f;
        }
        [Serializable] public sealed class Helper
        {
            [Tooltip("Спутник из клетки помощника (решение владельца 13.12): стреляет рядом с героем до конца этажа (калибровать)")]
            public int damage = 6;
            public float attacksPerSecond = 2f, range = 7f, projectileSpeed = 12f, followDistance = 1.5f, moveSpeed = 5.5f;
        }
        [Serializable] public sealed class Environment
        {
            [Tooltip("HP разрушаемого укрытия/бочки (GDD §8.4; калибровать)")] public int coverHp = 40;
            [Tooltip("Шипы-ловушка: урон, телеграф, активны, пауза, с (калибровать)")] public int spikeDamage = 12;
            public float spikeTelegraphSeconds = 0.6f, spikeActiveSeconds = 0.8f, spikeIdleSeconds = 2.0f;
            [Tooltip("Обломки исчезают через, с (GDD §10.2: пару секунд)")] public float debrisSeconds = 2f;
        }

        public string id;
        [Range(0f, 1f)] public float critChance = 0.05f;
        public float critMultiplier = 2f;
        public WeaponPrices weaponPrice = new WeaponPrices();
        [Range(0f, 1f)] public float weaponSellbackFraction = 0.5f;
        public Gold gold = new Gold();
        public ChestLoot chestLoot = new ChestLoot();
        public Healing healing = new Healing();
        public Contact contact = new Contact();
        public Merchant merchant = new Merchant();
        public Landmark landmark = new Landmark();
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
        public SpareHeart spareHeart = new SpareHeart();
        public RoomModifiers roomModifiers = new RoomModifiers();
        public Helper helper = new Helper();
        public Environment environment = new Environment();
    }
}
