using UnityEngine;

namespace MetroS25.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MobileInputRouter input;
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private Transform weaponRig;

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 3.2f;
        [SerializeField] private float crouchSpeed = 1.65f;
        [SerializeField] private float sprintSpeed = 5.4f;
        [SerializeField] private float acceleration = 11f;
        [SerializeField] private float gravity = -18f;

        [Header("Crouch")]
        [SerializeField] private float standingHeight = 1.78f;
        [SerializeField] private float crouchingHeight = 1.12f;
        [SerializeField] private float standingCameraY = 1.60f;
        [SerializeField] private float crouchingCameraY = 0.96f;
        [SerializeField] private float crouchTransitionSpeed = 9f;

        [Header("Camera Feel")]
        [SerializeField] private float maxPitchDegrees = 82f;
        [SerializeField] private float bobFrequencyWalk = 7.5f;
        [SerializeField] private float bobFrequencySprint = 11.5f;
        [SerializeField] private float bobAmplitudeWalk = 0.032f;
        [SerializeField] private float bobAmplitudeSprint = 0.058f;
        [SerializeField] private float strafeRollDegrees = 1.8f;
        [SerializeField] private float weaponSwayAmount = 0.015f;
        [SerializeField] private float weaponSwaySmoothing = 10f;
        [SerializeField] private float recoilRecoverySpeed = 12f;

        public bool IsCrouching { get; private set; }
        public bool IsSprinting { get; private set; }
        public float CurrentSpeedRatio { get; private set; }
        public float NoiseLevel { get; private set; }

        private CharacterController _cc;
        private float _pitch;
        private float _verticalVelocity;
        private Vector3 _horizontalVelocity;
        private float _bobTimer;
        private float _currentCameraY;
        private float _currentRoll;
        private Vector2 _recoilOffset;
        private Vector2 _recoilVelocity;
        private Vector3 _weaponRigBasePos;
        private Vector3 _currentWeaponSway;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _currentCameraY = standingCameraY;
            if (weaponRig != null)
            {
                _weaponRigBasePos = weaponRig.localPosition;
            }
        }

        public void AddRecoil(float pitchKickDegrees, float yawKickDegrees)
        {
            _recoilVelocity.x += pitchKickDegrees;
            _recoilVelocity.y += yawKickDegrees;
        }

        private void Update()
        {
            if (input == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            HandleCrouchToggle();
            HandleLook(dt);
            HandleMovement(dt);
            HandleCameraEffects(dt);
        }

        private void HandleCrouchToggle()
        {
            if (input.CrouchPressedThisFrame)
            {
                IsCrouching = !IsCrouching;
            }
        }

        private void HandleLook(float dt)
        {
            Vector2 delta = input.LookDelta;

            // Recoil spring decay
            _recoilOffset = Vector2.Lerp(_recoilOffset, Vector2.zero, 1f - Mathf.Exp(-recoilRecoverySpeed * dt));
            _recoilOffset += _recoilVelocity * dt * 10f;
            _recoilVelocity = Vector2.Lerp(_recoilVelocity, Vector2.zero, 1f - Mathf.Exp(-recoilRecoverySpeed * 1.4f * dt));

            float yaw = delta.x + (_recoilVelocity.y * dt * 6f);
            transform.Rotate(Vector3.up, yaw, Space.Self);

            _pitch = Mathf.Clamp(_pitch - delta.y - (_recoilVelocity.x * dt * 6f), -maxPitchDegrees, maxPitchDegrees);

            float targetRoll = -input.MoveInput.x * strafeRollDegrees * (IsSprinting ? 1.25f : 0.8f);
            _currentRoll = Mathf.Lerp(_currentRoll, targetRoll, 1f - Mathf.Exp(-8f * dt));

            if (cameraPivot != null)
            {
                cameraPivot.localRotation = Quaternion.Euler(_pitch - _recoilOffset.x * 0.2f, _recoilOffset.y * 0.1f, _currentRoll);
            }

            if (weaponRig != null)
            {
                Vector3 swayTarget = new Vector3(
                    Mathf.Clamp(-delta.x * weaponSwayAmount * 0.08f, -0.04f, 0.04f),
                    Mathf.Clamp(-delta.y * weaponSwayAmount * 0.08f, -0.04f, 0.04f),
                    0f);
                _currentWeaponSway = Vector3.Lerp(_currentWeaponSway, swayTarget, 1f - Mathf.Exp(-weaponSwaySmoothing * dt));
                weaponRig.localPosition = _weaponRigBasePos + _currentWeaponSway;
            }
        }

        private void HandleMovement(float dt)
        {
            Vector2 move = input.MoveInput;
            IsSprinting = input.SprintHeld && !IsCrouching && move.y > 0.35f && !input.AimHeld;

            float targetSpeed = IsCrouching ? crouchSpeed : (IsSprinting ? sprintSpeed : walkSpeed);
            Vector3 desiredDir = transform.right * move.x + transform.forward * move.y;
            Vector3 desiredVel = desiredDir * targetSpeed;

            _horizontalVelocity = Vector3.Lerp(_horizontalVelocity, desiredVel, 1f - Mathf.Exp(-acceleration * dt));

            if (_cc.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }
            _verticalVelocity += gravity * dt;

            Vector3 velocity = _horizontalVelocity;
            velocity.y = _verticalVelocity;
            _cc.Move(velocity * dt);

            float speed = new Vector2(_horizontalVelocity.x, _horizontalVelocity.z).magnitude;
            CurrentSpeedRatio = Mathf.Clamp01(speed / Mathf.Max(0.1f, sprintSpeed));
            NoiseLevel = IsCrouching ? CurrentSpeedRatio * 0.2f : (IsSprinting ? 1f : CurrentSpeedRatio * 0.55f);

            float targetHeight = IsCrouching ? crouchingHeight : standingHeight;
            _cc.height = Mathf.Lerp(_cc.height, targetHeight, 1f - Mathf.Exp(-crouchTransitionSpeed * dt));
            _cc.center = new Vector3(0f, _cc.height * 0.5f, 0f);
        }

        private void HandleCameraEffects(float dt)
        {
            if (cameraPivot == null)
            {
                return;
            }

            float targetY = IsCrouching ? crouchingCameraY : standingCameraY;
            _currentCameraY = Mathf.Lerp(_currentCameraY, targetY, 1f - Mathf.Exp(-crouchTransitionSpeed * dt));

            float bobOffset = 0f;
            if (CurrentSpeedRatio > 0.08f && _cc.isGrounded)
            {
                float freq = IsSprinting ? bobFrequencySprint : bobFrequencyWalk;
                float amp = IsSprinting ? bobAmplitudeSprint : (IsCrouching ? bobAmplitudeWalk * 0.5f : bobAmplitudeWalk);
                _bobTimer += dt * freq * (0.4f + CurrentSpeedRatio);
                bobOffset = Mathf.Sin(_bobTimer) * amp;
            }
            else
            {
                _bobTimer = 0f;
            }

            Vector3 localPos = cameraPivot.localPosition;
            localPos.y = _currentCameraY + bobOffset;
            cameraPivot.localPosition = localPos;
        }
    }
}
