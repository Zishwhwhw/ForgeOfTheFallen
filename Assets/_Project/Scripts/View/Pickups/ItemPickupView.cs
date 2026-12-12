using FotF.Data;
using FotF.View.Combat;
using FotF.View.Heroes;
using UnityEngine;

namespace FotF.View.Pickups
{
    /// <summary>Расходник на полу (зелье, бомба, сердце). Числа — ConsumableDefinition (items.json).</summary>
    public sealed class ItemPickupView : PickupBase
    {
        [SerializeField] ConsumableDefinition item;
        [SerializeField] SpriteRenderer icon;

        protected override bool Magnetic => false;

        public void Init(ConsumableDefinition def)
        {
            item = def;
            if (icon && def && def.icon) icon.sprite = def.icon;
        }

        protected override void Collect(HeroController hero) => ItemUse.Apply(hero, item);
    }

    /// <summary>Применение расходника к герою (подбор, покупка у торговца).</summary>
    public static class ItemUse
    {
        public static void Apply(HeroController hero, ConsumableDefinition item)
        {
            if (item == null || hero == null) return;
            if (item.breaksSecretWalls || item.areaDamage > 0) { hero.AddBombs(1); return; }   // бомбы хранятся
            if (item.heal > 0) hero.Heal(item.heal);
            if (item.mana > 0) hero.AddMana(item.mana);
        }
    }
}
