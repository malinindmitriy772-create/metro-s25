// Minimal Unity API surface used by the MetroS25 scripts.
// Purpose: allow the project's C# to be compiled by Roslyn (dotnet build) WITHOUT the Unity editor,
// which catches syntax errors, wrong member names, wrong argument types and missing usings.
// It is NOT a Unity runtime - bodies are empty on purpose.
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.Field)]
    public class SerializeField : Attribute { }

    [AttributeUsage(AttributeTargets.Field)]
    public class HeaderAttribute : Attribute { public HeaderAttribute(string header) { } }

    [AttributeUsage(AttributeTargets.Field)]
    public class TooltipAttribute : Attribute { public TooltipAttribute(string tooltip) { } }

    [AttributeUsage(AttributeTargets.Field)]
    public class RangeAttribute : Attribute { public RangeAttribute(float min, float max) { } }

    [AttributeUsage(AttributeTargets.Field)]
    public class SpaceAttribute : Attribute { public SpaceAttribute() { } public SpaceAttribute(float h) { } }

    [AttributeUsage(AttributeTargets.Field)]
    public class HideInInspector : Attribute { }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public class RequireComponent : Attribute
    {
        public RequireComponent(Type requiredComponent) { }
        public RequireComponent(Type a, Type b) { }
    }

    [AttributeUsage(AttributeTargets.Class)]
    public class DisallowMultipleComponent : Attribute { }

    [AttributeUsage(AttributeTargets.Class)]
    public class AddComponentMenu : Attribute { public AddComponentMenu(string menu) { } }

    [AttributeUsage(AttributeTargets.Class)]
    public class ExecuteAlways : Attribute { }

    [AttributeUsage(AttributeTargets.Class)]
    public class ExecuteInEditMode : Attribute { }

    [AttributeUsage(AttributeTargets.Class)]
    public class SelectionBaseAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Field)]
    public class MinAttribute : Attribute { public MinAttribute(float min) { } }

    public class ContextMenu : Attribute { public ContextMenu(string name) { } }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0);
        public static Vector2 one => new Vector2(1, 1);
        public static Vector2 up => new Vector2(0, 1);
        public static Vector2 right => new Vector2(1, 0);
        public float magnitude => (float)Math.Sqrt(x * x + y * y);
        public float sqrMagnitude => x * x + y * y;
        public Vector2 normalized => this;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float s) => new Vector2(a.x * s, a.y * s);
        public static Vector2 operator *(float s, Vector2 a) => new Vector2(a.x * s, a.y * s);
        public static Vector2 operator /(Vector2 a, float s) => new Vector2(a.x / s, a.y / s);
        public static Vector2 ClampMagnitude(Vector2 v, float max) => v;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a;
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y);
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new Vector3(0, 0, 0);
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 down => new Vector3(0, -1, 0);
        public static Vector3 right => new Vector3(1, 0, 0);
        public static Vector3 left => new Vector3(-1, 0, 0);
        public static Vector3 forward => new Vector3(0, 0, 1);
        public static Vector3 back => new Vector3(0, 0, -1);
        public float magnitude => (float)Math.Sqrt(x * x + y * y + z * z);
        public float sqrMagnitude => x * x + y * y + z * z;
        public Vector3 normalized => this;
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float s) => new Vector3(a.x * s, a.y * s, a.z * s);
        public static Vector3 operator *(float s, Vector3 a) => new Vector3(a.x * s, a.y * s, a.z * s);
        public static Vector3 operator /(Vector3 a, float s) => new Vector3(a.x / s, a.y / s, a.z / s);
        public static Vector3 Cross(Vector3 a, Vector3 b) => a;
        public static float Angle(Vector3 a, Vector3 b) => 0f;
        public static float Distance(Vector3 a, Vector3 b) => 0f;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a;
        public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0);
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public static Quaternion identity => new Quaternion();
        public static Quaternion Euler(float x, float y, float z) => identity;
        public static Quaternion LookRotation(Vector3 f) => identity;
        public static Quaternion LookRotation(Vector3 f, Vector3 u) => identity;
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) => a;
        public static Quaternion Lerp(Quaternion a, Quaternion b, float t) => a;
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1, 1);
        public static Color black => new Color(0, 0, 0, 1);
        public static Color red => new Color(1, 0, 0, 1);
        public static Color clear => new Color(0, 0, 0, 0);
        public static Color operator *(Color c, float s) => new Color(c.r * s, c.g * s, c.b * s, c.a * s);
    }

    public struct Rect
    {
        public float x, y, width, height;
        public Vector2 position => new Vector2(x, y);
        public Vector2 size => new Vector2(width, height);
        public static bool operator ==(Rect a, Rect b) => true;
        public static bool operator !=(Rect a, Rect b) => false;
        public override bool Equals(object o) => base.Equals(o);
        public override int GetHashCode() => 0;
    }

    public struct LayerMask
    {
        public int value;
        public static implicit operator int(LayerMask m) => m.value;
        public static implicit operator LayerMask(int v) => new LayerMask { value = v };
    }

    public static class Mathf
    {
        public const float Deg2Rad = 0.0174532924f;
        public const float Rad2Deg = 57.29578f;
        public const float PI = 3.14159274f;
        public static float Clamp(float v, float a, float b) => v;
        public static int Clamp(int v, int a, int b) => v;
        public static float Clamp01(float v) => v;
        public static float Lerp(float a, float b, float t) => a;
        public static float MoveTowards(float a, float b, float d) => a;
        public static float Max(float a, float b) => a;
        public static int Max(int a, int b) => a;
        public static float Min(float a, float b) => a;
        public static int Min(int a, int b) => a;
        public static float Sin(float v) => 0f;
        public static float Cos(float v) => 0f;
        public static float Sqrt(float v) => 0f;
        public static float Exp(float v) => 0f;
        public static float Pow(float a, float b) => 0f;
        public static float Tan(float v) => 0f;
        public static float Abs(float v) => v;
        public static int Abs(int v) => v;
        public static int RoundToInt(float v) => 0;
        public static int FloorToInt(float v) => 0;
        public static int CeilToInt(float v) => 0;
        public static float PerlinNoise(float x, float y) => 0f;
        public static bool Approximately(float a, float b) => false;
    }

    public static class ScalableBufferManager
    {
        public static void ResizeBuffers(float widthScale, float heightScale) { }
        public static float widthScale => 1f;
        public static float heightScale => 1f;
    }

    public static class Time
    {
        public static float time => 0f;
        public static float deltaTime => 0f;
        public static float unscaledDeltaTime => 0f;
        public static float fixedDeltaTime => 0f;
        public static float timeScale { get; set; }
    }

    public static class Random
    {
        public static float Range(float a, float b) => a;
        public static int Range(int a, int b) => a;
        public static Vector2 insideUnitCircle => Vector2.zero;
        public static float value => 0f;
    }

    public static class Debug
    {
        public static void Log(object o) { }
        public static void LogWarning(object o) { }
        public static void LogError(object o) { }
        public static void LogException(Exception e) { }
    }

    public static class Application
    {
        public static int targetFrameRate { get; set; }
        public static string unityVersion => "6000.0.32f1";
        public static string dataPath => "/project/Assets";
        public static bool isBatchMode => false;
        public delegate void LogCallback(string condition, string stackTrace, LogType type);
        public static event LogCallback logMessageReceived;
        public static bool isPlaying => false;
    }

    public static class Screen
    {
        public static int width => 2340;
        public static int height => 1080;
        public static Rect safeArea => new Rect();
        public static SleepTimeout sleepTimeout { get; set; }
    }

    public enum SleepTimeout { NeverSleep = -1, SystemSetting = -2 }

    public enum TouchPhase { None = 0, Began = 1, Moved = 2, Ended = 3, Canceled = 4, Stationary = 5 }
    public enum LightType { Spot = 0, Directional = 1, Point = 2, Area = 3 }
    public enum QueryTriggerInteraction { UseGlobal = 0, Ignore = 1, Collide = 2 }
    public enum FindObjectsSortMode { None = 0, InstanceID = 1 }
    public enum FindObjectsInactive { Exclude = 0, Include = 1 }
    public enum ColorSpace { Gamma = 0, Linear = 1 }
    public enum RenderPipelineAssetPlaceholder { None }

    public class Object
    {
        public string name { get; set; }
        public int GetInstanceID() => 0;
        public static Object Instantiate(Object o) => o;
        public static Object Instantiate(Object o, Transform parent) => o;
        public static T Instantiate<T>(T o, Transform parent) where T : Object => o;
        public static void Destroy(Object o) { }
        public static void DestroyImmediate(Object o) { }
        public static void DontDestroyOnLoad(Object o) { }
        public static T FindFirstObjectByType<T>() where T : Object => null;
        public static T[] FindObjectsByType<T>(FindObjectsSortMode mode) where T : Object => new T[0];
        public static T[] FindObjectsByType<T>(FindObjectsInactive inactive, FindObjectsSortMode mode) where T : Object => new T[0];
        public static implicit operator bool(Object o) => o != null;
        public static bool operator ==(Object a, Object b) => ReferenceEquals(a, b);
        public static bool operator !=(Object a, Object b) => !ReferenceEquals(a, b);
        public override bool Equals(object o) => base.Equals(o);
        public override int GetHashCode() => 0;
    }

    public class GameObject : Object
    {
        public GameObject() { }
        public GameObject(string name) { }
        public Transform transform => null;
        public int layer { get; set; }
        public string tag { get; set; }
        public bool activeSelf => true;
        public bool activeInHierarchy => true;
        public void SetActive(bool v) { }
        public T AddComponent<T>() where T : Component => null;
        public Component AddComponent(Type t) => null;
        public T GetComponent<T>() => default;
        public Component GetComponent(Type t) => null;
        public T GetComponentInChildren<T>() => default;
        public static GameObject Find(string n) => null;
        public static GameObject FindWithTag(string t) => null;
    }

    public class Component : Object
    {
        public GameObject gameObject => null;
        public Transform transform => null;
        public T GetComponent<T>() => default;
        public Component GetComponent(Type t) => null;
        public T GetComponentInParent<T>() => default;
        public T GetComponentInChildren<T>() => default;
        public T[] GetComponents<T>() => new T[0];
        public T[] GetComponentsInChildren<T>() => new T[0];
        public T[] GetComponentsInChildren<T>(bool includeInactive) => new T[0];
        public bool TryGetComponent<T>(out T c) { c = default; return false; }
        public string tag { get; set; }
    }

    public class Behaviour : Component { public bool enabled { get; set; } public bool isActiveAndEnabled => true; }

    public class MonoBehaviour : Behaviour
    {
        public void Invoke(string method, float time) { }
        public void CancelInvoke() { }
        public Coroutine StartCoroutine(System.Collections.IEnumerator r) => null;
        public void StopAllCoroutines() { }
    }

    public class Coroutine { }

    public class Transform : Component
    {
        public Vector3 position { get; set; }
        public Quaternion rotation { get; set; }
        public Vector3 localPosition { get; set; }
        public Quaternion localRotation { get; set; }
        public Vector3 localScale { get; set; }
        public Vector3 eulerAngles { get; set; }
        public Vector3 localEulerAngles { get; set; }
        public Vector3 forward => Vector3.forward;
        public Vector3 right => Vector3.right;
        public Vector3 up => Vector3.up;
        public Transform parent { get; set; }
        public Transform root => null;
        public int childCount => 0;
        public Transform GetChild(int i) => null;
        public void SetParent(Transform p) { }
        public void SetParent(Transform p, bool worldPositionStays) { }
        public void SetPositionAndRotation(Vector3 p, Quaternion r) { }
        public void Rotate(Vector3 axis, float angle, Space space) { }
        public void Translate(Vector3 v) { }
        public bool IsChildOf(Transform t) => false;
        public Vector3 TransformPoint(Vector3 v) => v;
        public Vector3 InverseTransformPoint(Vector3 v) => v;
    }

    public enum Space { World = 0, Self = 1 }

    public class RectTransform : Transform
    {
        public Vector2 anchorMin { get; set; }
        public Vector2 anchorMax { get; set; }
        public Vector2 offsetMin { get; set; }
        public Vector2 offsetMax { get; set; }
        public Vector2 anchoredPosition { get; set; }
        public Vector2 sizeDelta { get; set; }
        public Vector2 pivot { get; set; }
        public Rect rect => new Rect();
    }

    public class Transform2DPlaceholder { }

    public class Camera : Behaviour
    {
        public static Camera main => null;
        public float fieldOfView { get; set; }
        public float nearClipPlane { get; set; }
        public float farClipPlane { get; set; }
        public int cullingMask { get; set; }
        public bool allowHDR { get; set; }
    }

    public class Light : Behaviour
    {
        public LightType type { get; set; }
        public Color color { get; set; }
        public float intensity { get; set; }
        public float range { get; set; }
        public float spotAngle { get; set; }
        public float innerSpotAngle { get; set; }
        public float shadowStrength { get; set; }
        public LightShadows shadows { get; set; }
    }

    public enum LightShadows { None = 0, Hard = 1, Soft = 2 }

    public class Renderer : Component
    {
        public Material material { get; set; }
        public Material[] materials { get; set; }
        public bool enabled { get; set; }
        public MaterialPropertyBlock GetPropertyBlock(MaterialPropertyBlock block) => block;
        public void SetPropertyBlock(MaterialPropertyBlock block) { }
        public bool isVisible => true;
    }

    public class MeshRenderer : Renderer { }
    public class MeshFilter : Component { public Mesh mesh { get; set; } public Mesh sharedMesh { get; set; } }
    public class Mesh : Object { }
    public class MaterialPropertyBlock
    {
        public void SetColor(int id, Color c) { }
        public void SetColor(string name, Color c) { }
        public void SetFloat(int id, float v) { }
        public void Clear() { }
    }

    public class Shader : Object
    {
        public static int PropertyToID(string name) => 0;
        public static Shader Find(string name) => null;
    }

    public class Material : Object
    {
        public Material(Shader s) { }
        public Shader shader { get; set; }
        public Color color { get; set; }
        public void SetFloat(string name, float v) { }
        public void SetFloat(int id, float v) { }
        public void SetColor(int id, Color c) { }
        public void SetColor(string n, Color c) { }
        public void SetVector(int id, Vector4 v) { }
        public void SetTexture(int id, Texture t) { }
        public float GetFloat(string name) => 0f;
        public void EnableKeyword(string k) { }
        public void DisableKeyword(string k) { }
    }

    public struct Vector4 { public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } }
    public class Texture : Object { }

    public class Collider : Component
    {
        public bool isTrigger { get; set; }
        public bool enabled { get; set; }
        public Bounds bounds => new Bounds();
        public Transform transform => null;
    }

    public struct Bounds { public Vector3 center, size, extents; }

    public struct RaycastHit
    {
        public Vector3 point;
        public Vector3 normal;
        public float distance;
        public Collider collider;
        public Transform transform;
    }

    public static class Physics
    {
        public static bool Raycast(Vector3 o, Vector3 d, out RaycastHit hit, float max, int mask, QueryTriggerInteraction q)
        { hit = default; return false; }
        public static bool Raycast(Vector3 o, Vector3 d, out RaycastHit hit, float max, int mask)
        { hit = default; return false; }
        public static bool Raycast(Vector3 o, Vector3 d, out RaycastHit hit, float max)
        { hit = default; return false; }
        public static bool Raycast(Vector3 o, Vector3 d, float max, int mask, QueryTriggerInteraction q) => false;
        public static int RaycastNonAlloc(Vector3 o, Vector3 d, RaycastHit[] results, float max, int mask, QueryTriggerInteraction q) => 0;
        public static bool Linecast(Vector3 a, Vector3 b, int mask, QueryTriggerInteraction q) => false;
        public static bool Linecast(Vector3 a, Vector3 b) => false;
        public static Collider[] OverlapSphere(Vector3 p, float r, int mask, QueryTriggerInteraction q) => new Collider[0];
    }

    public class CharacterController : Collider
    {
        public bool isGrounded => true;
        public float height { get; set; }
        public float radius { get; set; }
        public Vector3 center { get; set; }
        public float slopeLimit { get; set; }
        public float stepOffset { get; set; }
        public float skinWidth { get; set; }
        public float minMoveDistance { get; set; }
        public bool detectCollisions { get; set; }
        public void Move(Vector3 motion) { }
    }

    public class BoxCollider : Collider { public Vector3 size { get; set; } public Vector3 center { get; set; } }

    public class AudioClip : Object
    {
        public float length => 0f;
    }

    public class AudioSource : Behaviour
    {
        public AudioClip clip { get; set; }
        public bool loop { get; set; }
        public float pitch { get; set; }
        public float volume { get; set; }
        public bool isPlaying => false;
        public bool playOnAwake { get; set; }
        public float spatialBlend { get; set; }
        public void Play() { }
        public void Stop() { }
        public void Pause() { }
        public void PlayOneShot(AudioClip c) { }
        public void PlayOneShot(AudioClip c, float volumeScale) { }
    }

    public class AudioListener : Behaviour { }

    public static class QualitySettings
    {
        public static int vSyncCount { get; set; }
        public static void SetQualityLevel(int index, bool applyExpensiveChanges) { }
        public static void SetQualityLevel(int index) { }
        public static int GetQualityLevel() => 0;
        public static RenderPipelineAsset renderPipeline { get; set; }
        public static int antiAliasing { get; set; }
    }

    public class RenderPipelineAsset : Object { }

    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject => null;
        public static ScriptableObject CreateInstance(Type t) => null;
    }
}

