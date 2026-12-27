using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Gameplay;

namespace ChaiThela.Systemic
{
    public enum SlotAcceptanceMode
    {
        GeneralShelf,
        StoveBurnerGrate,
        ChillerInterior,
        PlateFoodBay
    }

    /// <summary>
    /// Universal magnetic [Q] / [E] snap slot across the entire game:
    /// - GeneralShelf: Cart shelves (DisplayCase exclusivity + multi-jug/dabba sub-slots)
    /// - StoveBurnerGrate: 1-Burner, 2-Burner, and Starter Stove grates (Patila, Kadhai, Tawa, Ketli -> syncs ModularGasBurner!)
    /// - ChillerInterior: Interior shelves inside Mini-Fridge & Cold-Drink Cooler (requires door open, auto-chills items!)
    /// - PlateFoodBay: Thali & Paper Dona bays (food pieces, katoris, chutney cups!)
    /// </summary>
    public class SnapShelfSlot : MonoBehaviour, IInteractable
    {
        public static readonly List<SnapShelfSlot> AllSlots = new List<SnapShelfSlot>();

        public string SlotLabel = "Shelf Slot";
        public ItemSizeTier MaxAllowedSize = ItemSizeTier.Small;

        [Header("Universal Snap Role")]
        public SlotAcceptanceMode AcceptanceMode = SlotAcceptanceMode.GeneralShelf;
        public ModularGasBurner LinkedBurner;
        public UniversalContainer ParentAppliance;
        public bool SetsRefrigeratedState = false;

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
            if (AcceptanceMode == SlotAcceptanceMode.StoveBurnerGrate && LinkedBurner == null)
                LinkedBurner = GetComponent<ModularGasBurner>() ?? GetComponentInParent<ModularGasBurner>();
            if (AcceptanceMode == SlotAcceptanceMode.ChillerInterior && ParentAppliance == null)
                ParentAppliance = GetComponentInParent<UniversalContainer>();
        }

        private void OnEnable()
        {
            if (_parentShelf == null) _parentShelf = GetComponentInParent<AttachableShelf>();
            if (AcceptanceMode == SlotAcceptanceMode.StoveBurnerGrate && LinkedBurner == null)
                LinkedBurner = GetComponent<ModularGasBurner>() ?? GetComponentInParent<ModularGasBurner>();
            if (AcceptanceMode == SlotAcceptanceMode.ChillerInterior && ParentAppliance == null)
                ParentAppliance = GetComponentInParent<UniversalContainer>();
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

            // Never snap an item onto a slot inside itself!
            if (transform.IsChildOf(item.transform)) return false;

            var grab = item.GetComponent<GrabbableItem>();

            switch (AcceptanceMode)
            {
                case SlotAcceptanceMode.StoveBurnerGrate:
                    if (LinkedBurner != null && LinkedBurner.MountedVessel != null) return false;
                    var bms = GetComponent<BurnerMountSlot>();
                    if (bms != null && bms.IsOccupied) return false;
                    return BurnerMountSlot.IsHeatSafeVessel(grab);

                case SlotAcceptanceMode.ChillerInterior:
                    if (ParentAppliance != null && ParentAppliance.HasLid && !ParentAppliance.IsLidOpen)
                        return false;
                    if (item.Category == ProductCategory.DisplayCase || item.SizeTier > MaxAllowedSize)
                        return false;
                    return true;

                case SlotAcceptanceMode.PlateFoodBay:
                    if (item.SizeTier > MaxAllowedSize) return false;
                    if (item.Category == ProductCategory.DisplayCase || item.Category == ProductCategory.CookwareAndKettle)
                        return false;
                    var ucPlate = item.GetComponent<UniversalContainer>();
                    if (ucPlate != null)
                    {
                        return ucPlate.Archetype == VesselArchetype.SteelKatori ||
                               ucPlate.Archetype == VesselArchetype.PaperDona ||
                               ucPlate.Archetype == VesselArchetype.GenericBowl ||
                               ucPlate.Archetype == VesselArchetype.CuttingGlass ||
                               ucPlate.Archetype == VesselArchetype.ClayKulhad ||
                               ucPlate.Archetype == VesselArchetype.PaperCup;
                    }
                    return true;

                default:
                    if (item.SizeTier > MaxAllowedSize) return false;
                    bool isCase = item.Category == ProductCategory.DisplayCase || item.SizeTier == ItemSizeTier.Large;
                    if (ExclusiveForDisplayCase)
                    {
                        if (!isCase) return false;
                        if (_parentShelf != null && _parentShelf.HasAnyOccupiedSlots()) return false;
                        return true;
                    }
                    else
                    {
                        if (isCase && !AllowDisplayCase) return false;
                        if (_parentShelf != null && _parentShelf.HasExclusiveOccupant()) return false;
                        return true;
                    }
            }
        }

