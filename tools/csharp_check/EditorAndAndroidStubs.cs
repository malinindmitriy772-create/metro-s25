// Stubs for UnityEditor / AndroidJNI / AI Navigation so the Editor tooling can be compiled too.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityEngine
{
    public class AndroidJavaObject : IDisposable
    {
        public AndroidJavaObject(string className, params object[] args) { }
        public T Call<T>(string method, params object[] args) => default;
        public void Call(string method, params object[] args) { }
        public T GetStatic<T>(string field) => default;
        public T Get<T>(string field) => default;
        public void SetStatic<T>(string field, T value) { }
        public void Dispose() { }
    }

    public class AndroidJavaClass : AndroidJavaObject
    {
        public AndroidJavaClass(string className) : base(className) { }
    }

    public enum LogType { Error = 0, Assert = 1, Warning = 2, Log = 3, Exception = 4 }
}

namespace UnityEngine.AI
{
    public enum NavMeshCollectGeometry { RenderMeshes = 0, PhysicsColliders = 1 }
}

namespace Unity.AI.Navigation
{
    public class NavMeshSurface : MonoBehaviour
    {
        public enum CollectObjects { All = 0, Volume = 1, Children = 2 }
        public CollectObjects collectObjects { get; set; }
        public UnityEngine.AI.NavMeshCollectGeometry useGeometry { get; set; }
        public LayerMask layerMask { get; set; }
        public UnityEngine.AI.NavMeshData navMeshData { get; set; }
        public int agentTypeID { get; set; }
        public void BuildNavMesh() { }
        public void RemoveData() { }
    }
}

namespace UnityEditor
{
    [AttributeUsage(AttributeTargets.Method)]
    public class MenuItem : Attribute
    {
        public MenuItem(string path) { }
        public MenuItem(string path, bool validate) { }
        public MenuItem(string path, bool validate, int priority) { }
    }

    [AttributeUsage(AttributeTargets.Class)]
    public class InitializeOnLoadAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public class InitializeOnLoadMethodAttribute : Attribute { }

    public enum SerializedPropertyType
    {
        Generic = 0, Integer = 1, Boolean = 2, Float = 3, String = 4, Color = 5, ObjectReference = 6,
        LayerMask = 7, Enum = 8, Vector2 = 9, Vector3 = 10, Vector4 = 11, Rect = 12, ArraySize = 13,
        Character = 14, AnimationCurve = 15, Bounds = 16, Gradient = 17, Quaternion = 18, ExposedReference = 19,
        FixedBufferSize = 20, Vector2Int = 21, Vector3Int = 22, RectInt = 23, BoundsInt = 24, ManagedReference = 25
    }

    public class SerializedProperty
    {
        public int intValue { get; set; }
        public float floatValue { get; set; }
        public bool boolValue { get; set; }
        public string stringValue { get; set; }
        public UnityEngine.Object objectReferenceValue { get; set; }
        public int enumValueIndex { get; set; }
        public SerializedPropertyType propertyType => SerializedPropertyType.Generic;
        public bool isArray => false;
        public int arraySize { get; set; }
        public SerializedProperty GetArrayElementAtIndex(int i) => null;
        public void InsertArrayElementAtIndex(int i) { }
        public void DeleteArrayElementAtIndex(int i) { }
        public SerializedProperty FindPropertyRelative(string path) => null;
    }

    public class SerializedObject
    {
        public SerializedObject(UnityEngine.Object target) { }
        public SerializedObject(UnityEngine.Object[] targets) { }
        public SerializedProperty FindProperty(string path) => null;
        public bool ApplyModifiedProperties() => true;
        public void ApplyModifiedPropertiesWithoutUndo() { }
        public void Update() { }
        public UnityEngine.Object targetObject => null;
    }

    public static class AssetDatabase
    {
        public static T LoadAssetAtPath<T>(string path) where T : UnityEngine.Object => null;
        public static UnityEngine.Object LoadAssetAtPath(string path, Type type) => null;
        public static void CreateAsset(UnityEngine.Object asset, string path) { }
        public static string CreateFolder(string parent, string newFolderName) => "";
        public static bool IsValidFolder(string path) => true;
        public static void SaveAssets() { }
        public static void Refresh() { }
        public static void DeleteAsset(string path) { }
        public static string GUIDToAssetPath(string guid) => "";
        public static string[] FindAssets(string filter) => new string[0];
        public static string GetAssetPath(UnityEngine.Object o) => "";
        public static T[] LoadAllAssetsAtPath<T>(string path) where T : UnityEngine.Object => new T[0];
    }

    public static class EditorUtility
    {
        public static void SetDirty(UnityEngine.Object o) { }
        public static bool DisplayDialog(string title, string message, string ok) => true;
        public static void ClearProgressBar() { }
    }

    public static class EditorApplication
    {
        public static void Exit(int code) { }
        public static bool isPlaying => false;
        public static bool isBatchMode => false;
        public delegate void CallbackFunction();
        public static CallbackFunction update;
        public static CallbackFunction delayCall;
    }

    public static class Selection
    {
        public static UnityEngine.Object activeObject { get; set; }
    }

    public enum BuildTarget
    {
        StandaloneWindows = 5, iOS = 9, Android = 13, StandaloneOSX = 2, StandaloneLinux64 = 24
    }

    public enum BuildTargetGroup { Unknown = 0, Standalone = 1, iOS = 4, Android = 7 }

    public enum ScriptingImplementation { Mono2x = 0, IL2CPP = 1, WinRTDotNET = 2, CoreCLR = 3 }

    public enum ManagedStrippingLevel { Disabled = 0, Low = 1, Medium = 2, High = 3, Minimal = 4 }

