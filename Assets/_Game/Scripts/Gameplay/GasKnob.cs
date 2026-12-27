using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Direct 1-Step Gas Burner Dial Knob (Step 2.20):
    /// - [E] turns the gas stove ON and immediately ignites the flame &amp; heats the Patila (no lighter required!).
    /// - [E] when ON shuts off the flame &amp; heat immediately.
    /// </summary>
    public class GasKnob : MonoBehaviour, IInteractable
    {
        public ChaiPatila Patila;
        public Transform KnobMesh;
        public GameObject FlameVisual;
        public Light FlameLight;

        /// <summary>True when gas valve is open.</summary>
        public bool IsGasFlowing { get; private set; }
        /// <summary>True when burner is burning.</summary>
        public bool IsLit { get; private set; }
        /// <summary>Backward-compatible alias: true when burner is burning.</summary>
        public bool IsGasOn => IsLit;

        private Vector3 _baseFlameScale;
        private Quaternion _baseKnobRot;
        private bool _captured;

        public string PromptTitle => IsLit ? "Gas Burner (LIT)" : "Gas Burner (OFF)";
        public string PromptAction => IsLit ? "[E] Turn OFF" : "[E] Turn ON";

        private void Awake()
        {
            Capture();
            if (FlameVisual != null) FlameVisual.SetActive(false);
            if (FlameLight != null) FlameLight.enabled = false;
        }

        private void Capture()
        {
            if (_captured) return;
            if (FlameVisual != null) _baseFlameScale = FlameVisual.transform.localScale;
            if (KnobMesh != null) _baseKnobRot = KnobMesh.localRotation;
            _captured = true;
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            SetGas(!IsLit);
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }

        /// <summary>Turns the gas burner ON (immediately ignited) or OFF.</summary>
        public void SetGas(bool on)
        {
            Capture();
            if (IsLit == on && IsGasFlowing == on) return;

            IsGasFlowing = on;
            IsLit = on;

            if (FlameVisual != null)
            {
                FlameVisual.SetActive(on);
                if (on) FlameVisual.transform.localScale = _baseFlameScale;
            }
            if (FlameLight != null)
            {
                FlameLight.enabled = on;
                if (on)
                {
                    FlameLight.intensity = 0.55f;
                    FlameLight.range = 1.25f;
                }
            }
            if (Patila != null) Patila.SetHeat(on);

            if (on)
            {
                ChaiAudioPlayer.Play("GasIgnite", transform.position, 0.9f);
                if (Domain.EconomyDomain.Instance != null)
                    Domain.EconomyDomain.Instance.RaiseToast("Gas burner lit!", GamePalette.UiSage);
            }
            if (ProceduralAudioBank.Instance != null)
                ProceduralAudioBank.Instance.PlayClick();
        }

        /// <summary>Backward-compatible entry point kept for any existing scene/script references.</summary>
        public bool Ignite()
        {
            SetGas(true);
            return true;
        }

        private void Update()
        {
            if (KnobMesh != null && _captured)
            {
                Quaternion targetRot = _baseKnobRot * Quaternion.Euler(0f, IsLit ? 90f : 0f, 0f);
                KnobMesh.localRotation = Quaternion.Slerp(KnobMesh.localRotation, targetRot, Time.deltaTime * 12f);
            }

            if (IsLit && FlameVisual != null && _captured)
            {
                float fx = 1f + Mathf.Sin(Time.time * 24f) * 0.06f;
                float fy = 1f + Mathf.Cos(Time.time * 18f) * 0.14f;
                FlameVisual.transform.localScale = new Vector3(_baseFlameScale.x * fx, _baseFlameScale.y * fy, _baseFlameScale.z * fx);
                if (FlameLight != null)
                    FlameLight.intensity = 0.55f + Mathf.Sin(Time.time * 21f) * 0.09f;
            }
        }
    }
}