        /// <summary>
        /// Computes a Y-axis rotation (testing 0, 180, 90, 270 deg) for cookware/patilas so long handles
        /// automatically flip 180 deg away from adjacent occupied burners or neighboring patilas!
        /// </summary>
        public static Quaternion ComputeNonOverlappingRotation(Transform slotTf, PlaceableItem item, Quaternion baseRot)
        {
            if (slotTf == null || item == null) return baseRot;
            var grab = item.GetComponent<GrabbableItem>();
            var uc = item.GetComponent<UniversalContainer>();
            bool isHandledCookware = (grab != null && grab.Kind == ChaiThela.Domain.ToolKind.Patila) ||
                                     (uc != null && (uc.Archetype == VesselArchetype.Patila || uc.Archetype == VesselArchetype.Kadhai || uc.Archetype == VesselArchetype.Tawa || uc.Archetype == VesselArchetype.KetliThermos));
            if (!isHandledCookware) return baseRot;

            // Estimate local horizontal handle direction from renderer mesh bounds farthest from pivot
            Vector3 localHandleDir = Vector3.right;
            var mfs = item.GetComponentsInChildren<MeshFilter>(true);
            float maxOffsetSq = 0.0004f;
            for (int i = 0; i < mfs.Length; i++)
            {
                if (mfs[i] == null || mfs[i].sharedMesh == null) continue;
                Vector3 c = item.transform.InverseTransformPoint(mfs[i].transform.TransformPoint(mfs[i].sharedMesh.bounds.center));
                c.y = 0f;
                if (c.sqrMagnitude > maxOffsetSq)
                {
                    maxOffsetSq = c.sqrMagnitude;
                    localHandleDir = c.normalized;
                }
            }

            // Collect nearby occupied cookware/burner positions within 0.60m horizontally
            var neighbors = new List<Vector3>();
            Vector3 slotPos = slotTf.position;
            for (int i = 0; i < AllSlots.Count; i++)
            {
                var other = AllSlots[i];
                if (other == null || other.IsEmpty || other.Occupant == item || other.transform == slotTf) continue;
                Vector3 d = other.transform.position - slotPos;
                d.y = 0f;
                if (d.sqrMagnitude > 0.0004f && d.sqrMagnitude < 0.36f)
                    neighbors.Add(other.transform.position);
            }
            // Also check nearby free-placed Patilas/Cookware (zero-allocation static registry)
            var allPl = PlaceableItem.AllItems;
            for (int i = 0; i < allPl.Count; i++)
            {
                var other = allPl[i];
                if (other == null || other == item || other.CurrentShelfSlot != null) continue;
                if (other.Category != ProductCategory.CookwareAndKettle) continue;
                Vector3 d = other.transform.position - slotPos;
                d.y = 0f;
                if (d.sqrMagnitude > 0.0004f && d.sqrMagnitude < 0.36f)
                    neighbors.Add(other.transform.position);
            }
            if (neighbors.Count == 0) return baseRot;

            float[] candidateYaws = { 0f, 180f, 90f, 270f };
            Quaternion bestRot = baseRot;
            float bestMinClearance = -1f;
            const float handleReach = 0.28f;

            for (int c = 0; c < candidateYaws.Length; c++)
            {
                Quaternion candRot = baseRot * Quaternion.Euler(0f, candidateYaws[c], 0f);
                Vector3 tipPos = slotPos + (candRot * localHandleDir) * handleReach;
                float minDist = float.MaxValue;
                for (int n = 0; n < neighbors.Count; n++)
                {
                    Vector3 diff = tipPos - neighbors[n];
                    diff.y = 0f;
                    float dist = diff.magnitude;
                    if (dist < minDist) minDist = dist;
                }
                if (minDist > bestMinClearance)
                {
                    bestMinClearance = minDist;
                    bestRot = candRot;
                }
            }
            return bestRot;
        }

