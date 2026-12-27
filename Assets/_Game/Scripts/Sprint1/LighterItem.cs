using System;
using UnityEngine;
using UnityEngine.InputSystem;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Audio;
using ChaiThela.Systemic;

namespace ChaiThela.Sprint1
{
    public enum LighterStyle
    {
        Matchbox,
        PiezoSpark,
        BrassWindproof,
        LongNozzle
    }

    /// <summary>
    /// Step 2.19 Bulletproof Dual-Hand Gas Spark Lighter:
    /// - Hold [R] near a GasKnob or ModularGasBurner -> physically snaps the lighter nozzle beside the burner ring in LateUpdate().
    /// - Press [LMB] while snapped (or aimed near the burner) -> sparks and ignites GasKnob (and co-located ModularGasBurner ONLY if GasKnob is ON!).
    /// - Release [R] -> smoothly restores lighter back to hand.
    /// </summary>
    public class LighterItem : GrabbableItem
    {
        [Header("Lighter Config")]
        public LighterStyle Style = LighterStyle.PiezoSpark;
        public Light SparkFlashLight;
        public ParticleSystem SparkParticles;
        public Transform NozzleTip;

        public float FizzleChance
        {
            get
            {
                return Style switch
                {
                    LighterStyle.Matchbox => 0.25f,
                    LighterStyle.PiezoSpark => 0f,
                    LighterStyle.BrassWindproof => 0f,
                    LighterStyle.LongNozzle => 0f,
                    _ => 0f
                };
            }
        }

        public bool IsSnappedToBurner => _isSnappedToBurner;

        public static event Action<LighterItem, bool, Vector3> OnLighterSpark;

        private float _sparkLightTimer;
        private float _recoilTimer;
        private Vector3 _baseLocalPos;
        private bool _recoilCaptured;

        // Dual-hand [R]-snap state
        private bool _isSnappedToBurner;
        private bool _firstSnapFrame;
        private Transform _originalHoldParent;
        private Vector3 _savedHeldPos;
        private Vector3 _savedHeldRot;
        private Vector3 _targetSnapPos;
        private Quaternion _targetSnapRot;
        private GasKnob _snappedKnob;
        private ModularGasBurner _snappedBurner;
        private GasKnob _lastValidKnob;
        private ModularGasBurner _lastValidBurner;
        private float _lastValidTimer;

        public override string PromptTitle
        {
            get
            {
                int pct = Mathf.RoundToInt(FizzleChance * 100f);
                return pct > 0 ? $"{DisplayName} ({Style} · {pct}% fizzle)" : $"{DisplayName} ({Style} · Reliable)";
            }
        }

        public override string PromptAction => "[E] Grab (L/R)  ·  Hold [R] Snap to Burner  ·  [LMB] Spark";

        protected override void Awake()
        {
            base.Awake();
            Kind = ToolKind.Lighter;
            if (string.IsNullOrEmpty(DisplayName) || DisplayName == "Item")
                DisplayName = Style == LighterStyle.PiezoSpark ? "Gas Lighter" : Style.ToString();
            EnsureSparkLight();
        }