namespace UnityEngine.Rendering
{
    public enum GraphicsDeviceType
    {
        Direct3D11 = 2, Null = 4, OpenGLES2 = 8, OpenGLES3 = 11, OpenGLCore = 17, Vulkan = 21, Metal = 16
    }

    public class GraphicsSettings
    {
        public static RenderPipelineAsset defaultRenderPipeline { get; set; }
        public static RenderPipelineAsset currentRenderPipeline => null;
    }

    public class VolumeProfile : ScriptableObject { }
}

namespace UnityEngine.Rendering.Universal
{
    public class UniversalRenderPipelineAsset : RenderPipelineAsset
    {
        public float shadowDistance { get; set; }
        public float renderScale { get; set; }
        public static UniversalRenderPipelineAsset Create(ScriptableRendererData rendererData = null) => null;
        public int msaaSampleCount { get; set; }
        public bool supportsHDR { get; set; }
    }

    public class ScriptableRendererData : ScriptableObject { }
    public class UniversalRendererData : ScriptableRendererData { public int renderingMode { get; set; } }

    public enum AntialiasingMode { None = 0, FastApproximateAntialiasing = 1, SubpixelMorphologicalAntiAliasing = 2, TemporalAntiAliasing = 3 }

    public class UniversalAdditionalCameraData : MonoBehaviour
    {
        public bool renderPostProcessing { get; set; }
        public bool renderShadows { get; set; }
        public AntialiasingMode antialiasing { get; set; }
    }