        public static SnapShelfSlot FindBestForAim(Ray aimRay, PlaceableItem item, float maxReach = 3.2f, float maxRayOffset = 0.24f, Vector3? aimHitPoint = null)
        {
            if (item == null) return null;
            SnapShelfSlot best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < AllSlots.Count; i++)
            {
                var slot = AllSlots[i];
                if (slot == null || !slot.CanSnap(item)) continue;

                float yBias = slot.AcceptanceMode == SlotAcceptanceMode.PlateFoodBay ? 0.025f
                    : slot.AcceptanceMode == SlotAcceptanceMode.ChillerInterior ? 0.03f
                    : slot.AcceptanceMode == SlotAcceptanceMode.StoveBurnerGrate ? 0.04f
                    : 0.08f;
                Vector3 target = slot.transform.position + Vector3.up * yBias;
                Vector3 toSlot = target - aimRay.origin;
                float along = Vector3.Dot(toSlot, aimRay.direction);
                if (along < 0.20f || along > maxReach) continue;

                float radius = slot.ExclusiveForDisplayCase ? maxRayOffset * 1.25f
                    : slot.AcceptanceMode == SlotAcceptanceMode.ChillerInterior ? maxRayOffset * 1.50f
                    : slot.AcceptanceMode == SlotAcceptanceMode.StoveBurnerGrate ? maxRayOffset * 1.25f
                    : slot.AcceptanceMode == SlotAcceptanceMode.PlateFoodBay ? maxRayOffset * 0.85f
                    : maxRayOffset;

                // Measure snap distance strictly against mouse/crosshair target point when available!
                float targetDist;
                if (aimHitPoint.HasValue)
                {
                    float hitDist = Vector3.Distance(target, aimHitPoint.Value);
                    Vector3 closestOnRay = aimRay.origin + aimRay.direction * along;
                    float perpDist = Vector3.Distance(target, closestOnRay);
                    targetDist = Mathf.Min(hitDist, perpDist);
                }
                else
                {
                    Vector3 closestOnRay = aimRay.origin + aimRay.direction * along;
                    targetDist = Vector3.Distance(target, closestOnRay);
                }
                if (targetDist > radius) continue;

                float priorityBias = slot.AcceptanceMode == SlotAcceptanceMode.StoveBurnerGrate ? -0.03f
                    : slot.AcceptanceMode == SlotAcceptanceMode.PlateFoodBay ? -0.02f
                    : slot.AcceptanceMode == SlotAcceptanceMode.ChillerInterior ? -0.02f
                    : 0f;
                float score = targetDist + priorityBias;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = slot;
                }
            }
            return best;
        }

        public bool SnapItem(PlaceableItem item, Quaternion? worldRotOverride = null)
        {
            if (!IsEmpty && Occupant != item)
            {
                ChaiThela.Audio.ProceduralAudioBank.Instance?.PlayBad();
                ChaiThela.Domain.EconomyDomain.Instance?.RaiseToast($"{SlotLabel} is already occupied!", ChaiThela.Core.GamePalette.UiVermilion);
                return false;
            }
            if (!CanSnap(item)) return false;

            item.CaptureOriginalScale();

            if (item.CurrentFreeSurface != null) item.CurrentFreeSurface.RemoveItem(item);
            if (item.CurrentShelfSlot != null) item.CurrentShelfSlot.ClearSlot();

            Occupant = item;
            item.CurrentShelfSlot = this;
            item.transform.SetParent(transform, false);
            item.transform.localPosition = Vector3.zero;
            item.transform.rotation = worldRotOverride ?? ComputeNonOverlappingRotation(transform, item, transform.rotation);

            if (item.HasCapturedOriginalScale)
            {
                Vector3 pScale = transform.lossyScale;
                Vector3 target = item.OriginalWorldScale;
                item.transform.localScale = new Vector3(
                    Mathf.Abs(pScale.x) > 0.0001f ? target.x / pScale.x : target.x,
                    Mathf.Abs(pScale.y) > 0.0001f ? target.y / pScale.y : target.y,
                    Mathf.Abs(pScale.z) > 0.0001f ? target.z / pScale.z : target.z);
            }

            item.SetPhysicsLockedToParent(true);
            var cols = item.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
                if (cols[i] != null) cols[i].enabled = true;
            var parentPlate = GetComponentInParent<PlaceableItem>();
            if (parentPlate != null && parentPlate != item)
                item.IgnoreCollisionsWith(parentPlate.GetComponentsInChildren<Collider>(true), true);
            if (PlayerController.Instance != null)
                item.IgnoreCollisionsWith(PlayerController.Instance.GetComponentsInChildren<Collider>(true), true);

            item.SetNestedHierarchyHeld(false);

            var uc = item.GetComponent<UniversalContainer>();
            var nestedUcs = item.GetComponentsInChildren<UniversalContainer>(true);
            for (int i = 0; i < nestedUcs.Length; i++)
            {
                nestedUcs[i].IsShelteredFromRain = SheltersFromRain;
                if (SetsRefrigeratedState || AcceptanceMode == SlotAcceptanceMode.ChillerInterior)
                    nestedUcs[i].IsInsideRefrigerator = true;
            }

            if (AcceptanceMode == SlotAcceptanceMode.StoveBurnerGrate)
            {
                if (LinkedBurner != null)
                    LinkedBurner.MountedVessel = uc;
                var bms = GetComponent<BurnerMountSlot>();
                if (bms != null)
                {
                    bms.MountedPlaceable = item;
                    bms.MountedContainer = uc;
                    bms.LegacyPatila = item.GetComponent<ChaiPatila>();
                }
            }

            var ctrl = GetComponentInParent<ThelaLoadAndWobbleController>();
            if (ctrl != null) ctrl.RecalculateLoad();
            return true;
        }

        public PlaceableItem ClearSlot()
        {
            var prev = Occupant;
            Occupant = null;
            if (prev != null)
            {
                if (prev.CurrentShelfSlot == this)
                    prev.CurrentShelfSlot = null;

                prev.RestoreIgnoredCollisions();
                if (prev.transform.parent == transform)
                    prev.transform.SetParent(null, true);
                var nestedUcs = prev.GetComponentsInChildren<UniversalContainer>(true);
                for (int i = 0; i < nestedUcs.Length; i++)
                {
                    if (SetsRefrigeratedState || AcceptanceMode == SlotAcceptanceMode.ChillerInterior)
                        nestedUcs[i].IsInsideRefrigerator = false;
                }
            }

            if (AcceptanceMode == SlotAcceptanceMode.StoveBurnerGrate)
            {
                if (LinkedBurner != null)
                    LinkedBurner.MountedVessel = null;
                var bms = GetComponent<BurnerMountSlot>();
                if (bms != null && (bms.MountedPlaceable == prev || (prev != null && bms.MountedContainer == prev.GetComponent<UniversalContainer>())))
                {
                    bms.MountedPlaceable = null;
                    bms.MountedContainer = null;
                    bms.LegacyPatila = null;
                }
            }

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