        private void Update()
        {
            if (_sparkLightTimer > 0f)
            {
                _sparkLightTimer -= Time.deltaTime;
                if (SparkFlashLight != null)
                {
                    SparkFlashLight.enabled = _sparkLightTimer > 0f;
                    SparkFlashLight.intensity = Mathf.Clamp01(_sparkLightTimer / 0.08f) * 3.5f;
                }
            }

            if (!IsHeld)
            {
                ClearBurnerSnap();
                _lastValidKnob = null;
                _lastValidBurner = null;
                _lastValidTimer = 0f;
                _recoilTimer = 0f;
                _recoilCaptured = false;
                return;
            }

            if (_lastValidTimer > 0f)
            {
                _lastValidTimer -= Time.deltaTime;
                if (_lastValidTimer <= 0f)
                {
                    _lastValidKnob = null;
                    _lastValidBurner = null;
                }
            }

            var kb = Keyboard.current;
            var interactor = PlayerInteractor.Instance;

            // Evaluate [R] hold snap state (actual world-pose lock runs in LateUpdate so nothing overrides it!)
            if (kb != null && kb.rKey.isPressed && interactor != null)
            {
                FindBurnerTarget(interactor, out GasKnob targetKnob, out ModularGasBurner targetBurner, out Transform targetTf);
                if (targetTf != null)
                {
                    if (!_isSnappedToBurner)
                    {
                        _originalHoldParent = transform.parent;
                        _savedHeldPos = _recoilCaptured ? _baseLocalPos : transform.localPosition;
                        _savedHeldRot = transform.localEulerAngles;
                        _isSnappedToBurner = true;
                        _firstSnapFrame = true;
                        transform.SetParent(null, true);
                        if (_rb != null)
                        {
                            _rb.linearVelocity = Vector3.zero;
                            _rb.angularVelocity = Vector3.zero;
                            _rb.isKinematic = true;
                        }
                    }

                    _snappedKnob = targetKnob;
                    _snappedBurner = targetBurner;
                    if (targetKnob != null || targetBurner != null)
                    {
                        _lastValidKnob = targetKnob;
                        _lastValidBurner = targetBurner;
                        _lastValidTimer = 0.35f;
                    }

                    Vector3 burnerPos = targetKnob != null && targetKnob.FlameVisual != null
                        ? targetKnob.FlameVisual.transform.position
                        : targetTf.position + Vector3.up * 0.08f;

                    Vector3 toPlayer = interactor.transform.position - burnerPos;
                    toPlayer.y = 0f;
                    if (toPlayer.sqrMagnitude < 1e-4f) toPlayer = -interactor.transform.forward;
                    toPlayer.Normalize();

                    _targetSnapPos = burnerPos + toPlayer * 0.14f + Vector3.up * 0.045f;
                    _targetSnapRot = Quaternion.LookRotation(-toPlayer + Vector3.down * 0.25f, Vector3.up);
                }
                else
                {
                    ClearBurnerSnap();
                }
            }
            else if (_isSnappedToBurner)
            {
                ClearBurnerSnap();
            }

            if (_recoilTimer > 0f && !_isSnappedToBurner)
            {
                _recoilTimer -= Time.deltaTime;
                float kick = Mathf.Sin(Mathf.Clamp01(_recoilTimer / 0.12f) * Mathf.PI) * 0.024f;
                transform.localPosition = _baseLocalPos + new Vector3(0f, -kick * 0.4f, -kick);
                if (_recoilTimer <= 0f)
                {
                    transform.localPosition = _baseLocalPos;
                    _recoilCaptured = false;
                }
            }

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                bool lit = TrySpark();
                if (!lit)
                {
                    if (EconomyDomain.Instance != null)
                        EconomyDomain.Instance.RaiseToast("*click* Fizzled! Click [LMB] again.", GamePalette.UiVermilion);
                    return;
                }

                // 1. Prioritize currently snapped target (Hold [R] + [LMB])
                if (_isSnappedToBurner)
                {
                    if (TryIgnitePair(_snappedKnob, _snappedBurner))
                        return;
                }

                // 2. Fallback to current aim / proximity / recent latch (0.35s)
                if (interactor != null)
                {
                    FindBurnerTarget(interactor, out GasKnob aimedKnob, out ModularGasBurner aimedBurner, out _);
                    if (aimedKnob == null && aimedBurner == null && _lastValidTimer > 0f)
                    {
                        aimedKnob = _lastValidKnob;
                        aimedBurner = _lastValidBurner;
                    }
                    if (TryIgnitePair(aimedKnob, aimedBurner))
                        return;
                }

                if (EconomyDomain.Instance != null)
                    EconomyDomain.Instance.RaiseToast("Hold [R] near the stove burner and click [LMB] to ignite!", GamePalette.UiParchmentDark);
            }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (_isSnappedToBurner && IsHeld)
            {
                if (transform.parent != null)
                    transform.SetParent(null, true);

                if (_firstSnapFrame)
                {
                    transform.position = _targetSnapPos;
                    transform.rotation = _targetSnapRot;
                    _firstSnapFrame = false;
                }
                else
                {
                    transform.position = Vector3.Lerp(transform.position, _targetSnapPos, Time.deltaTime * 30f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, _targetSnapRot, Time.deltaTime * 30f);
                }
            }
        }

