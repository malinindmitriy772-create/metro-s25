using UnityEngine;
using MetroS25.Player;
using MetroS25.Survival;
using MetroS25.Weapons;

namespace MetroS25.Audio
{
    /// <summary>
    /// Atmospheric audio controller: tunnel ambience, random water drips,
    /// muffled gas-mask breathing scaled by sprint/low filter, bolt clicks, and dynamo crank loop.
    /// </summary>
    public sealed class AtmosphereAudioController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FirstPersonController playerFps;
        [SerializeField] private GasMaskSystem gasMask;
        [SerializeField] private FlashlightAndDynamo flashlight;
        [SerializeField] private WeaponBase[] weapons;

        [Header("Audio Sources")]
        [SerializeField] private AudioSource tunnelAmbientSource;
        [SerializeField] private AudioSource waterDripSource;
        [SerializeField] private AudioSource maskBreathSource;
        [SerializeField] private AudioSource dynamoCrankSource;
        [SerializeField] private AudioSource sfxOneShotSource;

        [Header("Clips")]
        [SerializeField] private AudioClip[] waterDripClips;
        [SerializeField] private AudioClip dryFireBoltClickClip;
        [SerializeField] private AudioClip maskToggleClip;
        [SerializeField] private AudioClip maskWipeClip;
        [SerializeField] private AudioClip filterSwapClip;

        [Header("Drip Timing")]
        [SerializeField] private float minDripInterval = 2.5f;
        [SerializeField] private float maxDripInterval = 8.5f;

        private float _nextDripTime;

        private void OnEnable()
        {
            if (gasMask != null)
            {
                gasMask.OnMaskToggled += HandleMaskToggled;
                gasMask.OnWipeStarted += HandleMaskWipe;
                gasMask.OnFilterSwapped += HandleFilterSwap;
            }

            if (flashlight != null)
            {
                flashlight.OnDynamoStateChanged += HandleDynamoStateChanged;
            }

            if (weapons != null)
            {
                for (int i = 0; i < weapons.Length; i++)
                {
                    if (weapons[i] != null)
                    {
                        weapons[i].OnDryFire += HandleDryFire;
                    }
                }
            }
        }

        private void OnDisable()
        {
            if (gasMask != null)
            {
                gasMask.OnMaskToggled -= HandleMaskToggled;
                gasMask.OnWipeStarted -= HandleMaskWipe;
                gasMask.OnFilterSwapped -= HandleFilterSwap;
            }

            if (flashlight != null)
            {
                flashlight.OnDynamoStateChanged -= HandleDynamoStateChanged;
            }

            if (weapons != null)
            {
                for (int i = 0; i < weapons.Length; i++)
                {
                    if (weapons[i] != null)
                    {
                        weapons[i].OnDryFire -= HandleDryFire;
                    }
                }
            }
        }

        private void Start()
        {
            if (tunnelAmbientSource != null && !tunnelAmbientSource.isPlaying)
            {
                tunnelAmbientSource.loop = true;
                tunnelAmbientSource.Play();
            }

            _nextDripTime = Time.time + Random.Range(minDripInterval, maxDripInterval);
        }

        private void Update()
        {
            UpdateWaterDrips();
            UpdateMaskBreathing();
        }

        private void UpdateWaterDrips()
        {
            if (waterDripSource == null || waterDripClips == null || waterDripClips.Length == 0)
            {
                return;
            }

            if (Time.time >= _nextDripTime)
            {
                AudioClip clip = waterDripClips[Random.Range(0, waterDripClips.Length)];
                waterDripSource.pitch = Random.Range(0.88f, 1.15f);
                waterDripSource.PlayOneShot(clip, Random.Range(0.28f, 0.6f));
                _nextDripTime = Time.time + Random.Range(minDripInterval, maxDripInterval);
            }
        }

        private void UpdateMaskBreathing()
        {
            if (maskBreathSource == null || gasMask == null)
            {
                return;
            }

            bool shouldPlay = gasMask.IsMaskOn;
            if (shouldPlay && !maskBreathSource.isPlaying)
            {
                maskBreathSource.loop = true;
                maskBreathSource.Play();
            }
            else if (!shouldPlay && maskBreathSource.isPlaying)
            {
                maskBreathSource.Stop();
            }

            if (shouldPlay)
            {
                float sprintFactor = playerFps != null && playerFps.IsSprinting ? 1f : 0f;
                float lowFilterFactor = 1f - gasMask.FilterNormalized;
                float exertion = Mathf.Clamp01(sprintFactor * 0.65f + lowFilterFactor * 0.85f);

                maskBreathSource.pitch = Mathf.Lerp(0.92f, 1.42f, exertion);
                maskBreathSource.volume = Mathf.Lerp(0.32f, 0.82f, exertion);
            }
        }

        private void HandleMaskToggled(bool _) => PlayOneShot(maskToggleClip, 0.7f);
        private void HandleMaskWipe() => PlayOneShot(maskWipeClip, 0.65f);
        private void HandleFilterSwap() => PlayOneShot(filterSwapClip, 0.85f);
        private void HandleDryFire() => PlayOneShot(dryFireBoltClickClip, 0.8f);

        private void HandleDynamoStateChanged(bool isCharging)
        {
            if (dynamoCrankSource == null)
            {
                return;
            }

            if (isCharging && !dynamoCrankSource.isPlaying)
            {
                dynamoCrankSource.loop = true;
                dynamoCrankSource.Play();
            }
            else if (!isCharging && dynamoCrankSource.isPlaying)
            {
                dynamoCrankSource.Stop();
            }
        }

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (sfxOneShotSource != null && clip != null)
            {
                sfxOneShotSource.PlayOneShot(clip, volume);
            }
        }
    }
}
