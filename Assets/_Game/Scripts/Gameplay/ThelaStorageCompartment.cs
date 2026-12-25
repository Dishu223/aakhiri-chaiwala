using UnityEngine;
using ChaiThela.Core;
using ChaiThela.UI;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Underside storage compartment built into the Thela.
    /// Interact ([E]) or press [I] nearby to open the Minecraft-style Grid Storage UI!
    /// </summary>
    public class ThelaStorageCompartment : MonoBehaviour, IInteractable
    {
        public string PromptTitle => "Thela Underside Storage";
        public string PromptAction => "[E] / [I] Open Storage Inventory";

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            PrototypeUIController.Instance?.ToggleStorageInventory();
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }
}
