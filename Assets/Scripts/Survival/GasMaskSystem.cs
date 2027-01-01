using System;
using UnityEngine;
using MetroS25.Player;

namespace MetroS25.Survival
{
    /// <summary>
    /// Diegetic gas mask system: toggle equip animation timer, 180s filter countdown,
    /// spare filter swap, glass cracks on damage, condensation/dirt buildup, and manual wipe shader mask.
    /// </summary>
    public sealed class GasMaskSystem : MonoBehaviour
    {
        private static readonly int MaskOpacityId = Shader.PropertyToID("_MaskOpacity");
        private static readonly int CondensationId = Shader.PropertyToID("_Condensation");
        private static readonly int CrackLevelId = Shader.PropertyToID("_CrackLevel");
        private static readonly int WipeProgressId = Shader.PropertyToID("_WipeProgress");
        private static readonly int BreathFogId = Shader.PropertyToID("_BreathFog");

        [Header("References")]
        [SerializeField] private MobileInputRouter input;
        [SerializeField] private Material gasMaskGlassMaterial;
        [SerializeField] private GameObject gasMaskOverlayObject;

        [Header("Filter & Durability")]
        [SerializeField] private float maxFilterSeconds = 180f;
        [SerializeField] private int spareFilters = 3;
        [SerializeField] private float condensationRatePerSecond = 0.014f;
        [SerializeField] private float wipeDuration = 0.55f;
        [SerializeField] private float equipTransitionDuration = 0.45f;

        public bool IsMaskOn { get; private set; }
        public float FilterTimeRemaining { get; private set; }
        public float FilterNormalized => Mathf.Clamp01(FilterTimeRemaining / Mathf.Max(1f, maxFilterSeconds));
        public float CrackLevel => _crackLevel;
        public int SpareFilters => spareFilters;
        public bool IsSuffocating => !IsMaskOn || FilterTimeRemaining <= 0.1f;

        public event Action<bool> OnMaskToggled;
        public event Action OnFilterSwapped;
        public event Action OnWipeStarted;

        private float _equipBlend;
        private float _condensation;
        private float _crackLevel;
        private float _wipeTimer;
        private bool _isWiping;
        private float _breathPhase;

        private void Awake()
        {
            FilterTimeRemaining = maxFilterSeconds;
            IsMaskOn = false;
            _equipBlend = 0f;
            PushShaderProperties();
        }

        public void AddDamageToMask(float normalizedDamage)
        {
            if (!IsMaskOn)
            {
                return;
            }

            _crackLevel = Mathf.Clamp01(_crackLevel + normalizedDamage);
            _condensation = Mathf.Clamp01(_condensation + normalizedDamage * 0.35f);
        }

        public void AddDirtSplash(float amount)
        {
            if (IsMaskOn)
            {
                _condensation = Mathf.Clamp01(_condensation + amount);
            }
        }

        public void AddSpareFilter(int count = 1)
        {
            spareFilters = Mathf.Max(0, spareFilters + count);
        }

        public void ToggleMask()
        {
            IsMaskOn = !IsMaskOn;
            OnMaskToggled?.Invoke(IsMaskOn);
        }

        public void TrySwapFilter()
        {
            if (!IsMaskOn || spareFilters <= 0)
            {
                return;
            }

            spareFilters--;
            FilterTimeRemaining = maxFilterSeconds;
            OnFilterSwapped?.Invoke();
        }

        public void StartWipe()
        {
            if (!IsMaskOn || _isWiping)
            {
                return;
            }

            _isWiping = true;
            _wipeTimer = 0f;
            OnWipeStarted?.Invoke();
        }

        private void Update()
        {
            if (input != null)
            {
                if (input.ToggleGasMaskPressedThisFrame) ToggleMask();
                if (input.WipeMaskPressedThisFrame) StartWipe();
                if (input.SwapFilterPressedThisFrame) TrySwapFilter();
            }

            float dt = Time.deltaTime;
            float targetBlend = IsMaskOn ? 1f : 0f;
            _equipBlend = Mathf.MoveTowards(_equipBlend, targetBlend, dt / Mathf.Max(0.05f, equipTransitionDuration));

            if (gasMaskOverlayObject != null)
            {
                gasMaskOverlayObject.SetActive(_equipBlend > 0.01f);
            }

            if (IsMaskOn)
            {
                FilterTimeRemaining = Mathf.Max(0f, FilterTimeRemaining - dt);
                _condensation = Mathf.Clamp01(_condensation + condensationRatePerSecond * dt);

                float breathRate = FilterNormalized < 0.25f ? 3.2f : 1.65f;
                _breathPhase += dt * breathRate;

                if (_isWiping)
                {
                    _wipeTimer += dt;
                    float progress = Mathf.Clamp01(_wipeTimer / Mathf.Max(0.1f, wipeDuration));
                    _condensation = Mathf.Lerp(_condensation, 0.02f, progress * dt * 6f);
                    if (progress >= 1f)
                    {
                        _isWiping = false;
                        _condensation = 0f;
                    }
                }
            }

            PushShaderProperties();
        }

        private void PushShaderProperties()
        {
            if (gasMaskGlassMaterial == null)
            {
                return;
            }

            gasMaskGlassMaterial.SetFloat(MaskOpacityId, _equipBlend);
            gasMaskGlassMaterial.SetFloat(CondensationId, _condensation);
            gasMaskGlassMaterial.SetFloat(CrackLevelId, _crackLevel);
            gasMaskGlassMaterial.SetFloat(WipeProgressId, _isWiping ? Mathf.Clamp01(_wipeTimer / Mathf.Max(0.1f, wipeDuration)) : 0f);
            float breathFog = IsMaskOn ? (0.12f + 0.14f * (0.5f + 0.5f * Mathf.Sin(_breathPhase))) : 0f;
            gasMaskGlassMaterial.SetFloat(BreathFogId, breathFog);
        }
    }
}
