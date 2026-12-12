using System;
using UnityEngine;

namespace FotF.Data
{
    /// <summary>Босс (GDD §7.7). Фазы по порогу HP, атаки по id (fist_slam, shockwave, helmet_throw, shield_ram, stomp, bullet_ring, core_dash).</summary>
    [CreateAssetMenu(menuName = "FotF/Data/Boss", fileName = "boss_")]
    public sealed class BossDefinition : ScriptableObject
    {
        [Serializable]
        public sealed class Attack
        {
            public string id;
            public int damage;
            [Tooltip("Замах, с (калибровать; кулак — 1.0 по GDD)")]
            public float windupSeconds = 0.8f;
            public AttackShape shape;
            public int count = 1;
        }

        [Serializable]
        public sealed class Minions
        {
            public int count;
            public int maxHp;
        }

        [Serializable]
        public sealed class Phase
        {
            public float untilHpFraction;
            public Minions minions = new Minions();
            public Attack[] attacks = Array.Empty<Attack>();
        }

        [Serializable]
        public sealed class Reward
        {
            [Range(0f, 1f)] public float healFraction = 0.5f;
            public int passiveChoices = 3;
            [Range(0f, 1f), Tooltip("Шанс «Кулака Голема» (калибровать)")]
            public float fistDropChance = 0.25f;
            [Tooltip("Кристаллы за победу (калибровать)")]
            public int crystals = 30;
        }

        public string id;
        public string nameKey;
        public int maxHp = 1500;
        [Range(0f, 1f)] public float rageAtHpFraction = 0.15f;
        public float rageSpeedMultiplier = 1.25f;
        public Phase[] phases = Array.Empty<Phase>();
        public Reward reward = new Reward();
    }
}
