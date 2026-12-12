using System.Collections.Generic;
using System.IO;
using FotF.Data;
using FotF.View.UI.Menu;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FotF.EditorTools.Build
{
    /// <summary>
    /// FotF → Собрать → UI: префабы ui_settings_panel, ui_pause_menu и сцена Boot (камера, EventSystem, главное меню),
    /// Build Settings: Boot, Refuge, Prologue, Run, GreyBox (те, что существуют). Серая коробка: дальше правится в Inspector.
    /// Повторный запуск пересобирает префабы и Boot целиком.
    /// </summary>
    public static class UiBuilder
    {
        public const string UiPrefabDir = "Assets/_Project/Prefabs/UI";
        public const string SceneDir = "Assets/_Project/Scenes";
        public const string SettingsPrefabPath = UiPrefabDir + "/ui_settings_panel.prefab";
        public const string PausePrefabPath = UiPrefabDir + "/ui_pause_menu.prefab";
        public const string BootScenePath = SceneDir + "/Boot.unity";
        public const string ControlsPath = "Assets/_Project/Scripts/Input/FotFControls.inputactions";
        public const string UiActionsPath = "Assets/Settings/InputSystem_Actions.inputactions";
        static readonly string[] SceneOrder = { "Boot", "Refuge", "Prologue", "Run", "GreyBox" };

        [MenuItem("FotF/Собрать/UI: меню, настройки, пауза + сцена Boot")]
        public static void BuildAll()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(FotF.EditorTools.Data.BalanceImporter.DatabasePath);
            if (!db) { Debug.LogError("[Build] нет game_database — сначала FotF → Данные → Импорт баланса"); return; }
            if (!UiKit.Font) { Debug.LogError("[Build] нет шрифта " + UiKit.FontPath); return; }
            EnsureFontFallback();
            var settings = BuildSettingsPanel();
            BuildPauseMenu(settings);
            BuildBootScene(db, settings);
            UpdateBuildSettings();
            Debug.Log("[Build] UI собран: " + SettingsPrefabPath + ", " + PausePrefabPath + ", " + BootScenePath);
        }

        /// <summary>font_ui_dynamic — фолбэк TMP по умолчанию, чтобы кириллица не превращалась в квадраты в любом TMP-тексте.</summary>
        static void EnsureFontFallback()
        {
            var tmp = TMP_Settings.instance;
            if (!tmp) return;
            var so = new SerializedObject(tmp);
            var list = so.FindProperty("m_fallbackFontAssets");
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == UiKit.Font) return;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = UiKit.Font;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(tmp);
        }

        // ---------- Настройки ----------
        static GameObject BuildSettingsPanel()
        {
            var root = UiKit.Rect("ui_settings_panel", null);
            UiKit.Stretch(root);
            var view = root.gameObject.AddComponent<SettingsPanelView>();

            var dim = UiKit.Rect("Panel", root);
            UiKit.Stretch(dim);
            dim.gameObject.AddComponent<Image>().color = UiKit.DimColor;
            var col = UiKit.Column("Box", dim, new Vector2(820, 860), UiKit.PanelColor);

            UiKit.Text("Title", col, "menu.settings", 48, TextAlignmentOptions.Center);
            var music = UiKit.Slider("Music", UiKit.LabeledRow("RowMusic", col, "settings.music"));
            var sfx = UiKit.Slider("Sfx", UiKit.LabeledRow("RowSfx", col, "settings.sfx"));

            var langRow = UiKit.LabeledRow("RowLanguage", col, "settings.language");
            var lang = UiKit.Button("Language", langRow, null, out var langValue);
            UiKit.Layout(lang.gameObject, width: 360, flexW: 1);

            var feelRow = UiKit.LabeledRow("RowGameFeel", col, "settings.gamefeel");
            var feel = UiKit.Slider("GameFeel", feelRow, 0, 2, true);
            UiKit.Layout(feel.gameObject, width: 200, flexW: 0);
            var feelValue = UiKit.Text("Value", feelRow, null, 30);
            UiKit.Layout(feelValue.gameObject, width: 200);

            var shake = UiKit.Toggle("Shake", UiKit.LabeledRow("RowShake", col, "settings.shake"));
            var numbers = UiKit.Toggle("Numbers", UiKit.LabeledRow("RowNumbers", col, "settings.numbers"));
            var assist = UiKit.Toggle("Assist", UiKit.LabeledRow("RowAssist", col, "settings.assist"));
            var full = UiKit.Toggle("Fullscreen", UiKit.LabeledRow("RowFullscreen", col, "settings.fullscreen"));
            var back = UiKit.Button("Back", col, "menu.back");

            UiKit.Set(view, "panel", dim.gameObject);
            UiKit.Set(view, "music", music);
            UiKit.Set(view, "sfx", sfx);
            UiKit.Set(view, "gameFeel", feel);
            UiKit.Set(view, "gameFeelValue", feelValue);
            UiKit.Set(view, "language", lang);
            UiKit.Set(view, "languageValue", langValue);
            UiKit.Set(view, "screenShake", shake);
            UiKit.Set(view, "damageNumbers", numbers);
            UiKit.Set(view, "assistAim", assist);
            UiKit.Set(view, "fullscreen", full);
            UiKit.Set(view, "back", back);
            dim.gameObject.SetActive(false);
            return SavePrefab(root.gameObject, SettingsPrefabPath);
        }

        // ---------- Пауза ----------
        static void BuildPauseMenu(GameObject settingsPrefab)
        {
            var root = new GameObject("ui_pause_menu", typeof(RectTransform));
            root.layer = LayerMask.NameToLayer("UI");
            AddCanvas(root, 50);
            var view = root.AddComponent<PauseMenuView>();

            var dim = UiKit.Rect("Panel", root.transform);
            UiKit.Stretch(dim);
            dim.gameObject.AddComponent<Image>().color = UiKit.DimColor;
            var col = UiKit.Column("Box", dim, new Vector2(560, 480), UiKit.PanelColor, 18);
            UiKit.Text("Title", col, "menu.paused", 52, TextAlignmentOptions.Center);
            var resume = UiKit.Button("Resume", col, "menu.continue");
            var settings = UiKit.Button("Settings", col, "menu.settings");
            var abandon = UiKit.Button("Abandon", col, "menu.abandon");
            var toMain = UiKit.Button("ToMainMenu", col, "menu.to_main");

            var panel = InstantiatePrefab(settingsPrefab, root.transform);

            UiKit.Set(view, "controls", AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath));
            UiKit.Set(view, "panel", dim.gameObject);
            UiKit.Set(view, "resume", resume);
            UiKit.Set(view, "settings", settings);
            UiKit.Set(view, "abandon", abandon);
            UiKit.Set(view, "toMainMenu", toMain);
            UiKit.Set(view, "settingsPanel", panel.GetComponent<SettingsPanelView>());
            dim.gameObject.SetActive(false);
            SavePrefab(root, PausePrefabPath);
        }

        // ---------- Boot ----------
        static void BuildBootScene(GameDatabase db, GameObject settingsPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // NewScene(Single) выгружает неиспользуемые ассеты: ссылки, загруженные до него, становятся пустыми.
            db = AssetDatabase.LoadAssetAtPath<GameDatabase>(FotF.EditorTools.Data.BalanceImporter.DatabasePath);
            settingsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SettingsPrefabPath);
            AddCamera();
            AddEventSystem();

            var canvas = new GameObject("Canvas", typeof(RectTransform));
            canvas.layer = LayerMask.NameToLayer("UI");
            AddCanvas(canvas, 0);
            var view = canvas.AddComponent<MainMenuView>();

            var menu = UiKit.Column("Menu", canvas.transform, new Vector2(620, 620), new Color(0, 0, 0, 0), 20);
            UiKit.Text("Title", menu, null, 72, TextAlignmentOptions.Center, "Forge of the Fallen");
            UiKit.Layout(menu.GetChild(0).gameObject, height: 140);
            var play = UiKit.Button("Play", menu, "menu.play", 72);
            var prologue = UiKit.Button("Prologue", menu, "menu.prologue", 72);
            var settings = UiKit.Button("Settings", menu, "menu.settings", 72);
            var quit = UiKit.Button("Quit", menu, "menu.quit", 72);

            var panel = InstantiatePrefab(settingsPrefab, canvas.transform);

            UiKit.Set(view, "database", db);
            UiKit.Set(view, "root", menu.gameObject);
            UiKit.Set(view, "play", play);
            UiKit.Set(view, "prologue", prologue);
            UiKit.Set(view, "settings", settings);
            UiKit.Set(view, "quit", quit);
            UiKit.Set(view, "settingsPanel", panel.GetComponent<SettingsPanelView>());

            Directory.CreateDirectory(SceneDir);
            EditorSceneManager.SaveScene(scene, BootScenePath);
        }

        // ---------- Общие ----------
        public static void AddCanvas(GameObject go, int sortingOrder)
        {
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
        }

        public static Camera AddCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.04f, 0.05f, 1f);
            go.transform.position = new Vector3(0, 0, -10);
            go.AddComponent<AudioListener>();
            return cam;
        }

        public static void AddEventSystem()
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
            var module = es.AddComponent<InputSystemUIInputModule>();
            // Ссылки только на сохранённый ассет: AssignDefaultActions() берёт несохранённый встроенный набор и в редакторе падает.
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(UiActionsPath);
            if (!asset) { Debug.LogError("[Build] нет " + UiActionsPath + " (карта UI для EventSystem)"); return; }
            InputActionReference Ref(string action) => InputActionReference.Create(asset.FindAction("UI/" + action, true));
            module.actionsAsset = asset;
            module.point = Ref("Point");
            module.leftClick = Ref("Click");
            module.rightClick = Ref("RightClick");
            module.middleClick = Ref("MiddleClick");
            module.scrollWheel = Ref("ScrollWheel");
            module.move = Ref("Navigate");
            module.submit = Ref("Submit");
            module.cancel = Ref("Cancel");
            module.trackedDevicePosition = Ref("TrackedDevicePosition");
            module.trackedDeviceOrientation = Ref("TrackedDeviceOrientation");
        }

        public static GameObject InstantiatePrefab(GameObject prefab, Transform parent)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (go.transform is RectTransform rt) UiKit.Stretch(rt);
            return go;
        }

        public static GameObject SavePrefab(GameObject root, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        public static void UpdateBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>();
            foreach (var name in SceneOrder)
            {
                var path = SceneDir + "/" + name + ".unity";
                if (File.Exists(path)) list.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[Build] Build Settings: " + string.Join(", ", list.ConvertAll(s => Path.GetFileNameWithoutExtension(s.path))));
        }
    }
}
