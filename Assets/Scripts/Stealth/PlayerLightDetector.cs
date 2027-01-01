using UnityEngine;
using MetroS25.Survival;

namespace MetroS25.Stealth
{
    /// <summary>
    /// Dynamically computes player illumination (0..1) from nearby active lights,
    /// player flashlight, and trench lighter, with line-of-sight checks.
    /// Zero-GC using a cached array of tunnel lights.
    /// </summary>
    public sealed class PlayerLightDetector : MonoBehaviour
    {
        [SerializeField] private Transform samplePoint;
        [SerializeField] private FlashlightAndDynamo flashlight;
        [SerializeField] private LighterController lighter;
        [SerializeField] private Light[] sceneLights;
        [SerializeField] private float ambientBaseline = 0.06f;
        [SerializeField] private float updateIntervalSeconds = 0.12f;
        [SerializeField] private LayerMask occlusionMask = ~0;

        public float LightLevel { get; private set; }

        private float _nextSampleTime;

        public void SetSceneLights(Light[] lights)
        {
            sceneLights = lights;
        }

        private void Update()
        {
            if (Time.time < _nextSampleTime)
            {
                return;
            }

            _nextSampleTime = Time.time + updateIntervalSeconds;
            RecomputeLightLevel();
        }

        private void RecomputeLightLevel()
        {
            Vector3 pos = samplePoint != null ? samplePoint.position : transform.position;
            float accum = ambientBaseline;

            if (flashlight != null && flashlight.IsOn && flashlight.ChargeNormalized > 0.05f)
            {
                accum += 0.35f;
            }

            if (lighter != null && lighter.IsLit)
            {
                accum += 0.25f;
            }

            if (sceneLights != null)
            {
                for (int i = 0; i < sceneLights.Length; i++)
                {
                    Light l = sceneLights[i];
                    if (l == null || !l.enabled || l.intensity <= 0.05f || l.type == LightType.Directional)
                    {
                        continue;
                    }

                    Vector3 toLight = l.transform.position - pos;
                    float sqrDist = toLight.sqrMagnitude;
                    float range = l.range;
                    if (sqrDist > range * range)
                    {
                        continue;
                    }

                    float dist = Mathf.Sqrt(sqrDist);
                    float attenuation = 1f - Mathf.Clamp01(dist / Mathf.Max(0.1f, range));
                    if (attenuation <= 0.02f)
                    {
                        continue;
                    }

                    if (Physics.Raycast(pos, toLight / dist, dist - 0.1f, occlusionMask, QueryTriggerInteraction.Ignore))
                    {
                        continue;
                    }

                    accum += attenuation * attenuation * Mathf.Clamp01(l.intensity * 0.18f);
                }
            }

            LightLevel = Mathf.Clamp01(accum);
        }
    }
}
