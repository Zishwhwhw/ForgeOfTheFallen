using System;
using FotF.State;
using FotF.Utils.Localization;
using FotF.View.Run;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FotF.View.UI.Menu
{
    /// <summary>
    /// Настройки (settings.json): громкость музыки/звуков, язык RU/EN/PL (GDD §10.4), сила ощущений 0/1/2, тряска, цифры урона (GDD §10.2),
    /// помощь в прицеливании (GDD §5.5), полный экран. Изменения применяются сразу и пишутся на диск при закрытии.
    /// Панель общая для главного меню и паузы.
    /// </summary>
    public sealed class SettingsPanelView : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] Slider music, sfx, gameFeel;
        [SerializeField] TextMeshProUGUI gameFeelValue;
        [SerializeField] Button language;
        [SerializeField] TextMeshProUGUI languageValue;
        [SerializeField] Toggle screenShake, damageNumbers, assistAim, fullscreen;
        [SerializeField] Button back;

        Action _onClose;
        public bool Visible => panel && panel.activeSelf;

        /// <summary>Изменились настройки (громкость, сила ощущений) — подписчики применяют без перезапуска.</summary>
        public static event Action<SettingsState> Applied;

        void Awake()
        {
            if (panel) panel.SetActive(false);
            if (gameFeel) { gameFeel.minValue = 0; gameFeel.maxValue = 2; gameFeel.wholeNumbers = true; }
            if (music) music.onValueChanged.AddListener(v => Change(s => s.MusicVolume = v));
            if (sfx) sfx.onValueChanged.AddListener(v => Change(s => s.SfxVolume = v));
            if (gameFeel) gameFeel.onValueChanged.AddListener(v => Change(s => s.GameFeel = Mathf.RoundToInt(v)));
            if (screenShake) screenShake.onValueChanged.AddListener(v => Change(s => s.ScreenShake = v));
            if (damageNumbers) damageNumbers.onValueChanged.AddListener(v => Change(s => s.DamageNumbers = v));
            if (assistAim) assistAim.onValueChanged.AddListener(v => Change(s => s.AssistAim = v));
            if (fullscreen) fullscreen.onValueChanged.AddListener(v => Screen.fullScreen = v);
            if (language) language.onClick.AddListener(() => Change(s => { s.Language = Loc.Next(s.Language); Loc.SetLanguage(s.Language); }));
            if (back) back.onClick.AddListener(Close);
        }

        public void Open(Action onClose)
        {
            _onClose = onClose;
            var s = GameSession.Settings;
            if (music) music.SetValueWithoutNotify(s.MusicVolume);
            if (sfx) sfx.SetValueWithoutNotify(s.SfxVolume);
            if (gameFeel) gameFeel.SetValueWithoutNotify(s.GameFeel);
            if (screenShake) screenShake.SetIsOnWithoutNotify(s.ScreenShake);
            if (damageNumbers) damageNumbers.SetIsOnWithoutNotify(s.DamageNumbers);
            if (assistAim) assistAim.SetIsOnWithoutNotify(s.AssistAim);
            if (fullscreen) fullscreen.SetIsOnWithoutNotify(Screen.fullScreen);
            Labels(s);
            if (panel) panel.SetActive(true);
            if (back) back.Select();
        }

        public void Close()
        {
            if (!Visible) return;
            GameSession.SaveSettings();
            if (panel) panel.SetActive(false);
            var cb = _onClose; _onClose = null;
            cb?.Invoke();
        }

        void Change(Action<SettingsState> edit)
        {
            var s = GameSession.Settings;
            edit(s);
            Labels(s);
            Applied?.Invoke(s);
        }

        void Labels(SettingsState s)
        {
            if (gameFeelValue) gameFeelValue.text = Loc.T("settings.gamefeel." + Mathf.Clamp(s.GameFeel, 0, 2));
            if (languageValue) languageValue.text = Loc.T("lang." + s.Language);
        }
    }
}
