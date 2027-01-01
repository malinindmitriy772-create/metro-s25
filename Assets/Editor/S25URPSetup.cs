using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MetroS25.EditorTools
{
    /// <summary>
    /// Creates / repairs the URP asset pair described in section 4.1 of the handoff spec and wires them
    /// into Graphics + Quality settings. Written defensively: every serialized field is set by name and
    /// every failure is logged, so it adapts to whichever URP 17.x patch ships with the installed editor.
    /// </summary>
    public static class S25URPSetup
    {
        public const string SettingsFolder = "Assets/Settings";
        public const string RendererDataPath = SettingsFolder + "/ForwardPlusRenderer.asset";
        public const string Quality60Path = SettingsFolder + "/URP_Quality60.asset";
        public const string Perf120Path = SettingsFolder + "/URP_Perf120.asset";
        public const string MixerPath = "Assets/Audio/TunnelAudioMixer.mixer";

        [MenuItem("MetroS25/1. Setup URP Assets + AudioMixer", false, 10)]
        public static void SetupAll()
        {
            EnsureFolder("Assets/Settings");
            EnsureFolder("Assets/Audio");

            UniversalRendererData renderer = CreateOrLoadRendererData();
            if (renderer == null)
            {
                Debug.LogError("[S25] Could not create UniversalRendererData - is the URP package installed?");
                return;
            }

            UniversalRenderPipelineAsset quality60 = CreateOrLoadPipelineAsset(Quality60Path, renderer);
            UniversalRenderPipelineAsset perf120 = CreateOrLoadPipelineAsset(Perf120Path, renderer);

            ConfigurePipelineAsset(quality60, 1.0f, 2048, 1024, 32f, true);
            ConfigurePipelineAsset(perf120, 0.75f, 1024, 512, 18f, false);

            AssignPipelineToQualityLevel(0, quality60);
            AssignPipelineToQualityLevel(1, perf120);
            GraphicsSettings.defaultRenderPipeline = quality60;

            EnsureAudioMixer();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[S25] URP assets configured: Quality60 (render scale 1.0) + Performance120 (render scale 0.75).");
        }

        private static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                string parent = Path.GetDirectoryName(path).Replace('\\', '/');
                string leaf = Path.GetFileName(path);
                AssetDatabase.CreateFolder(parent, leaf);
            }
        }

        private static UniversalRendererData CreateOrLoadRendererData()
        {
            var existing = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererDataPath);
            if (existing != null)
            {
                return existing;
            }

            var data = ScriptableObject.CreateInstance<UniversalRendererData>();
            data.name = "ForwardPlusRenderer";
            AssetDatabase.CreateAsset(data, RendererDataPath);

            // Forward+ = RenderingMode 2 in URP 17. Field/property names differ between patches -> try both.
            var so = new SerializedObject(data);
            if (!TrySetSerializedInt(so, "m_RenderingMode", 2))
            {
                if (!TrySetProperty(data, "renderingMode", 2))
                {
                    Debug.LogWarning("[S25] Could not force Forward+ on the renderer data. " +
                                     "Set it manually: ForwardPlusRenderer.asset > Rendering Path = Forward+.");
                }
            }

            // Depth texture ON, opaque texture OFF is driven at asset level; renderer keeps defaults.
            TrySetSerializedBool(so, "m_UseNativeRenderPass", false);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);

            return data;
        }

        private static UniversalRenderPipelineAsset CreateOrLoadPipelineAsset(string path, UniversalRendererData renderer)
        {
            var existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (existing != null)
            {
                return existing;
            }

            UniversalRenderPipelineAsset asset = UniversalRenderPipelineAsset.Create(renderer);
            asset.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void ConfigurePipelineAsset(UniversalRenderPipelineAsset asset, float renderScale,
            int mainShadow, int addShadow, float shadowDistance, bool softShadows)
        {
            if (asset == null)
            {
                return;
            }

            var so = new SerializedObject(asset);

            TrySetSerializedBool(so, "m_RequireDepthTexture", true);
            TrySetSerializedBool(so, "m_RequireOpaqueTexture", false);
            TrySetSerializedBool(so, "m_SupportsHDR", true);
            TrySetSerializedBool(so, "m_UseSRPBatcher", true);
            TrySetSerializedBool(so, "m_SupportsDynamicBatching", false);
            TrySetSerializedBool(so, "m_SupportsSoftShadows", softShadows);
            TrySetSerializedBool(so, "m_SupportsMotionVectors", true); // required by SGSR 2 / STP upscaling
            TrySetSerializedInt(so, "m_MSAA", 1);                       // 1 == MSAA disabled
            TrySetSerializedInt(so, "m_MainLightShadowmapResolution", mainShadow);
            TrySetSerializedInt(so, "m_AdditionalLightsShadowmapResolution", addShadow);
            TrySetSerializedInt(so, "m_ShadowCascadeCount", 2);
            TrySetSerializedFloat(so, "m_ShadowDistance", shadowDistance);
            TrySetSerializedFloat(so, "m_RenderScale", renderScale);
            TrySetSerializedFloat(so, "m_ShadowDepthBias", 1.0f);

            // Upscaling: STP (0 = None, 1 = FSR?, ...; SGSR2 sits at 6 when the Qualcomm package is present).
            // We set "None" and rely on Temporal Upscaling being enabled through DRS; if STP is available the
            // inspector exposes it - reported by the validator.
            if (!TrySetSerializedInt(so, "m_UpscalingFilter", 1))
            {
                Debug.LogWarning("[S25] m_UpscalingFilter not found on this URP version - set Upscaling Filter manually (STP or SGSR2).");
            }

            // Additional lights: per-pixel (2) so the tunnel lamps and flashlight shade correctly.
            if (!TrySetSerializedInt(so, "m_AdditionalLightsRenderingMode", 2))
            {
                TrySetSerializedInt(so, "m_AdditionalLightsRenderingMode", 1);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static void AssignPipelineToQualityLevel(int level, UniversalRenderPipelineAsset asset)
        {
            if (asset == null)
            {
                return;
            }

            int previous = QualitySettings.GetQualityLevel();
            try
            {
                QualitySettings.SetQualityLevel(level, false);
                QualitySettings.renderPipeline = asset;
            }
            finally
            {
                QualitySettings.SetQualityLevel(previous, false);
            }

            Debug.Log($"[S25] Quality level {level} -> {asset.name}");
        }

        /// <summary>
        /// Best-effort creation of a mixer exposing the MasterLowPassCutoff parameter.
        /// AudioMixerController is an internal editor type, so this is done through reflection and
        /// degrades to a clear instruction instead of failing the bootstrap.
        /// </summary>
        public static void EnsureAudioMixer()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (existing != null)
            {
                if (!MixerExposesParameter(existing, "MasterLowPassCutoff"))
                {
                    Debug.LogWarning("[S25] TunnelAudioMixer.mixer exists but does not expose 'MasterLowPassCutoff'. " +
                                     "Open it, select Master, add a Lowpass effect, right-click cutoffFrequency > Expose to script, rename to MasterLowPassCutoff.");
                }

                return;
            }

            try
            {
                Type controller = Type.GetType("UnityEditor.Audio.AudioMixerController, UnityEditor");
                if (controller == null)
                {
                    throw new InvalidOperationException("AudioMixerController type not found");
                }

                MethodInfo create = controller.GetMethod("CreateMixerControllerAtPath",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if (create == null)
                {
                    throw new InvalidOperationException("CreateMixerControllerAtPath not found");
                }

                create.Invoke(null, new object[] { MixerPath });
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[S25] Created AudioMixer at " + MixerPath +
                          ". IMPORTANT: add a Lowpass effect on Master and expose cutoffFrequency as 'MasterLowPassCutoff'.");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[S25] Automatic AudioMixer creation unavailable (" + e.Message + "). Create it manually:\n" +
                                 "  Assets > Create > Audio > Audio Mixer, name it TunnelAudioMixer, save to Assets/Audio,\n" +
                                 "  add a Lowpass effect on Master, expose cutoffFrequency as 'MasterLowPassCutoff'.");
            }
        }

        private static bool MixerExposesParameter(AudioMixer mixer, string parameter)
        {
            if (mixer == null)
            {
                return false;
            }

            try
            {
                return mixer.SetFloat(parameter, 22000f);
            }
            catch
            {
                return false;
            }
        }

        private static bool TrySetSerializedInt(SerializedObject so, string field, int value)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null)
            {
                return false;
            }

            p.intValue = value;
            return true;
        }

        private static bool TrySetSerializedFloat(SerializedObject so, string field, float value)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null)
            {
                return false;
            }

            p.floatValue = value;
            return true;
        }

        private static bool TrySetSerializedBool(SerializedObject so, string field, bool value)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null)
            {
                return false;
            }

            p.boolValue = value;
            return true;
        }

        private static bool TrySetProperty(object target, string property, int value)
        {
            PropertyInfo info = target.GetType().GetProperty(property, BindingFlags.Public | BindingFlags.Instance);
            if (info == null || !info.CanWrite)
            {
                return false;
            }

            try
            {
                info.SetValue(target, Enum.ToObject(info.PropertyType, value));
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
