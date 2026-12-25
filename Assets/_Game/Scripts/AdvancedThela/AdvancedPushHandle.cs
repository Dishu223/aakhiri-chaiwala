using UnityEngine;
using ChaiThela.Gameplay;

namespace ChaiThela.Advanced
{
    /// <summary>
    /// Side/rear push handles for steering and rolling the 3.20m flagship thela!
    /// </summary>
    public class AdvancedPushHandle : MonoBehaviour, IInteractable
    {
        public AdvancedThelaController Owner;

        public string PromptTitle => (Owner != null && Owner.IsBeingPushed)
            ? "Pushing Flagship Thela"
            : "Thela Push Handles";

        public string PromptAction => (Owner != null && Owner.IsBeingPushed)
            ? "[E] Park Cart Here"
            : "[E] Grab & Push Cart";

        public bool CanInteract(PlayerInteractor interactor) => Owner != null && (Owner.IsBeingPushed || interactor.HeldItem == null);

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (Owner == null) return;
            Transform pusher = interactor != null ? interactor.transform : null;
            Owner.TogglePush(pusher);
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }
}
