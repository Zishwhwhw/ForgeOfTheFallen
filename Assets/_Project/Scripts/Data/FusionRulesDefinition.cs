using UnityEngine;

namespace FotF.Data
{
    /// <summary>Числа сплава (GDD §6.2). Шанс джекпота и порог −10% — из GDD; вес доминанты — калибровать.</summary>
    [CreateAssetMenu(menuName = "FotF/Data/Fusion Rules", fileName = "fusion_rules")]
    public sealed class FusionRulesDefinition : ScriptableObject
    {
        public string id = "fusion.rules";
        [Range(0.5f, 1f), Tooltip("Доля статов доминирующего родителя при доминанте A/B (калибровать)")]
        public float dominantWeight = 0.7f;
        [Range(0f, 0.1f), Tooltip("Шанс идеального сплава (GDD: 2–3%)")]
        public float jackpotChance = 0.025f;
        [Range(0f, 1f), Tooltip("Гибрид не слабее лучшего родителя минус 10% (GDD п.152)")]
        public float floorOfBestParent = 0.9f;
        [Tooltip("Длительность ритуала, с (GDD §6.4: 3–4 с, пропускаемо)")]
        public float ritualSeconds = 3.2f;
        [Tooltip("Перековка на кузнице (GDD §6.3): сколько раз и почём (цена — калибровать)")]
        public int reforgeLimit = 1;
        public int reforgePrice = 50;
        [Tooltip("Ключи реплик Франкена из темноты (GDD п.155: 15–20 реплик × RU/EN/PL); тексты — Assets/_Project/Localization. Черновые, текст — за владельцем")]
        public string[] frankenLines = { "forge.line.01", "forge.line.02", "forge.line.03" };
        [Tooltip("Реплики после идеального сплава (после «ИДЕАЛЬНЫЙ СПЛАВ!»); пусто — обычные")]
        public string[] jackpotLines = { "forge.jackpot.01", "forge.jackpot.02", "forge.jackpot.03" };
        [Tooltip("Реплики, когда пара уже есть в дневнике сплавов; пусто — обычные")]
        public string[] repeatLines = { "forge.repeat.01", "forge.repeat.02" };
    }
}
