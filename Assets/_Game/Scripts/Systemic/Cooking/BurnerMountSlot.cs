using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;

namespace ChaiThela.Systemic
{
    /// <summary>
    /// Live snap-mount grate on any 1-burner, 2-burner, or 4-burner stove.
    /// Accepts heat-safe vessels (Patila, Kadhai, Tawa, KetliThermos, or legacy ChaiPatila),
    /// shows a hover highlight ring, mounts/unmounts cleanly with [E] or [Q], stays synced with SnapShelfSlot,
    /// supports carried LPG hose attachment, and feeds LinkedBurner.MountedVessel.
    /// </summary>
    public class BurnerMountSlot : MonoBehaviour, IInteractable
    {
        public static readonly List<BurnerMountSlot> AllSlots = new List<BurnerMountSlot>();

        [Header("Links")]
        public string SlotLabel = "Gas Burner Grate";
        public ModularGasBurner LinkedBurner;
        public Transform MountPoint;
        public Renderer HighlightRingRenderer;

        [Header("Runtime State")]
        public PlaceableItem MountedPlaceable;
        public UniversalContainer MountedContainer;
        public ChaiPatila LegacyPatila;

        public bool IsOccupied => MountedPlaceable != null || MountedContainer != null || LegacyPatila != null;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static MaterialPropertyBlock _mpb;

        private void OnEnable()
        {
            if (!AllSlots.Contains(this)) AllSlots.Add(this);
            if (MountPoint == null) MountPoint = transform;
            if (LinkedBurner == null) LinkedBurner = GetComponent<ModularGasBurner>() ?? GetComponentInParent<ModularGasBurner>();
            EnsureHighlightRing();
            EnsureSnapSlot();
        }

        private void EnsureSnapSlot()
        {
            var snap = GetComponent<SnapShelfSlot>();
            if (snap == null) snap = gameObject.AddComponent<SnapShelfSlot>();
            snap.SlotLabel = SlotLabel;
            snap.AcceptanceMode = SlotAcceptanceMode.StoveBurnerGrate;
            snap.MaxAllowedSize = ItemSizeTier.Medium;
            snap.LinkedBurner = LinkedBurner;
            snap.AllowDisplayCase = false;
        }

        private void OnDisable()
        {
            AllSlots.Remove(this);
        }

        private void Update()
        {
            UpdateHoverHighlight();
            SyncLegacyPatilaHeat();
        }

        public static bool IsHeatSafeVessel(GrabbableItem item)
        {
            if (item == null) return false;
            if (item.GetComponent<ChaiPatila>() != null || item.Kind == ToolKind.Patila) return true;
            if (item.GetComponent<ChaiThela.Sprint1.KetliThermos>() != null) return true;

            var uc = item as UniversalContainer ?? item.GetComponent<UniversalContainer>();
            if (uc != null)
            {
                return uc.Archetype == VesselArchetype.Patila ||
                       uc.Archetype == VesselArchetype.Kadhai ||
                       uc.Archetype == VesselArchetype.Tawa ||
                       uc.Archetype == VesselArchetype.KetliThermos;
            }

            string n = ((item.DisplayName ?? "") + " " + item.name).ToLowerInvariant();
            return n.Contains("patila") || n.Contains("kadhai") || n.Contains("tawa") || n.Contains("ketli");
        }

        public bool CanMount(GrabbableItem item)
        {
            return !IsOccupied && isActiveAndEnabled && IsHeatSafeVessel(item);
        }