    public static class CameraExtensions
    {
        public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this Camera camera) => null;
    }
}

namespace UnityEngine.AI
{
    public class NavMeshAgent : Behaviour
    {
        public float speed { get; set; }
        public float acceleration { get; set; }
        public float angularSpeed { get; set; }
        public float stoppingDistance { get; set; }
        public float radius { get; set; }
        public float height { get; set; }
        public int agentTypeID { get; set; }
        public bool isOnNavMesh => true;
        public bool pathPending => false;
        public float remainingDistance => 0f;
        public bool autoBraking { get; set; }
        public bool autoRepath { get; set; }
        public Vector3 destination { get; set; }
        public Vector3 velocity { get; set; }
        public bool SetDestination(Vector3 target) => true;
        public void ResetPath() { }
    }

    public class NavMeshData : Object { }

    public static class NavMesh
    {
        public const int AllAreas = -1;
        public const int WalkableAreaMask = 1;
        public static bool SamplePosition(Vector3 sourcePosition, out NavMeshHit hit, float maxDistance, int areaMask)
        { hit = default; return false; }
    }

    public struct NavMeshHit { public Vector3 position; public float distance; }
}

namespace UnityEngine.Audio
{
    public class AudioMixerGroup : Object { }
    public class AudioMixerSnapshot : Object { }

