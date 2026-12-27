using UnityEngine;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;

namespace ChaiThela.Systemic
{
    /// <summary>
    /// Tactile Mixer / Blender appliance: pour liquids or spices into its jar (UniversalContainer),
    /// then press [E] or [RMB] to blend frothy Cold Coffee, Masala Shikanji, or fresh Spice Paste
    /// with physical wobble vibration and craft quality boost!
    /// </summary>
    public class MixerAppliance : MonoBehaviour, IInteractable
    {
        public string DisplayName = "Mixer Grinder";
        public float BlendDurationSeconds = 2.8f;

        private UniversalContainer _jar;
        private bool _isBlending;
        private float _blendTimer;
        private Vector3 _baseLocalPos;
        private bool _capturedBase;

        public string PromptTitle
        {
            get
            {
                if (_isBlending)
                {
                    int pct = Mathf.RoundToInt((1f - Mathf.Clamp01(_blendTimer / BlendDurationSeconds)) * 100f);
                    return $"{DisplayName} — Blending ({pct}%)";
                }
                if (_jar != null && _jar.Primary != null && !_jar.Primary.IsEmpty)
                    return $"{DisplayName} — {_jar.Primary.DisplayLabel}";
                return $"{DisplayName} (Empty)";
            }
        }

        public string PromptAction
        {
            get
            {
                if (_isBlending) return "Blending...";
                if (_jar != null && _jar.Primary != null && !_jar.Primary.IsEmpty)
                    return "[E] Blend  ·  [R] Pick Up";
                return "Pour Milk/Coffee/Water [RMB]  ·  [R] Pick Up";
            }
        }

        private void Awake()
        {
            _jar = GetComponent<UniversalContainer>();
            if (_jar == null)
            {
                _jar = gameObject.AddComponent<UniversalContainer>();
                _jar.DisplayName = DisplayName;
                _jar.Archetype = VesselArchetype.GenericJug;
                _jar.HasLid = false;
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (_isBlending) return;
            if (_jar == null || _jar.Primary == null || _jar.Primary.IsEmpty)
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast("Pour milk, coffee, or water into the Mixer first!", GamePalette.UiParchment);
                return;
            }

            _baseLocalPos = transform.localPosition;
            _capturedBase = true;
            _isBlending = true;
            _blendTimer = BlendDurationSeconds;
            ProceduralAudioBank.Instance?.PlayClick();
            EconomyDomain.Instance?.RaiseToast("Blending... Whirrrr!", GamePalette.Marigold);
        }

        public void OnSecondaryInteract(PlayerInteractor interactor)
        {
            if (interactor != null && interactor.ActiveHeld != null && _jar != null)
            {
                if (SystemicInteractionResolver.TryInteract(interactor.ActiveHeld, _jar, interactor, InteractionInputMode.Secondary))
                    return;
            }
            OnPrimaryInteract(interactor);
        }

        private void Update()
        {
            if (!_isBlending) return;
            if (_jar != null && _jar.IsHeld)
            {
                _isBlending = false;
                return;
            }

            _blendTimer -= Time.deltaTime;
            if (_capturedBase)
            {
                float jitter = 0.0045f;
                transform.localPosition = _baseLocalPos + new Vector3(
                    Mathf.Sin(Time.time * 95f) * jitter,
                    Mathf.Cos(Time.time * 110f) * jitter * 0.5f,
                    Mathf.Sin(Time.time * 83f) * jitter);
            }

            if (_blendTimer <= 0f)
            {
                _isBlending = false;
                if (_capturedBase) transform.localPosition = _baseLocalPos;
                FinishBlend();
            }
        }

        private void FinishBlend()
        {
            if (_jar == null || _jar.Primary == null || _jar.Primary.IsEmpty) return;

            var p = _jar.Primary;
            p.Quality.CraftScore01 = Mathf.Clamp01(p.Quality.CraftScore01 + 0.18f);

            // Transform Milk + Coffee -> Frothy Cold Coffee, or Water + Lemon -> Masala Shikanji
            bool hasMilk = p.HasIngredient("milk");
            bool hasCoffee = p.HasIngredient("coffee");
            bool hasLemon = p.HasIngredient("lemon");

            if (hasMilk && hasCoffee)
            {
                var coldCoffee = SubstanceRegistry.Get("cold_coffee");
                if (coldCoffee != null)
                {
                    float amt = p.CurrentAmount;
                    float temp = Mathf.Min(p.Quality.TemperatureC, 12f);
                    p.Clear();
                    p.AddSubstance(coldCoffee, amt, temp);
                    p.Quality.CraftScore01 = 0.96f;
                }
                EconomyDomain.Instance?.RaiseToast("Blended Frothy Cold Coffee! (+Craft Bonus)", GamePalette.UiSage);
            }
            else if (hasLemon)
            {
                var nimbu = SubstanceRegistry.Get("nimbu_paani");
                if (nimbu != null)
                {
                    float amt = p.CurrentAmount;
                    float temp = Mathf.Min(p.Quality.TemperatureC, 12f);
                    p.Clear();
                    p.AddSubstance(nimbu, amt, temp);
                    p.Quality.CraftScore01 = 0.94f;
                }
                EconomyDomain.Instance?.RaiseToast("Blended Zesty Masala Shikanji! (+Craft Bonus)", GamePalette.UiSage);
            }
            else
            {
                EconomyDomain.Instance?.RaiseToast($"Smoothly blended {p.DisplayLabel}! (+18% Craft)", GamePalette.UiSage);
            }

            ProceduralAudioBank.Instance?.PlayPerfect();
        }
    }
}
