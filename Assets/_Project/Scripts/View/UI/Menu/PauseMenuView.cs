using System;
using FotF.View.Heroes;
using FotF.View.Run;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FotF.View.UI.Menu
{
    /// <summary>
    /// Пауза (Esc, действие Pause): Продолжить / Настройки / Покинуть забег / В главное меню. Время стоит, ввод героя заблокирован.
    /// «Покинуть забег» — как смерть: экран итогов и убежище (сейва между этажами в срезе нет, GDD §3.1). Кнопка есть только в забеге.
    /// </summary>
    public sealed class PauseMenuView : MonoBehaviour
    {
        [SerializeField] InputActionAsset controls;
        [SerializeField] GameObject panel;
        [SerializeField] Button resume, settings, abandon, toMainMenu;
        [SerializeField] SettingsPanelView settingsPanel;

        /// <summary>Задаёт RunDirector: завершить забег поражением.</summary>
        public Action Abandon { get; set; }
        /// <summary>Нельзя открыть (выбор пассивки, итоги, ритуал).</summary>
        public Func<bool> Blocked { get; set; }

        InputAction _pause;
        float _timeScaleBefore = 1f;
        public bool IsOpen => panel && panel.activeSelf;

        void Awake()
        {
            if (panel) panel.SetActive(false);
            _pause = controls ? controls.FindActionMap("Player", true).FindAction("Pause", false) : null;
            if (resume) resume.onClick.AddListener(Close);
            if (settings) settings.onClick.AddListener(OpenSettings);
            if (abandon) abandon.onClick.AddListener(() => { Close(); Abandon?.Invoke(); });
            if (toMainMenu) toMainMenu.onClick.AddListener(() => { Close(); SceneManager.LoadScene(GameSession.BootScene); });
        }

        void OnEnable() { if (_pause != null) _pause.Enable(); }

        void Update()
        {
            if (_pause == null || !_pause.WasPressedThisFrame()) return;
            if (settingsPanel && settingsPanel.Visible) { settingsPanel.Close(); return; }
            if (IsOpen) Close(); else Open();
        }

        public void Open()
        {
            if (IsOpen || (Blocked != null && Blocked())) return;
            FotF.View.Combat.HitStop.Cancel();
            _timeScaleBefore = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            FotF.View.Combat.HitStop.Paused = true;
            LockHeroes(true);
            if (abandon) abandon.gameObject.SetActive(Abandon != null);
            if (panel) panel.SetActive(true);
            if (resume) resume.Select();
        }

        public void Close()
        {
            if (!IsOpen) return;
            if (settingsPanel && settingsPanel.Visible) settingsPanel.Close();
            if (panel) panel.SetActive(false);
            FotF.View.Combat.HitStop.Paused = false;
            Time.timeScale = _timeScaleBefore;
            LockHeroes(false);
        }

        void OpenSettings()
        {
            if (!settingsPanel) return;
            if (panel) panel.SetActive(false);
            settingsPanel.Open(() => { if (panel) panel.SetActive(true); if (settings) settings.Select(); });
        }

        static void LockHeroes(bool locked)
        {
            foreach (var h in FindObjectsByType<HeroController>(FindObjectsSortMode.None)) h.InputLocked = locked;
        }

        void OnDestroy() { if (IsOpen) { FotF.View.Combat.HitStop.Paused = false; Time.timeScale = _timeScaleBefore; } }
    }
}
