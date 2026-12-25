using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    public class GasKnob : MonoBehaviour, IInteractable
    {
        public ChaiPatila Patila;
        public Transform KnobMesh;
        public GameObject FlameVisual;
        public Light FlameLight;

        public bool IsGasOn { get; private set; }

        private Vector3 _baseFlameScale;
        private bool _capturedScale;

        public string PromptTitle => IsGasOn ? "Gas Burner (ON)" : "Gas Burner (OFF)";
        public string PromptAction => IsGasOn ? "[E] Turn OFF" : "[E] Ignite Gas";

        private void Awake()
        {
            CaptureScale();
        }

        private void CaptureScale()
        {
            if (!_capturedScale && FlameVisual != null)
            {
                _baseFlameScale = FlameVisual.transform.localScale;
                _capturedScale = true;
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            SetGas(!IsGasOn);
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }

        public void SetGas(bool on)
        {
            CaptureScale();
            IsGasOn = on;
            if (KnobMesh != null)
                KnobMesh.localEulerAngles = new Vector3(0f, on ? 75f : 0f, 0f);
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
            if (IsGasOn && FlameVisual != null && _capturedScale)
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
