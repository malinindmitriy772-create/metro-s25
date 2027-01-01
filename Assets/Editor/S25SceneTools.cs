using System;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using MetroS25.AI;
using MetroS25.Audio;
using MetroS25.Core;
using MetroS25.Performance;
using MetroS25.Player;
using MetroS25.Stealth;
using MetroS25.Survival;
using MetroS25.Weapons;

namespace MetroS25.EditorTools
{
    /// <summary>
    /// Finishes the scene work that cannot be stored reliably as hand-written YAML:
    /// injects package-provided components (NavMeshSurface, InputSystemUIInputModule,
    /// UniversalAdditionalCameraData), bakes the tunnel NavMesh, and binds asset references
    /// (URP asset, AudioMixer, glass material) into the MonoBehaviour fields.
    /// All steps are idempotent - safe to run on every build.
    /// </summary>
    public static class S25SceneTools
    {
        public const string ScenePath = "Assets/Scenes/TunnelVerticalSlice.unity";
        public const string NavMeshAssetPath = "Assets/Scenes/TunnelNavMesh.asset";
        public const string TunnelRootName = "Tunnel";

        [MenuItem("MetroS25/2. Finish Scene (components + NavMesh + bindings)", false, 20)]
        public static void FinishScene()
        {
            if (!System.IO.File.Exists(ScenePath))
            {
                Debug.LogError("[S25] Scene not found: " + ScenePath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            EnsureInputSystemEventModule();
            EnsureCameraData();
            EnsureNavMeshSurfaceAndBake();
            BindAssetReferences();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[S25] Scene finished and saved: " + ScenePath);
        }

        [MenuItem("MetroS25/3. Bake NavMesh Only", false, 21)]
        public static void BakeNavMeshOnly()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EnsureNavMeshSurfaceAndBake();
            EditorSceneManager.SaveOpenScenes();
        }

        private static void EnsureInputSystemEventModule()
        {
            EventSystem es = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                var go = new GameObject("EventSystem");
                es = go.AddComponent<EventSystem>();
                Debug.Log("[S25] Created EventSystem.");
            }

            Type moduleType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (moduleType == null)
            {
                Debug.LogWarning("[S25] Input System package not found - UI buttons will not respond to touch.");
                return;
            }

            // Remove the legacy standalone module (throws at runtime when Active Input Handling = Input System only).
            BaseInputModule standAlone = es.GetComponent<BaseInputModule>();
            if (standAlone != null && standAlone.GetType() != moduleType)
            {
                UnityEngine.Object.DestroyImmediate(standAlone);
            }

            if (es.GetComponent(moduleType) == null)
            {
                es.gameObject.AddComponent(moduleType);
                Debug.Log("[S25] Added InputSystemUIInputModule to EventSystem.");
            }
        }

        private static void EnsureCameraData()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                Debug.LogWarning("[S25] No camera tagged MainCamera found.");
                return;
            }

            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            var so = new SerializedObject(data);
            bool changed = false;

            changed |= TrySetBool(so, "m_RenderPostProcessing", true);
            changed |= TrySetBool(so, "m_RenderShadows", true);
            changed |= TrySetInt(so, "m_Antialiasing", 0);            // no TAA - upscaling handled by STP/SGSR2
            changed |= TrySetInt(so, "m_AntialiasingQuality", 2);
            changed |= TrySetInt(so, "m_RequiresDepthTextureOption", 1);
            changed |= TrySetInt(so, "m_RequiresOpaqueTextureOption", 0);

