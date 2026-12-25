using UnityEngine;

namespace ChaiThela.Gameplay
{
    public interface IInteractable
    {
        string PromptTitle { get; }
        string PromptAction { get; }
        bool CanInteract(PlayerInteractor interactor);
        void OnPrimaryInteract(PlayerInteractor interactor);
        void OnSecondaryInteract(PlayerInteractor interactor);
    }
}
