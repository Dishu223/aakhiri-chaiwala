using UnityEngine;
using ChaiThela.Gameplay;
using ChaiThela.Audio;
using ChaiThela.UI;

namespace ChaiThela.Advanced
{
    public class AdvancedReserveInteract : MonoBehaviour, IInteractable
    {
        public string Title = "Supply Crate";
        public string Action = "[E] Open Reserve Inventory";

        public void Init(string title, string action)
        {
            Title = title; Action = action;
        }

        public string PromptTitle => Title;
        public string PromptAction => Action;
        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            ProceduralAudioBank.Instance?.PlayClick();
            PrototypeUIController.Instance?.OpenUndersideReserveInventory();
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }
}
