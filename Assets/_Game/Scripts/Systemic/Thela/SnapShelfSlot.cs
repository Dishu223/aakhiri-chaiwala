using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Gameplay;

namespace ChaiThela.Systemic
{
    /// <summary>
    /// Smart magnetic shelf slot with ProductCategory filtering and mutual exclusion!
    /// - Exclusive DisplayCase slots lock out all sibling sub-slots on the same shelf when occupied
    ///   (1 Display Case per Big Shelf — zero overlapping ever!).
    /// - Multiple Jugs, Kettles, or Dabbe neatly snap into side-by-side sub-slots on either a
    ///   Single Big Shelf (3 side-by-side) or a Multi-Tier Small Shelf (3 per tier = 6 total!).
    /// </summary>
    public class SnapShelfSlot : MonoBehaviour, IInteractable
    {
        public static readonly List<SnapShelfSlot> AllSlots = new List<SnapShelfSlot>();

        public string SlotLabel = "Shelf Slot";
        public ItemSizeTier MaxAllowedSize = ItemSizeTier.Small;

        [Header("Category & Exclusivity Rules")]
        [Tooltip("If true, this slot ONLY accepts DisplayCase items and locks out all other slots on this shelf.")]
        public bool ExclusiveForDisplayCase = false;
        [Tooltip("If false, DisplayCase items cannot be placed in this slot.")]
        public bool AllowDisplayCase = false;

        public bool SheltersFromRain = true;
        public PlaceableItem Occupant { get; private set; }

        public bool IsEmpty => Occupant == null;

        public string PromptTitle => IsEmpty ? $"{SlotLabel} (Empty)" : $"{SlotLabel} ({Occupant.ItemId})";
        public string PromptAction => IsEmpty ? "[E] / [Q] Snap Held Item" : "[E] Take Item";

        private AttachableShelf _parentShelf;

        private void Awake()
        {
            _parentShelf = GetComponentInParent<AttachableShelf>();
        }

        private void OnEnable()
        {
            if (_parentShelf == null) _parentShelf = GetComponentInParent<AttachableShelf>();
            if (!AllSlots.Contains(this)) AllSlots.Add(this);
        }

        private void OnDisable()
        {
            AllSlots.Remove(this);
        }

        public bool CanSnap(PlaceableItem item)
        {
            if (!isActiveAndEnabled || !gameObject.activeInHierarchy) return false;
            if (!IsEmpty || item == null) return false;
            if (item.SizeTier > MaxAllowedSize) return false;

            bool isCase = item.Category == ProductCategory.DisplayCase || item.SizeTier == ItemSizeTier.Large;

            if (ExclusiveForDisplayCase)
            {
                // Exclusive case slot ONLY accepts DisplayCases, and ONLY when the entire shelf is empty!
                if (!isCase) return false;
                if (_parentShelf != null && _parentShelf.HasAnyOccupiedSlots()) return false;
                return true;
            }
            else
            {
                // Regular sub-slot rejects DisplayCases (unless explicitly allowed) AND is locked out if an exclusive Case sits on this shelf!
                if (isCase && !AllowDisplayCase) return false;
                if (_parentShelf != null && _parentShelf.HasExclusiveOccupant()) return false;
                return true;
            }
        }

        public static SnapShelfSlot FindBestForAim(Ray aimRay, PlaceableItem item, float maxReach = 4.8f, float maxRayOffset = 0.42f)
        {
            if (item == null) return null;
            SnapShelfSlot best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < AllSlots.Count; i++)
            {
                var slot = AllSlots[i];
                if (slot == null || !slot.CanSnap(item)) continue;

                Vector3 target = slot.transform.position + Vector3.up * 0.12f;
                Vector3 toSlot = target - aimRay.origin;
                float along = Vector3.Dot(toSlot, aimRay.direction);
                if (along < 0.35f || along > maxReach) continue;

                Vector3 closestOnRay = aimRay.origin + aimRay.direction * along;
                float perpDist = Vector3.Distance(target, closestOnRay);
                float radius = slot.ExclusiveForDisplayCase ? maxRayOffset * 1.45f : maxRayOffset;
                if (perpDist > radius) continue;

                float score = perpDist + along * 0.03f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = slot;
                }
            }
            return best;
        }

        public bool SnapItem(PlaceableItem item)
        {
            if (!CanSnap(item)) return false;

            if (item.CurrentFreeSurface != null) item.CurrentFreeSurface.RemoveItem(item);
            if (item.CurrentShelfSlot != null) item.CurrentShelfSlot.ClearSlot();

            Occupant = item;
            item.CurrentShelfSlot = this;
            item.transform.SetParent(transform, false);
            item.transform.localPosition = Vector3.zero;
            item.transform.localRotation = Quaternion.identity;

            var cols = item.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) cols[i].enabled = true;

            var uc = item.GetComponent<UniversalContainer>();
            if (uc != null) uc.IsShelteredFromRain = SheltersFromRain;

            var ctrl = GetComponentInParent<ThelaLoadAndWobbleController>();
            if (ctrl != null) ctrl.RecalculateLoad();
            return true;
        }

        public PlaceableItem ClearSlot()
        {
            var prev = Occupant;
            Occupant = null;
            if (prev != null && prev.CurrentShelfSlot == this)
                prev.CurrentShelfSlot = null;

            var ctrl = GetComponentInParent<ThelaLoadAndWobbleController>();
            if (ctrl != null) ctrl.RecalculateLoad();
            return prev;
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            if (interactor == null) return false;
            if (IsEmpty && interactor.HeldItem != null)
                return CanSnap(interactor.HeldItem.GetComponent<PlaceableItem>());
            return !IsEmpty && interactor.FindFreeHand() != -1;
        }

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (interactor == null) return;
            if (IsEmpty && interactor.HeldItem != null)
            {
                interactor.PlaceActiveAtPreview();
            }
            else if (!IsEmpty)
            {
                var grab = Occupant.GetComponent<GrabbableItem>();
                if (grab != null && interactor.CanGrabItem(grab))
                {
                    ClearSlot();
                    interactor.Grab(grab);
                }
            }
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }
}
