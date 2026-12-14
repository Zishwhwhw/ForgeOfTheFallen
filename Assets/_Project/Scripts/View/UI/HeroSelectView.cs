using System;
using FotF.Data;
using FotF.Utils.Localization;
using FotF.View.UI.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FotF.View.UI
{
    /// <summary>
    /// Панель выбора героя в убежище (GDD §4.3): имя, лор, HP/броня/мана полосами, стартовое оружие, рывок/навык/ульта, звёзды,
    /// листание ← →, «Выбрать» / «Открыть». Только показ и кнопки: что выбрано и что открыть — решает HubDirector.
    /// </summary>
    public sealed class HeroSelectView : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] TextMeshProUGUI heroName;
        [SerializeField] TextMeshProUGUI lore;
        [SerializeField] RectTransform hpFill, armorFill, manaFill;
        [SerializeField] TextMeshProUGUI hpValue, armorValue, manaValue;
        [SerializeField] Image weaponIcon;
        [SerializeField] TextMeshProUGUI weaponName;
        [SerializeField] TextMeshProUGUI dash, skill, ult;
        [SerializeField] TextMeshProUGUI stars;
        [SerializeField] TextMeshProUGUI hint;
        [SerializeField] Button prev, next, choose;
        [SerializeField] TextMeshProUGUI chooseLabel;
        [Tooltip("Максимумы полос: HP, броня, мана (полоса = значение / максимум)")]
        [SerializeField] Vector3 barMax = new Vector3(150f, 80f, 300f);

        public event Action Prev, Next, Choose, Back;
        public bool IsOpen => panel && panel.activeSelf;

        void Awake()
        {
            if (prev) prev.onClick.AddListener(() => Prev?.Invoke());
            if (next) next.onClick.AddListener(() => Next?.Invoke());
            if (choose) choose.onClick.AddListener(() => Choose?.Invoke());
        }

        public void Open() { if (panel) panel.SetActive(true); if (hint) hint.text = Loc.T("select.hint"); }
        public void Close() { if (panel) panel.SetActive(false); }

        public void Show(HeroDefinition h, WeaponDefinition startWeapon, bool unlocked, int starsHave, int starsMax)
        {
            if (!h) return;
            string id = h.id.Replace("hero.", "");
            heroName.text = Names.Of(h.id);
            lore.text = Loc.T($"hero.{id}.lore");
            Bar(hpFill, hpValue, h.maxHp, barMax.x);
            Bar(armorFill, armorValue, h.maxArmor, barMax.y);
            Bar(manaFill, manaValue, h.maxMana, barMax.z);
            if (weaponIcon) { weaponIcon.sprite = startWeapon ? startWeapon.sprite : null; weaponIcon.enabled = weaponIcon.sprite; weaponIcon.preserveAspect = true; }
            if (weaponName) weaponName.text = Loc.T("select.weapon", startWeapon ? Names.Of(startWeapon.id) : "—");
            dash.text = $"<color=#f77622>{Loc.T("select.dash")}</color>  {Loc.T($"hero.{id}.dash")}";
            skill.text = $"<color=#f77622>{Loc.T("select.skill")}</color>  {Loc.T($"hero.{id}.skill")}";
            ult.text = $"<color=#f77622>{Loc.T("select.ult")}</color>  {Loc.T($"hero.{id}.ult")}";
            if (stars) stars.text = Loc.T("select.stars", starsHave, starsMax);
            chooseLabel.text = unlocked ? Loc.T("select.choose") : Loc.T("select.unlock", h.unlockPrice);
        }

        static void Bar(RectTransform fill, TextMeshProUGUI value, int v, float max)
        {
            if (fill) fill.anchorMax = new Vector2(Mathf.Clamp01(v / Mathf.Max(1f, max)), 1f);
            if (value) value.text = v.ToString();
        }

        void Update()
        {
            if (!IsOpen) return;
            var k = Keyboard.current; if (k == null) return;
            if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) Prev?.Invoke();
            if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) Next?.Invoke();
            if (k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) Choose?.Invoke();
            if (k.escapeKey.wasPressedThisFrame) Back?.Invoke();
        }
    }
}
