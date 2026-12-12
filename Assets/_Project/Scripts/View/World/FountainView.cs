using System;
using FotF.Logic.Loot;
using FotF.View.Combat;
using FotF.View.Heroes;
using TMPro;
using UnityEngine;

namespace FotF.View.World
{
    /// <summary>Фонтан (GDD §7.9): две чаши — полное лечение или +15 макс. HP. Один раз.</summary>
    public sealed class FountainView : MonoBehaviour
    {
        public ServicePointView fullHeal;
        public ServicePointView maxHp;
        [SerializeField] SpriteRenderer water;

        public void SetUsed(bool used)
        {
            if (fullHeal) fullHeal.Enabled = !used;
            if (maxHp) maxHp.Enabled = !used;
            if (water) water.color = used ? new Color(0.5f, 0.5f, 0.5f) : Color.white;
        }
    }
}
