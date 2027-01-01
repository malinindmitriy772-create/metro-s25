using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using MetroS25.Core;

namespace MetroS25.Survival
{
    /// <summary>
    /// Diegetic health feedback without an HP bar: pulsing crimson vignette,
    /// low-pass AudioMixer cutoff, and Android VibrationEffect haptics.
    /// </summary>
    public sealed class DiegeticHealthSystem : MonoBehaviour, IDamageable
    {
        [Header("Health")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float regenDelaySeconds = 4.5f;
        [SerializeField] private float regenPerSecond = 8f;

        [Header("Diegetic Feedback")]
        [SerializeField] private Image damageVignetteImage;
        [SerializeField] private AudioMixer masterMixer;
        [SerializeField] private string lowPassParamName = "MasterLowPassCutoff";
        [SerializeField] private float healthyCutoffHz = 22000f;
        [SerializeField] private float criticalCutoffHz = 520f;
        [SerializeField] private GasMaskSystem gasMask;

        public bool IsAlive => _health > 0f;
        public float HealthNormalized => Mathf.Clamp01(_health / Mathf.Max(1f, maxHealth));

        private float _health;
        private float _lastDamageTime;
        private float _impactFlash;
        private float _lastCutoffHz = float.NaN;
        private bool _mixerWarned;
        private Color _vignetteColor = new Color(0.55f, 0.02f, 0.02f, 0f);

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _vibrator;
        private AndroidJavaClass _vibrationEffectClass;
#endif

        private void Awake()
        {
            _health = maxHealth;
            InitAndroidHaptics();
        }

        private void InitAndroidHaptics()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                _vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect");
            }
            catch
            {
                _vibrator = null;
            }
#endif
        }

        public void TriggerHaptic(long milliseconds, int amplitude = 160)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_vibrator != null && _vibrationEffectClass != null)
            {
                try
                {
                    int clampedAmp = Mathf.Clamp(amplitude, 1, 255);
                    using var effect = _vibrationEffectClass.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, clampedAmp);
                    _vibrator.Call("vibrate", effect);
                }
                catch
                {
                    // Device vibrator unavailable or restricted by battery saver
                }
            }
#endif
        }

        public void ApplyDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, GameObject instigator)
        {
            if (!IsAlive)
            {
                return;
            }

            _health = Mathf.Max(0f, _health - amount);
            _lastDamageTime = Time.time;
            _impactFlash = Mathf.Clamp01(_impactFlash + amount / 45f);

            if (gasMask != null && gasMask.IsMaskOn)
            {
                gasMask.AddDamageToMask(Mathf.Clamp01(amount / 110f));
            }

            TriggerHaptic(75, Mathf.RoundToInt(Mathf.Lerp(90f, 255f, amount / 50f)));
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (IsAlive && Time.time - _lastDamageTime >= regenDelaySeconds && _health < maxHealth)
            {
                _health = Mathf.Min(maxHealth, _health + regenPerSecond * dt);
            }

            _impactFlash = Mathf.MoveTowards(_impactFlash, 0f, dt * 1.8f);
            float missing = 1f - HealthNormalized;
            float pulse = missing > 0.2f ? (0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.Lerp(3f, 8f, missing))) : 0f;

            if (damageVignetteImage != null)
            {
                float alpha = Mathf.Clamp01(_impactFlash * 0.55f + missing * (0.28f + 0.34f * pulse));
                _vignetteColor.a = alpha;
                damageVignetteImage.color = _vignetteColor;
            }

            if (masterMixer != null)
            {
                float cutoff = Mathf.Lerp(healthyCutoffHz, criticalCutoffHz, Mathf.Pow(missing, 1.3f));

                // Only push to the mixer when the value actually moved (SetFloat is a native call).
                if (float.IsNaN(_lastCutoffHz) || Mathf.Abs(cutoff - _lastCutoffHz) >= 5f)
                {
                    _lastCutoffHz = cutoff;
                    if (!masterMixer.SetFloat(lowPassParamName, cutoff) && !_mixerWarned)
                    {
                        // AudioMixer.SetFloat returns false when the parameter is not exposed.
                        _mixerWarned = true;
                        Debug.LogWarning("[S25] AudioMixer parameter '" + lowPassParamName +
                                         "' is not exposed - see docs/MISSING_ASSETS_AND_FINDINGS.md checklist.");
                    }
                }
            }
        }
    }
}
