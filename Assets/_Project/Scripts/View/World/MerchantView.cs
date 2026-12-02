using System.Collections.Generic;
using FotF.Data;
using FotF.Logic.Economy;
using FotF.View.Combat;
using FotF.View.Enemies;
using FotF.View.Heroes;
using UnityEngine;

namespace FotF.View.World
{
    /// <summary>
    /// Торговец (Docs/design/Торговец.md, GDD §7.10): прилавок с оружием и расходниками, скупка оружия за 50%,
    /// скидка за покупки в забеге. Ударить торговца — он зовёт Капитана стражи, после боя товары даром.
    /// </summary>
    public sealed class MerchantView : MonoBehaviour, IInteractable, IDamageable
    {
        [SerializeField] ShopSlotView[] slots = System.Array.Empty<ShopSlotView>();
        [SerializeField] SpriteRenderer body;
        [SerializeField] WeaponPickupView weaponDropPrefab;
        [Tooltip("Мини-босс, которого зовёт торговец")]
        [SerializeField] EnemyController guardPrefab;

        FloorRunner _floor;
        BalanceConstants _c;
        bool _angry, _fled;
        EnemyController _guard;

        public bool Free { get; private set; }
        public Team Team => Team.Enemy;
        public bool CanInteract => !_angry && !_fled;
        public Vector3 Position => transform.position;

        public string Prompt
        {
            get
            {
                var hero = FindAnyObjectByType<HeroController>();
                var w = hero ? hero.State.ActiveWeapon.Instance : null;
                return w == null ? "Торговец: оружие и зелья" : $"E — продать {w.DisplayName} за {SellPrice(w)} золота";
            }
        }

        void Start()
        {
            _floor = FindAnyObjectByType<FloorRunner>();
            _c = _floor ? _floor.Constants : null;
            Restock();
        }

        void Restock()
        {
            var weaponPool = new List<WeaponDefinition>();
            if (_floor && _floor.Catalog)
                foreach (var w in _floor.Catalog.weapons)
                    if (w && FotF.Logic.Loot.ChestLoot.InChestPool(w.rarity)) weaponPool.Add(w);
            var items = _floor ? _floor.ShopItems() : new List<ConsumableDefinition>();
            int weapons = _c ? _c.merchant.Int("weaponSlots", 2) : 2;
            int k = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i]) continue;
                if (k < weapons && weaponPool.Count > 0) { var w = weaponPool[Random.Range(0, weaponPool.Count)]; weaponPool.Remove(w); slots[i].Stock(this, w, null); k++; }
                else if (items.Count > 0) slots[i].Stock(this, null, items[Random.Range(0, items.Count)]);
                else slots[i].Stock(this, null, null);
            }
        }

        int BasePrice(ShopSlotView s)
        {
            if (s.Weapon) return WeaponPrice(s.Weapon.rarity);
            return s.Item ? Mathf.Max(1, s.Item.price) : 0;
        }

        int WeaponPrice(Rarity r)
        {
            var p = _c ? _c.weaponPrice : new ValueMap();
            return ShopRules.WeaponPrice(r, p.Int("Common", 60), p.Int("Rare", 120), p.Int("Epic", 220));
        }

        public int PriceOf(ShopSlotView s)
        {
            var hero = FindAnyObjectByType<HeroController>();
            if (Free || hero == null) return 0;
            var m = _c ? _c.merchant : new ValueMap();
            return ShopRules.BuyPrice(BasePrice(s), hero.State.ShopPurchases, m.Number("discountPerPurchase", 0.1f), m.Number("maxDiscount", 0.3f),
                FotF.Logic.Passives.PassiveRules.PriceMultiplier(hero.State));
        }

        int SellPrice(FotF.State.WeaponInstance w) =>
            ShopRules.SellPrice(WeaponPrice(w.IsHybrid ? Rarity.Franken : w.Rarity), _c ? _c.weaponSellbackFraction : 0.5f);

        public bool TryPay(HeroController hero, ShopSlotView s)
        {
            int price = PriceOf(s);
            if (hero.State.Gold < price)
            {
                Announce($"Не хватает {price - hero.State.Gold} золота");
                return false;
            }
            hero.State.Gold -= price;
            if (!Free) hero.State.ShopPurchases++;
            foreach (var slot in slots) if (slot) slot.Refresh();
            return true;
        }

        public void DropWeapon(FotF.State.WeaponInstance w, Vector3 at)
        {
            if (weaponDropPrefab) Instantiate(weaponDropPrefab, at, Quaternion.identity, transform.parent).Init(w);
        }

        /// <summary>Продать активное оружие.</summary>
        public void Interact(HeroController hero)
        {
            if (!CanInteract) return;
            var w = hero.State.ActiveWeapon.Instance;
            if (w == null) return;
            int price = SellPrice(w);
            hero.TakeActiveWeapon();
            hero.State.Gold += price;                                   // скупка — без бонуса Жадности
            Announce($"Продано за {price} золота");
        }

        /// <summary>Нападение: торговец убегает и зовёт Капитана; после победы товары даром.</summary>
        public void TakeHit(in HitInfo hit)
        {
            if (hit.Source != Team.Player || _angry) return;
            _angry = true;
            Announce("Стража! Капитан, сюда!");
            if (guardPrefab)
            {
                _guard = Instantiate(guardPrefab, transform.position + Vector3.right * 2f, Quaternion.identity, transform.parent);
                _guard.SetTarget(FindAnyObjectByType<HeroController>());
                _guard.Died += _ => { Free = true; Announce("Товары торговца — даром"); foreach (var s in slots) if (s) s.Refresh(); };
            }
            else Free = true;
            _fled = true;
            if (body) body.enabled = false;
            foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
        }

        void Announce(string text)
        {
            var hud = FindAnyObjectByType<UI.HeroHudView>();
            if (hud) hud.ShowAnnouncement(text);
        }
    }
}