    public class AudioMixer : Object
    {
        public AudioMixerGroup outputAudioMixerGroup => null;
        public bool SetFloat(string name, float value) => true;
        public bool GetFloat(string name, out float value) { value = 0f; return true; }
        public bool ClearFloat(string name) => true;
        public void TransitionToSnapshots(AudioMixerSnapshot[] snapshots, float[] weights, float timeToReach) { }
        public AudioMixerSnapshot FindSnapshot(string name) => null;
    }
}

namespace UnityEngine.UI
{
    public class Graphic : MonoBehaviour
    {
        public Color color { get; set; }
        public bool raycastTarget { get; set; }
        public Material material { get; set; }
        public RectTransform rectTransform => null;
        public void SetAllDirty() { }
    }

    public class MaskableGraphic : Graphic { }

    public class Image : MaskableGraphic
    {
        public Sprite sprite { get; set; }
        public Type type { get; set; }
        public bool preserveAspect { get; set; }
        public float fillAmount { get; set; }
        public bool fillCenter { get; set; }
        public enum Type { Simple = 0, Sliced = 1, Tiled = 2, Filled = 3 }
    }

    public class Sprite : Object { }

    public class Text : MaskableGraphic
    {
        public string text { get; set; }
        public int fontSize { get; set; }
        public Font font { get; set; }
    }

