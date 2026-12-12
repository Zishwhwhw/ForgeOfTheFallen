using UnityEngine;

namespace FotF.Data
{
    /// <summary>Расходник (GDD §7.9): зелья, бомба, сердце из сундука.</summary>
    [CreateAssetMenu(menuName = "FotF/Data/Consumable", fileName = "item_")]
    public sealed class ConsumableDefinition : ScriptableObject
    {
        public string id;
        public string nameKey;
        public int heal;
        public int mana;
        public int price;
        public int areaDamage;
        public bool breaksSecretWalls;
        [Tooltip("Радиус взрыва бомбы, юниты (калибровать)")] public float areaRadius = 2f;
        [Tooltip("Запасное сердце (GDD §3.1): доля макс. HP после воскрешения (калибровать)")] [Range(0f, 1f)] public float reviveHpFraction = 0.5f;
        public Sprite icon;
    }
}
