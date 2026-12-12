using FotF.View.Heroes;
using FotF.View.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using FotF.Utils.Localization;
using FotF.View.UI.Localization;

namespace FotF.View.UI
{
    /// <summary>HUD серой коробки: HP / броня / мана, оружие, золото, подсказка E, объявления комнаты, смерть.</summary>
    public sealed class HeroHudView : MonoBehaviour
    {
        [SerializeField] HeroController hero;
        [SerializeField] RoomController room;
        [SerializeField] Image hpFill, armorFill, manaFill;
        [SerializeField] TextMeshProUGUI hpText, armorText, manaText, weaponText, dashText;
        [SerializeField] TextMeshProUGUI goldText, promptText, announceText, deathText;
        [Tooltip("Бомбы, статусы, пассивки/проклятия, этаж (необязательно)")]
        [SerializeField] TextMeshProUGUI bombsText, statusText, buildText, floorText;
        [Tooltip("Навык (F) и ульта (R): готовность / секунды (GDD §4.1)")]
        [SerializeField] TextMeshProUGUI skillText, ultimateText;
        [SerializeField] float announceSeconds = 2f;

        float _announceLeft;

        void OnEnable() { if (room) room.Announce += OnAnnounce; }
        void OnDisable() { if (room) room.Announce -= OnAnnounce; }

        /// <summary>Забег: герой появился из префаба.</summary>
        public void Bind(HeroController h) => hero = h;
        public void Announce(string text) => OnAnnounce(text);
        public void SetFloor(string text) { if (floorText) floorText.text = text; }
        public void SetBuild(string text) { if (buildText) buildText.text = text; }

        void OnAnnounce(string text)
        {
            if (!announceText) return;
            announceText.text = text; announceText.enabled = true; _announceLeft = announceSeconds;
        }

        void LateUpdate()
        {
            if (hero == null) return;
            var s = hero.State;
            Set(hpFill, hpText, s.Hp, s.MaxHp);
            Set(armorFill, armorText, s.Armor, s.MaxArmor);
            Set(manaFill, manaText, s.Mana, s.MaxMana);
            if (weaponText) { var w = s.ActiveWeapon.Instance; weaponText.text = w == null ? Loc.T("hud.hands_empty") : Loc.T("hud.weapon", s.ActiveSlot + 1, Names.Weapon(w), w.Damage, w.ManaCost, (w.IsHybrid ? Loc.T("hud.franken") : "") + (w.IsJackpot ? " ★" : "")); }
            if (dashText) dashText.text = s.DashCharges > 0 ? Loc.T("hud.dash_ready") : Loc.T("hud.dash_cd", s.DashRechargeLeft);
            if (goldText) goldText.text = Loc.T("hud.gold", s.Gold);
            if (skillText) skillText.text = s.SkillCooldownLeft > 0f ? Loc.T("hud.skill_cd", s.SkillCooldownLeft) : Loc.T("hud.skill_ready");
            if (ultimateText) ultimateText.text = s.UltimateCooldownLeft > 0f ? Loc.T("hud.ult_cd", s.UltimateCooldownLeft) : Loc.T("hud.ult_ready");
            if (bombsText) bombsText.text = Loc.T("hud.bombs", s.Bombs) + "   " + Loc.T("hud.potions", s.Potions.Count) + (s.SpareHearts > 0 ? "   ♥×" + s.SpareHearts : "");
            if (statusText) statusText.text = (s.BastionLeft > 0f ? Loc.T("status.bastion", s.BastionLeft) + " " : "") + StatusLine(s.Statuses);
            if (promptText)
            {
                var f = hero.Focus;
                string t = f != null && !s.IsDead ? f.Prompt : "";
                if (f is FotF.View.World.WeaponPickupView pick && pick.Weapon != null) t += "\n" + WeaponCard.Text(pick.Weapon, s.ActiveWeapon.Instance);
                promptText.text = t;
            }
            if (deathText) deathText.enabled = s.IsDead;
            if (announceText && _announceLeft > 0f && (_announceLeft -= Time.unscaledDeltaTime) <= 0f) announceText.enabled = false;
        }

        static string StatusLine(FotF.State.StatusSet st)
        {
            var sb = new System.Text.StringBuilder();
            if (st.BurnLeft > 0f) sb.Append(Loc.T("status.burn")).Append(' ');
            if (st.Frozen) sb.Append(Loc.T("status.frozen")).Append(' ');
            else if (st.ColdStacks > 0) sb.Append(Loc.T("status.cold", st.ColdStacks)).Append(' ');
            if (st.Shocked) sb.Append(Loc.T("status.shock")).Append(' ');
            if (st.PoisonLeft > 0f) sb.Append(Loc.T("status.poison")).Append(' ');
            return sb.ToString();
        }

        static void Set(Image fill, TextMeshProUGUI text, int value, int max)
        {
            if (fill) fill.fillAmount = max > 0 ? value / (float)max : 0f;
            if (text) text.text = $"{value}/{max}";
        }
    }
}

