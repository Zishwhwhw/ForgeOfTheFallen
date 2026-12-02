using FotF.View.Combat;
using FotF.View.Enemies;
using FotF.View.Heroes;
using FotF.View.World;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FotF.View.DebugTools
{
    /// <summary>
    /// Дебаг режим (Docs/design/Дебаг режим.md, ✏️): F1 — вкл/выкл; F2 бессмертие, F3 следующее оружие,
    /// F4 убить врагов, F5 следующий этаж, F6 +100 золота и полные HP/броня/мана. Только редактор и development-сборка.
    /// </summary>
    public sealed class DebugModeView : MonoBehaviour
    {
        [SerializeField] HeroController hero;
        [SerializeField] FloorRunner floor;
        [Tooltip("Плашка сверху экрана")]
        [SerializeField] TextMeshProUGUI label;

        public bool Active { get; private set; }
        int _weaponIndex = -1;

        void Awake() { if (label) label.enabled = false; }

        void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.f1Key.wasPressedThisFrame) Toggle();
            if (!Active || hero == null) return;
            if (kb.f2Key.wasPressedThisFrame) { hero.GodMode = !hero.GodMode; Refresh(); }
            if (kb.f3Key.wasPressedThisFrame) NextWeapon();
            if (kb.f4Key.wasPressedThisFrame) KillAll();
            if (kb.f5Key.wasPressedThisFrame && floor) floor.DebugNextFloor();
            if (kb.f6Key.wasPressedThisFrame) { hero.AddGold(100); hero.RefillVitals(); }
#endif
        }

        public void Toggle()
        {
            Active = !Active;
            if (!Active && hero) hero.GodMode = false;
            Refresh();
        }

        public void NextWeapon()
        {
            var cat = hero.Catalog;
            if (cat == null || cat.weapons.Length == 0) return;
            _weaponIndex = (_weaponIndex + 1) % cat.weapons.Length;
            hero.SetSlot(hero.State.ActiveSlot, WeaponFactory.Create(cat.weapons[_weaponIndex]));
            Refresh();
        }

        public void KillAll()
        {
            foreach (var e in FindObjectsByType<EnemyController>(FindObjectsInactive.Exclude))
                if (!e.State.IsDead) e.TakeHit(new HitInfo(99999, false, Vector2.zero, 0f, Team.Player));
        }

        void Refresh()
        {
            if (!label) return;
            label.enabled = Active;
            if (!Active) return;
            string weapon = hero && hero.State.ActiveWeapon.Instance != null ? hero.State.ActiveWeapon.Instance.DisplayName : "—";
            label.text = $"ДЕБАГ РЕЖИМ  ·  F2 бессмертие: {(hero && hero.GodMode ? "вкл" : "выкл")}  ·  F3 оружие: {weapon}  ·  F4 убить врагов  ·  F5 след. этаж  ·  F6 +100 золота, полное HP";
        }
    }
}
