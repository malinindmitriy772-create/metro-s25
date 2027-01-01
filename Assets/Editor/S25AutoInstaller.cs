using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MetroS25.EditorTools
{
    /// <summary>
    /// One-shot project bootstrap. Runs automatically the first time the project is opened
    /// (and can be re-run from the menu), because three things cannot be stored as hand-authored
    /// YAML reliably: the URP asset pair, the AudioMixer, and the baked NavMesh.
    ///
    /// Steps: URP assets -> quality levels -> scene finishing (package components, NavMesh, bindings).
    /// The completion marker lives in ProjectSettings so a fresh clone bootstraps again.
    /// </summary>
    [InitializeOnLoad]
    public static class S25AutoInstaller
    {
        private const string MarkerPath = "ProjectSettings/S25BootstrapDone.txt";

        static S25AutoInstaller()
        {
            // Defer: AssetDatabase is not ready during the static constructor.
            EditorApplication.delayCall += RunIfNeeded;
        }

        [MenuItem("MetroS25/0. Run Full Bootstrap (URP + Scene + NavMesh)", false, 1)]
        public static void RunFullBootstrap()
        {
            Debug.Log("[S25] === Full bootstrap start ===");
            S25URPSetup.SetupAll();
            S25SceneTools.FinishScene();
            WriteMarker();
            AssetDatabase.SaveAssets();
            Debug.Log("[S25] === Full bootstrap complete === " +
                      "Next: open Assets/Scenes/TunnelVerticalSlice.unity and press Play, or build via MetroS25/Build.");
        }

        private static void RunIfNeeded()
        {
            if (File.Exists(MarkerPath))
            {
                return;
            }

            if (Application.isBatchMode && System.Environment.GetEnvironmentVariable("S25_BOOTSTRAP_IN_BATCH") != "1")
            {
                // In batch builds the build script itself calls the bootstrap, so skip the auto path.
                return;
            }

            Debug.Log("[S25] First import detected - running one-shot bootstrap.");
            RunFullBootstrap();
        }

        private static void WriteMarker()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
                File.WriteAllText(MarkerPath,
                    "MetroS25 bootstrap completed by S25AutoInstaller.\n" +
                    "Delete this file to force a re-bootstrap on next editor load.\n" +
                    "Re-run manually: menu MetroS25 > 0. Run Full Bootstrap.\n");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[S25] Could not write bootstrap marker: " + e.Message);
            }
        }

        [MenuItem("MetroS25/Open Tunnel Scene", false, 200)]
        public static void OpenScene()
        {
            EditorSceneManager.OpenScene(S25SceneTools.ScenePath, OpenSceneMode.Single);
        }
    }
}
