using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Systemic.Foundation;

namespace ChaiThela.Systemic.Plates
{
    /// <summary>
    /// Shelf snap zone that neatly holds single PlainPlateItems OR full plate stacks
    /// in real-world spaced slots (300mm pitch for 260mm plates), with live GREEN snap preview!
    /// </summary>
    public class ShelfPlateZone : MonoBehaviour, IInteractable, IPlacementSnapPreview
    {
        public string ShelfLabel = "Plate Shelf";
        public int MaxSlots = 3;
        public float SlotPitchMeters = 0.30f; // 260mm plate + 40mm breathing room
        public Vector3 FirstSlotMetersOffset = new Vector3(-0.30f, 0.020f, 0f); // Flush on 40mm-thick shelf top

        private readonly List<PlainPlateItem> _storedPlates = new List<PlainPlateItem>();

        public string PromptTitle => $"{ShelfLabel} ({CountValid()}/{MaxSlots} slots)";
        public string PromptAction
        {
            get
            {
                var held = PlayerInteractor.Instance?.ActiveHeld;
                if (held is PlainPlateItem)
                    return CountValid() < MaxSlots ? "[E] / [Q] Snap Plate / Stack on Shelf" : "Shelf Full";
                return CountValid() > 0 ? "[E] Take Plate / Stack From Shelf" : "Hold a Plate or Stack to Store";
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public bool TryGetSnapPreviewPose(GrabbableItem heldItem, out Vector3 worldPos, out Quaternion worldRot)
        {
            worldPos = transform.position;
            worldRot = transform.rotation;
            PruneNulls();
            if (!(heldItem is PlainPlateItem) || _storedPlates.Count >= MaxSlots) return false;

            int idx = _storedPlates.Count;
            worldPos = transform.position + transform.rotation * (FirstSlotMetersOffset + new Vector3(idx * SlotPitchMeters, 0f, 0f));
            worldRot = transform.rotation;
            return true;
        }

        public bool TryCommitSnapPlacement(GrabbableItem heldItem, PlayerInteractor interactor)
        {
            PruneNulls();
            if (!(heldItem is PlainPlateItem) || interactor == null || interactor.ActiveHeld != heldItem) return false;
            if (_storedPlates.Count >= MaxSlots) return false;
            OnPrimaryInteract(interactor);
            return true;
        }

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (interactor == null) return;
            PruneNulls();

            if (interactor.ActiveHeld is PlainPlateItem heldPlate)
            {
                if (_storedPlates.Count >= MaxSlots)
                {
                    ProceduralAudioBank.Instance?.PlayBad();
                    EconomyDomain.Instance?.RaiseToast($"{ShelfLabel} is full!", GamePalette.UiVermilion);
                    return;
                }

                interactor.DetachActiveForPlacement();
                int idx = _storedPlates.Count;
                Vector3 worldSlot = transform.position + transform.rotation * (FirstSlotMetersOffset + new Vector3(idx * SlotPitchMeters, 0f, 0f));
                heldPlate.PlaceAt(worldSlot, transform.rotation, transform, keepKinematic: true);

                _storedPlates.Add(heldPlate);
                ProceduralAudioBank.Instance?.PlayClink();
                return;
            }

            if (_storedPlates.Count > 0 && interactor.FindFreeHand() != -1)
            {
                int last = _storedPlates.Count - 1;
                var plate = _storedPlates[last];
                _storedPlates.RemoveAt(last);
                if (plate != null)
                {
                    plate.transform.SetParent(null, true);
                    interactor.Grab(plate);
                }
            }
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }

        private int CountValid() { PruneNulls(); return _storedPlates.Count; }

        private void PruneNulls()
        {
            for (int i = _storedPlates.Count - 1; i >= 0; i--)
                if (_storedPlates[i] == null || _storedPlates[i].IsHeld) _storedPlates.RemoveAt(i);
        }
    }

