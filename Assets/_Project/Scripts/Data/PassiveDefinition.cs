using UnityEngine;

namespace FotF.Data
{
    /// <summary>Пассивка (GDD §7.2): только эффекты, меняющие игру; без плоских +статов.</summary>
    [CreateAssetMenu(menuName = "FotF/Data/Passive", fileName = "passive_")]
    public sealed class PassiveDefinition : ScriptableObject
    {
        public string id;
        public string nameKey;
        public string displayName;
        [Tooltip("Код эффекта: ExtraDashCharge, BulletRicochet, IronVow… (см. ModifierService)")]
        public string effect;
        public NamedValue[] values = System.Array.Empty<NamedValue>();
        [Tooltip("Пусто — обычный пул (выбор после этажа); boss — сильные пассивки после Голема (решение владельца 13.12)")]
        public string pool = "";
        public Sprite icon;
    }
}
