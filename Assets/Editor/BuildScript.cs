using UnityEditor;
using UnityEngine;

/// <summary>
/// Batch-mode entry points, resolved by <c>-executeMethod</c>.
///
/// This class deliberately lives in the <b>global namespace</b> so that the command from section 7 of the
/// handoff spec works verbatim:
///
///   Unity -batchmode -quit -projectPath . -buildTarget Android \
///         -executeMethod BuildScript.BuildAndroidApk \
///         -logFile build/build_android_release.log
///
/// Every method here sets a deterministic process exit code when running in batch mode, so CI and the
/// build_apk.sh / build_apk.bat wrappers can test the result with errorlevel / $?.
///
///   BuildScript.BuildAndroidApk             -> build/MetroS25.apk      (release)
///   BuildScript.BuildAndroidApkDevelopment  -> build/MetroS25_dev.apk  (debuggable)
///   BuildScript.Bootstrap                   -> URP assets + scene + NavMesh only, no build
/// </summary>
public static class BuildScript
{
    /// <summary>Release APK into build/MetroS25.apk (bootstrap runs first, always).</summary>
    public static void BuildAndroidApk()
    {
        bool ok = MetroS25.EditorTools.S25BuildAndroid.BuildApk(false);
        Finish(ok, "build/MetroS25.apk");
    }

    /// <summary>Development APK into build/MetroS25_dev.apk (Profilers / AllowDebugging).</summary>
    public static void BuildAndroidApkDevelopment()
    {
        bool ok = MetroS25.EditorTools.S25BuildAndroid.BuildApk(true);
        Finish(ok, "build/MetroS25_dev.apk");
    }

    /// <summary>
    /// URP assets + Player-ready scene + baked NavMesh, without touching the Gradle/IL2CPP pipeline.
    /// Useful to warm up a fresh clone: <c>-executeMethod BuildScript.Bootstrap</c>.
    /// </summary>
    public static void Bootstrap()
    {
        Debug.Log("[S25] Bootstrap requested from command line.");
        MetroS25.EditorTools.S25AutoInstaller.RunFullBootstrap();
        Finish(true, null);
    }

    /// <summary>
    /// Opens the vertical-slice scene in the Editor and reports what Unity made of it, without
    /// touching the Gradle/IL2CPP pipeline. Used by CI as a fast gate after scene edits:
    /// <c>-executeMethod BuildScript.CheckScene</c>.
    /// </summary>
    public static void CheckScene()
    {
        const string scenePath = "Assets/Scenes/TunnelVerticalSlice.unity";
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
            scenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
        int roots = scene.GetRootGameObjects().Length;
        var all = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
        int behaviours = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Length;
        Debug.Log("[S25] Scene opened: " + scenePath);
        Debug.Log("[S25] Root objects: " + roots + " | GameObjects: " + all.Length + " | MonoBehaviours: " + behaviours);
        Finish(true, null);
    }

    private static void Finish(bool ok, string apkRelativePath)
    {
        MetroS25.EditorTools.S25BuildAndroid.CloseLog();

        if (ok)
        {
            Debug.Log("[S25] EXIT 0: " + (apkRelativePath == null ? "bootstrap complete" : apkRelativePath + " is ready"));
        }
        else
        {
            Debug.LogError("[S25] EXIT 1: build failed - open build/build_report_*.txt and the log above. " +
                           "Most common causes: Android Build Support not installed, or Unity not activated.");
        }

        if (Application.isBatchMode)
        {
            EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