    /// <summary>
    /// Drop-in Fridge / Cooler shelf zone: accepts plates (empty or with food/chutney/cups)
    /// and chills them + all carried items to 4°C, with live GREEN snap preview!
    /// </summary>
    public class FridgeThermalZone : MonoBehaviour, IInteractable, IPlacementSnapPreview
    {
        public string FridgeLabel = "Mini Fridge";
        public float TargetTempC = 4f;
        public float CoolingRateCPerSec = 2.5f;
        public int MaxItems = 4;

        private readonly List<GrabbableItem> _chilledItems = new List<GrabbableItem>();

        public string PromptTitle => $"{FridgeLabel} ({CountValid()}/{MaxItems} · {TargetTempC:0}°C)";
        public string PromptAction
        {
            get
            {
                var held = PlayerInteractor.Instance?.ActiveHeld;
                if (held != null && IsFridgeSafeItem(held))
                    return CountValid() < MaxItems ? "[E] / [Q] Store Inside Fridge" : "Fridge Full";
                return CountValid() > 0 ? "[E] Take Chilled Item" : "Hold Plate / Cup / Food to Chill";
            }
        }

        private void Update()
        {
            PruneNulls();
            float dt = Time.deltaTime;
            for (int i = 0; i < _chilledItems.Count; i++)
            {
                var body = _chilledItems[i].GetComponent<IThermalBody>();
                if (body != null)
                {
                    body.CurrentZone = ThermalZoneKind.Fridge;
                    body.ApplyThermalTick(TargetTempC, CoolingRateCPerSec, dt);
                }
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public bool TryGetSnapPreviewPose(GrabbableItem heldItem, out Vector3 worldPos, out Quaternion worldRot)
        {
            worldPos = transform.position;
            worldRot = transform.rotation;
            PruneNulls();
            if (heldItem == null || !IsFridgeSafeItem(heldItem) || _chilledItems.Count >= MaxItems) return false;

            int idx = _chilledItems.Count;
            Vector3 metersOff = new Vector3((idx % 2 == 0 ? -0.14f : 0.14f), 0.16f + (idx / 2) * 0.28f, 0f);
            worldPos = transform.position + transform.rotation * metersOff;
            worldRot = transform.rotation;
            return true;
        }

        public bool TryCommitSnapPlacement(GrabbableItem heldItem, PlayerInteractor interactor)
        {
            PruneNulls();
            if (heldItem == null || interactor == null || interactor.ActiveHeld != heldItem) return false;
            if (!IsFridgeSafeItem(heldItem) || _chilledItems.Count >= MaxItems) return false;
            OnPrimaryInteract(interactor);
            return true;
        }

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (interactor == null) return;
            PruneNulls();

            var held = interactor.ActiveHeld;
            if (held != null)
            {
                if (!IsFridgeSafeItem(held))
                {
                    ProceduralAudioBank.Instance?.PlayBad();
                    EconomyDomain.Instance?.RaiseToast($"{held.DisplayName} cannot go in the fridge!", GamePalette.UiVermilion);
                    return;
                }
                if (_chilledItems.Count >= MaxItems)
                {
                    ProceduralAudioBank.Instance?.PlayBad();
                    EconomyDomain.Instance?.RaiseToast($"{FridgeLabel} is full!", GamePalette.UiVermilion);
                    return;
                }

                interactor.DetachActiveForPlacement();
                int idx = _chilledItems.Count;
                Vector3 metersOff = new Vector3((idx % 2 == 0 ? -0.14f : 0.14f), 0.16f + (idx / 2) * 0.28f, 0f);
                Vector3 worldSlot = transform.position + transform.rotation * metersOff;
                held.PlaceAt(worldSlot, transform.rotation, transform, keepKinematic: true);

                var body = held.GetComponent<IThermalBody>();
                if (body != null) body.CurrentZone = ThermalZoneKind.Fridge;

                _chilledItems.Add(held);
                ProceduralAudioBank.Instance?.PlayClink();
                EconomyDomain.Instance?.RaiseToast($"Chilling {held.DisplayName} at {TargetTempC:0}°C!", GamePalette.UiSage);
                return;
            }

            if (_chilledItems.Count > 0 && interactor.FindFreeHand() != -1)
            {
                int last = _chilledItems.Count - 1;
                var item = _chilledItems[last];
                _chilledItems.RemoveAt(last);
                if (item != null)
                {
                    item.transform.SetParent(null, true);
                    var body = item.GetComponent<IThermalBody>();
                    if (body != null) body.CurrentZone = ThermalZoneKind.Ambient;
                    interactor.Grab(item);
                }
            }
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }

        private bool IsFridgeSafeItem(GrabbableItem item)
        {
            var body = item.GetComponent<IThermalBody>();
            if (body != null) return body.IsFridgeSafe;
            return item is PlainPlateItem || item is CupItem;
        }

        private int CountValid() { PruneNulls(); return _chilledItems.Count; }

        private void PruneNulls()
        {
            for (int i = _chilledItems.Count - 1; i >= 0; i--)
                if (_chilledItems[i] == null || _chilledItems[i].IsHeld) _chilledItems.RemoveAt(i);
        }
    }

