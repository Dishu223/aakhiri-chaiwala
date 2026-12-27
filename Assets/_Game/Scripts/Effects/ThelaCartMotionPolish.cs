using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ChaiThela.Gameplay;
using ChaiThela.Audio;

namespace ChaiThela.Effects
{
    /// <summary>
    /// Tactile Cart Movement Feel Upgrade (Step 2.12):
    /// - Fixes violent Left Shift camera jerk by reading WASD input directly with smooth damping (no position-delta feedback loop!).
    /// - Quadratic speed-based prop wobble: barely trembles when creeping slowly, rattles convincingly when moving fast or yanking!
    /// - Local-space offsets restored every frame so zero drift ever accumulates.
    /// - Pressing [X] while moving the cart gives a satisfying forward yank/shove and exits move-cart mode.
    /// </summary>
    public class ThelaCartMotionPolish : MonoBehaviour
    {
        public static ThelaCartMotionPolish Instance { get; private set; }

        [Header("Fast Push (Left Shift)")]
        [Tooltip("Extra horizontal speed added smoothly when holding Left Shift while pushing the cart (m/s).")]
        public float ShiftExtraSpeed = 1.85f;
        public float ShiftAccel = 7.5f;

        [Header("Forward Yank & Release ([X] Key)")]
        public float YankInitialSpeed = 4.0f;
        public float YankDeceleration = 3.6f;

        [Header("Prop Wobble / Rattle Feel")]
        public float MaxPosJitter = 0.0052f;
        public float MaxRotWobbleDeg = 3.0f;

        private ThelaController _lastThela;
        private Vector3 _lastCartPos;
        private Vector3 _lastCartForward;
        private bool _hasLastCart;

        // Smooth Shift boost (zero camera jerk!)
        private float _shiftBoostCurrent;

        // Yank glide momentum
        private Vector3 _yankVel;
        private float _yankWobbleBoost;

        private class WobbleEntry
        {
            public Transform Tf;
            public GrabbableItem Grab;
            public Vector3 AppliedPosOffset;
            public Quaternion AppliedRotOffset = Quaternion.identity;
            public float Phase;
        }

        private readonly Dictionary<Transform, WobbleEntry> _tracked = new Dictionary<Transform, WobbleEntry>();
        private float _rescanTimer;
        private float _clinkCooldown;

        private Transform _chassisTf;
        private Quaternion _chassisAppliedRot = Quaternion.identity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("ThelaCartMotionPolish");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<ThelaCartMotionPolish>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            RestoreAllOffsets();
            if (Instance == this) Instance = null;
        }

