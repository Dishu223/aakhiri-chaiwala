using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Audio;
using ChaiThela.UI;

namespace ChaiThela.Advanced
{
    public class AdvancedSimpleInteract : MonoBehaviour, IInteractable
    {
        public string Title = "Prop";
        public string Action = "[E] Inspect";
        public string Feedback = "Ready!";

        public void Init(string title, string action, string feedback)
        {
            Title = title; Action = action; Feedback = feedback;
        }

        public string PromptTitle => Title;
        public string PromptAction => Action;
        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            ProceduralAudioBank.Instance?.PlayClick();
            EconomyDomain.Instance?.RaiseToast(Feedback, GamePalette.UiBrass);
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }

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
