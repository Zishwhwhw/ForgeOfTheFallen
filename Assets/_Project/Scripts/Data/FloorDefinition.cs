using System;
using UnityEngine;

namespace FotF.Data
{
    /// <summary>Этаж Замка (floors.json, GDD §8): размер, шансы спец-комнат, пулы врагов. Поля «калибровать» — черновик.</summary>
    [CreateAssetMenu(menuName = "FotF/Data/Floor", fileName = "floor_")]
    public sealed class FloorDefinition : ScriptableObject
    {
        [Serializable] public sealed class RarityWeights { public float Common = 0.6f, Rare = 0.3f, Epic = 0.1f; }

        public string id;
        [Range(0, 3)] public int index;
        public int combatRoomsMin = 5, combatRoomsMax = 7;
        public int wavesMin = 2, wavesMax = 3;
        [Tooltip("Бюджет волны — сумма HP врагов (калибровать)")]
        public int waveHpBudgetMin = 60, waveHpBudgetMax = 100;
        [Range(0f, 1f)] public float forgeChance = 0.4f;
        [Range(0f, 1f)] public float merchantChance = 0.5f;
        [Range(0f, 1f)] public float miniBossChance;
        [Range(0f, 1f)] public float eliteRoomChance = 0.5f;
        [Range(0f, 1f)] public float treasureChance = 0.3f;
        [Range(0f, 1f)] public float fountainChance = 0.15f;
        [Range(0f, 1f)] public float shrineChance = 0.25f;
        [Range(0f, 1f)] public float secretChance = 0.5f;
        [Range(0f, 1f)] public float helperCageChance = 0.15f;
        [Range(0f, 1f)] public float landmarkChance = 0.1f;
        [Range(0f, 1f)] public float roomModifierChance = 0.125f;
        [Range(0f, 1f)] public float mimicChestChance = 0.05f;
        [Tooltip("Пауза между волнами, с (калибровать)")] public float delayBetweenWaves = 1f;
        public EnemyDefinition[] enemyPool = Array.Empty<EnemyDefinition>();
        public EnemyDefinition[] elitePool = Array.Empty<EnemyDefinition>();
        public EnemyDefinition miniBoss;
        public RarityWeights weaponRarityWeights = new RarityWeights();
    }
}
