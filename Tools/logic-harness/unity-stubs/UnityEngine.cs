// Заглушки UnityEngine (Unity 6) — только сигнатуры для проверки компиляции. Не для рантайма.
#pragma warning disable CS0626, CS0067, CS0414, CS0649, CS1591
using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine
{
    public class Object
    {
        public string name { get; set; }
        public EntityId GetEntityId() => default;
        public static implicit operator bool(Object o) => !ReferenceEquals(o, null);
        public static T Instantiate<T>(T original) where T : Object => original;
        public static T Instantiate<T>(T original, Vector3 position, Quaternion rotation) where T : Object => original;
        public static T Instantiate<T>(T original, Vector3 position, Quaternion rotation, Transform parent) where T : Object => original;
        public static T Instantiate<T>(T original, Transform parent) where T : Object => original;
        public static void Destroy(Object obj) { }
        public static void Destroy(Object obj, float t) { }
        public static void DestroyImmediate(Object obj) { }
        public static void DontDestroyOnLoad(Object target) { }
        public static T FindFirstObjectByType<T>() where T : Object => null;
        public static T FindAnyObjectByType<T>() where T : Object => null;
        public static T[] FindObjectsByType<T>() where T : Object => null;
        public static T[] FindObjectsByType<T>(FindObjectsSortMode mode) where T : Object => null;
        public HideFlags hideFlags { get; set; }
    }
    public struct EntityId : IEquatable<EntityId> { public bool Equals(EntityId other) => true; public override int GetHashCode() => 0; }
    public enum FindObjectsSortMode { None, InstanceID }
    [Flags] public enum HideFlags { None = 0, DontSave = 52 }

    public class ScriptableObject : Object { public static ScriptableObject CreateInstance(Type t) => null; public static T CreateInstance<T>() where T : ScriptableObject => null; }
    public class TextAsset : Object { public string text => null; public byte[] bytes => null; }

    public class Component : Object
    {
        public Transform transform => null;
        public GameObject gameObject => null;
        public string tag { get; set; }
        public T GetComponent<T>() => default;
        public Component GetComponent(Type t) => null;
        public T GetComponentInParent<T>() => default;
        public T GetComponentInChildren<T>() => default;
        public T GetComponentInChildren<T>(bool includeInactive) => default;
        public T[] GetComponentsInChildren<T>() => null;
        public T[] GetComponentsInChildren<T>(bool includeInactive) => null;
        public bool TryGetComponent<T>(out T component) { component = default; return false; }
        public bool CompareTag(string tag) => false;
    }
    public class Behaviour : Component { public bool enabled { get; set; } public bool isActiveAndEnabled => true; }
    public class MonoBehaviour : Behaviour
    {
        public Coroutine StartCoroutine(IEnumerator routine) => null;
        public void StopCoroutine(Coroutine routine) { }
        public void StopAllCoroutines() { }
        public void Invoke(string methodName, float time) { }
        public void CancelInvoke(string methodName) { }
        public void CancelInvoke() { }
        public bool IsInvoking(string methodName) => false;
    }
    public sealed class Coroutine { }
    public class YieldInstruction { }
    public sealed class WaitForSeconds : YieldInstruction { public WaitForSeconds(float s) { } }
    public sealed class WaitForSecondsRealtime : CustomYieldInstruction { public WaitForSecondsRealtime(float s) { } public override bool keepWaiting => false; }
    public abstract class CustomYieldInstruction : IEnumerator { public abstract bool keepWaiting { get; } public object Current => null; public bool MoveNext() => keepWaiting; public void Reset() { } }
    public sealed class WaitForEndOfFrame : YieldInstruction { }
    public sealed class WaitForFixedUpdate : YieldInstruction { }

    public sealed class GameObject : Object
    {
        public GameObject() { } public GameObject(string name) { } public GameObject(string name, params Type[] components) { }
        public Transform transform => null;
        public int layer { get; set; }
        public bool activeSelf => true; public bool activeInHierarchy => true;
        public void SetActive(bool value) { }
        public string tag { get; set; }
        public T[] GetComponentsInChildren<T>() => Array.Empty<T>(); public T[] GetComponentsInChildren<T>(bool includeInactive) => Array.Empty<T>();
        public SceneManagement.Scene scene => default;
        public T GetComponent<T>() => default;
        public T AddComponent<T>() where T : Component => null;
        public T GetComponentInParent<T>() => default;
        public T GetComponentInChildren<T>() => default;
        public bool TryGetComponent<T>(out T component) { component = default; return false; }
    }

    public class Transform : Component, IEnumerable
    {
        public Vector3 position { get; set; }
        public Vector3 localPosition { get; set; }
        public Quaternion rotation { get; set; }
        public Quaternion localRotation { get; set; }
        public Vector3 localScale { get; set; }
        public Vector3 lossyScale => default;
        public Vector3 eulerAngles { get; set; }
        public Vector3 localEulerAngles { get; set; }
        public Vector3 right { get; set; }
        public Vector3 up { get; set; }
        public Vector3 forward { get; set; }
        public Transform parent { get; set; }
        public int childCount => 0;
        public Transform GetChild(int i) => null;
        public void SetParent(Transform p) { } public void SetParent(Transform p, bool worldPositionStays) { }
        public void SetPositionAndRotation(Vector3 p, Quaternion r) { }
        public Vector3 TransformPoint(Vector3 p) => p; public Vector3 InverseTransformPoint(Vector3 p) => p;
        public Transform Find(string n) => null;
        public void SetAsLastSibling() { }
        public IEnumerator GetEnumerator() { yield break; }
    }
    public sealed class RectTransform : Transform { public Vector2 anchoredPosition { get; set; } public Vector2 sizeDelta { get; set; } public Vector2 anchorMin { get; set; } public Vector2 anchorMax { get; set; } public Vector2 pivot { get; set; } public Vector2 offsetMin { get; set; } public Vector2 offsetMax { get; set; } }

    public struct Vector2 : IEquatable<Vector2>
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => default; public static Vector2 one => new Vector2(1, 1);
        public static Vector2 up => new Vector2(0, 1); public static Vector2 down => new Vector2(0, -1);
        public static Vector2 left => new Vector2(-1, 0); public static Vector2 right => new Vector2(1, 0);
        public float magnitude => 0f; public float sqrMagnitude => 0f; public Vector2 normalized => this;
        public void Normalize() { }
        public static float Distance(Vector2 a, Vector2 b) => 0f;
        public static float Dot(Vector2 a, Vector2 b) => 0f;
        public static float Angle(Vector2 a, Vector2 b) => 0f;
        public static float SignedAngle(Vector2 a, Vector2 b) => 0f;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a;
        public static Vector2 MoveTowards(Vector2 a, Vector2 b, float d) => a;
        public static Vector2 ClampMagnitude(Vector2 v, float m) => v;
        public static Vector2 Perpendicular(Vector2 v) => v;
        public static Vector2 Reflect(Vector2 d, Vector2 n) => d;
        public static Vector2 operator +(Vector2 a, Vector2 b) => a; public static Vector2 operator -(Vector2 a, Vector2 b) => a;
        public static Vector2 operator -(Vector2 a) => a; public static Vector2 operator *(Vector2 a, float d) => a;
        public static Vector2 operator *(float d, Vector2 a) => a; public static Vector2 operator /(Vector2 a, float d) => a;
        public static bool operator ==(Vector2 a, Vector2 b) => true; public static bool operator !=(Vector2 a, Vector2 b) => false;
        public static implicit operator Vector3(Vector2 v) => default; public static implicit operator Vector2(Vector3 v) => default;
        public bool Equals(Vector2 o) => true; public override bool Equals(object o) => true; public override int GetHashCode() => 0;
    }
    public struct Vector2Int { public int x, y; public Vector2Int(int x, int y) { this.x = x; this.y = y; } public static Vector2Int zero => default; }
    public struct Vector3 : IEquatable<Vector3>
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public Vector3(float x, float y) { this.x = x; this.y = y; z = 0; }
        public static Vector3 zero => default; public static Vector3 one => default; public static Vector3 up => default;
        public static Vector3 down => default; public static Vector3 right => default; public static Vector3 left => default; public static Vector3 forward => default;
        public float magnitude => 0f; public float sqrMagnitude => 0f; public Vector3 normalized => this;
        public static float Distance(Vector3 a, Vector3 b) => 0f;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a;
        public static Vector3 MoveTowards(Vector3 a, Vector3 b, float d) => a;
        public static Vector3 Scale(Vector3 a, Vector3 b) => a;
        public static Vector3 SmoothDamp(Vector3 c, Vector3 t, ref Vector3 v, float s) => c;
        public static Vector3 SmoothDamp(Vector3 c, Vector3 t, ref Vector3 v, float s, float max, float dt) => c;
        public static Vector3 operator +(Vector3 a, Vector3 b) => a; public static Vector3 operator -(Vector3 a, Vector3 b) => a;
        public static Vector3 operator -(Vector3 a) => a; public static Vector3 operator *(Vector3 a, float d) => a;
        public static Vector3 operator *(float d, Vector3 a) => a; public static Vector3 operator /(Vector3 a, float d) => a;
        public static bool operator ==(Vector3 a, Vector3 b) => true; public static bool operator !=(Vector3 a, Vector3 b) => false;
        public bool Equals(Vector3 o) => true; public override bool Equals(object o) => true; public override int GetHashCode() => 0;
    }
    public struct Quaternion
    {
        public static Quaternion identity => default;
        public static Quaternion Euler(float x, float y, float z) => default;
        public static Quaternion AngleAxis(float a, Vector3 axis) => default;
        public static Quaternion operator *(Quaternion a, Quaternion b) => a;
        public static Vector3 operator *(Quaternion q, Vector3 v) => v;
        public Vector3 eulerAngles => default;
    }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; a = 1; }
        public static Color operator +(Color a, Color b) => new Color(a.r + b.r, a.g + b.g, a.b + b.b, a.a + b.a); public static Color operator -(Color a, Color b) => new Color(a.r - b.r, a.g - b.g, a.b - b.b, a.a - b.a);
        public static Color white => default; public static Color black => default; public static Color red => default;
        public static Color clear => default; public static Color yellow => default; public static Color gray => default; public static Color green => default; public static Color cyan => default;
        public static Color Lerp(Color a, Color b, float t) => a;
        public static Color operator *(Color a, float b) => a; public static Color operator *(Color a, Color b) => a;
        public static implicit operator Color(Color32 c) => default;
    }
    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } public static implicit operator Color32(Color c) => default; }
    public struct Bounds { public Vector3 center => default; public Vector3 size => default; public Vector3 extents => default; public Vector3 ClosestPoint(Vector3 p) => p; }
    public struct Rect { public float x, y, width, height; public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; } }

    public static class Mathf
    {
        public const float PI = 3.14159265f, Rad2Deg = 57.29578f, Deg2Rad = 0.01745329f, Infinity = float.PositiveInfinity, Epsilon = 1.401298E-45f;
        public static float Sin(float f) => 0; public static float Cos(float f) => 0; public static float Atan2(float y, float x) => 0;
        public static float Sqrt(float f) => 0; public static float Abs(float f) => 0; public static int Abs(int v) => 0;
        public static float Min(float a, float b) => a; public static float Max(float a, float b) => a; public static int Min(int a, int b) => a; public static int Max(int a, int b) => a;
        public static float Max(params float[] v) => 0;
        public static float Clamp(float v, float a, float b) => v; public static int Clamp(int v, int a, int b) => v; public static float Clamp01(float v) => v;
        public static float Lerp(float a, float b, float t) => a; public static float LerpUnclamped(float a, float b, float t) => a; public static float InverseLerp(float a, float b, float v) => 0;
        public static float MoveTowards(float c, float t, float d) => c; public static float MoveTowardsAngle(float c, float t, float d) => c;
        public static float PingPong(float t, float l) => 0; public static float Repeat(float t, float l) => 0;
        public static float SmoothStep(float a, float b, float t) => 0; public static float DeltaAngle(float a, float b) => 0;
        public static int RoundToInt(float f) => 0; public static int FloorToInt(float f) => 0; public static int CeilToInt(float f) => 0;
        public static float Round(float f) => 0; public static float Floor(float f) => 0; public static float Sign(float f) => 0; public static float Pow(float f, float p) => 0; public static float Exp(float p) => 0;
        public static bool Approximately(float a, float b) => true;
    }
    public static class Random
    {
        public static float value => 0; public static Vector2 insideUnitCircle => default;
        public static float Range(float a, float b) => a; public static int Range(int a, int b) => a;
        public static void InitState(int seed) { }
    }
    public static class Time
    {
        public static float deltaTime => 0; public static float unscaledDeltaTime => 0; public static float fixedDeltaTime => 0;
        public static float time => 0; public static float unscaledTime => 0; public static float timeScale { get; set; }
        public static int frameCount => 0;
    }
    public static class Debug
    {
        public static void Log(object m) { } public static void Log(object m, Object c) { }
        public static void LogWarning(object m) { } public static void LogWarning(object m, Object c) { }
        public static void LogError(object m) { } public static void LogError(object m, Object c) { }
        public static void LogException(Exception e) { }
        public static void DrawLine(Vector3 a, Vector3 b, Color c) { }
    }
    public static class Gizmos
    {
        public static Color color { get; set; }
        public static void DrawWireSphere(Vector3 c, float r) { } public static void DrawLine(Vector3 a, Vector3 b) { }
        public static void DrawWireCube(Vector3 c, Vector3 s) { } public static void DrawCube(Vector3 c, Vector3 s) { } public static void DrawSphere(Vector3 c, float r) { }
    }
    public static class Application
    {
        public static string persistentDataPath => ""; public static bool isPlaying => true; public static int targetFrameRate { get; set; }
        public static void Quit() { } public static bool isEditor => true;
    }
    public static class Screen { public static bool fullScreen { get; set; } public static int width => 0; public static int height => 0; }
    public static class PlayerPrefs { public static int GetInt(string k, int d) => d; public static void SetInt(string k, int v) { } public static void Save() { } }

    public sealed class Camera : Behaviour
    {
        public static Camera main => null;
        public bool orthographic { get; set; } public Color backgroundColor { get; set; } public CameraClearFlags clearFlags { get; set; }
        public Vector3 ScreenToWorldPoint(Vector3 p) => p; public Vector3 WorldToScreenPoint(Vector3 p) => p;
        public float orthographicSize { get; set; }
    }
    public class Renderer : Component
    {
        public bool enabled { get; set; } public Material material { get; set; } public Material sharedMaterial { get; set; }
        public int sortingOrder { get; set; } public string sortingLayerName { get; set; } public Bounds bounds => default;
    }
    public sealed class SpriteRenderer : Renderer
    {
        public Sprite sprite { get; set; } public Color color { get; set; } public bool flipX { get; set; } public bool flipY { get; set; }
        public Vector2 size { get; set; } public SpriteDrawMode drawMode { get; set; }
    }
    public enum SpriteDrawMode { Simple, Sliced, Tiled }
    public sealed class LineRenderer : Renderer
    {
        public int positionCount { get; set; } public void SetPosition(int i, Vector3 p) { } public void SetPositions(Vector3[] p) { }
        public float startWidth { get; set; } public float endWidth { get; set; } public Color startColor { get; set; } public Color endColor { get; set; }
        public bool useWorldSpace { get; set; }
    }
    public sealed class Sprite : Object { public Rect rect => default; public Vector2 pivot => default; public float pixelsPerUnit => 32; public Texture2D texture => null; public Bounds bounds => default; }
    public class Texture : Object { public int width => 0; public int height => 0; }
    public sealed class Texture2D : Texture
    {
        public Texture2D(int w, int h) { } public Texture2D(int w, int h, TextureFormat f, bool mip) { }
        public Color GetPixel(int x, int y) => default; public void SetPixel(int x, int y, Color c) { }
        public Color[] GetPixels() => null; public void SetPixels(Color[] c) { } public Color32[] GetPixels32() => null; public void SetPixels32(Color32[] c) { }
        public void Apply() { } public bool isReadable => true; public FilterMode filterMode { get; set; }
        public byte[] EncodeToPNG() => null; public bool LoadImage(byte[] data) => true;
    }
    public enum TextureFormat { RGBA32 = 4, ARGB32 = 5 }
    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum TextureWrapMode { Repeat, Clamp, Mirror, MirrorOnce }
    public sealed class Material : Object { public Material(Shader s) { } public Material(Material m) { } public Color color { get; set; } public void SetFloat(string n, float v) { } public void SetColor(string n, Color c) { } public float GetFloat(string n) => 0; }
    public sealed class Shader : Object { public static Shader Find(string n) => null; public static int PropertyToID(string n) => 0; }

    public enum RigidbodyType2D { Dynamic, Kinematic, Static }
    public sealed class Rigidbody2D : Component
    {
        public Vector2 linearVelocity { get; set; } public Vector2 position { get; set; } public bool simulated { get; set; }
        public RigidbodyType2D bodyType { get; set; } public float linearDamping { get; set; } public float gravityScale { get; set; } public LayerMask excludeLayers { get; set; }
        public void MovePosition(Vector2 p) { } public void AddForce(Vector2 f) { } public void AddForce(Vector2 f, ForceMode2D m) { }
    }
    public enum ForceMode2D { Force, Impulse }
    public class Collider2D : Behaviour
    {
        public Bounds bounds => default; public bool isTrigger { get; set; } public Rigidbody2D attachedRigidbody => null;
        public Vector2 ClosestPoint(Vector2 p) => p; public bool OverlapPoint(Vector2 p) => false;
    }
    public sealed class CircleCollider2D : Collider2D { public float radius { get; set; } }
    public sealed class BoxCollider2D : Collider2D { public Vector2 size { get; set; } }
    public sealed class Collision2D
    {
        public Collider2D collider => null; public GameObject gameObject => null; public Transform transform => null;
        public ContactPoint2D GetContact(int i) => default; public int contactCount => 0;
    }
    public struct ContactPoint2D { public Vector2 normal => default; public Vector2 point => default; }
    public struct ContactFilter2D
    {
        public bool useTriggers, useLayerMask; public LayerMask layerMask;
        public ContactFilter2D NoFilter() => this; public void SetLayerMask(LayerMask m) { }
    }
    public struct RaycastHit2D { public Collider2D collider => null; public Vector2 point => default; public Vector2 normal => default; public float distance => 0; public static implicit operator bool(RaycastHit2D h) => false; }
    public static class Physics2D
    {
        public static int OverlapCircle(Vector2 p, float r, ContactFilter2D f, List<Collider2D> results) => 0;
        public static Collider2D OverlapCircle(Vector2 p, float r, int layerMask) => null;
        public static Collider2D OverlapPoint(Vector2 p, int layerMask) => null;
        public static RaycastHit2D Raycast(Vector2 o, Vector2 d, float dist, int layerMask) => default;
        public static RaycastHit2D Linecast(Vector2 a, Vector2 b, int layerMask) => default;
        public static RaycastHit2D CircleCast(Vector2 o, float r, Vector2 d, float dist, int layerMask) => default;
        public static void IgnoreCollision(Collider2D a, Collider2D b, bool ignore) { }
    }
    public struct LayerMask
    {
        public int value { get; set; }
        public static int NameToLayer(string n) => 0; public static int GetMask(params string[] n) => 0;
        public static implicit operator int(LayerMask m) => 0; public static implicit operator LayerMask(int v) => default;
    }

    public sealed class AudioClip : Object { }
    public sealed class AudioSource : Behaviour { public void PlayOneShot(AudioClip c) { } public void PlayOneShot(AudioClip c, float v) { } public float volume { get; set; } public AudioClip clip { get; set; } public void Play() { } public void Stop() { } public bool loop { get; set; } public bool isPlaying => false; public float pitch { get; set; } public float time { get; set; } public bool ignoreListenerPause { get; set; } }

    // ── атрибуты ──
    [AttributeUsage(AttributeTargets.Field)] public sealed class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.Field)] public sealed class SerializeReference : Attribute { }
    [AttributeUsage(AttributeTargets.Field)] public sealed class HideInInspector : Attribute { }
    public class PropertyAttribute : Attribute { }
    public sealed class HeaderAttribute : PropertyAttribute { public HeaderAttribute(string h) { } }
    public sealed class TooltipAttribute : PropertyAttribute { public TooltipAttribute(string t) { } }
    public sealed class RangeAttribute : PropertyAttribute { public RangeAttribute(float a, float b) { } }
    public sealed class MinAttribute : PropertyAttribute { public MinAttribute(float m) { } }
    public sealed class TextAreaAttribute : PropertyAttribute { public TextAreaAttribute() { } public TextAreaAttribute(int a, int b) { } }
    public sealed class SpaceAttribute : PropertyAttribute { public SpaceAttribute() { } public SpaceAttribute(float h) { } }
    [AttributeUsage(AttributeTargets.Class)] public sealed class CreateAssetMenuAttribute : Attribute { public string menuName { get; set; } public string fileName { get; set; } public int order { get; set; } }
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)] public sealed class RequireComponent : Attribute { public RequireComponent(Type a) { } public RequireComponent(Type a, Type b) { } }
    [AttributeUsage(AttributeTargets.Class)] public sealed class DisallowMultipleComponent : Attribute { }
    [AttributeUsage(AttributeTargets.Class)] public sealed class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int o) { } }
    [AttributeUsage(AttributeTargets.Method)] public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute() { } public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad, SubsystemRegistration }

    public static class JsonUtility { public static string ToJson(object o) => ""; public static T FromJson<T>(string j) => default; }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene { public int buildIndex => 0; public string name => ""; public bool IsValid() => true; }
    public enum LoadSceneMode { Single, Additive }
    public static class SceneManager
    {
        public static void LoadScene(int i) { } public static void LoadScene(string n) { } public static void LoadScene(string n, LoadSceneMode m) { }
        public static Scene GetActiveScene() => default;
        public static AsyncOperation LoadSceneAsync(string n) => null;
    }
}
namespace UnityEngine { public class AsyncOperation : YieldInstruction { public bool isDone => true; } }

