using UnityEngine;
using MetroS25.Stealth;

namespace MetroS25.Survival
{
    /// <summary>
    /// Diegetic wrist watch: rotates filter timer hands and updates stealth visibility LED.
    /// </summary>
    public sealed class WristWatchController : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [Header("References")]
        [SerializeField] private GasMaskSystem gasMask;
        [SerializeField] private PlayerLightDetector lightDetector;
        [SerializeField] private Transform minuteHand;
        [SerializeField] private Transform secondHand;
        [SerializeField] private Renderer stealthLedRenderer;

        [Header("LED Colors")]
        [SerializeField] private Color hiddenColor = new Color(0.15f, 1f, 0.3f, 1f);
        [SerializeField] private Color cautionColor = new Color(1f, 0.72f, 0.1f, 1f);
        [SerializeField] private Color exposedColor = new Color(1f, 0.12f, 0.08f, 1f);
        [SerializeField] private float emissionIntensity = 2.6f;

        private MaterialPropertyBlock _ledBlock;

        private void Awake()
        {
            _ledBlock = new MaterialPropertyBlock();
        }

        private void Update()
        {
            UpdateHands();
            UpdateStealthLed();
        }

        private void UpdateHands()
        {
            if (gasMask == null)
            {
                return;
            }

            float remaining = gasMask.FilterTimeRemaining;
            float minutes = remaining / 60f;
            float seconds = remaining % 60f;

            if (minuteHand != null)
            {
                // 3-minute dial mapped cleanly over 180 degrees
                float minAngle = Mathf.Lerp(-90f, 90f, Mathf.Clamp01(minutes / 3f));
                minuteHand.localRotation = Quaternion.Euler(0f, 0f, -minAngle);
            }

            if (secondHand != null)
            {
                float secAngle = (seconds / 60f) * 360f;
                secondHand.localRotation = Quaternion.Euler(0f, 0f, -secAngle);
            }
        }

        private void UpdateStealthLed()
        {
            if (stealthLedRenderer == null || lightDetector == null)
            {
                return;
            }

            float lightLevel = lightDetector.LightLevel;
            Color targetColor;
            if (lightLevel < 0.3f)
            {
                targetColor = hiddenColor;
            }
            else if (lightLevel < 0.65f)
            {
                targetColor = cautionColor;
            }
            else
            {
                targetColor = exposedColor;
            }

            stealthLedRenderer.GetPropertyBlock(_ledBlock);
            _ledBlock.SetColor(EmissionColorId, targetColor * emissionIntensity);
            stealthLedRenderer.SetPropertyBlock(_ledBlock);
        }
    }
}
