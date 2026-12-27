using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ChaiThela.RailwayStation.Runtime;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ChaiThela.CameraTools
{
    /// <summary>
    /// Interactive Showcase Camera & Walkability Tester for Chai Junction (v3):
    /// - [1..6] Cinematic Camera Presets | [7] Follow Live Train (cycles all 3 trains)
    /// - [V] Toggle Walk Mode (grounded CharacterController capsule on PF1 to test stairs, FOB & ramps!)
    /// - [WASD / QE / RMB] Free-Fly or Grounded Walk | [Shift] Sprint/Fast
    /// - [F] Toggle Bokeh DOF | [B] Toggle Volumetric Light Beams | [H] Toggle HUD
    /// </summary>
    public class StationPreviewFlyCam : MonoBehaviour
    {
        public float FlySpeed = 16f;
        public float FastMultiplier = 3.2f;
        public float WalkSpeed = 5.4f;
        public float MouseSensitivity = 0.22f;

        private float _yaw;
        private float _pitch;
        private bool _showHud = true;
        private bool _dofEnabled = false;
        private bool _volumetricsEnabled = true;

        private bool _walkMode = false;
        private CharacterController _walker;
        private float _verticalVel;

        private bool _followTrainMode = false;
        private int _followTrainIdx = 0;
        private DynamicRailwayTrain[] _trains;

        private struct CamPreset
        {
            public string Name;
            public Vector3 Pos;
            public Vector3 LookAt;
        }

        private static readonly CamPreset[] Presets =
        {
            new CamPreset { Name = "1: Golden-Dusk Hero Vista",   Pos = new Vector3(-42f, 16f, -34f), LookAt = new Vector3(0f, 5f, 8f) },
            new CamPreset { Name = "2: PF1 Chai Bay Close-Up",   Pos = new Vector3(-8f, 3.0f, -4.5f), LookAt = new Vector3(12f, 2.2f, -4.8f) },
            new CamPreset { Name = "3: FOB Bridge Deck View",    Pos = new Vector3(-28f, 8.2f, -6f),  LookAt = new Vector3(-28f, 7.2f, 34f) },
            new CamPreset { Name = "4: Circular Loops Aerial",   Pos = new Vector3(0f, 135f, -95f),   LookAt = new Vector3(0f, 2f, 124f) },
            new CamPreset { Name = "5: Forecourt & Clock Tower", Pos = new Vector3(26f, 6.5f, -42f),  LookAt = new Vector3(0f, 10f, -15f) },
            new CamPreset { Name = "6: PF2/3 Island Platform",   Pos = new Vector3(38f, 3.4f, 15.8f), LookAt = new Vector3(-10f, 2.8f, 15.8f) },
        };

        private void Start()
        {
            var cam = GetComponent<Camera>();
            if (cam != null && cam.farClipPlane < 1500f) cam.farClipPlane = 1800f;
            _trains = FindObjectsByType<DynamicRailwayTrain>(FindObjectsSortMode.None);
            ApplyPreset(0);
        }

        private void OnDestroy()
        {
            if (_walker != null) Destroy(_walker.gameObject);
        }

        private void Update()
        {
            HandleHotkeys();
            if (_walkMode) UpdateWalkMode();
            else if (_followTrainMode) UpdateFollowTrainMode();
            else UpdateFreeFly();
        }

        private void HandleHotkeys()
        {
            if (WasKeyPressed(KeyCode.H)) _showHud = !_showHud;
            if (WasKeyPressed(KeyCode.F)) ToggleDof();
            if (WasKeyPressed(KeyCode.B)) ToggleVolumetrics();
            if (WasKeyPressed(KeyCode.V)) ToggleWalkMode();

            for (int i = 0; i < Presets.Length; i++)
            {
                if (WasKeyPressed(KeyCode.Alpha1 + i))
                {
                    ExitWalkAndFollow();
                    ApplyPreset(i);
                }
            }

            if (WasKeyPressed(KeyCode.Alpha7))
            {
                if (_trains == null || _trains.Length == 0)
                    _trains = FindObjectsByType<DynamicRailwayTrain>(FindObjectsSortMode.None);
                if (_trains != null && _trains.Length > 0)
                {
                    if (_walkMode) ToggleWalkMode();
                    if (_followTrainMode) _followTrainIdx = (_followTrainIdx + 1) % _trains.Length;
                    _followTrainMode = true;
                }
            }
        }

        private void ExitWalkAndFollow()
        {
            if (_walkMode) ToggleWalkMode();
            _followTrainMode = false;
        }

        private void ApplyPreset(int idx)
        {
            var p = Presets[Mathf.Clamp(idx, 0, Presets.Length - 1)];
            transform.position = p.Pos;
            transform.LookAt(p.LookAt);
            Vector3 e = transform.rotation.eulerAngles;
            _yaw = e.y;
            _pitch = e.x > 180f ? e.x - 360f : e.x;
        }

        private void ToggleWalkMode()
        {
            _walkMode = !_walkMode;
            _followTrainMode = false;
            if (_walkMode)
            {
                if (_walker == null)
                {
                    var go = new GameObject("StationPreview_WalkTester");
                    _walker = go.AddComponent<CharacterController>();
                    _walker.radius = 0.36f;
                    _walker.height = 1.76f;
                    _walker.center = new Vector3(0f, 0.88f, 0f);
                    _walker.slopeLimit = 45f;
                    _walker.stepOffset = 0.38f;
                }
                _walker.enabled = false;
                _walker.transform.position = new Vector3(-14f, 1.05f, -5.0f);
                _walker.enabled = true;
                _verticalVel = 0f;
                _yaw = -90f;
                _pitch = 4f;
            }
            else if (_walker != null)
            {
                _walker.enabled = false;
            }
        }

        private void UpdateWalkMode()
        {
            if (_walker == null) return;
            UpdateMouseLook(true);

            Vector2 move = ReadMoveAxes();
            float spd = WalkSpeed * (IsShiftHeld() ? 1.85f : 1.0f);
            Vector3 fwd = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
            Vector3 right = Quaternion.Euler(0f, _yaw, 0f) * Vector3.right;
            Vector3 horiz = (fwd * move.y + right * move.x) * spd;

            if (_walker.isGrounded)
            {
                _verticalVel = -2f;
                if (WasKeyPressed(KeyCode.Space)) _verticalVel = 5.2f;
            }
            else
            {
                _verticalVel -= 16f * Time.deltaTime;
            }

            _walker.Move((horiz + Vector3.up * _verticalVel) * Time.deltaTime);
            transform.position = _walker.transform.position + new Vector3(0f, 1.62f, 0f);
            transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }

        private void UpdateFollowTrainMode()
        {
            if (_trains == null || _trains.Length == 0 || _trains[_followTrainIdx] == null)
            {
                _followTrainMode = false;
                return;
            }
            var tr = _trains[_followTrainIdx];
            Vector3 locoPos = tr.GetLocomotiveWorldPosition();
            Vector3 fwd = tr.GetLocomotiveForward();
            Vector3 side = Vector3.Cross(Vector3.up, fwd).normalized;
            Vector3 desired = locoPos + fwd * 22f + side * 11f + Vector3.up * 7.5f;
            transform.position = Vector3.Lerp(transform.position, desired, Time.deltaTime * 4.5f);
            transform.LookAt(locoPos + Vector3.up * 2.2f);
        }

        private void UpdateFreeFly()
        {
            UpdateMouseLook(false);
            Vector2 move = ReadMoveAxes();
            float vert = (IsKeyHeld(KeyCode.E) ? 1f : 0f) - (IsKeyHeld(KeyCode.Q) ? 1f : 0f);
            float spd = FlySpeed * (IsShiftHeld() ? FastMultiplier : 1f);
            Vector3 delta = (transform.forward * move.y + transform.right * move.x + Vector3.up * vert) * spd * Time.deltaTime;
            transform.position += delta;
        }

        private void UpdateMouseLook(bool alwaysAllowLmbOrRmb)
        {
            bool rotating = IsMouseRightHeld() || (alwaysAllowLmbOrRmb && IsMouseLeftHeld());
            if (!rotating) return;
            Vector2 d = ReadMouseDelta();
            _yaw += d.x * MouseSensitivity;
            _pitch = Mathf.Clamp(_pitch - d.y * MouseSensitivity, -85f, 85f);
            transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }

        private void ToggleDof()
        {
            var vol = FindFirstObjectByType<Volume>();
            if (vol == null || vol.sharedProfile == null) return;
            if (vol.sharedProfile.TryGet<DepthOfField>(out var dof) && dof != null)
            {
                _dofEnabled = !_dofEnabled;
                dof.active = _dofEnabled;
            }
        }

        private void ToggleVolumetrics()
        {
            _volumetricsEnabled = !_volumetricsEnabled;
            var root = GameObject.Find("Station_Atmosphere_Particles");
            if (root != null) root.SetActive(_volumetricsEnabled);
        }

        private void OnGUI()
        {
            if (!_showHud) return;
            GUI.color = new Color(0.05f, 0.04f, 0.08f, 0.78f);
            GUI.Box(new Rect(14, 14, 410, 114), GUIContent.none);
            GUI.color = new Color(1f, 0.88f, 0.62f, 1f);
            string modeLabel = _walkMode ? "WALK MODE (PF1 Capsule)" : (_followTrainMode ? "FOLLOW TRAIN MODE" : "FREE-FLY CAMERA");
            GUI.Label(new Rect(24, 20, 390, 22), $"<b>CHAI JUNCTION (10x WORLD)</b>  —  {modeLabel}");
            GUI.color = Color.white;
            GUI.Label(new Rect(24, 42, 390, 20), "[1-6] Camera Presets  |  [7] Follow Train  |  [V] Walk Mode");
            GUI.Label(new Rect(24, 62, 390, 20), "[WASD/QE + RMB] Move  |  [Shift] Fast  |  [Space] Jump");
            GUI.Label(new Rect(24, 82, 390, 20), $"[F] Bokeh DOF: {(_dofEnabled ? "ON" : "OFF")}  |  [B] Volumetrics: {(_volumetricsEnabled ? "ON" : "OFF")}  |  [H] Hide HUD");
            GUI.Label(new Rect(24, 102, 390, 20), $"Pos: {transform.position.x:F1}, {transform.position.y:F1}, {transform.position.z:F1}");

            // Top-right Live Train Timetable HUD
            if (_trains != null && _trains.Length > 0)
            {
                float w = 470f;
                float h = 34f + _trains.Length * 22f;
                float x = Screen.width - w - 14f;
                GUI.color = new Color(0.05f, 0.04f, 0.08f, 0.82f);
                GUI.Box(new Rect(x, 14, w, h), GUIContent.none);
                GUI.color = new Color(1f, 0.84f, 0.35f, 1f);
                GUI.Label(new Rect(x + 12, 20, w - 24, 20), "<b>LIVE CIRCULAR RAILWAY TIMETABLE</b>");
                GUI.color = Color.white;
                for (int i = 0; i < _trains.Length; i++)
                {
                    if (_trains[i] == null) continue;
                    GUI.Label(new Rect(x + 12, 42 + i * 22, w - 24, 20), _trains[i].GetHudStatusLine());
                }
            }
        }

        // Dual Input System / Legacy Input helpers
        private static bool WasKeyPressed(KeyCode kc)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return false;
            switch (kc)
            {
                case KeyCode.H: return kb.hKey.wasPressedThisFrame;
                case KeyCode.F: return kb.fKey.wasPressedThisFrame;
                case KeyCode.B: return kb.bKey.wasPressedThisFrame;
                case KeyCode.V: return kb.vKey.wasPressedThisFrame;
                case KeyCode.Space: return kb.spaceKey.wasPressedThisFrame;
                case KeyCode.Alpha1: return kb.digit1Key.wasPressedThisFrame;
                case KeyCode.Alpha2: return kb.digit2Key.wasPressedThisFrame;
                case KeyCode.Alpha3: return kb.digit3Key.wasPressedThisFrame;
                case KeyCode.Alpha4: return kb.digit4Key.wasPressedThisFrame;
                case KeyCode.Alpha5: return kb.digit5Key.wasPressedThisFrame;
                case KeyCode.Alpha6: return kb.digit6Key.wasPressedThisFrame;
                case KeyCode.Alpha7: return kb.digit7Key.wasPressedThisFrame;
                default: return false;
            }
#else
            return Input.GetKeyDown(kc);
#endif
        }

        private static bool IsKeyHeld(KeyCode kc)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return false;
            switch (kc)
            {
                case KeyCode.W: return kb.wKey.isPressed;
                case KeyCode.S: return kb.sKey.isPressed;
                case KeyCode.A: return kb.aKey.isPressed;
                case KeyCode.D: return kb.dKey.isPressed;
                case KeyCode.Q: return kb.qKey.isPressed;
                case KeyCode.E: return kb.eKey.isPressed;
                default: return false;
            }
#else
            return Input.GetKey(kc);
#endif
        }

        private static bool IsShiftHeld()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);
#else
            return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif
        }

        private static Vector2 ReadMoveAxes()
        {
            float x = (IsKeyHeld(KeyCode.D) ? 1f : 0f) - (IsKeyHeld(KeyCode.A) ? 1f : 0f);
            float y = (IsKeyHeld(KeyCode.W) ? 1f : 0f) - (IsKeyHeld(KeyCode.S) ? 1f : 0f);
            return new Vector2(x, y);
        }

        private static bool IsMouseRightHeld()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.rightButton.isPressed;
#else
            return Input.GetMouseButton(1);
#endif
        }

        private static bool IsMouseLeftHeld()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.isPressed;
#else
            return Input.GetMouseButton(0);
#endif
        }

        private static Vector2 ReadMouseDelta()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
#else
            return new Vector2(Input.GetAxis("Mouse X") * 12f, Input.GetAxis("Mouse Y") * 12f);
#endif
        }
    }
}
