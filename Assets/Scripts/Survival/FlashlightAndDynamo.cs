using System;
using UnityEngine;
using MetroS25.Player;

namespace MetroS25.Survival
{
    /// <summary>
    /// Tactical flashlight with battery drain, flicker at low charge,
    /// focused bright beam check (scares mutants), and manual dynamo charging mode.
    /// </summary>
    public sealed class FlashlightAndDynamo : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MobileInputRouter input;
        [SerializeField] private Light flashlightSpot;
        [SerializeField] private GameObject volumetricConeObject;

        [Header("Battery Settings")]
        [SerializeField] private float drainRatePerSecond = 0.011f;
        [SerializeField] private float dynamoChargeRatePerSecond = 0.32f;
        [SerializeField] private float maxIntensity = 18f;
        [SerializeField] private float beamRange = 24f;
        [SerializeField] private float beamHalfAngleDegrees = 22f;

        public bool IsOn { get; private set; }
        public bool IsChargingDynamo { get; private set; }
        public float ChargeNormalized { get; private set; } = 1f;
        public float EffectiveIntensity { get; private set; }

        public event Action<bool> OnToggleChanged;
        public event Action<bool> OnDynamoStateChanged;

        private float _flickerSeed;

        private void Awake()
        {
            _flickerSeed = UnityEngine.Random.Range(0f, 100f);
            IsOn = true;
            ApplyLightState();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            bool wasCharging = IsChargingDynamo;

            if (input != null)
            {
                if (input.ToggleFlashlightPressedThisFrame)
                {
                    IsOn = !IsOn;
                    OnToggleChanged?.Invoke(IsOn);
                }

                IsChargingDynamo = input.DynamoChargeHeld;
            }

            if (wasCharging != IsChargingDynamo)
            {
                OnDynamoStateChanged?.Invoke(IsChargingDynamo);
            }

            if (IsChargingDynamo)
            {
                ChargeNormalized = Mathf.Clamp01(ChargeNormalized + dynamoChargeRatePerSecond * dt);
            }
            else if (IsOn && ChargeNormalized > 0f)
            {
                ChargeNormalized = Mathf.Max(0f, ChargeNormalized - drainRatePerSecond * dt);
            }

            ApplyLightState();
        }

        private void ApplyLightState()
        {
            bool active = IsOn && ChargeNormalized > 0.005f;
            float flicker = 1f;
            if (active && ChargeNormalized < 0.25f)
            {
                float noise = Mathf.PerlinNoise(_flickerSeed, Time.time * 18f);
                flicker = noise > 0.35f ? 1f : 0.22f;
            }

            EffectiveIntensity = active ? maxIntensity * Mathf.Clamp01(ChargeNormalized * 2.2f) * flicker : 0f;

            if (flashlightSpot != null)
            {
                flashlightSpot.enabled = active;
                flashlightSpot.intensity = EffectiveIntensity;
                flashlightSpot.range = beamRange;
                flashlightSpot.spotAngle = beamHalfAngleDegrees * 2f;
            }

            if (volumetricConeObject != null)
            {
                volumetricConeObject.SetActive(active);
            }
        }

        public bool IsPointIlluminatedByBeam(Vector3 worldPoint)
        {
            if (!IsOn || ChargeNormalized < 0.15f || flashlightSpot == null)
            {
                return false;
            }

            Transform t = flashlightSpot.transform;
            Vector3 toTarget = worldPoint - t.position;
            float dist = toTarget.magnitude;
            if (dist > beamRange || dist < 0.1f)
            {
                return false;
            }

            float angle = Vector3.Angle(t.forward, toTarget / dist);
            if (angle > beamHalfAngleDegrees)
            {
                return false;
            }

            if (Physics.Raycast(t.position, toTarget / dist, out RaycastHit hit, dist))
            {
                return (hit.point - worldPoint).sqrMagnitude < 2.25f;
            }

            return true;
        }
    }
}
