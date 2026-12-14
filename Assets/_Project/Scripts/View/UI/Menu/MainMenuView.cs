using FotF.Data;
using FotF.View.Run;
using FotF.View.UI.Localization;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FotF.View.UI.Menu
{
    /// <summary>
    /// Главное меню (сцена Boot): Играть / Пролог / Настройки / Выход.
    /// «Играть» ведёт в пролог, пока он не пройден (GDD §2.5: минуты 0–5 — пролог, потом убежище), иначе — в убежище.
    /// </summary>
    public sealed class MainMenuView : MonoBehaviour
    {
        [Tooltip("База с таблицами текстов (GameDatabase.localization)")]
        [SerializeField] GameDatabase database;
        [SerializeField] GameObject root;
        [SerializeField] Button play, prologue, settings, quit;
        [SerializeField] SettingsPanelView settingsPanel;

        void Start()
        {
            LocTables.Ensure(database);
            Time.timeScale = 1f;
            if (play) play.onClick.AddListener(Play);
            if (prologue)
            {
                prologue.onClick.AddListener(() => SceneManager.LoadScene(GameSession.PrologueScene));
                prologue.gameObject.SetActive(GameSession.Profile.PrologueDone);   // до первого прохождения пролог — это «Играть»
            }
            if (settings) settings.onClick.AddListener(OpenSettings);
            if (quit) quit.onClick.AddListener(Application.Quit);
            if (play) play.Select();
        }

        void Play() { GameSession.OpenHeroSelect = true; SceneManager.LoadScene(GameSession.Profile.PrologueDone ? GameSession.HubScene : GameSession.PrologueScene); }

        void OpenSettings()
        {
            if (!settingsPanel) return;
            if (root) root.SetActive(false);
            settingsPanel.Open(() => { if (root) root.SetActive(true); if (settings) settings.Select(); });
        }
    }
}
