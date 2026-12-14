using System.IO;
using FotF.Logic.Save;
using FotF.State;
using UnityEngine;

namespace FotF.View.Run
{
    /// <summary>
    /// Мета-прогресс между сценами: профиль (кристаллы, открытые герои, дневник сплавов), настройки, выбранный герой.
    /// Файлы — persistentDataPath/profile.json и settings.json (Architecture §8.4); запись атомарная (SaveStore).
    /// </summary>
    public static class GameSession
    {
        // имена сцен — Architecture §3: Boot (главное меню), Refuge (убежище), Prologue, Run
        public const string BootScene = "Boot";
        public const string HubScene = "Refuge";
        public const string PrologueScene = "Prologue";
        public const string RunScene = "Run";

        static ProfileState _profile;
        static SettingsState _settings;
        static readonly SaveStore Store = new SaveStore(new DiskFiles());

        static string ProfilePath => Path.Combine(Application.persistentDataPath, "profile.json");
        static string SettingsPath => Path.Combine(Application.persistentDataPath, "settings.json");

        /// <summary>Герой следующего забега (выбирается в убежище).</summary>
        public static string SelectedHeroId { get; set; }
        /// <summary>«Играть» из меню → убежище открывается выбором героя (GDD §4.3); после забега — сразу выбранный герой.</summary>
        public static bool OpenHeroSelect { get; set; } = true;

        public static ProfileState Profile
        {
            get
            {
                if (_profile != null) return _profile;
                var r = Store.LoadProfile(ProfilePath);
                if (r.Recovered) Debug.LogWarning($"[Save] профиль восстановлен из {r.Source}: {r.Error}");
                _profile = r.Value;
                return _profile;
            }
        }

        public static SettingsState Settings
        {
            get
            {
                if (_settings != null) return _settings;
                var r = Store.LoadSettings(SettingsPath);
                if (r.Recovered) Debug.LogWarning($"[Save] настройки восстановлены из {r.Source}: {r.Error}");
                _settings = r.Value;
                return _settings;
            }
        }

        public static void SaveProfile()
        {
            try { Store.SaveProfile(ProfilePath, Profile); }
            catch (System.Exception e) { Debug.LogError("[Save] профиль не записан: " + e.Message); }
        }

        public static void SaveSettings()
        {
            try { Store.SaveSettings(SettingsPath, Settings); }
            catch (System.Exception e) { Debug.LogError("[Save] настройки не записаны: " + e.Message); }
        }
    }
}