    public class Font : Object { }

    public class CanvasScaler : MonoBehaviour
    {
        public enum ScaleMode { ConstantPixelSize = 0, ScaleWithScreenSize = 1, ConstantPhysicalSize = 2 }
        public ScaleMode uiScaleMode { get; set; }
        public Vector2 referenceResolution { get; set; }
        public float matchWidthOrHeight { get; set; }
    }

    public class GraphicRaycaster : MonoBehaviour { }

    public class Canvas : Behaviour
    {
        public enum RenderMode { ScreenSpaceOverlay = 0, ScreenSpaceCamera = 1, WorldSpace = 2 }
        public RenderMode renderMode { get; set; }
        public Camera worldCamera { get; set; }
        public int sortingOrder { get; set; }
        public bool overrideSorting { get; set; }
    }
}

namespace UnityEngine.EventSystems
{
    public class EventSystem : MonoBehaviour
    {
        public static EventSystem current { get; set; }
        public bool IsPointerOverGameObject(int pointerId) => false;
        public bool IsPointerOverGameObject() => false;
    }

    public class BaseInputModule : MonoBehaviour { }

    public class PointerEventData
    {
        public int pointerId;
        public Vector2 position;
        public Vector2 delta;
    }

    public interface IEventSystemHandler { }
    public interface IPointerDownHandler : IEventSystemHandler { void OnPointerDown(PointerEventData eventData); }
    public interface IPointerUpHandler : IEventSystemHandler { void OnPointerUp(PointerEventData eventData); }
    public interface IPointerExitHandler : IEventSystemHandler { void OnPointerExit(PointerEventData eventData); }
    public interface IPointerEnterHandler : IEventSystemHandler { void OnPointerEnter(PointerEventData eventData); }
    public interface IPointerClickHandler : IEventSystemHandler { void OnPointerClick(PointerEventData eventData); }
}