        private static bool TryIgnitePair(GasKnob knob, ModularGasBurner burner)
        {
            bool handled = false;
            if (knob != null)
            {
                bool knobIgnited = knob.Ignite();
                if (!knobIgnited)
                    return true; // Gas knob is OFF — do NOT bypass and ignite a co-located ModularGasBurner!

                handled = true;
                if (burner == null)
                    burner = FindClosestBurner(knob.transform.position, 0.75f);
            }

            if (burner != null)
            {
                if (knob == null)
                {
                    GasKnob nearbyKnob = FindClosestKnob(burner.transform.position, 0.75f);
                    if (nearbyKnob != null)
                    {
                        bool nearbyIgnited = nearbyKnob.Ignite();
                        if (!nearbyIgnited)
                            return true; // Nearby GasKnob is OFF — respect it!
                        handled = true;
                    }
                }

                if (burner.GasState != BurnerGasState.Lit)
                {
                    burner.IsConnectedToCylinder = true;
                    burner.Ignite(false);
                    if (!handled && EconomyDomain.Instance != null)
                        EconomyDomain.Instance.RaiseToast("Burner ignited!", GamePalette.UiSage);
                    handled = true;
                }
                else if (!handled)
                {
                    handled = true;
                }
            }

            return handled;
        }

        private void ClearBurnerSnap()
        {
            if (!_isSnappedToBurner) return;
            _isSnappedToBurner = false;
            _firstSnapFrame = false;
            _snappedKnob = null;
            _snappedBurner = null;
            if (IsHeld && _originalHoldParent != null)
            {
                transform.SetParent(_originalHoldParent, false);
                transform.localPosition = _savedHeldPos;
                transform.localEulerAngles = _savedHeldRot;
            }
            _originalHoldParent = null;
        }