    [Flags]
    public enum AndroidArchitecture { None = 0, ARMv7 = 1, ARM64 = 2, X86 = 4, X86_64 = 8, All = -1 }

    public enum AndroidSdkVersions
    {
        AndroidApiLevelAuto = 0, AndroidApiLevel23 = 23, AndroidApiLevel24 = 24, AndroidApiLevel26 = 26,
        AndroidApiLevel29 = 29, AndroidApiLevel30 = 30, AndroidApiLevel31 = 31, AndroidApiLevel32 = 32,
        AndroidApiLevel33 = 33, AndroidApiLevel34 = 34, AndroidApiLevel35 = 35
    }

    public enum AndroidTargetDevice { Full = 0, Fat = 1, Small = 2, None = 3 }

    public enum UIOrientation { Portrait = 0, PortraitUpsideDown = 1, LandscapeRight = 2, LandscapeLeft = 3, AutoRotation = 4 }

    public static class PlayerSettings
    {
        public static string bundleVersion { get; set; }
        public static string companyName { get; set; }
        public static string productName { get; set; }
        public static ColorSpace colorSpace { get; set; }
        public static UIOrientation defaultInterfaceOrientation { get; set; }
        public static void SetGraphicsAPIs(BuildTarget target, UnityEngine.Rendering.GraphicsDeviceType[] apis) { }
        public static UnityEngine.Rendering.GraphicsDeviceType[] GetGraphicsAPIs(BuildTarget target) => new UnityEngine.Rendering.GraphicsDeviceType[0];
        public static void SetScriptingBackend(Build.NamedBuildTarget target, ScriptingImplementation impl) { }
        public static void SetManagedStrippingLevel(Build.NamedBuildTarget target, ManagedStrippingLevel level) { }
        public static void SetApplicationIdentifier(Build.NamedBuildTarget target, string id) { }
        public static void SetApiCompatibilityLevel(Build.NamedBuildTarget target, int level) { }

        public static class Android
        {
            public static AndroidArchitecture targetArchitectures { get; set; }
            public static AndroidSdkVersions minSdkVersion { get; set; }
            public static AndroidSdkVersions targetSdkVersion { get; set; }
            public static bool renderOutsideSafeArea { get; set; }
            public static bool optimizedFramePacing { get; set; }
            public static int bundleVersionCode { get; set; }
            public static AndroidTargetDevice targetDevices { get; set; }
            public static bool useCustomKeystore { get; set; }
            public static bool useAPKExpansionFiles { get; set; }
        }
    }

    public static class EditorBuildSettings
    {
        public static EditorBuildSettingsScene[] scenes { get; set; }
    }

    public class EditorBuildSettingsScene
    {
        public EditorBuildSettingsScene(string path, bool enabled) { }
        public string path { get; set; }
        public bool enabled { get; set; }
    }
}

namespace UnityEditor.Build
{
    public struct NamedBuildTarget
    {
        public static NamedBuildTarget Android => default;
        public static NamedBuildTarget Standalone => default;
        public static NamedBuildTarget iPhone => default;
        public string TargetName => "";
    }

    [Flags]
    public enum BuildOptions
    {
        None = 0, Development = 1, AutoRunPlayer = 4, ShowBuiltPlayer = 8, AllowDebugging = 32,
        SymlinkSources = 64, BuildAdditionalStreamedScenes = 128, ConnectWithProfiler = 512, StrictMode = 16384
    }

    public struct BuildPlayerOptions
    {
        public string[] scenes { get; set; }
        public string locationPathName { get; set; }
        public UnityEditor.BuildTarget target { get; set; }
        public UnityEditor.BuildTargetGroup targetGroup { get; set; }
        public BuildOptions options { get; set; }
    }

    public static class BuildPipeline
    {
        public static Build.Reporting.BuildReport BuildPlayer(BuildPlayerOptions options) => null;
        public static bool IsBuildTargetSupported(UnityEditor.BuildTargetGroup group, UnityEditor.BuildTarget target) => true;
    }
}

namespace UnityEditor.Build.Reporting
{
    public enum BuildResult { Unknown = 0, Succeeded = 1, Failed = 2, Cancelled = 3 }

    public struct BuildSummary
    {
        public BuildResult result => BuildResult.Succeeded;
        public int totalErrors => 0;
        public int totalWarnings => 0;
        public ulong totalSize => 0;
        public TimeSpan totalTime => TimeSpan.Zero;
    }

    public struct BuildStepMessage
    {
        public UnityEngine.LogType type => UnityEngine.LogType.Log;
        public string content => "";
    }

    public class BuildStep
    {
        public string name => "";
        public BuildStepMessage[] messages => new BuildStepMessage[0];
    }

    public class BuildReport
    {
        public BuildSummary summary => default;
        public BuildStep[] steps => new BuildStep[0];
    }
}

namespace UnityEditor.SceneManagement
{
    public enum OpenSceneMode { Single = 0, Additive = 1, AdditiveWithoutLoading = 2 }

    public static class EditorSceneManager
    {
        public static UnityEngine.SceneManagement.Scene OpenScene(string path, OpenSceneMode mode) => default;
        public static UnityEngine.SceneManagement.Scene NewScene(OpenSceneMode mode) => default;
        public static bool MarkSceneDirty(UnityEngine.SceneManagement.Scene scene) => true;
        public static bool SaveScene(UnityEngine.SceneManagement.Scene scene) => true;
        public static bool SaveScene(UnityEngine.SceneManagement.Scene scene, string path) => true;
        public static bool SaveOpenScenes() => true;
    }
}
