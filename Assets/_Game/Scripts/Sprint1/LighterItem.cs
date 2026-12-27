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
    /// Phase 2 Kitchen Gas Spark Lighter: ignites burners with crisp click/spark FX and
    /// style-specific fizzle chance. Stove GasKnob stays directly toggleable with [E] so
    /// players are never soft-locked.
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
                    LighterStyle.PiezoSpark => 0.05f,
                    LighterStyle.BrassWindproof => 0f,
                    LighterStyle.LongNozzle => 0f,
                    _ => 0f
                };
            }
        }

        /// <summary>Fired whenever the lighter is clicked: (lighter, didIgnite, sparkWorldPos).</summary>
        public static event Action<LighterItem, bool, Vector3> OnLighterSpark;

        private float _sparkLightTimer;
        private float _recoilTimer;
        private Vector3 _baseLocalPos;
        private bool _recoilCaptured;

        public override string PromptTitle
        {
            get
            {
                int pct = Mathf.RoundToInt(FizzleChance * 100f);
                return pct > 0 ? $"{DisplayName} ({Style} · {pct}% fizzle)" : $"{DisplayName} ({Style} · Reliable)";
            }
        }

        public override string PromptAction => "[E] Grab  ·  [LMB] Click Spark on Burner";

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
                _recoilTimer = 0f;
                _recoilCaptured = false;
            }
            if (_recoilTimer > 0f)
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

            if (!IsHeld) return;
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                bool lit = TrySpark();
                if (!lit) return;

                var interactor = PlayerInteractor.Instance;
                if (interactor == null) return;

                if (interactor.CurrentTarget is GasKnob knob && !knob.IsGasOn)
                {
                    knob.SetGas(true);
                    return;
                }

                // Also ignite ModularGasBurner if aimed at a stove burner
                if (interactor.RayOrigin != null &&
                    Physics.Raycast(interactor.RayOrigin.position, interactor.RayOrigin.forward, out RaycastHit hit, interactor.InteractRange))
                {
                    var burner = hit.collider.GetComponentInParent<ModularGasBurner>();
                    if (burner != null && burner.GasState != BurnerGasState.Lit)
                    {
                        burner.IsConnectedToCylinder = true;
                        burner.OnPrimaryInteract(interactor);
                        if (burner.GasState != BurnerGasState.Lit)
                            burner.OnPrimaryInteract(interactor);
                        return;
                    }
                    var hitKnob = hit.collider.GetComponentInParent<GasKnob>();
                    if (hitKnob != null && !hitKnob.IsGasOn)
                        hitKnob.SetGas(true);
                }
            }
        }

        /// <summary>
        /// Attempts to ignite a flame using the lighter's fizzle probability, firing crisp click/spark FX.
        /// </summary>
        public bool TrySpark()
        {
            Vector3 sparkPos = NozzleTip != null ? NozzleTip.position : (transform.position + transform.forward * 0.11f);
            bool fizzled = UnityEngine.Random.value < FizzleChance;

            if (!_recoilCaptured && IsHeld)
            {
                _baseLocalPos = transform.localPosition;
                _recoilCaptured = true;
            }
            _recoilTimer = 0.12f;

            if (SparkFlashLight != null)
            {
                SparkFlashLight.transform.position = sparkPos;
                SparkFlashLight.enabled = true;
                SparkFlashLight.intensity = fizzled ? 1.0f : 3.5f;
                _sparkLightTimer = fizzled ? 0.04f : 0.09f;
            }
            if (SparkParticles != null)
            {
                SparkParticles.transform.position = sparkPos;
                SparkParticles.Emit(fizzled ? 4 : 14);
            }

            if (fizzled)
            {
                ProceduralAudioBank.Instance?.PlayClick();
                EconomyDomain.Instance?.RaiseToast($"*tick-fzz* {Style} fizzled! Strike again.", GamePalette.UiVermilion);
                OnLighterSpark?.Invoke(this, false, sparkPos);
                return false;
            }

            ProceduralAudioBank.Instance?.PlayClick();
            ProceduralAudioBank.Instance?.PlayPop();
            EconomyDomain.Instance?.RaiseToast($"*tik!* Spark!", GamePalette.Marigold);
            OnLighterSpark?.Invoke(this, true, sparkPos);
            return true;
        }

        private void EnsureSparkLight()
        {
            if (SparkFlashLight != null) return;
            var go = new GameObject("SparkFlashLight");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, 0.11f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1.0f, 0.72f, 0.25f);
            l.range = 0.55f;
            l.intensity = 0f;
            l.enabled = false;
            SparkFlashLight = l;
        }
    }
}
