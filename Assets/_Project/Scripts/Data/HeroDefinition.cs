using System;
using UnityEngine;

namespace FotF.Data
{
    /// <summary>Описание героя (GDD §4). Цифры — для калибровки, финал в Docs/COMBAT_BALANCE.md.</summary>
    [CreateAssetMenu(menuName = "FotF/Data/Hero", fileName = "hero_")]
    public sealed class HeroDefinition : ScriptableObject
    {
        public string id;
        public string nameKey;

        [Header("Живучесть (GDD §4.1–4.2)")]
        public int maxHp = 120;
        public int maxArmor = 60;
        public int maxMana = 150;
        [Tooltip("Броня начинает восстанавливаться через N секунд без урона (GDD: 3 с)")]
        public float armorRegenDelay = 3f;
        [Tooltip("Скорость восстановления брони, ед./с (калибровать)")]
        public float armorRegenPerSecond = 30f;

        [Header("Движение (калибровать)")]
        public float moveSpeed = 5f;

        [Header("Рывок (GDD §4.1: 1 заряд, перезарядка ~1 с, i-frames)")]
        public int dashCharges = 1;
        public float dashCooldown = 1f;
        [Tooltip("Длительность рывка, с (калибровать)")]
        public float dashDuration = 0.18f;
        [Tooltip("Дальность рывка, юниты (калибровать)")]
        public float dashDistance = 3f;
        [Tooltip("Неуязвимость во время и сразу после рывка, с (калибровать)")]
        public float dashInvulnerability = 0.25f;

        [Tooltip("Рыцарь: щитовой рывок толкает врагов — сила отталкивания (калибровать)")]
        public float dashPushForce;
        [Tooltip("Маг: парение — рывок проходит сквозь врагов и их снаряды")]
        public bool dashPhases;

        [Header("Ульта (GDD §4.1: ~60 с)")]
        public float ultimateCooldown = 60f;

        [Serializable]
        public sealed class Skill
        {
            [Tooltip("Block (Рыцарь) / ChainLightning (Маг)")] public string kind = "None";
            public float cooldown = 4f;
            public float blockSeconds = 0.4f, blockArcDegrees = 120f;
            public int counterDamage = 25;
            public float counterRadius = 1.8f, counterKnockback = 8f;
            public int chainDamage = 12, chainTargets = 4;
            public float chainRange = 7f, chainJump = 3.5f;
            [Range(0f, 1f)] public float chainShockChance = 0.5f;
        }

        [Serializable]
        public sealed class Ultimate
        {
            [Tooltip("Bastion (Рыцарь) / StormSphere (Маг)")] public string kind = "None";
            public float bastionSeconds = 10f;
            [Range(0f, 1f)] public float bastionDamageTaken = 0.5f;
            public float sphereSeconds = 6f, sphereSpeed = 2.5f, sphereRadius = 3f, sphereTickSeconds = 0.5f;
            public int sphereDamage = 8, sphereTargets = 3;
            [Range(0f, 1f)] public float sphereShockChance = 0.3f;
        }

        [Header("Навык и ульта (GDD §4.2; механика — трактовка ◆, числа калибровать)")]
        public Skill skill = new Skill();
        public Ultimate ultimate = new Ultimate();

        [Header("Старт")]
        public WeaponDefinition startWeapon;
        [Tooltip("Открыт сразу (Рыцарь) или за кристаллы (Маг)")]
        public bool unlockedFromStart = true;
        [Tooltip("Цена открытия в кристаллах (калибровать)")]
        public int unlockPrice = 100;
    }
}
