// Заглушки editor/UI API для UiBuilder — только сигнатуры Unity 6 (UnityEditor, UnityEngine.UI, EventSystems, InputSystem.UI, TMP).
#pragma warning disable CS0067, CS1591
using System;
using UnityEngine;

namespace UnityEditor
{
    public class SerializedObject : IDisposable
    {
        public SerializedObject(UnityEngine.Object obj) { }
        public UnityEngine.Object targetObject => null;
        public SerializedProperty FindProperty(string propertyPath) => null;
        public bool ApplyModifiedProperties() => true; public bool ApplyModifiedPropertiesWithoutUndo() => true;
        public void Update() { } public void Dispose() { }
    }
    public class SerializedProperty
    {
        public UnityEngine.Object objectReferenceValue { get; set; } public string stringValue { get; set; } public int intValue { get; set; }
        public float floatValue { get; set; } public bool boolValue { get; set; } public int arraySize { get; set; }
        public SerializedProperty GetArrayElementAtIndex(int index) => null; public SerializedProperty FindPropertyRelative(string relativePropertyPath) => null;
    }
    public static class PrefabUtility
    {
        public static GameObject SaveAsPrefabAsset(GameObject instanceRoot, string assetPath) => null;
        public static UnityEngine.Object InstantiatePrefab(UnityEngine.Object assetComponentOrGameObject) => null;
        public static UnityEngine.Object InstantiatePrefab(UnityEngine.Object assetComponentOrGameObject, Transform parent) => null;
    }
    public sealed class EditorBuildSettingsScene
    {
        public EditorBuildSettingsScene(string path, bool enable) { this.path = path; enabled = enable; }
        public string path; public bool enabled;
    }
    public static class EditorBuildSettings { public static EditorBuildSettingsScene[] scenes { get; set; } = Array.Empty<EditorBuildSettingsScene>(); }
}

namespace UnityEditor.SceneManagement
{
    public enum NewSceneSetup { EmptyScene, DefaultGameObjects }
    public enum NewSceneMode { Single, Additive }
    public enum OpenSceneMode { Single, Additive, AdditiveWithoutLoading }
    public static class EditorSceneManager
    {
        public static UnityEngine.SceneManagement.Scene NewScene(NewSceneSetup setup, NewSceneMode mode) => default;
        public static bool SaveScene(UnityEngine.SceneManagement.Scene scene, string dstScenePath) => true;
        public static UnityEngine.SceneManagement.Scene OpenScene(string scenePath, OpenSceneMode mode) => default;
        public static bool MarkSceneDirty(UnityEngine.SceneManagement.Scene scene) => true;
    }
}

namespace UnityEngine
{
    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum CameraClearFlags { Skybox = 1, SolidColor = 2, Depth = 3, Nothing = 4 }
    public sealed class Canvas : Behaviour { public RenderMode renderMode { get; set; } public int sortingOrder { get; set; } }
    public class RectOffset { public RectOffset() { } public RectOffset(int left, int right, int top, int bottom) { } }
}

namespace UnityEngine.EventSystems
{
    public class UIBehaviour : MonoBehaviour { }
    public class EventSystem : UIBehaviour { public static EventSystem current { get; set; } }
    public abstract class BaseInputModule : UIBehaviour { }
}

namespace UnityEngine.InputSystem.UI
{
    public class InputSystemUIInputModule : UnityEngine.EventSystems.BaseInputModule { }
}

namespace UnityEngine.UI
{
    public class CanvasScaler : Behaviour
    {
        public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize, ConstantPhysicalSize }
        public ScaleMode uiScaleMode { get; set; } public Vector2 referenceResolution { get; set; }
    }
    public class GraphicRaycaster : Behaviour { }
    public class LayoutElement : Behaviour { public float preferredHeight { get; set; } public float preferredWidth { get; set; } public float flexibleWidth { get; set; } }
    public abstract class LayoutGroup : Behaviour { public RectOffset padding { get; set; } public TextAnchor childAlignment { get; set; } }
    public abstract class HorizontalOrVerticalLayoutGroup : LayoutGroup
    {
        public float spacing { get; set; } public bool childControlWidth { get; set; } public bool childControlHeight { get; set; }
        public bool childForceExpandWidth { get; set; } public bool childForceExpandHeight { get; set; }
    }
    public class VerticalLayoutGroup : HorizontalOrVerticalLayoutGroup { }
    public class HorizontalLayoutGroup : HorizontalOrVerticalLayoutGroup { }
    public static class DefaultControls
    {
        public struct Resources { public Sprite standard, background, inputField, knob, checkmark, dropdown, mask; }
        public static GameObject CreateSlider(Resources resources) => null;
        public static GameObject CreateToggle(Resources resources) => null;
        public static GameObject CreateButton(Resources resources) => null;
    }
}

namespace TMPro
{
    public enum TextAlignmentOptions { TopLeft = 257, Top = 258, Left = 513, Center = 514, Right = 516, Midline = 4610 }
}
