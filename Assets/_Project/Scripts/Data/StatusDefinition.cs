using UnityEngine;

namespace FotF.Data
{
    /// <summary>Статус (GDD §7.3). Значения по умолчанию — калибровать (в GDD не заданы).</summary>
    [CreateAssetMenu(menuName = "FotF/Data/Status", fileName = "status_")]
    public sealed class StatusDefinition : ScriptableObject
    {
        public string id;
        public Element element;
        public float tickDamage = 4f;
        public float tickSeconds = 0.5f;
        public float durationSeconds = 3f;
        [Range(0f, 1f)] public float slowFraction = 0.3f;
        public float stunSeconds = 0.6f;
        public Stacking stacking = Stacking.RefreshTimer;
        [Min(1)] public int maxStacks = 1;
        public int freezeAtStacks;
        public float freezeSeconds = 1.5f;
        [Range(0f, 1f), Tooltip("Доля наложений, которые босс игнорирует")]
        public float bossResist;
    }
}