        private void LateUpdate()
        {
            var thela = ThelaController.Instance;
            if (thela == null)
            {
                _hasLastCart = false;
                return;
            }

            if (_lastThela != thela)
            {
                RestoreAllOffsets();
                _tracked.Clear();
                _lastThela = thela;
                _chassisTf = thela.transform.Find("VisualModel");
                _chassisAppliedRot = Quaternion.identity;
                _hasLastCart = false;
            }

            // Always remove previous frame's wobble offsets FIRST (even when paused)
            RestoreAllOffsets();

            float dt = Mathf.Clamp(Time.deltaTime, 0f, 0.05f);
            if (dt <= 1e-5f) return;

            var player = PlayerController.Instance;
            var interactor = PlayerInteractor.Instance;
            var kb = Keyboard.current;
            bool isPushing = player != null && player.IsPushingThela;

            // 1. Handle [X] Yank & Release while moving cart
            if (isPushing && kb != null && kb.xKey.wasPressedThisFrame)
            {
                Vector3 shoveDir = player.transform.forward;
                shoveDir.y = 0f;
                if (shoveDir.sqrMagnitude < 1e-4f) shoveDir = thela.transform.forward;
                shoveDir.Normalize();

                if (interactor != null)
                    interactor.TogglePushThela(thela);
                else
                    player.IsPushingThela = false;

                _shiftBoostCurrent = 0f;
                _yankVel = shoveDir * YankInitialSpeed;
                _yankWobbleBoost = 1.65f;
                isPushing = false;

                ChaiAudioPlayer.Play("CupPlace", thela.transform.position + Vector3.up * 0.9f, 0.72f);
            }

            // 2. Smooth [Left Shift] extra speed using DIRECT WASD input (ZERO position-delta feedback jerk!)
            float targetBoost = 0f;
            Vector3 inputDir = Vector3.zero;
            if (isPushing && player != null && kb != null)
            {
                float ix = 0f, iz = 0f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) iz += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) iz -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) ix += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) ix -= 1f;

                if (kb.leftShiftKey.isPressed && (Mathf.Abs(ix) > 0.01f || Mathf.Abs(iz) > 0.01f))
                {
                    Vector3 fwd = player.transform.forward; fwd.y = 0f;
                    Vector3 right = player.transform.right; right.y = 0f;
                    if (fwd.sqrMagnitude > 1e-4f) fwd.Normalize();
                    if (right.sqrMagnitude > 1e-4f) right.Normalize();
                    inputDir = (fwd * iz + right * ix).normalized;
                    targetBoost = ShiftExtraSpeed;
                }
            }

            _shiftBoostCurrent = Mathf.MoveTowards(_shiftBoostCurrent, targetBoost, ShiftAccel * dt);
            if (_shiftBoostCurrent > 0.01f && inputDir.sqrMagnitude > 0.01f && player != null && isPushing)
            {
                Vector3 boostStep = inputDir * (_shiftBoostCurrent * dt);
                if (!HasObstacleAhead(thela, boostStep))
                {
                    var cc = player.GetComponent<CharacterController>();
                    if (cc != null && cc.enabled)
                        cc.Move(boostStep);
                    else
                        player.transform.position += boostStep;
                }
            }

            // 3. Apply active [X] yank momentum glide with smooth deceleration & wall safety
            if (_yankVel.sqrMagnitude > 0.0025f)
            {
                float spd = _yankVel.magnitude;
                Vector3 step = _yankVel * dt;
                if (!HasObstacleAhead(thela, step))
                {
                    thela.transform.position += step;
                }
                else
                {
                    _yankVel = Vector3.zero;
                    _yankWobbleBoost = Mathf.Max(_yankWobbleBoost, 1.8f);
                    ChaiAudioPlayer.Play("ItemPickup", thela.transform.position + Vector3.up * 0.85f, 0.85f);
                }
                float nextSpd = Mathf.Max(0f, spd - YankDeceleration * dt);
                _yankVel = nextSpd > 0.01f ? _yankVel.normalized * nextSpd : Vector3.zero;
            }

            // 4. Measure cart speed & turn rate for QUADRATIC wobble intensity
            //    (very subtle when moving slow, noticeably livelier when moving fast / shifting!)
            Vector3 curPos = thela.transform.position;
            Vector3 curFwd = thela.transform.forward;
            curFwd.y = 0f;
            if (curFwd.sqrMagnitude > 1e-5f) curFwd.Normalize();

            float cartSpeed = 0f;
            float turnRate = 0f;
            if (_hasLastCart)
            {
                Vector3 d = curPos - _lastCartPos;
                d.y = 0f;
                cartSpeed = Mathf.Clamp(d.magnitude / dt, 0f, 10f);
                if (curFwd.sqrMagnitude > 0.5f && _lastCartForward.sqrMagnitude > 0.5f)
                    turnRate = Mathf.Clamp(Vector3.Angle(_lastCartForward, curFwd) / dt, 0f, 180f);
            }
            _lastCartPos = curPos;
            _lastCartForward = curFwd;
            _hasLastCart = true;

            _yankWobbleBoost = Mathf.MoveTowards(_yankWobbleBoost, 0f, dt * 2.4f);

            float s01 = Mathf.Clamp01(cartSpeed / 3.8f);
            float t01 = Mathf.Clamp01(turnRate / 140f);
            float intensity = Mathf.Clamp01(s01 * s01 * 1.25f + t01 * t01 * 0.45f + _yankWobbleBoost * 0.72f);
            if (intensity <= 0.008f)
                return;

            _rescanTimer -= dt;
            if (_rescanTimer <= 0f)
            {
                _rescanTimer = 0.45f;
                RescanCartProps(thela);
            }

            if (_chassisTf != null)
            {
                float t = Time.time;
                float roll = (Mathf.PerlinNoise(t * 14f, 1.7f) - 0.5f) * 2f * 0.55f * intensity;
                float pitch = (Mathf.PerlinNoise(t * 11f, 5.3f) - 0.5f) * 2f * 0.45f * intensity;
                _chassisAppliedRot = Quaternion.Euler(pitch, 0f, roll);
                _chassisTf.localRotation = _chassisTf.localRotation * _chassisAppliedRot;
            }

            float timeNow = Time.time;
            float freq = Mathf.Lerp(10f, 22f, intensity);
            foreach (var kv in _tracked)
            {
                var e = kv.Value;
                if (e.Tf == null) continue;
                if (e.Grab != null && e.Grab.IsHeld) continue;

                float p = e.Phase;
                float nx = (Mathf.PerlinNoise(timeNow * freq + p, 2.1f) - 0.5f) * 2f;
                float ny = (Mathf.PerlinNoise(timeNow * (freq * 1.15f) + p, 7.4f) - 0.5f) * 2f;
                float nz = (Mathf.PerlinNoise(timeNow * (freq * 0.9f) + p, 11.9f) - 0.5f) * 2f;

                Vector3 posOff = new Vector3(
                    nx * MaxPosJitter * intensity,
                    Mathf.Abs(ny) * MaxPosJitter * 0.52f * intensity,
                    nz * MaxPosJitter * intensity);

                Quaternion rotOff = Quaternion.Euler(
                    nx * MaxRotWobbleDeg * intensity,
                    ny * MaxRotWobbleDeg * 0.30f * intensity,
                    nz * MaxRotWobbleDeg * intensity);

                e.Tf.localPosition += posOff;
                e.Tf.localRotation = e.Tf.localRotation * rotOff;
                e.AppliedPosOffset = posOff;
                e.AppliedRotOffset = rotOff;
            }

            _clinkCooldown -= dt;
            if (intensity > 0.55f && _clinkCooldown <= 0f)
            {
                _clinkCooldown = UnityEngine.Random.Range(0.42f, 0.90f);
                ChaiAudioPlayer.Play("ItemPickup", curPos + Vector3.up * 0.95f, 0.14f * intensity);
            }
        }

        private void RestoreAllOffsets()
        {
            if (_chassisTf != null)
            {
                _chassisTf.localRotation = _chassisTf.localRotation * Quaternion.Inverse(_chassisAppliedRot);
                _chassisAppliedRot = Quaternion.identity;
            }

            foreach (var kv in _tracked)
            {
                var e = kv.Value;
                if (e.Tf == null) continue;
                if (e.AppliedPosOffset != Vector3.zero)
                {
                    e.Tf.localPosition -= e.AppliedPosOffset;
                    e.AppliedPosOffset = Vector3.zero;
                }
                if (e.AppliedRotOffset != Quaternion.identity)
                {
                    e.Tf.localRotation = e.Tf.localRotation * Quaternion.Inverse(e.AppliedRotOffset);
                    e.AppliedRotOffset = Quaternion.identity;
                }
            }
        }

        private void RescanCartProps(ThelaController thela)
        {
            var grabs = thela.GetComponentsInChildren<GrabbableItem>(false);
            for (int i = 0; i < grabs.Length; i++)
            {
                var g = grabs[i];
                if (g == null || g.IsHeld) continue;
                if (!_tracked.ContainsKey(g.transform))
                {
                    _tracked[g.transform] = new WobbleEntry
                    {
                        Tf = g.transform,
                        Grab = g,
                        Phase = UnityEngine.Random.Range(0f, 100f)
                    };
                }
            }

            List<Transform> removeList = null;
            foreach (var kv in _tracked)
            {
                if (kv.Key == null || !kv.Key.IsChildOf(thela.transform))
                {
                    if (removeList == null) removeList = new List<Transform>();
                    removeList.Add(kv.Key);
                }
            }
            if (removeList != null)
            {
                for (int i = 0; i < removeList.Count; i++)
                    _tracked.Remove(removeList[i]);
            }
        }

        private static bool HasObstacleAhead(ThelaController thela, Vector3 step)
        {
            float dist = step.magnitude;
            if (dist <= 1e-4f) return false;
            Vector3 origin = thela.transform.position + Vector3.up * 0.75f;
            var hits = Physics.SphereCastAll(origin, 0.45f, step.normalized, dist + 0.55f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i].collider;
                if (col == null) continue;
                if (col.transform.IsChildOf(thela.transform)) continue;
                if (PlayerController.Instance != null && col.transform.IsChildOf(PlayerController.Instance.transform)) continue;
                return true;
            }
            return false;
        }
    }
}
