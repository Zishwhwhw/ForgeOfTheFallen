using UnityEngine;

namespace FotF.Data
{
    /// <summary>Проклятие-сделка (GDD §7.8): плюс и минус. Святилище снимает целиком.</summary>
    [CreateAssetMenu(menuName = "FotF/Data/Curse", fileName = "curse_")]
    public sealed class CurseDefinition : ScriptableObject
    {
        public string id;
        public string nameKey;
        public string displayName;
        public EffectData bonus = new EffectData();
        public EffectData penalty = new EffectData();
        public Sprite icon;
    }
}