namespace UnityEngine.Rendering { public sealed class SortingGroup : Behaviour { public int sortingOrder { get; set; } } }
namespace UnityEngine.Rendering.Universal { public sealed class Light2D : Behaviour { public float intensity { get; set; } public float pointLightOuterRadius { get; set; } public Color color { get; set; } } }

namespace UnityEngine.UI
{
    public class Graphic : Behaviour { public Color color { get; set; } public RectTransform rectTransform => null; }
    public class Image : Graphic { public float fillAmount { get; set; } public Sprite sprite { get; set; } }
    public class Text : Graphic { public string text { get; set; } }
    public class Button : Selectable { public ButtonClickedEvent onClick { get; } = new ButtonClickedEvent(); public sealed class ButtonClickedEvent : Events.UnityEvent { } }
    public class Selectable : Behaviour { public bool interactable { get; set; } public virtual void Select() { } }
    public class Slider : Selectable { public float value { get; set; } public float minValue { get; set; } public float maxValue { get; set; } public bool wholeNumbers { get; set; } public void SetValueWithoutNotify(float input) { } public Events.UnityEvent<float> onValueChanged { get; } = new Events.UnityEvent<float>(); }
    public class Toggle : Selectable { public bool isOn { get; set; } public void SetIsOnWithoutNotify(bool value) { } public Events.UnityEvent<bool> onValueChanged { get; } = new Events.UnityEvent<bool>(); }
}
namespace UnityEngine.Events
{
    public class UnityEvent { public void AddListener(Action a) { } public void RemoveListener(Action a) { } public void RemoveAllListeners() { } public void Invoke() { } }
    public class UnityEvent<T> { public void AddListener(Action<T> a) { } public void RemoveListener(Action<T> a) { } public void Invoke(T v) { } }
}