namespace UnityEngine.InputSystem
{
    public enum TouchPhase { None = 0, Began = 1, Moved = 2, Ended = 3, Canceled = 4, Stationary = 5 }

    public class InputDevice { }
    public class InputControl { }
    public class InputControl<TValue> : InputControl { public TValue ReadValue() => default; }

    public class Vector2Control : InputControl<Vector2> { }
    public class Vector3Control : InputControl<Vector3> { }
    public class IntegerControl : InputControl<int> { }
    public class StickControl : Vector2Control { }
    public class DpadControl : InputControl<Vector2> { public ButtonControl up, down, left, right; }

    public class ButtonControl : InputControl<float>
    {
        public bool isPressed => false;
        public bool wasPressedThisFrame => false;
        public bool wasReleasedThisFrame => false;
    }

    public class KeyControl : ButtonControl { }
    public class TouchPhaseControl : InputControl<TouchPhase> { }

    public class TouchControl : InputControl
    {
        public TouchPhaseControl phase;
        public IntegerControl touchId;
        public Vector2Control position;
        public Vector2Control delta;
        public Vector2Control radius;
    }

    public class ReadOnlyArray<T>
    {
        public int Count => 0;
        public T this[int index] => default;
    }

    public class Touchscreen : InputDevice
    {
        public static Touchscreen current => null;
        public ReadOnlyArray<TouchControl> touches => null;
    }