        public bool MountVessel(GrabbableItem item, PlayerInteractor interactor = null)
        {
            if (!CanMount(item)) return false;

            if (interactor != null && interactor.ActiveHeld == item)
                interactor.DetachActiveForPlacement();

            var placeable = item.GetComponent<PlaceableItem>();
            if (placeable == null)
            {
                placeable = item.gameObject.AddComponent<PlaceableItem>();
                placeable.ItemId = string.IsNullOrEmpty(item.DisplayName) ? item.name : item.DisplayName;
                placeable.Category = ProductCategory.CookwareAndKettle;
                placeable.SizeTier = ItemSizeTier.Medium;
            }
            placeable.CaptureOriginalScale();

            if (placeable.CurrentFreeSurface != null) placeable.CurrentFreeSurface.RemoveItem(placeable);
            if (placeable.CurrentShelfSlot != null) placeable.CurrentShelfSlot.ClearSlot();

            Transform anchor = MountPoint != null ? MountPoint : transform;
            Quaternion bestRot = SnapShelfSlot.ComputeNonOverlappingRotation(anchor, placeable, anchor.rotation);
            item.PlaceAt(anchor.position, bestRot, anchor, true);
            item.transform.localPosition = Vector3.zero;
            item.transform.rotation = bestRot;

            if (placeable.HasCapturedOriginalScale)
            {
                Vector3 pScale = anchor.lossyScale;
                Vector3 target = placeable.OriginalWorldScale;
                item.transform.localScale = new Vector3(
                    Mathf.Abs(pScale.x) > 0.0001f ? target.x / pScale.x : target.x,
                    Mathf.Abs(pScale.y) > 0.0001f ? target.y / pScale.y : target.y,
                    Mathf.Abs(pScale.z) > 0.0001f ? target.z / pScale.z : target.z);
            }

            var rb = item.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;

            placeable.SetNestedHierarchyHeld(false);

            var snap = GetComponent<SnapShelfSlot>();
            if (snap != null && snap.IsEmpty)
            {
                snap.SnapItem(placeable, bestRot);
                if (MountPoint != null && MountPoint != snap.transform)
                    item.transform.position = MountPoint.position;
            }
            else
            {
                MountedPlaceable = placeable;
                MountedContainer = item as UniversalContainer ?? item.GetComponent<UniversalContainer>();
                LegacyPatila = item.GetComponent<ChaiPatila>();
                if (LinkedBurner != null)
                    LinkedBurner.MountedVessel = MountedContainer;
            }

            GetComponentInParent<ThelaLoadAndWobbleController>()?.RecalculateLoad();
            ProceduralAudioBank.Instance?.PlayClink();
            EconomyDomain.Instance?.RaiseToast($"Placed {item.DisplayName} on {SlotLabel}!", GamePalette.UiBrass);
            return true;
        }

        public GrabbableItem UnmountVessel()
        {
            GrabbableItem item = (GrabbableItem)MountedContainer
                ?? (LegacyPatila != null ? LegacyPatila.GetComponent<GrabbableItem>() : null)
                ?? (MountedPlaceable != null ? MountedPlaceable.GetComponent<GrabbableItem>() : null);

            var snap = GetComponent<SnapShelfSlot>();
            if (snap != null && !snap.IsEmpty)
            {
                snap.ClearSlot();
            }

            MountedPlaceable = null;
            MountedContainer = null;
            LegacyPatila = null;

            if (LinkedBurner != null)
                LinkedBurner.MountedVessel = null;

            GetComponentInParent<ThelaLoadAndWobbleController>()?.RecalculateLoad();
            return item;
        }

        // ─── IInteractable ────────────────────────────────────────────────────

        public string PromptTitle
        {
            get
            {
                if (IsOccupied)
                {
                    string name = MountedContainer != null ? MountedContainer.DisplayName
                        : LegacyPatila != null ? "Chai Patila" : "Vessel";
                    return $"{SlotLabel} ({name})";
                }
                return LinkedBurner != null ? LinkedBurner.PromptTitle : SlotLabel;
            }
        }

