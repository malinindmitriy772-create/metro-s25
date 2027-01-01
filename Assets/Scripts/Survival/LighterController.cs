using UnityEngine;
using MetroS25.Player;

namespace MetroS25.Survival
{
    /// <summary>
    /// Off-hand trench lighter usable simultaneously alongside weapons.
    /// Provides warm flickering light in close quarters and boosts player illumination slightly.
    /// </summary>
    public sealed class LighterController : MonoBehaviour
    {
        [SerializeField] private MobileInputRouter input;
        [SerializeField] private Light flameLight;
        [SerializeField] private GameObject flameVisual;
        [SerializeField] private float baseIntensity = 3.2f;
        [SerializeField] private float flickerAmount = 0.7f;
        [SerializeField] private float flickerSpeed = 12f;

        public bool IsLit { get; private set; }

        private float _seed;

        private void Awake()
        {
            _seed = Random.Range(0f, 50f);
            SetLit(false);
        }

        public void SetLit(bool lit)
        {
            IsLit = lit;
            if (flameLight != null) flameLight.enabled = lit;
            if (flameVisual != null) flameVisual.SetActive(lit);
        }

        private void Update()
        {
            if (input != null && input.ToggleLighterPressedThisFrame)
            {
                SetLit(!IsLit);
            }

            if (IsLit && flameLight != null)
            {
                float n = Mathf.PerlinNoise(_seed, Time.time * flickerSpeed);
                flameLight.intensity = baseIntensity + (n - 0.5f) * 2f * flickerAmount;
            }
        }
    }
}
