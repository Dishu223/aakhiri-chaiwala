using UnityEngine;
using ChaiThela.UI;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Underside Reserve Storage Doors on the Thela.
    /// Interacting ([E]) opens the SEPARATE Reserve Inventory (different from [I] Deck Stock!)
    /// where players transfer spare ingredients & cups up to the Thela deck.
    /// </summary>
    public class ThelaStorageCompartment : MonoBehaviour, IInteractable
    {
        public string PromptTitle => "Underside Reserve Storage";
        public string PromptAction => "[E] Open Reserve Inventory";

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            Audio.ProceduralAudioBank.Instance?.PlayClick();
            PrototypeUIController.Instance?.OpenUndersideReserveInventory();
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }
}
