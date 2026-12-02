using UnityEngine;

namespace FotF.Data
{
    /// <summary>Помощник из клетки (Docs/design/Клетка помощника.md): идёт с героем до конца забега.</summary>
    [CreateAssetMenu(menuName = "FotF/Data/Helper", fileName = "helper_")]
    public sealed class HelperDefinition : ScriptableObject
    {
        public string id;
        public string nameKey;
        public string displayName;

        public int maxHp = 60;
        [Tooltip("Оружие помощника (ссылка на оружие по id)")]
        public WeaponDefinition weaponId;
        [Tooltip("Урон оружия помощника × множитель")]
        public float damageMultiplier = 0.6f;

        [Header("Следование, клетки")]
        public float followMin = 2f;
        public float followMax = 4f;
        [Tooltip("Отстал дальше — телепорт к герою")]
        public float teleportDistance = 12f;
        public float attackRange = 9f;
        public float moveSpeed = 4.5f;

        [Tooltip("HP клетки, в которой сидит помощник")]
        public int cageHp = 30;
    }
}