    /// <summary>
    /// Drop-in Patila Lid Receiver: attach to any ChaiPatila (or cooking vessel).
    /// Any flat plate with diameter >= RimDiameterMm - 5mm snaps GREEN onto the rim as a lid!
    /// </summary>
    public class PatilaLidReceiver : MonoBehaviour, IPlacementSnapPreview
    {
        public float VesselRimDiameterMm = 200f;
        public float RimTopOffsetMeters = 0.125f;

        private PlainPlateItem _attachedPlate;

        public bool IsCovered => _attachedPlate != null;

        public bool TryGetSnapPreviewPose(GrabbableItem heldItem, out Vector3 worldPos, out Quaternion worldRot)
        {
            worldPos = transform.position + transform.up * RimTopOffsetMeters;
            worldRot = transform.rotation;
            if (IsCovered || !(heldItem is PlainPlateItem plate)) return false;
            if (!plate.IsEmpty || plate.PlateStackCount > 1) return false;
            float plateDiam = plate.Systemic != null ? plate.Systemic.RimDiameterMm : 260f;
            return plateDiam >= VesselRimDiameterMm - 5f;
        }

        public bool TryCommitSnapPlacement(GrabbableItem heldItem, PlayerInteractor interactor)
        {
            if (heldItem is PlainPlateItem plate && interactor != null && interactor.ActiveHeld == plate)
                return TryCoverWithPlate(plate, interactor);
            return false;
        }

        public bool TryCoverWithPlate(PlainPlateItem plate, PlayerInteractor interactor = null)
        {
            if (plate == null || IsCovered) return false;
            if (!plate.IsEmpty || plate.PlateStackCount > 1)
            {
                EconomyDomain.Instance?.RaiseToast("Use a single empty plate to cover the patila!", GamePalette.UiBrass);
                return false;
            }

            float plateDiam = plate.Systemic != null ? plate.Systemic.RimDiameterMm : 260f;
            if (plateDiam < VesselRimDiameterMm - 5f)
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast($"Plate ({plateDiam:0}mm) is too small to cover this patila ({VesselRimDiameterMm:0}mm)!", GamePalette.UiVermilion);
                return false;
            }

            if (interactor != null && interactor.ActiveHeld == plate)
                interactor.DetachActiveForPlacement();

            _attachedPlate = plate;
            plate.SetCoveringReceiver(this);
            plate.PlaceAt(transform.position + transform.up * RimTopOffsetMeters, transform.rotation, transform, keepKinematic: true);

            ProceduralAudioBank.Instance?.PlayClink();
            EconomyDomain.Instance?.RaiseToast("Patila covered! Heat retention boosted.", GamePalette.UiSage);
            return true;
        }

        public PlainPlateItem RemoveLidPlate()
        {
            if (_attachedPlate == null) return null;
            var plate = _attachedPlate;
            _attachedPlate = null;
            plate.SetCoveringReceiver(null);
            plate.transform.SetParent(null, true);
            var rb = plate.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = false;
            ProceduralAudioBank.Instance?.PlayClink();
            return plate;
        }
    }
}