        public string PromptAction
        {
            get
            {
                if (LPGCylinderConnector.ActiveCarriedHose != null)
                    return "[E] Attach LPG Gas Hose to Stove  ·  [RMB] Drop Hose";

                var interactor = PlayerInteractor.Instance;
                var held = interactor != null ? interactor.ActiveHeld : null;

                if (CanMount(held))
                    return $"[E] / [Q] Place {held.DisplayName} on Burner";

                if (IsOccupied)
                {
                    if (held != null && MountedContainer != null)
                    {
                        string ctx = SystemicInteractionResolver.GetPromptAction(held, MountedContainer, interactor);
                        if (!string.IsNullOrEmpty(ctx))
                            return ctx + "  ·  [RMB] Toggle Burner";
                        return $"[E] Use {held.DisplayName} on {MountedContainer.DisplayName}  ·  [RMB] Toggle Burner";
                    }
                    return "[E] Pick Up Vessel  ·  [RMB] Toggle Burner";
                }

                return LinkedBurner != null ? LinkedBurner.PromptAction : "[E] Place Patila / Kadhai / Ketli";
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (interactor == null) return;

            if (LPGCylinderConnector.ActiveCarriedHose != null)
            {
                LPGCylinderConnector.ActiveCarriedHose.TryAttachToStove(transform, false);
                return;
            }

            var held = interactor.ActiveHeld;

            // 1. Holding a heat-safe vessel + empty grate -> mount it!
            if (CanMount(held))
            {
                MountVessel(held, interactor);
                return;
            }

            // 2. Occupied grate + holding an ingredient/jug/spoon -> delegate interaction to mounted vessel!
            if (IsOccupied && held != null && MountedContainer != null)
            {
                MountedContainer.OnPrimaryInteract(interactor);
                return;
            }

            // 3. Occupied grate + empty hand -> pick up the mounted vessel!
            if (IsOccupied && interactor.FindFreeHand() != -1)
            {
                var vessel = UnmountVessel();
                if (vessel != null)
                    interactor.Grab(vessel);
                return;
            }

            // 4. Empty grate + not holding vessel -> delegate to ModularGasBurner (ignite / turn gas on)
            if (LinkedBurner != null)
                LinkedBurner.OnPrimaryInteract(interactor);
        }

        public void OnSecondaryInteract(PlayerInteractor interactor)
        {
            if (LPGCylinderConnector.ActiveCarriedHose != null)
            {
                LPGCylinderConnector.ActiveCarriedHose.DropCarriedHose(false);
                return;
            }

            if (LinkedBurner != null)
                LinkedBurner.OnSecondaryInteract(interactor);
        }

        private void SyncLegacyPatilaHeat()
        {
            if (LegacyPatila == null || LinkedBurner == null) return;
            LegacyPatila.SetHeat(LinkedBurner.GasState == BurnerGasState.Lit);
        }

        private void UpdateHoverHighlight()
        {
            if (HighlightRingRenderer == null) return;
            var interactor = PlayerInteractor.Instance;
            bool show = interactor != null && CanMount(interactor.ActiveHeld) &&
                        (interactor.CurrentTarget as Component) != null &&
                        (((Component)interactor.CurrentTarget).transform == transform ||
                         ((Component)interactor.CurrentTarget).transform.IsChildOf(transform));

            HighlightRingRenderer.enabled = show;
            if (show)
            {
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * 6f);
                Color c = new Color(0.25f, 0.92f, 0.55f, 0.72f * pulse);
                _mpb.SetColor(BaseColorId, c);
                _mpb.SetColor(EmissionId, c * 1.4f);
                HighlightRingRenderer.SetPropertyBlock(_mpb);
            }
        }

        private void EnsureHighlightRing()
        {
            if (HighlightRingRenderer != null) return;
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "BurnerSnapRing";
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(MountPoint, false);
            ring.transform.localPosition = new Vector3(0f, 0.004f, 0f);
            ring.transform.localScale = new Vector3(0.18f, 0.003f, 0.18f);
            var r = ring.GetComponent<Renderer>();
            r.sharedMaterial = GamePalette.MakeLitTransparent("Mat_BurnerSnapRing", new Color(0.25f, 0.92f, 0.55f, 0.55f));
            r.enabled = false;
            HighlightRingRenderer = r;
        }
    }
}
