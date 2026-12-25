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

        public string PromptTitle => IsGasOn ? "Gas Burner (ON)" : "Gas Burner (OFF)";
        public string PromptAction => IsGasOn ? "[E] Turn OFF" : "[E] Ignite Gas";

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            SetGas(!IsGasOn);
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }

        public void SetGas(bool on)
        {
            IsGasOn = on;
            if (KnobMesh != null)
                KnobMesh.localEulerAngles = new Vector3(0f, on ? 75f : 0f, 0f);
            if (FlameVisual != null)
                FlameVisual.SetActive(on);
            if (FlameLight != null)
                FlameLight.enabled = on;

            ProceduralAudioBank.Instance?.PlayClick();
            if (Patila != null)
                Patila.SetHeat(on);
        }

        private void Update()
        {
            if (IsGasOn && FlameVisual != null)
            {
                float f = 1f + Mathf.Sin(Time.time * 26f) * 0.08f;
                FlameVisual.transform.localScale = new Vector3(f, 0.9f + Mathf.Cos(Time.time * 19f) * 0.12f, f);
            }
        }
    }
}