            if (changed)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(data);
                Debug.Log("[S25] Main Camera: post-processing ON, AA OFF, depth texture ON, opaque texture OFF.");
            }

            if (cam.GetComponent<AudioListener>() == null)
            {
                cam.gameObject.AddComponent<AudioListener>();
                Debug.Log("[S25] Added AudioListener to Main Camera.");
            }
        }

        private static void EnsureNavMeshSurfaceAndBake()
        {
            GameObject tunnel = GameObject.Find(TunnelRootName);
            if (tunnel == null)
            {
                Debug.LogError("[S25] Tunnel root object not found - cannot bake NavMesh.");
                return;
            }

            NavMeshSurface surface = tunnel.GetComponent<NavMeshSurface>();
            if (surface == null)
            {
                surface = tunnel.AddComponent<NavMeshSurface>();
                surface.collectObjects = NavMeshSurface.CollectObjects.Children;
                surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.RenderMeshes;
                surface.layerMask = ~0;
                Debug.Log("[S25] Added NavMeshSurface to Tunnel.");
            }

            surface.collectObjects = NavMeshSurface.CollectObjects.Children;
            surface.BuildNavMesh();

            if (surface.navMeshData != null)
            {
                string dir = "Assets/Scenes";
                if (!AssetDatabase.IsValidFolder(dir))
                {
                    AssetDatabase.CreateFolder("Assets", "Scenes");
                }

                if (AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(NavMeshAssetPath) == null)
                {
                    AssetDatabase.CreateAsset(surface.navMeshData, NavMeshAssetPath);
                }

                EditorUtility.SetDirty(surface);
                Debug.Log("[S25] NavMesh baked. Triangles/agents ready; NavMeshData at " + NavMeshAssetPath);
            }
            else
            {
                Debug.LogWarning("[S25] NavMesh bake produced no data - check tunnel colliders/meshes.");
            }
        }

        private static void BindAssetReferences()
        {
            UniversalRenderPipelineAsset urp =
                AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(S25URPSetup.Quality60Path);
            AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(S25URPSetup.MixerPath);
            Material glass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/GasMaskGlass.mat");

            var perf = UnityEngine.Object.FindFirstObjectByType<S25PerformanceManager>();
            if (perf != null && urp != null)
            {
                var so = new SerializedObject(perf);
                SerializedProperty p = so.FindProperty("urpAsset");
                if (p != null && p.objectReferenceValue == null)
                {
                    p.objectReferenceValue = urp;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    Debug.Log("[S25] Bound URP asset into S25PerformanceManager.");
                }
            }

            var health = UnityEngine.Object.FindFirstObjectByType<DiegeticHealthSystem>();
            if (health != null && mixer != null)
            {
                var so = new SerializedObject(health);
                SerializedProperty p = so.FindProperty("masterMixer");
                if (p != null && p.objectReferenceValue == null)
                {
                    p.objectReferenceValue = mixer;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    Debug.Log("[S25] Bound AudioMixer into DiegeticHealthSystem.");
                }
            }

            var mask = UnityEngine.Object.FindFirstObjectByType<GasMaskSystem>();
            if (mask != null && glass != null)
            {
                var so = new SerializedObject(mask);
                SerializedProperty p = so.FindProperty("gasMaskGlassMaterial");
                if (p != null && p.objectReferenceValue == null)
                {
                    p.objectReferenceValue = glass;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    Debug.Log("[S25] Bound GasMaskGlass material into GasMaskSystem.");
                }
            }
        }

        /// <summary>Reports every required serialized reference that is still null.</summary>
        public static List<string> CollectNullReferenceReport()
        {
            var problems = new List<string>();

            CheckRefs(problems, UnityEngine.Object.FindFirstObjectByType<FirstPersonController>(),
                "FirstPersonController", "input", "cameraPivot", "weaponRig");
            CheckRefs(problems, UnityEngine.Object.FindFirstObjectByType<MobileInputRouter>(),
                "MobileInputRouter", "hudSafeAreaRoot");
            CheckRefs(problems, UnityEngine.Object.FindFirstObjectByType<DiegeticHealthSystem>(),
                "DiegeticHealthSystem", "damageVignetteImage", "masterMixer", "gasMask");
            CheckRefs(problems, UnityEngine.Object.FindFirstObjectByType<GasMaskSystem>(),
                "GasMaskSystem", "input", "gasMaskGlassMaterial", "gasMaskOverlayObject");
            CheckRefs(problems, UnityEngine.Object.FindFirstObjectByType<FlashlightAndDynamo>(),
                "FlashlightAndDynamo", "input", "flashlightSpot", "volumetricConeObject");
            CheckRefs(problems, UnityEngine.Object.FindFirstObjectByType<LighterController>(),
                "LighterController", "input", "flameLight");
            CheckRefs(problems, UnityEngine.Object.FindFirstObjectByType<WristWatchController>(),
                "WristWatchController", "gasMask", "lightDetector", "minuteHand", "secondHand", "stealthLedRenderer");
            CheckRefs(problems, UnityEngine.Object.FindFirstObjectByType<PlayerLightDetector>(),
                "PlayerLightDetector", "samplePoint", "flashlight", "lighter");
            CheckRefs(problems, UnityEngine.Object.FindFirstObjectByType<WeaponManager>(),
                "WeaponManager", "input", "playerCamera");
            CheckRefs(problems, UnityEngine.Object.FindFirstObjectByType<S25PerformanceManager>(),
                "S25PerformanceManager", "urpAsset", "playerCameraTransform", "lightDetector");
            CheckRefs(problems, UnityEngine.Object.FindFirstObjectByType<AtmosphereAudioController>(),
                "AtmosphereAudioController", "playerFps", "gasMask", "flashlight");

            foreach (HumanoidEnemy enemy in UnityEngine.Object.FindObjectsByType<HumanoidEnemy>(FindObjectsSortMode.None))
            {
                CheckRefs(problems, enemy, "HumanoidEnemy(" + enemy.name + ")",
                    "playerTarget", "playerLight", "playerFps", "playerFlashlight", "patrolPoints", "muzzlePoint");
            }

            foreach (MutantNosalis mutant in UnityEngine.Object.FindObjectsByType<MutantNosalis>(FindObjectsSortMode.None))
            {
                CheckRefs(problems, mutant, "MutantNosalis(" + mutant.name + ")",
                    "playerTarget", "playerLight", "playerFps", "playerFlashlight", "patrolPoints");
            }

            return problems;
        }

        private static void CheckRefs(List<string> problems, UnityEngine.Object target, string label, params string[] fields)
        {
            if (target == null)
            {
                problems.Add(label + ": component not present in scene");
                return;
            }

            var so = new SerializedObject(target);
            foreach (string field in fields)
            {
                SerializedProperty p = so.FindProperty(field);
                if (p == null)
                {
                    problems.Add(label + ": serialized field '" + field + "' not found (script/field mismatch)");
                    continue;
                }

                if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue == null)
                {
                    problems.Add(label + ": reference '" + field + "' is NULL");
                }
                else if (p.isArray && p.arraySize == 0)
                {
                    problems.Add(label + ": array '" + field + "' is empty");
                }
            }
        }

        private static bool TrySetBool(SerializedObject so, string field, bool value)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null)
            {
                return false;
            }

            p.boolValue = value;
            return true;
        }

        private static bool TrySetInt(SerializedObject so, string field, int value)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null)
            {
                return false;
            }

            p.intValue = value;
            return true;
        }
    }
}
