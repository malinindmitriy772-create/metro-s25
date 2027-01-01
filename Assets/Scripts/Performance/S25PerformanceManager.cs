using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using MetroS25.Core;
using MetroS25.Stealth;

namespace MetroS25.Performance
{
    /// <summary>
    /// Samsung Galaxy S25 (Snapdragon 8 Elite / Adreno 830 TBDR / Vulkan 1.3) performance manager.
    /// Manages 60/120 FPS VRR target, ring-buffered frame time monitoring, Dynamic Resolution Scaling (DRS),
    /// distant light culling cache, and Quality vs Performance URP presets.
    /// </summary>
    public sealed class S25PerformanceManager : MonoBehaviour
    {
        [Header("Presets")]
        [SerializeField] private S25QualityPreset activePreset = S25QualityPreset.Quality60;
        [SerializeField] private UniversalRenderPipelineAsset urpAsset;
        [SerializeField] private Transform playerCameraTransform;
        [SerializeField] private PlayerLightDetector lightDetector;

        [Header("Dynamic Resolution Scaling (DRS)")]
        [SerializeField] private bool enableDrs = true;
        [SerializeField] private float qualityMinScale = 0.85f;
        [SerializeField] private float qualityMaxScale = 1.00f;
        [SerializeField] private float perfMinScale = 0.67f;
        [SerializeField] private float perfMaxScale = 0.75f;
        [SerializeField] private float drsAdjustInterval = 0.75f;
        [SerializeField] private float drsStep = 0.03f;

        [Header("Distant Light Culling")]
        [SerializeField] private Light[] tunnelLights;
        [SerializeField] private float lightCullDistanceQuality = 38f;
        [SerializeField] private float lightCullDistancePerformance = 26f;
        [SerializeField] private float lightCullCheckInterval = 0.25f;

        public float CurrentAverageFrameMs { get; private set; }
        public float CurrentRenderScale { get; private set; } = 1f;
        public S25QualityPreset ActivePreset => activePreset;

        private const int FrameSampleCount = 45;
        private readonly float[] _frameSamplesMs = new float[FrameSampleCount];
        private int _sampleWriteIndex;
        private float _targetFrameMs = 16.67f;
        private float _nextDrsCheckTime;
        private float _nextLightCullTime;
        private float[] _lightBaseIntensities;
        private readonly List<Light> _autoCollectedLights = new(32);

        private void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            CacheTunnelLights();
            ApplyPreset(activePreset);
        }

        private void CacheTunnelLights()
        {
            if (tunnelLights == null || tunnelLights.Length == 0)
            {
                // Auto-collect scene lights, but skip the player's own flashlight/lighter: they are
                // parented to the camera and must not be treated as cullable tunnel lamps
                // (otherwise PlayerLightDetector would count them twice).
                Light[] found = FindObjectsByType<Light>(FindObjectsSortMode.None);
                _autoCollectedLights.Clear();
                for (int i = 0; i < found.Length; i++)
                {
                    Light candidate = found[i];
                    if (candidate == null)
                    {
                        continue;
                    }

                    if (playerCameraTransform != null && candidate.transform.IsChildOf(playerCameraTransform))
                    {
                        continue;
                    }

                    _autoCollectedLights.Add(candidate);
                }

                tunnelLights = _autoCollectedLights.ToArray();
            }

            _lightBaseIntensities = new float[tunnelLights.Length];
            for (int i = 0; i < tunnelLights.Length; i++)
            {
                _lightBaseIntensities[i] = tunnelLights[i] != null ? tunnelLights[i].intensity : 0f;
            }

            if (lightDetector != null)
            {
                lightDetector.SetSceneLights(tunnelLights);
            }
        }

        public void ApplyPreset(S25QualityPreset preset)
        {
            activePreset = preset;

            if (preset == S25QualityPreset.Quality60)
            {
                Application.targetFrameRate = 60;
                _targetFrameMs = 16.67f;
                CurrentRenderScale = qualityMaxScale;
                QualitySettings.SetQualityLevel(0, true);
                if (urpAsset != null)
                {
                    urpAsset.shadowDistance = 32f;
                    urpAsset.renderScale = CurrentRenderScale;
                }
            }
            else
            {
                Application.targetFrameRate = 120;
                _targetFrameMs = 8.33f;
                CurrentRenderScale = perfMaxScale;
                QualitySettings.SetQualityLevel(1, true);
                if (urpAsset != null)
                {
                    urpAsset.shadowDistance = 18f;
                    urpAsset.renderScale = CurrentRenderScale;
                }
            }

            ScalableBufferManager.ResizeBuffers(CurrentRenderScale, CurrentRenderScale);
        }

        private void Update()
        {
            float frameMs = Time.unscaledDeltaTime * 1000f;
            _frameSamplesMs[_sampleWriteIndex] = frameMs;
            _sampleWriteIndex = (_sampleWriteIndex + 1) % FrameSampleCount;

            if (enableDrs && Time.time >= _nextDrsCheckTime)
            {
                _nextDrsCheckTime = Time.time + drsAdjustInterval;
                EvaluateAndAdjustDrs();
            }

            if (Time.time >= _nextLightCullTime)
            {
                _nextLightCullTime = Time.time + lightCullCheckInterval;
                CullDistantLights();
            }
        }

        private void EvaluateAndAdjustDrs()
        {
            float sum = 0f;
            for (int i = 0; i < FrameSampleCount; i++)
            {
                sum += _frameSamplesMs[i];
            }

            CurrentAverageFrameMs = sum / FrameSampleCount;

            float minScale = activePreset == S25QualityPreset.Quality60 ? qualityMinScale : perfMinScale;
            float maxScale = activePreset == S25QualityPreset.Quality60 ? qualityMaxScale : perfMaxScale;

            float newScale = CurrentRenderScale;
            if (CurrentAverageFrameMs > _targetFrameMs * 1.07f)
            {
                newScale = Mathf.Max(minScale, CurrentRenderScale - drsStep);
            }
            else if (CurrentAverageFrameMs < _targetFrameMs * 0.88f)
            {
                newScale = Mathf.Min(maxScale, CurrentRenderScale + drsStep);
            }

            if (!Mathf.Approximately(newScale, CurrentRenderScale))
            {
                CurrentRenderScale = newScale;
                ScalableBufferManager.ResizeBuffers(CurrentRenderScale, CurrentRenderScale);
                if (urpAsset != null)
                {
                    urpAsset.renderScale = CurrentRenderScale;
                }
            }
        }

        private void CullDistantLights()
        {
            if (playerCameraTransform == null || tunnelLights == null)
            {
                return;
            }

            Vector3 camPos = playerCameraTransform.position;
            float maxDist = activePreset == S25QualityPreset.Quality60
                ? lightCullDistanceQuality
                : lightCullDistancePerformance;
            float maxDistSqr = maxDist * maxDist;

            for (int i = 0; i < tunnelLights.Length; i++)
            {
                Light l = tunnelLights[i];
                if (l == null || l.type == LightType.Directional)
                {
                    continue;
                }

                // Keep player-attached lights always active
                if (l.transform.IsChildOf(playerCameraTransform))
                {
                    continue;
                }

                float sqrDist = (l.transform.position - camPos).sqrMagnitude;
                bool shouldEnable = sqrDist <= maxDistSqr && _lightBaseIntensities[i] > 0.01f;
                if (l.enabled != shouldEnable)
                {
                    l.enabled = shouldEnable;
                }
            }
        }
    }
}
