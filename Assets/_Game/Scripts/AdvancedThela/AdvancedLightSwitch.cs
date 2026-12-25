using UnityEngine;
using ChaiThela.Gameplay;

namespace ChaiThela.Advanced
{
    /// <summary>
    /// Physical brass toggle switch mounted on the canopy post for roof & shelf lights.
    /// </summary>
    public class AdvancedLightSwitch : MonoBehaviour, IInteractable
    {
        public AdvancedThelaController Owner;

        public string PromptTitle => (Owner != null && Owner.LightsOn)
            ? "Canopy Light Switch (ON)"
            : "Canopy Light Switch (OFF)";

        public string PromptAction => (Owner != null && Owner.LightsOn)
            ? "[E] Turn Stall Lights OFF"
            : "[E] Turn Stall Lights ON";

        public bool CanInteract(PlayerInteractor interactor) => Owner != null;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            Owner?.ToggleLights();
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }
}