    public class Gyroscope : InputDevice
    {
        public static Gyroscope current => null;
        public Vector3Control angularVelocity => null;
    }

    public class Gamepad : InputDevice
    {
        public static Gamepad current => null;
        public StickControl leftStick => null;
        public StickControl rightStick => null;
        public ButtonControl leftTrigger => null;
        public ButtonControl rightTrigger => null;
        public ButtonControl leftStickButton => null;
        public ButtonControl rightStickButton => null;
        public ButtonControl buttonEast => null;
        public ButtonControl buttonWest => null;
        public ButtonControl buttonNorth => null;
        public ButtonControl buttonSouth => null;
        public ButtonControl leftShoulder => null;
        public ButtonControl rightShoulder => null;
        public ButtonControl selectButton => null;
        public ButtonControl startButton => null;
        public DpadControl dpad => null;
    }

    public class Keyboard : InputDevice
    {
        public static Keyboard current => null;
        public KeyControl wKey, aKey, sKey, dKey, cKey, rKey, qKey, gKey, tKey, fKey, hKey, lKey, vKey, bKey, xKey, eKey;
        public KeyControl leftShiftKey, leftCtrlKey, spaceKey, escapeKey, digit1Key, digit2Key, digit3Key, tabKey;
    }

    public class Mouse : InputDevice
    {
        public static Mouse current => null;
        public Vector2Control delta => null;
        public ButtonControl leftButton => null;
        public ButtonControl rightButton => null;
        public ButtonControl middleButton => null;
    }

    public static class InputSystem
    {
        public static void EnableDevice(InputDevice device) { }
        public static void DisableDevice(InputDevice device) { }
        public static void Update() { }
    }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene { public string name => ""; public string path => ""; public bool isLoaded => true; }
}
