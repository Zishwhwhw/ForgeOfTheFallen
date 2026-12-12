// Заглушки Input System, TextMeshPro, UnityEditor — только сигнатуры.
#pragma warning disable CS0067, CS1591
using System;
using UnityEngine;

namespace UnityEngine.InputSystem
{
    public sealed class InputActionAsset : ScriptableObject
    {
        public InputActionMap FindActionMap(string n) => null; public InputActionMap FindActionMap(string n, bool throwIfNotFound) => null;
        public void Enable() { } public void Disable() { }
    }
    public sealed class InputActionMap { public InputAction FindAction(string n) => null; public InputAction FindAction(string n, bool t) => null; public void Enable() { } public void Disable() { } }
    public sealed class InputAction
    {
        public T ReadValue<T>() where T : struct => default;
        public bool WasPressedThisFrame() => false; public bool WasReleasedThisFrame() => false; public bool IsPressed() => false;
        public void Enable() { } public void Disable() { }
    }
    public class InputDevice { }
    public sealed class Keyboard : InputDevice { public static Keyboard current => null; }
    public sealed class Mouse : InputDevice { public static Mouse current => null; }
}

namespace TMPro
{
    public class TMP_FontAsset : UnityEngine.ScriptableObject { }
    public class TMP_Text : UnityEngine.UI.Graphic { public string text { get; set; } public float fontSize { get; set; } public TextAlignmentOptions alignment { get; set; } public TMP_FontAsset font { get; set; } public void SetText(string t) { } }
    public sealed class TextMeshPro : TMP_Text { }
    public sealed class TextMeshProUGUI : TMP_Text { }
}

namespace UnityEditor
{
    public static class AssetDatabase
    {
        public static string[] FindAssets(string filter) => Array.Empty<string>();
        public static string[] FindAssets(string filter, string[] folders) => Array.Empty<string>();
        public static string GUIDToAssetPath(string guid) => ""; public static string AssetPathToGUID(string p) => "";
        public static UnityEngine.Object LoadAssetAtPath(string p, Type t) => null;
        public static T LoadAssetAtPath<T>(string p) where T : UnityEngine.Object => null;
        public static void CreateAsset(UnityEngine.Object o, string p) { }
        public static string CreateFolder(string parent, string name) => "";
        public static bool IsValidFolder(string p) => true;
        public static void SaveAssets() { } public static void Refresh() { } public static void ImportAsset(string p) { } public static void ImportAsset(string p, ImportAssetOptions o) { }
        public static string GetAssetPath(UnityEngine.Object o) => "";
        public static void SaveAssetIfDirty(UnityEngine.Object o) { }
    }
    public static class EditorUtility { public static void SetDirty(UnityEngine.Object o) { } public static bool DisplayDialog(string t, string m, string ok) => true; public static bool DisplayDialog(string t, string m, string ok, string cancel) => true; }
    public static class Selection { public static UnityEngine.Object activeObject { get; set; } public static UnityEngine.Object[] objects { get; set; } public static string[] assetGUIDs => Array.Empty<string>(); }
    [Flags] public enum ImportAssetOptions { Default = 0, ForceUpdate = 1, ForceSynchronousImport = 8 }
    public static class Undo { public static void RecordObject(UnityEngine.Object o, string n) { } }
    public static class EditorApplication { public static Action delayCall; public static bool isPlaying => false; }
    [AttributeUsage(AttributeTargets.Method)] public sealed class MenuItem : Attribute { public MenuItem(string p) { } public MenuItem(string p, bool validate) { } public MenuItem(string p, bool v, int priority) { } }
    public class AssetPostprocessor { public string assetPath => ""; public AssetImporter assetImporter => null; }
    public class AssetImporter : UnityEngine.Object { }
    public sealed class TextureImporter : AssetImporter
    {
        public TextureImporterType textureType { get; set; } public float spritePixelsPerUnit { get; set; } public FilterMode filterMode { get; set; }
        public TextureImporterCompression textureCompression { get; set; } public bool mipmapEnabled { get; set; } public bool isReadable { get; set; } public bool alphaIsTransparency { get; set; } public TextureWrapMode wrapMode { get; set; }
        public SpriteImportMode spriteImportMode { get; set; } public void SaveAndReimport() { }
        public void ReadTextureSettings(TextureImporterSettings s) { } public void SetTextureSettings(TextureImporterSettings s) { }
        public Vector2 spritePivot { get; set; } public TextureImporterPlatformSettings GetDefaultPlatformTextureSettings() => null; public void SetPlatformTextureSettings(TextureImporterPlatformSettings s) { }
    }
    public sealed class TextureImporterSettings { public int spriteAlignment; public Vector2 spritePivot; public float spritePixelsPerUnit; public bool alphaIsTransparency; }
    public sealed class TextureImporterPlatformSettings { public int maxTextureSize; public TextureImporterCompression textureCompression; }
    public enum TextureImporterType { Default, Sprite = 8 }
    public enum TextureImporterCompression { Uncompressed, Compressed }
    public enum SpriteImportMode { None, Single, Multiple }
}
