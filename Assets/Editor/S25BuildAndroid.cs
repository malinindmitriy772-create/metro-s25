using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace MetroS25.EditorTools
{
    /// <summary>
    /// Android build entry point for the MetroS25 vertical slice.
    /// Enforces every constraint of spec section 4.2 at build time (the YAML in ProjectSettings is only a
    /// baseline), runs the full bootstrap (URP assets -> scene finishing -> NavMesh) and produces an APK.
    ///
    /// CLI (see build_apk.sh / build_apk.bat, which wrap exactly this):
    ///   Unity -batchmode -quit -projectPath . -buildTarget Android \
    ///         -executeMethod BuildScript.BuildAndroidApk \
    ///         -logFile build/build_android_release.log
    ///
    /// All paths are resolved from <c>Application.dataPath</c>, never from the process working directory:
    /// in batch mode the editor's CWD is not the project folder.
    /// </summary>
    public static class S25BuildAndroid
    {
        private const string OutputDirName = "build";

        // --- log tee -------------------------------------------------------------------------
        // CI runners (GameCI) capture Unity's stdout themselves and never pass -logFile, but the
        // handoff spec asks for build/build_android_<mode>.log as an artifact. We therefore mirror
        // every editor log message into that file while the build runs, so the artefact exists no
        // matter who invoked the build (editor menu, build_apk.sh or game-ci/unity-builder).
        private static StreamWriter _logWriter;
        private static readonly object _logLock = new object();
        private static bool _inLogHandler;

        /// <summary>Absolute path of the project root (parent of Assets/).</summary>
        public static string ProjectRoot
        {
            get { return Path.GetDirectoryName(Path.GetFullPath(Application.dataPath)); }
        }

        /// <summary>Absolute path of build/ inside the project.</summary>
        public static string BuildDirectory
        {
            get { return Path.Combine(ProjectRoot, OutputDirName); }
        }

        [MenuItem("MetroS25/Build/Android Release APK", false, 100)]
        public static void BuildAndroidApkReleaseMenu()
        {
            bool ok = BuildApk(false);
            if (!ok && !Application.isBatchMode)
            {
                EditorUtility.DisplayDialog("MetroS25 build failed",
                    "See " + Path.Combine(BuildDirectory, "build_report_release.txt") + " and the Unity console.",
                    "OK");
            }
        }

        [MenuItem("MetroS25/Build/Android Development APK", false, 101)]
        public static void BuildAndroidApkDevelopmentMenu()
        {
            bool ok = BuildApk(true);
            if (!ok && !Application.isBatchMode)
            {
                EditorUtility.DisplayDialog("MetroS25 build failed",
                    "See " + Path.Combine(BuildDirectory, "build_report_dev.txt") + " and the Unity console.",
                    "OK");
            }
        }

        /// <summary>Same as the menu items, callable from the CLI (both are the same code path).</summary>
        public static void BuildAndroidApkRelease()
        {
            BuildApk(false);
        }

        public static void BuildAndroidApkDevelopment()
        {
            BuildApk(true);
        }

        /// <summary>
        /// Full pipeline: preflight -> URP assets -> scene + NavMesh -> Player Settings -> APK.
        /// Returns true only if the APK exists on disk after a successful build.
        /// </summary>
        public static bool BuildApk(bool development)
        {
            string reportPath = Path.Combine(BuildDirectory, development ? "build_report_dev.txt" : "build_report_release.txt");
            var report = new StringBuilder();
            report.AppendLine("=== MetroS25 Android build ===");
            report.AppendLine("Unity:        " + Application.unityVersion);
            report.AppendLine("Time (UTC):   " + DateTime.UtcNow.ToString("u"));
            report.AppendLine("Project:      " + ProjectRoot);
            report.AppendLine("Mode:         " + (development ? "Development" : "Release"));

            try
            {
                Directory.CreateDirectory(BuildDirectory);
            }
            catch (Exception e)
            {
                Debug.LogError("[S25] Cannot create build directory: " + e.Message);
                return false;
            }

            OpenLog(Path.Combine(BuildDirectory, development ? "build_android_dev.log" : "build_android_release.log"));

            // --- 0. Preflight: fail fast with a readable reason instead of an editor stack trace. ---
            bool preflightOk = Preflight(report);

            // --- 1..3. Bootstrap: URP assets are created, package components injected, NavMesh baked. ---
            if (preflightOk)
            {
                report.AppendLine("--- Bootstrap ---");
                S25URPSetup.SetupAll();
                report.AppendLine("URP assets:   URP_Quality60 + URP_Perf120 + ForwardPlusRenderer (created/updated)");

                S25SceneTools.FinishScene();
                report.AppendLine("Scene:        components injected, bindings resolved, NavMesh baked + saved");

                EnsureSceneInBuildSettings(report);

                List<string> problems = S25SceneTools.CollectNullReferenceReport();
                foreach (string p in problems)
                {
                    report.AppendLine("WIRING: " + p);
                    Debug.LogWarning("[S25][wiring] " + p);
                }
                report.AppendLine("Wiring:       " + problems.Count + " unresolved reference(s)");

                // --- 4. Player settings per spec section 4.2 ---
                ApplyPlayerSettings(report);
            }

            // --- 5. Build ---
            string fileName = development ? "MetroS25_dev.apk" : "MetroS25.apk";
            string outputPath = Path.Combine(BuildDirectory, fileName);

            if (!preflightOk)
            {
                report.AppendLine("Result:       SKIPPED (preflight failed)");
                report.AppendLine("Output:       (no APK produced)");
                WriteReport(reportPath, report);
                CloseLog();
                return false;
            }

            if (File.Exists(outputPath))
            {
                File.Delete(outputPath); // never leave a stale APK behind that looks like a fresh build
            }

            var options = new BuildPlayerOptions
            {
                scenes = new[] { S25SceneTools.ScenePath },
                locationPathName = outputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = development ? BuildOptions.Development | BuildOptions.AllowDebugging : BuildOptions.None
            };

            BuildReport build = BuildPipeline.BuildPlayer(options);
            if (build == null)
            {
                report.AppendLine("Result:       FAILED (BuildPipeline returned no report - is Android Build Support installed?)");
                WriteReport(reportPath, report);
                CloseLog();
                return false;
            }

            BuildSummary summary = build.summary;

            report.AppendLine("--- Result ---");
            report.AppendLine("Result:       " + summary.result);
            report.AppendLine("Errors:       " + summary.totalErrors);
            report.AppendLine("Warnings:     " + summary.totalWarnings);
            report.AppendLine("Size:         " + (summary.totalSize / (1024f * 1024f)).ToString("0.0") + " MB");
            report.AppendLine("Duration:     " + summary.totalTime);
            report.AppendLine("Output:       " + outputPath);
            report.AppendLine("Keystore:     Unity debug keystore (installable; not store-ready)");

            if (summary.result != BuildResult.Succeeded)
            {
                foreach (BuildStep step in build.steps)
                {
                    foreach (BuildStepMessage msg in step.messages)
                    {
                        if (msg.type == LogType.Error || msg.type == LogType.Exception)
                        {
                            report.AppendLine("BUILD-ERROR:  [" + step.name + "] " + msg.content);
                        }
                    }
                }
            }

            bool apkExists = File.Exists(outputPath);
            report.AppendLine("APK on disk:  " + (apkExists ? "YES (" + new FileInfo(outputPath).Length + " bytes)" : "NO"));
            if (apkExists)
            {
                report.AppendLine("SHA256:       " + Sha256(outputPath));
            }

            WriteReport(reportPath, report);

            bool success = summary.result == BuildResult.Succeeded && apkExists;
            Debug.Log("[S25] BUILD RESULT: " + (success ? "SUCCESS -> " + outputPath : "FAILED"));
            CloseLog();
            return success;
        }

        /// <summary>
        /// Checks that the machine can actually produce an Android APK, and records the answer in the report.
        /// </summary>
        private static bool Preflight(StringBuilder report)
        {
            report.AppendLine("--- Preflight ---");
            bool ok = true;

            bool androidSupported = false;
            try
            {
                androidSupported = BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android);
            }
            catch (Exception e)
            {
                report.AppendLine("Android module: UNKNOWN (" + e.Message + ")");
            }

            report.AppendLine("Android module: " + (androidSupported ? "installed" : "MISSING"));
            if (!androidSupported)
            {
                report.AppendLine("  -> Unity Hub > Installs > <this version> > Add modules > Android Build Support");
                report.AppendLine("     (incl. SDK/NDK tools and OpenJDK). Then re-run this build.");
                ok = false;
            }

            bool urpPresent = Type.GetType(
                "UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset, Unity.RenderPipelines.Universal.Runtime") != null;
            report.AppendLine("URP 17 runtime: " + (urpPresent ? "present" : "MISSING (Package Manager > Universal RP)"));
            if (!urpPresent)
            {
                ok = false;
            }

            bool sceneExists = File.Exists(Path.Combine(ProjectRoot, S25SceneTools.ScenePath));
            report.AppendLine("Scene file:    " + (sceneExists ? "found" : "MISSING (" + S25SceneTools.ScenePath + ")"));
            if (!sceneExists)
            {
                ok = false;
            }

            if (!ok)
            {
                Debug.LogError("[S25] Preflight failed - see " + Path.Combine(BuildDirectory, "build_report_release.txt"));
            }

            return ok;
        }

        /// <summary>Makes sure the vertical-slice scene is the (only) enabled scene in Build Settings.</summary>
        public static void EnsureSceneInBuildSettings(StringBuilder report)
        {
            EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes ?? new EditorBuildSettingsScene[0];
            var list = new List<EditorBuildSettingsScene>();
            bool found = false;

            foreach (EditorBuildSettingsScene s in existing)
            {
                if (s == null || string.IsNullOrEmpty(s.path))
                {
                    continue;
                }

                if (string.Equals(s.path, S25SceneTools.ScenePath, StringComparison.OrdinalIgnoreCase))
                {
                    list.Add(new EditorBuildSettingsScene(s.path, true));
                    found = true;
                }
                else
                {
                    list.Add(s);
                }
            }

            if (!found)
            {
                list.Insert(0, new EditorBuildSettingsScene(S25SceneTools.ScenePath, true));
            }

            EditorBuildSettings.scenes = list.ToArray();
            report.AppendLine("Build settings: " + S25SceneTools.ScenePath + (found ? " (already listed)" : " (added)"));
        }

        public static void ApplyPlayerSettings(StringBuilder report)
        {
            report.AppendLine("--- Player settings applied ---");

            PlayerSettings.companyName = "MetroS25";
            PlayerSettings.productName = "Metro S25 Vertical Slice";

            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            report.AppendLine("GraphicsAPIs: Vulkan only");

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            report.AppendLine("ScriptingBackend: IL2CPP");

            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            report.AppendLine("Architectures: ARM64 only");

            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            int targetSdk = ResolveTargetSdk(report);
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)targetSdk;
            report.AppendLine("API levels: min 29 / target " + targetSdk + (targetSdk == 35 ? " (spec)" : " (CLI override)"));

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            report.AppendLine("Orientation: Landscape Left");

            PlayerSettings.Android.renderOutsideSafeArea = true;
            report.AppendLine("Render outside safe area: ON");

            PlayerSettings.Android.optimizedFramePacing = true;
            report.AppendLine("Optimized frame pacing: ON");

            PlayerSettings.colorSpace = ColorSpace.Linear;
            report.AppendLine("Color space: Linear");

            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);
            report.AppendLine("Managed stripping: Medium");

            // PlayerSettings.Android.targetDevices / AndroidTargetDevice were removed in Unity 6;
            // device coverage is expressed through targetArchitectures (ARM64 only) below.
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.metros25.verticalslices");
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.bundleVersion = "0.1.0";
            report.AppendLine("Package: com.metros25.verticalslices (versionCode 1)");

            PlayerSettings.Android.useCustomKeystore = false;
            report.AppendLine("Signing: debug keystore (release APK is installable, not store-ready)");

            ApplyTextureCompressionAstc(report);
            ApplyVulkanChecks(report);
        }

        /// <summary>
        /// Spec section 4.2 asks for target API 35. Unity only accepts a level whose Android SDK
        /// platform is installed in the editor's bundled SDK, so CI can override it without touching
        /// code:  customParameters: -s25TargetSdk 34
        /// </summary>
        private static int ResolveTargetSdk(StringBuilder report)
        {
            const int specTarget = 35;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (!string.Equals(args[i], "-s25TargetSdk", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                int parsed;
                if (int.TryParse(args[i + 1], out parsed) && parsed >= 29 && parsed <= 35)
                {
                    Debug.LogWarning("[S25] Target Android API overridden from the command line: " + parsed +
                                     " (spec default is " + specTarget + ")");
                    return parsed;
                }

                Debug.LogWarning("[S25] Ignoring -s25TargetSdk " + args[i + 1] + " (expected 29..35)");
            }

            return specTarget;
        }

        /// <summary>
        /// Texture compression format lives in the Android build configuration and moved between
        /// Unity versions - resolved through reflection with a clear fallback message.
        /// </summary>
        private static void ApplyTextureCompressionAstc(StringBuilder report)
        {
            // Spec section 4: ASTC texture compression for Android.
            // The documented switch is EditorUserBuildSettings.androidBuildSubtarget; the older
            // Android UserBuildSettings.AndroidBuildConfig reflection path returns null in Unity 6,
            // so it is kept only as a fallback.
            try
            {
                EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
                if (EditorUserBuildSettings.androidBuildSubtarget == MobileTextureSubtarget.ASTC)
                {
                    report.AppendLine("Texture compression: ASTC (per-texture overrides 4x4 / 6x6)");
                    return;
                }

                throw new InvalidOperationException("androidBuildSubtarget did not stick");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[S25] androidBuildSubtarget failed (" + e.Message + "), trying AndroidBuildConfig");
            }

            try
            {
                Type cfgType = Type.GetType("UnityEditor.Android.UserBuildSettings, UnityEditor.Android.Extensions") ??
                               Type.GetType("UnityEditor.Android.UserBuildSettings, UnityEditor");
                if (cfgType == null)
                {
                    throw new InvalidOperationException("UserBuildSettings type unavailable");
                }

                object config = cfgType.GetProperty("AndroidBuildConfig", BindingFlags.Public | BindingFlags.Static)
                    ?.GetValue(null);
                if (config == null)
                {
                    throw new InvalidOperationException("AndroidBuildConfig null");
                }

                PropertyInfo texFormat = config.GetType().GetProperty("textureCompressionFormat");
                if (texFormat == null)
                {
                    throw new InvalidOperationException("textureCompressionFormat property not found");
                }

                object astc = Enum.Parse(texFormat.PropertyType, "ASTC");
                texFormat.SetValue(config, astc);
                report.AppendLine("Texture compression: ASTC via AndroidBuildConfig");
            }
            catch (Exception e)
            {
                report.AppendLine("Texture compression: NOT SET automatically (" + e.Message +
                                  ") - set Build Settings > Texture Compression = ASTC manually");
                Debug.LogWarning("[S25] Texture compression fallback: " + e.Message);
            }
        }

        private static void ApplyVulkanChecks(StringBuilder report)
        {
            GraphicsDeviceType[] apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
            bool vulkanOnly = apis.Length == 1 && apis[0] == GraphicsDeviceType.Vulkan;
            report.AppendLine("Vulkan-only verified: " + (vulkanOnly ? "YES" : "NO -> " + string.Join(",", apis)));
            if (!vulkanOnly)
            {
                Debug.LogWarning("[S25] Graphics APIs are not Vulkan-only: " + string.Join(",", apis));
            }
        }

        private static void WriteReport(string reportPath, StringBuilder report)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
                File.WriteAllText(reportPath, report.ToString());
            }
            catch (Exception e)
            {
                Debug.LogError("[S25] Could not write build report: " + e.Message);
            }

            Debug.Log(report.ToString());
        }

        /// <summary>Starts mirroring the editor log into <paramref name="path"/> (best effort).</summary>
        public static void OpenLog(string path)
        {
            CloseLog();
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
                _logWriter = new StreamWriter(path, false, new UTF8Encoding(false)) { AutoFlush = true };
                Application.logMessageReceived += OnLogMessage;
                _logWriter.WriteLine("# MetroS25 build log (mirror of the editor log)");
                _logWriter.WriteLine("# Unity " + Application.unityVersion + " · batch=" + Application.isBatchMode +
                                     " · " + DateTime.UtcNow.ToString("u"));
                Debug.Log("[S25] Mirroring the editor log into " + path);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[S25] Could not open build log " + path + ": " + e.Message);
                _logWriter = null;
            }
        }

        private static void OnLogMessage(string condition, string stackTrace, LogType type)
        {
            if (_logWriter == null || _inLogHandler)
            {
                return;
            }

            _inLogHandler = true;
            try
            {
                string line = DateTime.UtcNow.ToString("HH:mm:ss.fff") + " [" + type + "] " + condition;
                lock (_logLock)
                {
                    _logWriter.WriteLine(line);
                    bool isProblem = type == LogType.Error || type == LogType.Exception || type == LogType.Assert;
                    if (isProblem && !string.IsNullOrEmpty(stackTrace))
                    {
                        _logWriter.WriteLine(stackTrace);
                    }
                }
            }
            catch
            {
                // never let logging break the build
            }
            finally
            {
                _inLogHandler = false;
            }
        }

        /// <summary>Flushes and closes the mirrored log. Safe to call more than once.</summary>
        public static void CloseLog()
        {
            if (_logWriter == null)
            {
                return;
            }

            try
            {
                Application.logMessageReceived -= OnLogMessage;
            }
            catch
            {
                // ignore
            }

            try
            {
                lock (_logLock)
                {
                    _logWriter.WriteLine("# end of log " + DateTime.UtcNow.ToString("u"));
                    _logWriter.Flush();
                    _logWriter.Dispose();
                }
            }
            catch
            {
                // ignore
            }
            finally
            {
                _logWriter = null;
            }
        }

        private static string Sha256(string path)
        {
            try
            {
                using (SHA256 sha = SHA256.Create())
                using (FileStream fs = File.OpenRead(path))
                {
                    byte[] hash = sha.ComputeHash(fs);
                    var sb = new StringBuilder(hash.Length * 2);
                    foreach (byte b in hash)
                    {
                        sb.Append(b.ToString("x2"));
                    }
                    return sb.ToString();
                }
            }
            catch (Exception e)
            {
                return "unavailable (" + e.Message + ")";
            }
        }
    }
}
