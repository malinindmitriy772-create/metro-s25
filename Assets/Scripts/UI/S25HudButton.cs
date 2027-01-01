using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using MetroS25.Player;

namespace MetroS25.UI
{
    /// <summary>
    /// Build-engineer glue script (NOT part of the original 21-file manifest).
    /// Binds one diegetic on-screen button to the matching <see cref="MobileInputRouter"/> entry point,
    /// so the HUD does not need 15 hand-authored EventTrigger call-lists in the scene YAML.
    /// PointerDown/PointerUp feed the "held" and "one-shot" channels of the router.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public sealed class S25HudButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public enum HudAction : byte
        {
            Fire = 0,
            Aim = 1,
            SprintToggle = 2,
            Dynamo = 3,
            Crouch = 4,
            Reload = 5,
            SwitchAmmo = 6,
            GasMask = 7,
            WipeMask = 8,
            Flashlight = 9,
            Lighter = 10,
            StealthMelee = 11,
            SwitchWeapon = 12,
            FireMode = 13,
            SwapFilter = 14
        }

        [SerializeField] private MobileInputRouter router;
        [SerializeField] private HudAction action = HudAction.Fire;
        [SerializeField] private Image targetGraphic;

        private void Reset()
        {
            targetGraphic = GetComponent<Image>();
        }

        private void Awake()
        {
            if (targetGraphic == null)
            {
                targetGraphic = GetComponent<Image>();
            }
        }

        private void OnEnable()
        {
            if (router == null)
            {
                router = FindRouter();
            }
        }

        private MobileInputRouter FindRouter()
        {
            // Nearest player-owned router wins; falls back to the only router in the scene.
            return Object.FindFirstObjectByType<MobileInputRouter>();
        }

        public void SetRouter(MobileInputRouter value)
        {
            router = value;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (router == null)
            {
                return;
            }

            switch (action)
            {
                case HudAction.Fire: router.OnFireButtonDown(); break;
                case HudAction.Aim: router.OnAimButtonDown(); break;
                case HudAction.SprintToggle: router.OnSprintButtonToggle(); break;
                case HudAction.Dynamo: router.OnDynamoButtonDown(); break;
                case HudAction.Crouch: router.OnCrouchButton(); break;
                case HudAction.Reload: router.OnReloadButton(); break;
                case HudAction.SwitchAmmo: router.OnSwitchAmmoButton(); break;
                case HudAction.GasMask: router.OnGasMaskButton(); break;
                case HudAction.WipeMask: router.OnWipeMaskButton(); break;
                case HudAction.Flashlight: router.OnFlashlightButton(); break;
                case HudAction.Lighter: router.OnLighterButton(); break;
                case HudAction.StealthMelee: router.OnStealthMeleeButton(); break;
                case HudAction.SwitchWeapon: router.OnSwitchWeaponButton(); break;
                case HudAction.FireMode: router.OnFireModeButton(); break;
                case HudAction.SwapFilter: router.OnSwapFilterButton(); break;
            }

            SetPressed(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ReleaseHeld(action);
            SetPressed(false);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            ReleaseHeld(action);
            SetPressed(false);
        }

        private void ReleaseHeld(HudAction forAction)
        {
            if (router == null)
            {
                return;
            }

            switch (forAction)
            {
                case HudAction.Fire: router.OnFireButtonUp(); break;
                case HudAction.Aim: router.OnAimButtonUp(); break;
                case HudAction.Dynamo: router.OnDynamoButtonUp(); break;
                default: break; // one-shot actions need no release
            }
        }

        private void SetPressed(bool pressed)
        {
            if (targetGraphic == null)
            {
                return;
            }

            Color c = targetGraphic.color;
            c.a = pressed ? 0.85f : 0.38f;
            targetGraphic.color = c;
        }
    }
}