        private static GasKnob FindClosestKnob(Vector3 center, float maxDist)
        {
            GasKnob best = null;
            float bestDist = maxDist;
#if UNITY_6000_4_OR_NEWER
            var allKnobs = FindObjectsByType<GasKnob>();
#else
            var allKnobs = FindObjectsByType<GasKnob>(FindObjectsSortMode.None);
#endif
            for (int i = 0; i < allKnobs.Length; i++)
            {
                var k = allKnobs[i];
                if (k == null) continue;
                Vector3 pos = k.FlameVisual != null ? k.FlameVisual.transform.position : k.transform.position;
                float d = Vector3.Distance(center, pos);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = k;
                }
            }
            return best;
        }

        private static ModularGasBurner FindClosestBurner(Vector3 center, float maxDist)
        {
            ModularGasBurner best = null;
            float bestDist = maxDist;
#if UNITY_6000_4_OR_NEWER
            var allBurners = FindObjectsByType<ModularGasBurner>();
#else
            var allBurners = FindObjectsByType<ModularGasBurner>(FindObjectsSortMode.None);
#endif
            for (int i = 0; i < allBurners.Length; i++)
            {
                var b = allBurners[i];
                if (b == null) continue;
                float d = Vector3.Distance(center, b.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = b;
                }
            }
            return best;
        }

        private static void FindBurnerTarget(
            PlayerInteractor interactor, out GasKnob knob, out ModularGasBurner burner, out Transform targetTf)
        {
            knob = null;
            burner = null;
            targetTf = null;

            if (interactor.CurrentTarget is GasKnob ck)
            {
                knob = ck;
                targetTf = ck.transform;
                return;
            }
            if (interactor.CurrentTarget is ModularGasBurner cb)
            {
                burner = cb;
                targetTf = cb.transform;
                return;
            }
            if (interactor.CurrentTarget is ChaiPatila cp && cp.LinkedGasKnob != null)
            {
                knob = cp.LinkedGasKnob;
                targetTf = cp.LinkedGasKnob.transform;
                return;
            }

            Vector3 searchCenter = interactor.RayOrigin != null
                ? interactor.RayOrigin.position + interactor.RayOrigin.forward * 1.15f
                : interactor.transform.position + interactor.transform.forward * 1.15f;

            if (interactor.RayOrigin != null &&
                Physics.Raycast(interactor.RayOrigin.position, interactor.RayOrigin.forward, out RaycastHit hit, interactor.InteractRange + 0.8f))
            {
                searchCenter = hit.point;
                var hk = hit.collider.GetComponentInParent<GasKnob>();
                if (hk != null) { knob = hk; targetTf = hk.transform; return; }
                var hb = hit.collider.GetComponentInParent<ModularGasBurner>();
                if (hb != null) { burner = hb; targetTf = hb.transform; return; }
                var hp = hit.collider.GetComponentInParent<ChaiPatila>();
                if (hp != null && hp.LinkedGasKnob != null) { knob = hp.LinkedGasKnob; targetTf = hp.LinkedGasKnob.transform; return; }
            }

            // Generous proximity fallback so holding [R] anywhere near the stove snaps cleanly
            knob = FindClosestKnob(searchCenter, 1.50f);
            burner = FindClosestBurner(searchCenter, 1.50f);

            if (knob != null)
            {
                targetTf = knob.transform;
                return;
            }
            if (burner != null)
            {
                targetTf = burner.transform;
                return;
            }

            if (ChaiPatila.Instance != null && ChaiPatila.Instance.LinkedGasKnob != null)
            {
                var lk = ChaiPatila.Instance.LinkedGasKnob;
                Vector3 pos = lk.FlameVisual != null ? lk.FlameVisual.transform.position : lk.transform.position;
                if (Vector3.Distance(searchCenter, pos) <= 1.85f)
                {
                    knob = lk;
                    targetTf = lk.transform;
                }
            }
        }

        public bool TrySpark()
        {
            Vector3 sparkPos = NozzleTip != null ? NozzleTip.position : (transform.position + transform.forward * 0.11f);
            bool fizzled = UnityEngine.Random.value < FizzleChance;

            if (!_recoilCaptured && IsHeld && !_isSnappedToBurner)
            {
                _baseLocalPos = transform.localPosition;
                _recoilCaptured = true;
            }
            if (!_isSnappedToBurner) _recoilTimer = 0.12f;

            if (SparkFlashLight != null)
            {
                SparkFlashLight.transform.position = sparkPos;
                SparkFlashLight.enabled = true;
                SparkFlashLight.intensity = fizzled ? 1.0f : 3.5f;
                _sparkLightTimer = 0.09f;
            }

            if (SparkParticles != null)
            {
                SparkParticles.transform.position = sparkPos;
                SparkParticles.Emit(fizzled ? 4 : 14);
            }

            if (ProceduralAudioBank.Instance != null)
                ProceduralAudioBank.Instance.PlayClick();
            OnLighterSpark?.Invoke(this, !fizzled, sparkPos);
            return !fizzled;
        }

        private void EnsureSparkLight()
        {
            if (SparkFlashLight != null) return;
            var go = new GameObject("SparkFlashLight");
            go.transform.SetParent(transform, false);
            SparkFlashLight = go.AddComponent<Light>();
            SparkFlashLight.type = LightType.Point;
            SparkFlashLight.color = new Color(1f, 0.72f, 0.25f);
            SparkFlashLight.range = 1.6f;
            SparkFlashLight.intensity = 0f;
            SparkFlashLight.enabled = false;
        }
    }
}
