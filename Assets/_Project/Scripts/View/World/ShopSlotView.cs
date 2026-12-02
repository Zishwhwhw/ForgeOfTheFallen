using FotF.Data;
using FotF.View.Combat;
using FotF.View.Heroes;
using TMPro;
using UnityEngine;

namespace FotF.View.World
{
    /// <summary>Товар на прилавке торговца: оружие или расходник с ценой. E — купить (Docs/design/Торговец.md).</summary>
    public sealed class ShopSlotView : MonoBehaviour, IInteractable
    {
        [SerializeField] SpriteRenderer icon;
        [SerializeField] TextMeshPro priceLabel;

        MerchantView _merchant;
        WeaponDefinition _weapon;
        ConsumableDefinition _item;
        bool _sold;

        public bool IsEmpty => _sold || (_weapon == null && _item == null);
        public bool CanInteract => !IsEmpty;
        public string Prompt => IsEmpty ? "" : $"E — купить: {Name} за {Price} золота";
        public Vector3 Position => transform.position;
        string Name => _weapon ? (_weapon.displayName ?? _weapon.id) : _item ? _item.id : "";
        public int Price => _merchant ? _merchant.PriceOf(this) : 0;
        public WeaponDefinition Weapon => _weapon;
        public ConsumableDefinition Item => _item;

        public void Stock(MerchantView merchant, WeaponDefinition weapon, ConsumableDefinition item)
        {
            _merchant = merchant; _weapon = weapon; _item = item; _sold = false;
            if (icon) { icon.sprite = weapon ? weapon.sprite : item ? item.icon : null; icon.enabled = icon.sprite != null; }
            Refresh();
        }

        public void Refresh()
        {
            if (priceLabel) priceLabel.text = IsEmpty ? "" : _merchant && _merchant.Free ? "даром" : Price.ToString();
        }

        public void Interact(HeroController hero)
        {
            if (IsEmpty || _merchant == null) return;
            if (!_merchant.TryPay(hero, this)) return;
            _sold = true;
            if (_weapon)
            {
                var dropped = hero.PickUp(WeaponFactory.Create(_weapon));
                if (dropped != null) _merchant.DropWeapon(dropped, transform.position + Vector3.down * 0.8f);
            }
            else if (_item)
            {
                if (_item.id == "item.bomb") hero.State.Bombs++;
                else { hero.HealFromPotion(_item.heal); FotF.Logic.Combat.Vitals.AddMana(hero.State, _item.mana); }
            }
            if (icon) icon.enabled = false;
            Refresh();
        }
    }
}
