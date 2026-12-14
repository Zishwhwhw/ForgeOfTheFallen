using System;
using UnityEngine;

namespace FotF.Data
{
    /// <summary>Где правило может ставить предмет.</summary>
    public enum DecorPlace
    {
        /// <summary>Пол (проходимая земля) вдали от края.</summary>
        Floor,
        /// <summary>Земля у самой воды/обрыва (берег).</summary>
        Shore,
        /// <summary>Вода у берега (камыш, кувшинки).</summary>
        WaterEdge,
        /// <summary>Открытая вода дальше от берега (камни, кристаллы).</summary>
        Water,
        /// <summary>Пол рядом с якорем (anchor): костёр, палатка, алтарь.</summary>
        NearAnchor,
        /// <summary>Вдоль главных маршрутов зоны (плиты, утоптанная земля).</summary>
        Path,
        /// <summary>Пол у самой стены, стена сверху (факелы, знамёна, обломки).</summary>
        WallBase,
        /// <summary>Верхние углы комнаты (паутина).</summary>
        Corner,
    }

    /// <summary>Одно правило рассыпателя: какие префабы, где, как густо, как далеко друг от друга, кучками или ровно.</summary>
    [Serializable]
    public sealed class DecorRule
    {
        public string name;
        [Tooltip("Варианты предмета: префабы Prefabs/Decor")]
        public GameObject[] prefabs = Array.Empty<GameObject>();
        public DecorPlace place;
        [Tooltip("Для NearAnchor: имя якоря (начало имени объекта ручной композиции, напр. l3_campfire)")]
        public string anchor;
        [Tooltip("Для NearAnchor: расстояние от якоря, юниты (мин, макс)")]
        public Vector2 anchorRange = new Vector2(1.5f, 3.5f);
        [Tooltip("Штук на 100 подходящих клеток")]
        [Min(0f)] public float density = 4f;
        [Tooltip("Минимум между предметами этого правила, юниты")]
        [Min(0.1f)] public float minDistance = 1.5f;
        [Tooltip("Кучки: масштаб шума Perlin, юниты; 0 — ровно по всей площади")]
        [Min(0f)] public float clusterScale;
        [Tooltip("Кучки: порог шума 0…1 (выше — реже и плотнее кучки)")]
        [Range(0f, 1f)] public float clusterThreshold = 0.5f;
        [Tooltip("Занимает место: другие предметы не встанут ближе радиуса (половина ширины спрайта)")]
        public bool blocks = true;
        public bool randomFlip = true;
        [Tooltip("Разброс масштаба (мин, макс)")]
        public Vector2 scale = Vector2.one;
    }

    /// <summary>Набор правил декора для зоны (остров лобби, берег, комнаты подземелья). Числа правятся в Inspector.</summary>
    [CreateAssetMenu(menuName = "FotF/Decor Rule Set", fileName = "decor_new")]
    public sealed class DecorRuleSet : ScriptableObject
    {
        public int seed = 1;
        [Tooltip("Ширина свободных дорожек между ключевыми точками (спавн, портал, мостики, места героев), юниты")]
        [Min(0f)] public float pathWidth = 1.4f;
        public DecorRule[] rules = Array.Empty<DecorRule>();
    }
}
