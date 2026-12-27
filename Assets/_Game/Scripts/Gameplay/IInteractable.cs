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

    /// <summary>
    /// Implemented by slotted/magnetic receivers (Plate Shelf, Mini Fridge, Plain Plate carrier/stack,
    /// Patila Lid Receiver) so PlayerInteractor snaps the green placement hologram directly to the
    /// exact next available slot and lets either [E] or [Q] commit the snap cleanly.
    /// Flat tables/counters do NOT implement this — they stay 100% free placement anywhere!
    /// </summary>
    public interface IPlacementSnapPreview
    {
        bool TryGetSnapPreviewPose(GrabbableItem heldItem, out Vector3 worldPos, out Quaternion worldRot);
        bool TryCommitSnapPlacement(GrabbableItem heldItem, PlayerInteractor interactor);
    }
}
