using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Audio;

namespace ChaiThela.Sprint1
{
    /// <summary>
    /// #70 UPI Soundbox: counter QR speaker box.
    /// [E] toggles Mute/Unmute. NotifyPayment plays chime & toast when unmuted.
    /// </summary>
    public class UpiSoundbox : MonoBehaviour, IInteractable
    {
        public bool IsMuted;
        public Renderer StatusLightRenderer;

        public string PromptTitle => IsMuted ? "UPI Soundbox (MUTED)" : "UPI Soundbox (ACTIVE)";
        public string PromptAction => IsMuted ? "[E] Unmute QR Box" : "[E] Mute QR Box";

        private void Awake()
        {
            RefreshLight();
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor) => ToggleMute();

        public void OnSecondaryInteract(PlayerInteractor interactor) { }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            RefreshLight();
            ProceduralAudioBank.Instance?.PlayClick();
            EconomyDomain.Instance?.RaiseToast(
                IsMuted ? "UPI Soundbox muted." : "UPI Soundbox active — payment alerts ON!",
                IsMuted ? GamePalette.UiVermilion : GamePalette.UiSage);
        }

        /// <summary>
        /// Announces an incoming QR payment when not muted.
        /// Ready to hook future Hindi/English voiceover audio clip here.
        /// </summary>
        public void NotifyPayment(int amountINR)
        {
            if (IsMuted) return;
            ProceduralAudioBank.Instance?.PlayCoin();
            EconomyDomain.Instance?.RaiseToast($"QR Soundbox: ₹{amountINR} received!", GamePalette.UiSage);
        }

        private void RefreshLight()
        {
            if (StatusLightRenderer == null || StatusLightRenderer.material == null) return;
            Color c = IsMuted ? GamePalette.UiVermilion : GamePalette.UiSage;
            if (StatusLightRenderer.material.HasProperty("_BaseColor"))
                StatusLightRenderer.material.SetColor("_BaseColor", c);
            if (StatusLightRenderer.material.HasProperty("_EmissionColor"))
                StatusLightRenderer.material.SetColor("_EmissionColor", c * (IsMuted ? 0.3f : 1.4f));
        }
    }
}
