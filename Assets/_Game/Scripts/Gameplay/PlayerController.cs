using UnityEngine;
using UnityEngine.InputSystem;

namespace ChaiThela.Gameplay
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        [Header("Movement")]
        public float WalkSpeed = 4.2f;
        public float SprintSpeed = 6.9f;
        public float PushCartSpeed = 2.2f;
        public float JumpHeight = 1.22f;
        public float Gravity = -18f;
        public float MouseSensitivity = 0.14f;

        [Header("Camera & Bob")]
        public Transform CameraPivot;
        public float StandingEyeHeight = 1.62f;
        public float CrouchEyeHeight = 1.12f;
        public float BobFrequency = 9.5f;
        public float BobAmplitude = 0.032f;
        public float BaseFov = 68f;
        public float SprintFov = 75f;

        public bool ControlsLocked { get; set; }
        public bool IsPushingThela { get; set; }
        public bool IsSprinting { get; private set; }

        private CharacterController _cc;
        private Camera _cam;
        private float _yaw;
        private float _pitch;
        private float _verticalVel;
        private float _bobTimer;
        private float _currentEyeHeight;
        private bool _cursorFree;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _cc = GetComponent<CharacterController>();
            _cam = GetComponentInChildren<Camera>();
            _yaw = transform.eulerAngles.y;
            _currentEyeHeight = StandingEyeHeight;
            SetCursorFree(false);
        }

        public void SetCursorFree(bool free)
        {
            _cursorFree = free;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }

        public bool IsCursorFree => _cursorFree;
        private float _fovPunchOffset;
        private float _fovPunchDecay = 9f;

        public void PunchFov(float deltaDegrees, float decaySpeed = 9f)
        {
            _fovPunchOffset = Mathf.Clamp(deltaDegrees, -6f, 8f);
            _fovPunchDecay = Mathf.Max(2f, decaySpeed);
        }

        private void Update()
        {
            if (ControlsLocked || _cursorFree)
            {
                IsSprinting = false;
                ApplyGravityOnly();
                return;
            }

            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null || mouse == null) return;

            // Mouse look
            Vector2 delta = mouse.delta.ReadValue() * MouseSensitivity;
            _yaw += delta.x;
            _pitch = Mathf.Clamp(_pitch - delta.y, -78f, 78f);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (CameraPivot != null)
                CameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);

            // Movement
            float moveX = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f)
                        - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
            float moveZ = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f)
                        - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);

            Vector3 move = (transform.right * moveX + transform.forward * moveZ);
            if (move.sqrMagnitude > 1f) move.Normalize();

            bool crouch = kb.leftCtrlKey.isPressed;
            bool sprintHeld = kb.leftShiftKey.isPressed && !crouch && !IsPushingThela && moveZ > 0.1f;
            IsSprinting = sprintHeld;

            float targetSpeed = IsPushingThela ? PushCartSpeed : (sprintHeld ? SprintSpeed : WalkSpeed);
            if (crouch) targetSpeed *= 0.55f;

            if (_cc.isGrounded && _verticalVel < 0f) _verticalVel = -2f;
            bool canJump = !IsPushingThela && (PlayerInteractor.Instance == null || !PlayerInteractor.Instance.IsUsingTimingNeedle);
            if (_cc.isGrounded && canJump && kb.spaceKey.wasPressedThisFrame)
            {
                _verticalVel = Mathf.Sqrt(JumpHeight * -2f * Gravity);
                Audio.ProceduralAudioBank.Instance?.PlayPop();
            }
            _verticalVel += Gravity * Time.deltaTime;

            Vector3 velocity = move * targetSpeed;
            velocity.y = _verticalVel;
            _cc.Move(velocity * Time.deltaTime);

            // Subtle sprint FOV punch
            if (_cam != null)
                _fovPunchOffset = Mathf.Lerp(_fovPunchOffset, 0f, Time.unscaledDeltaTime * _fovPunchDecay);
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, (sprintHeld ? SprintFov : BaseFov) + _fovPunchOffset, Time.unscaledDeltaTime * 12f);

            // Subtle head bob & crouch height
            float targetHeight = crouch ? CrouchEyeHeight : StandingEyeHeight;
            _currentEyeHeight = Mathf.Lerp(_currentEyeHeight, targetHeight, Time.deltaTime * 10f);
            float bobOffset = 0f;
            if (_cc.isGrounded && move.sqrMagnitude > 0.05f)
            {
                float freqMult = sprintHeld ? 1.38f : (IsPushingThela ? 0.65f : 1f);
                _bobTimer += Time.deltaTime * BobFrequency * freqMult;
                bobOffset = Mathf.Sin(_bobTimer) * BobAmplitude * (sprintHeld ? 1.35f : (IsPushingThela ? 0.6f : 1f));
            }
            if (CameraPivot != null)
                CameraPivot.localPosition = new Vector3(0f, _currentEyeHeight + bobOffset, 0f);
        }

        private void ApplyGravityOnly()
        {
            if (_cc == null) return;
            if (_cc.isGrounded && _verticalVel < 0f) _verticalVel = -2f;
            _verticalVel += Gravity * Time.deltaTime;
            _cc.Move(new Vector3(0f, _verticalVel, 0f) * Time.deltaTime);
        }
    }
}
