using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Physical brass toggle switch mounted on the thela pole to turn stall lights ON/OFF!
    /// </summary>
    public class ThelaLightSwitch : MonoBehaviour, IInteractable
    {
        public ThelaController Owner;
        public Transform Lever;

        public string PromptTitle => (Owner != null && Owner.MasterLightsOn) ? "Thela Light Switch (ON)" : "Thela Light Switch (OFF)";
        public string PromptAction => (Owner != null && Owner.MasterLightsOn) ? "[E] Switch Lights OFF" : "[E] Switch Lights ON";

        public bool CanInteract(PlayerInteractor interactor) => Owner != null;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (Owner == null) return;
            Owner.SetMasterLights(!Owner.MasterLightsOn);
            if (Lever != null)
                Lever.localEulerAngles = new Vector3(Owner.MasterLightsOn ? -28f : 28f, 0f, 0f);
            ProceduralAudioBank.Instance?.PlayClick();
            EconomyDomain.Instance?.RaiseToast(Owner.MasterLightsOn ? "Thela Lights ON" : "Thela Lights OFF", GamePalette.UiBrass);
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }
}
