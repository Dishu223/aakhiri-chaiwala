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

        // FOV punch (used by GameJuiceFX & TimingNeedleUI)
        private float _fovPunchOffset;
        private float _fovPunchDecay = 8f;

        // Movement un-trap / snap-back watchdog
        private readonly Collider[] _overlapBuf = new Collider[24];
        private float _stuckMoveTimer;
        private Collider _lastBlockingCollider;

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

        private void Start()
        {
            SanitizePlayerPhysics();
            UnstickFromEnclosingColliders();
        }

        private void SanitizePlayerPhysics()
        {
            if (_cc == null) return;
            _cc.enabled = true;
            _cc.minMoveDistance = 0f;
            if (_cc.skinWidth < 0.04f || _cc.skinWidth > 0.15f) _cc.skinWidth = 0.08f;
            if (_cc.stepOffset < 0.25f) _cc.stepOffset = 0.35f;

            // Ensure no Animator root motion pulls the player back to origin
            var anims = GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < anims.Length; i++)
            {
                if (anims[i] != null) anims[i].applyRootMotion = false;
            }

            // Disable any stray Rigidbody on the player root that would fight CharacterController
            var rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
            }

            // Ignore any non-trigger child colliders attached under Player_Chaiwala (e.g. avatar body/held props)
            var childCols = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < childCols.Length; i++)
            {
                var c = childCols[i];
                if (c == null || c == _cc) continue;
                Physics.IgnoreCollision(_cc, c, true);
            }
        }

        private void UnstickFromEnclosingColliders()
        {
            if (_cc == null || !_cc.enabled) return;

            Vector3 worldCenter = transform.TransformPoint(_cc.center);
            float half = Mathf.Max(0.1f, _cc.height * 0.5f - _cc.radius);
            Vector3 p1 = worldCenter + Vector3.up * (half * 0.85f);
            Vector3 p2 = worldCenter - Vector3.up * (half * 0.65f); // Keep clear of ground plane beneath feet

            int hits = Physics.OverlapCapsuleNonAlloc(p1, p2, _cc.radius * 0.92f, _overlapBuf, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
            {
                var col = _overlapBuf[i];
                if (col == null || col == _cc) continue;
                if (col.gameObject.name == "ChaiThela_SafetyGroundCollider") continue;

                // Never ignore flat floor colliders below feet
                if (col.bounds.max.y <= transform.position.y + 0.18f) continue;

                // If this collider is a child of the player OR its bounding box encloses the player's torso, ignore it!
                bool isChild = col.transform.IsChildOf(transform);
                bool enclosesTorso = col.bounds.Contains(worldCenter);
                if (isChild || enclosesTorso)
                {
                    Physics.IgnoreCollision(_cc, col, true);
                    Debug.Log($"[PlayerController] Freed player from enclosing/overlapping collider: '{col.gameObject.name}' (bounds={col.bounds.size})");
                }
            }

            // If a specific collider kept blocking horizontal movement while overlapping torso, ignore it too
            if (_lastBlockingCollider != null && _lastBlockingCollider != _cc &&
                _lastBlockingCollider.gameObject.name != "ChaiThela_SafetyGroundCollider" &&
                _lastBlockingCollider.bounds.max.y > transform.position.y + 0.25f &&
                _lastBlockingCollider.bounds.Contains(worldCenter))
            {
                Physics.IgnoreCollision(_cc, _lastBlockingCollider, true);
                Debug.Log($"[PlayerController] Freed player from blocking collider: '{_lastBlockingCollider.gameObject.name}'");
                _lastBlockingCollider = null;
            }
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit == null || hit.collider == null) return;
            // Record horizontal blockers (not floor normals pointing mostly up)
            if (Mathf.Abs(hit.normal.y) < 0.55f)
                _lastBlockingCollider = hit.collider;
        }

        public void SetCursorFree(bool free)
        {
            _cursorFree = free;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }

        public bool IsCursorFree => _cursorFree;

        public void PunchFov(float deltaFov, float decayRate = 8f)
        {
            _fovPunchOffset = Mathf.Clamp(_fovPunchOffset + deltaFov, -15f, 18f);
            if (decayRate > 0.1f) _fovPunchDecay = decayRate;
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

            Vector3 posBefore = transform.position;
            Vector3 velocity = move * targetSpeed;
            velocity.y = _verticalVel;
            _cc.Move(velocity * Time.deltaTime);

            // Watchdog: if player holds WASD but horizontal position is frozen/snapping back, unstick automatically!
            if (move.sqrMagnitude > 0.1f && Time.deltaTime > 0.0001f)
            {
                Vector2 movedXZ = new Vector2(transform.position.x - posBefore.x, transform.position.z - posBefore.z);
                if (movedXZ.magnitude < 0.001f)
                {
                    _stuckMoveTimer += Time.deltaTime;
                    if (_stuckMoveTimer >= 0.18f)
                    {
                        _stuckMoveTimer = 0f;
                        SanitizePlayerPhysics();
                        UnstickFromEnclosingColliders();
                    }
                }
                else
                {
                    _stuckMoveTimer = 0f;
                }
            }
            else
            {
                _stuckMoveTimer = 0f;
            }

            // Subtle sprint + juice FOV punch
            _fovPunchOffset = Mathf.Lerp(_fovPunchOffset, 0f, Time.deltaTime * _fovPunchDecay);
            if (_cam != null)
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, (sprintHeld ? SprintFov : BaseFov) + _fovPunchOffset, Time.deltaTime * 10f);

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
