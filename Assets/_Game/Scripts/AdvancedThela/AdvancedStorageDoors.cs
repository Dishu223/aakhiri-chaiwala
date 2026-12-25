using UnityEngine;
using ChaiThela.Gameplay;

namespace ChaiThela.Advanced
{
    /// <summary>
    /// Interactable dual slatted wooden underside storage doors on the Advanced Thela.
    /// Aiming and pressing [E] swings both doors smoothly open or closed!
    /// </summary>
    public class AdvancedStorageDoors : MonoBehaviour, IInteractable
    {
        public AdvancedThelaController Owner;

        public string PromptTitle => (Owner != null && Owner.DoorsOpen)
            ? "Under-Deck Storage (Open)"
            : "Under-Deck Storage Doors";

        public string PromptAction => (Owner != null && Owner.DoorsOpen)
            ? "[E] Close Cabinet Doors"
            : "[E] Open Storage Compartment";

        public bool CanInteract(PlayerInteractor interactor) => Owner != null;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            Owner?.ToggleDoors();
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }
}
