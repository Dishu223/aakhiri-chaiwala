using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Tactile gas burner dial knob that rotates smoothly 90° ON and smoothly BACK to 0° when OFF!
    /// </summary>
    public class GasKnob : MonoBehaviour, IInteractable
    {
        public ChaiPatila Patila;
        public Transform KnobMesh;
        public GameObject FlameVisual;
        public Light FlameLight;

        public bool IsGasOn { get; private set; }

        private Vector3 _baseFlameScale;
        private Quaternion _baseKnobRot;
        private bool _captured;

        public string PromptTitle => IsGasOn ? "Gas Burner (ON)" : "Gas Burner (OFF)";
        public string PromptAction => IsGasOn ? "[E] Turn OFF" : "[E] Ignite Gas";

        private void Awake() => Capture();

        private void Capture()
        {
            if (_captured) return;
            if (FlameVisual != null) _baseFlameScale = FlameVisual.transform.localScale;
            if (KnobMesh != null) _baseKnobRot = KnobMesh.localRotation;
            _captured = true;
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor) => SetGas(!IsGasOn);

        public void OnSecondaryInteract(PlayerInteractor interactor) { }

        public void SetGas(bool on)
        {
            Capture();
            IsGasOn = on;
            if (FlameVisual != null)
            {
                FlameVisual.SetActive(on);
                if (on) FlameVisual.transform.localScale = _baseFlameScale;
            }
            if (FlameLight != null)
            {
                FlameLight.enabled = on;
                FlameLight.intensity = 0.55f;
                FlameLight.range = 1.15f;
            }

            ProceduralAudioBank.Instance?.PlayClick();
            if (Patila != null)
                Patila.SetHeat(on);
        }

        private void Update()
        {
            // Smoothly rotate knob around its cylinder dial axis (local Y inside rotated KnobCap!)
            if (KnobMesh != null && _captured)
            {
                Quaternion targetRot = _baseKnobRot * Quaternion.Euler(0f, IsGasOn ? 90f : 0f, 0f);
                KnobMesh.localRotation = Quaternion.Slerp(KnobMesh.localRotation, targetRot, Time.deltaTime * 12f);
            }

            if (IsGasOn && FlameVisual != null && _captured)
            {
                float fx = 1f + Mathf.Sin(Time.time * 24f) * 0.06f;
                float fy = 1f + Mathf.Cos(Time.time * 18f) * 0.14f;
                FlameVisual.transform.localScale = new Vector3(_baseFlameScale.x * fx, _baseFlameScale.y * fy, _baseFlameScale.z * fx);
                if (FlameLight != null)
                    FlameLight.intensity = 0.50f + Mathf.Sin(Time.time * 21f) * 0.08f;
            }
        }
    }
}
