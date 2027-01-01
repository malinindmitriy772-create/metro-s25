using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace MetroS25.Player
{
    /// <summary>
    /// Combines virtual left joystick, right touch look zone, UI action buttons,
    /// calibrated gyroscope fine-aiming, and Unity Input System gamepad controls.
    /// Applies Safe Area padding for Galaxy S25 punch-hole camera cutout (2340x1080).
    /// </summary>
    public sealed class MobileInputRouter : MonoBehaviour
    {
        [Header("Safe Area")]
        [SerializeField] private RectTransform hudSafeAreaRoot;

        [Header("Sensitivity & Gyro")]
        [SerializeField] private float touchLookSensitivity = 0.14f;
        [SerializeField] private float gamepadLookSensitivity = 165f;
        [SerializeField] private bool gyroscopeEnabled = true;
        [SerializeField] private float gyroSensitivity = 18f;
        [SerializeField] private float gyroSmoothing = 14f;
        [SerializeField] private float gyroDeadzone = 0.025f;

        [Header("Touch Zone Split")]
        [Range(0.25f, 0.6f)]
        [SerializeField] private float leftJoystickScreenSplit = 0.42f;
        [SerializeField] private float joystickMaxRadiusPixels = 135f;

        [Header("On-screen Stick (optional visuals)")]
        [SerializeField] private RectTransform joystickBase;
        [SerializeField] private RectTransform joystickKnob;

        // Public polled states (Zero-GC)
        public Vector2 MoveInput { get; private set; }
        public Vector2 LookDelta { get; private set; }
        public bool FireHeld { get; private set; }
        public bool FirePressedThisFrame { get; private set; }
        public bool AimHeld { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool CrouchPressedThisFrame { get; private set; }
        public bool ReloadPressedThisFrame { get; private set; }
        public bool SwitchAmmoPressedThisFrame { get; private set; }
        public bool ToggleGasMaskPressedThisFrame { get; private set; }
        public bool WipeMaskPressedThisFrame { get; private set; }
        public bool ToggleFlashlightPressedThisFrame { get; private set; }
        public bool DynamoChargeHeld { get; private set; }
        public bool ToggleLighterPressedThisFrame { get; private set; }
        public bool StealthMeleePressedThisFrame { get; private set; }
        public bool SwitchWeaponPressedThisFrame { get; private set; }
        public bool ToggleFireModePressedThisFrame { get; private set; }
        public bool SwapFilterPressedThisFrame { get; private set; }

        private const int GyroCalibrationSamples = 15;

        private int _moveFingerId = -1;
        private int _lookFingerId = -1;
        private Vector2 _moveOrigin;
        private Vector2 _touchMove;
        private Vector2 _touchLookAccum;
        private Vector2 _smoothedGyro;
        private Vector3 _gyroBias;
        private Vector3 _gyroBiasAccum;
        private int _gyroBiasSamples;
        private bool _gyroCalibrated;
        private Vector2 _joystickHome;
        private Rect _lastSafeArea;

        private bool _uiFireHeld;
        private bool _uiFireJustPressed;
        private bool _uiAimHeld;
        private bool _uiSprintHeld;
        private bool _uiDynamoHeld;
        private bool _uiCrouch;
        private bool _uiReload;
        private bool _uiSwitchAmmo;
        private bool _uiToggleMask;
        private bool _uiWipeMask;
        private bool _uiToggleFlashlight;
        private bool _uiToggleLighter;
        private bool _uiMelee;
        private bool _uiSwitchWeapon;
        private bool _uiToggleFireMode;
        private bool _uiSwapFilter;

        private void OnEnable()
        {
            ApplySafeArea();
            EnableGyroscopeIfSupported();
        }

        private void EnableGyroscopeIfSupported()
        {
            if (UnityEngine.InputSystem.Gyroscope.current != null && gyroscopeEnabled)
            {
                InputSystem.EnableDevice(UnityEngine.InputSystem.Gyroscope.current);
            }
        }

        public void CalibrateGyroscope()
        {
            // Restart the bias measurement: the next GyroCalibrationSamples frames are averaged,
            // which is far more stable than latching a single (possibly noisy) sample.
            _gyroBiasAccum = Vector3.zero;
            _gyroBiasSamples = 0;
            _gyroBias = Vector3.zero;
            _gyroCalibrated = false;
        }

        public void SetGyroscopeEnabled(bool enabled)
        {
            gyroscopeEnabled = enabled;
            if (enabled)
            {
                EnableGyroscopeIfSupported();
            }
            else
            {
                _smoothedGyro = Vector2.zero;
            }
        }

        private void Update()
        {
            if (Screen.safeArea != _lastSafeArea)
            {
                ApplySafeArea();
            }

            ResetOneShotFlags();
            ReadTouchControls();
            ReadGamepadAndKeyboard();
            ConsumeUiButtons();
        }

        private void ResetOneShotFlags()
        {
            FirePressedThisFrame = false;
            CrouchPressedThisFrame = false;
            ReloadPressedThisFrame = false;
            SwitchAmmoPressedThisFrame = false;
            ToggleGasMaskPressedThisFrame = false;
            WipeMaskPressedThisFrame = false;
            ToggleFlashlightPressedThisFrame = false;
            ToggleLighterPressedThisFrame = false;
            StealthMeleePressedThisFrame = false;
            SwitchWeaponPressedThisFrame = false;
            ToggleFireModePressedThisFrame = false;
            SwapFilterPressedThisFrame = false;
            LookDelta = Vector2.zero;
        }

        private void ApplySafeArea()
        {
            if (hudSafeAreaRoot == null)
            {
                return;
            }

            Rect safe = Screen.safeArea;
            _lastSafeArea = safe;

            Vector2 anchorMin = safe.position;
            Vector2 anchorMax = safe.position + safe.size;
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            hudSafeAreaRoot.anchorMin = anchorMin;
            hudSafeAreaRoot.anchorMax = anchorMax;
            hudSafeAreaRoot.offsetMin = Vector2.zero;
            hudSafeAreaRoot.offsetMax = Vector2.zero;
        }

        private void Awake()
        {
            if (joystickKnob != null)
            {
                _joystickHome = joystickKnob.anchoredPosition;
            }
        }

        private void ReadTouchControls()
        {
            _touchLookAccum = Vector2.zero;

            if (Touchscreen.current == null)
            {
                _touchMove = Vector2.zero;
                return;
            }

            var touches = Touchscreen.current.touches;
            float splitX = Screen.width * leftJoystickScreenSplit;

            for (int i = 0; i < touches.Count; i++)
            {
                var touch = touches[i];
                var phase = touch.phase.ReadValue();
                int fingerId = touch.touchId.ReadValue();
                Vector2 pos = touch.position.ReadValue();

                if (phase == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(fingerId))
                    {
                        continue;
                    }

                    if (pos.x < splitX && _moveFingerId == -1)
                    {
                        _moveFingerId = fingerId;
                        _moveOrigin = pos;
                        _touchMove = Vector2.zero;
                    }
                    else if (pos.x >= splitX && _lookFingerId == -1)
                    {
                        _lookFingerId = fingerId;
                    }
                }
                else if (phase == UnityEngine.InputSystem.TouchPhase.Moved ||
                         phase == UnityEngine.InputSystem.TouchPhase.Stationary)
                {
                    if (fingerId == _moveFingerId)
                    {
                        Vector2 offset = pos - _moveOrigin;
                        float invRadius = 1f / Mathf.Max(1f, joystickMaxRadiusPixels);
                        _touchMove = Vector2.ClampMagnitude(offset * invRadius, 1f);
                    }
                    else if (fingerId == _lookFingerId)
                    {
                        _touchLookAccum += touch.delta.ReadValue() * touchLookSensitivity;
                    }
                }
                else if (phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                         phase == UnityEngine.InputSystem.TouchPhase.Canceled)
                {
                    if (fingerId == _moveFingerId)
                    {
                        _moveFingerId = -1;
                        _touchMove = Vector2.zero;
                    }
                    else if (fingerId == _lookFingerId)
                    {
                        _lookFingerId = -1;
                    }
                }
            }

            Vector2 gyroDelta = ReadGyroDelta();
            LookDelta += _touchLookAccum + gyroDelta;
            UpdateJoystickVisual();
        }

        /// <summary>
        /// Moves the cosmetic knob with the finger. Purely visual: the input itself is already
        /// produced by _touchMove, so a missing/absent knob changes nothing functionally.
        /// </summary>
        private void UpdateJoystickVisual()
        {
            if (joystickKnob == null)
            {
                return;
            }

            Vector2 home = joystickBase != null ? joystickBase.anchoredPosition : _joystickHome;
            joystickKnob.anchoredPosition = home + _touchMove * Mathf.Max(1f, joystickMaxRadiusPixels);
        }

        private Vector2 ReadGyroDelta()
        {
            if (!gyroscopeEnabled || UnityEngine.InputSystem.Gyroscope.current == null)
            {
                return Vector2.zero;
            }

            Vector3 raw = UnityEngine.InputSystem.Gyroscope.current.angularVelocity.ReadValue();
            if (!_gyroCalibrated)
            {
                _gyroBiasAccum += raw;
                _gyroBiasSamples++;
                _gyroBias = _gyroBiasAccum / Mathf.Max(1, _gyroBiasSamples);
                if (_gyroBiasSamples >= GyroCalibrationSamples)
                {
                    _gyroCalibrated = true;
                }
            }

            Vector3 corrected = raw - _gyroBias;
            // In landscape left/right on phone: yaw around Y or X depending on orientation;
            // using -corrected.y for horizontal look and corrected.x for vertical pitch fine-aim.
            Vector2 target = new Vector2(-corrected.y, corrected.x);
            if (target.sqrMagnitude < gyroDeadzone * gyroDeadzone)
            {
                target = Vector2.zero;
            }

            float blend = 1f - Mathf.Exp(-gyroSmoothing * Time.unscaledDeltaTime);
            _smoothedGyro = Vector2.Lerp(_smoothedGyro, target * (gyroSensitivity * Time.unscaledDeltaTime), blend);
            return _smoothedGyro;
        }

        private void ReadGamepadAndKeyboard()
        {
            Vector2 move = _touchMove;
            bool fireHeld = _uiFireHeld;
            bool aimHeld = _uiAimHeld;
            bool sprintHeld = _uiSprintHeld;
            bool dynamoHeld = _uiDynamoHeld;

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 stickMove = pad.leftStick.ReadValue();
                if (stickMove.sqrMagnitude > move.sqrMagnitude)
                {
                    move = stickMove;
                }

                Vector2 stickLook = pad.rightStick.ReadValue();
                if (stickLook.sqrMagnitude > 0.0025f)
                {
                    LookDelta += stickLook * (gamepadLookSensitivity * Time.unscaledDeltaTime);
                }

                fireHeld |= pad.rightTrigger.isPressed;
                if (pad.rightTrigger.wasPressedThisFrame) FirePressedThisFrame = true;
                aimHeld |= pad.leftTrigger.isPressed;
                sprintHeld |= pad.leftStickButton.isPressed;
                if (pad.buttonEast.wasPressedThisFrame) CrouchPressedThisFrame = true;
                if (pad.buttonWest.wasPressedThisFrame) ReloadPressedThisFrame = true;
                if (pad.buttonNorth.wasPressedThisFrame) SwitchWeaponPressedThisFrame = true;
                if (pad.dpad.up.wasPressedThisFrame) SwitchAmmoPressedThisFrame = true;
                if (pad.dpad.left.wasPressedThisFrame) ToggleGasMaskPressedThisFrame = true;
                if (pad.dpad.down.wasPressedThisFrame) WipeMaskPressedThisFrame = true;
                if (pad.dpad.right.wasPressedThisFrame) ToggleFlashlightPressedThisFrame = true;
                dynamoHeld |= pad.leftShoulder.isPressed;
                if (pad.rightShoulder.wasPressedThisFrame) StealthMeleePressedThisFrame = true;
                if (pad.selectButton.wasPressedThisFrame) ToggleLighterPressedThisFrame = true;
            }

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                Vector2 kbMove = Vector2.zero;
                if (kb.wKey.isPressed) kbMove.y += 1f;
                if (kb.sKey.isPressed) kbMove.y -= 1f;
                if (kb.aKey.isPressed) kbMove.x -= 1f;
                if (kb.dKey.isPressed) kbMove.x += 1f;
                if (kbMove.sqrMagnitude > 0.01f)
                {
                    move = kbMove.normalized;
                }

                sprintHeld |= kb.leftShiftKey.isPressed;
                if (kb.cKey.wasPressedThisFrame) CrouchPressedThisFrame = true;
                if (kb.rKey.wasPressedThisFrame) ReloadPressedThisFrame = true;
                if (kb.qKey.wasPressedThisFrame) SwitchAmmoPressedThisFrame = true;
                if (kb.gKey.wasPressedThisFrame) ToggleGasMaskPressedThisFrame = true;
                if (kb.tKey.wasPressedThisFrame) WipeMaskPressedThisFrame = true;
                if (kb.fKey.wasPressedThisFrame) ToggleFlashlightPressedThisFrame = true;
                dynamoHeld |= kb.hKey.isPressed;
                if (kb.lKey.wasPressedThisFrame) ToggleLighterPressedThisFrame = true;
                if (kb.vKey.wasPressedThisFrame) StealthMeleePressedThisFrame = true;
                if (kb.digit1Key.wasPressedThisFrame || kb.digit2Key.wasPressedThisFrame) SwitchWeaponPressedThisFrame = true;
                if (kb.bKey.wasPressedThisFrame) ToggleFireModePressedThisFrame = true;
                if (kb.xKey.wasPressedThisFrame) SwapFilterPressedThisFrame = true;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 mouseDelta = mouse.delta.ReadValue();
                if (mouseDelta.sqrMagnitude > 0.0001f && _lookFingerId == -1)
                {
                    LookDelta += mouseDelta * touchLookSensitivity;
                }

                fireHeld |= mouse.leftButton.isPressed;
                if (mouse.leftButton.wasPressedThisFrame) FirePressedThisFrame = true;
                aimHeld |= mouse.rightButton.isPressed;
            }

            MoveInput = Vector2.ClampMagnitude(move, 1f);
            FireHeld = fireHeld;
            AimHeld = aimHeld;
            SprintHeld = sprintHeld;
            DynamoChargeHeld = dynamoHeld;
        }

        private void ConsumeUiButtons()
        {
            if (_uiFireJustPressed) { FirePressedThisFrame = true; _uiFireJustPressed = false; }
            if (_uiCrouch) { CrouchPressedThisFrame = true; _uiCrouch = false; }
            if (_uiReload) { ReloadPressedThisFrame = true; _uiReload = false; }
            if (_uiSwitchAmmo) { SwitchAmmoPressedThisFrame = true; _uiSwitchAmmo = false; }
            if (_uiToggleMask) { ToggleGasMaskPressedThisFrame = true; _uiToggleMask = false; }
            if (_uiWipeMask) { WipeMaskPressedThisFrame = true; _uiWipeMask = false; }
            if (_uiToggleFlashlight) { ToggleFlashlightPressedThisFrame = true; _uiToggleFlashlight = false; }
            if (_uiToggleLighter) { ToggleLighterPressedThisFrame = true; _uiToggleLighter = false; }
            if (_uiMelee) { StealthMeleePressedThisFrame = true; _uiMelee = false; }
            if (_uiSwitchWeapon) { SwitchWeaponPressedThisFrame = true; _uiSwitchWeapon = false; }
            if (_uiToggleFireMode) { ToggleFireModePressedThisFrame = true; _uiToggleFireMode = false; }
            if (_uiSwapFilter) { SwapFilterPressedThisFrame = true; _uiSwapFilter = false; }
        }

        // UI Button Hooks (bind directly to mobile HUD EventTrigger / Button)
        public void OnFireButtonDown() { _uiFireHeld = true; _uiFireJustPressed = true; }
        public void OnFireButtonUp() { _uiFireHeld = false; }
        public void OnAimButtonDown() { _uiAimHeld = true; }
        public void OnAimButtonUp() { _uiAimHeld = false; }
        public void OnSprintButtonToggle() { _uiSprintHeld = !_uiSprintHeld; }
        public void OnDynamoButtonDown() { _uiDynamoHeld = true; }
        public void OnDynamoButtonUp() { _uiDynamoHeld = false; }
        public void OnCrouchButton() { _uiCrouch = true; }
        public void OnReloadButton() { _uiReload = true; }
        public void OnSwitchAmmoButton() { _uiSwitchAmmo = true; }
        public void OnGasMaskButton() { _uiToggleMask = true; }
        public void OnWipeMaskButton() { _uiWipeMask = true; }
        public void OnFlashlightButton() { _uiToggleFlashlight = true; }
        public void OnLighterButton() { _uiToggleLighter = true; }
        public void OnStealthMeleeButton() { _uiMelee = true; }
        public void OnSwitchWeaponButton() { _uiSwitchWeapon = true; }
        public void OnFireModeButton() { _uiToggleFireMode = true; }
        public void OnSwapFilterButton() { _uiSwapFilter = true; }
    }
}
