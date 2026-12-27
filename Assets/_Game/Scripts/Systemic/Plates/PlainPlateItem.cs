using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Systemic.Foundation;

namespace ChaiThela.Systemic.Plates
{
    public enum PlateItemCategory
    {
        SmallCupOrStack,   // 62–76mm glass/kulhad/cup (or its stack) -> 1.5 pts
        KatoriOrStack,     // 98–115mm katori/dona (or its stack)     -> 2.0 pts
        SolidFood,         // Samosa, Bun Maska, Vada Pav, Biscuit    -> 1.5 pts
        ChutneyOrSauce     // Thick chutney/sauce dollop on rim       -> 0.5 pts
    }

    [Serializable]
    public struct PlateFoodEntry
    {
        public string FoodId;
        public string DisplayName;
        public PlateItemCategory Category;
        public float PointCost;
        public float TemperatureC;
        public float Freshness01; // 1 = fresh, decays ~11x slower inside Fridge!
        public GameObject VisualObj;
    }

    /// <summary>
    /// Step 1: Plain Plate (260mm real-world metric) with complete systemic interactions:
    /// - Solids, chutneys & sauces ONLY (strictly rejects free liquids like water/milk/chai).
    /// - 6-point Surface Capacity Budget with concentric snap slots + live GREEN snap preview.
    /// - Self-stacking up to 8 clean/empty plates (12mm real-world step + live visual stack & collider resize).
    /// - Single plate OR whole stack can be placed freely on tables or snapped onto shelves/fridges.
    /// - Fridge cold preservation propagates 4°C cold to all food/chutney/cups on the plate.
    /// - Dishwasher washable & two-hand Gamchha wipeable (hold Plate in one hand + Gamchha in other).
    /// - Diameter-based Patila lid-cover (260mm plate covers any Patila <= 265mm rim).
    /// - Throw physics: scatters contents/carried items; ceramic/breakable plates shatter into shards!
    /// </summary>
    [RequireComponent(typeof(SystemicAssetController))]
    public class PlainPlateItem : GrabbableItem, ICleanable, IPlacementSnapPreview
    {
        public const float MaxSurfacePoints = 6.0f;
        public const int MaxChutneyDollops = 2;

        [Header("Plain Plate Settings (260mm Real-World)")]
        public SystemicAssetController Systemic;
        public bool ShatterOnHardThrow = false; // Auto-enabled if Profile.MaterialKind is Ceramic/Glass
        public float SurfaceTopY = 0.016f;
        public float OuterSnapRadiusM = 0.082f;
        public float ChutneyRimRadiusM = 0.095f;

        private readonly List<PlateFoodEntry> _foodEntries = new List<PlateFoodEntry>();
        private readonly List<GameObject> _carriedVessels = new List<GameObject>();
        private readonly List<float> _carriedVesselCosts = new List<float>();
        private readonly List<GameObject> _stackVisualClones = new List<GameObject>();

        private Transform _stackVisualRoot;
        private Transform _foodVisualRoot;
        private Renderer _plateRenderer;
        private BoxCollider _rootBoxCollider;
        private PatilaLidReceiver _coveringReceiver;
        private Color _baseCleanColor = new Color(0.82f, 0.84f, 0.86f, 1f);
        private bool _shattered;

        public float UsedSurfacePoints { get; private set; }
        public float RemainingSurfacePoints => Mathf.Max(0f, MaxSurfacePoints - UsedSurfacePoints);
        public int PlateStackCount => Systemic != null ? Systemic.StackCount : StackCount;
        public int MaxPlateStack => Systemic != null ? Systemic.MaxStackCount : 8;
        public int CarriedVesselCount { get { PruneNullCarriedVessels(); return _carriedVessels.Count; } }
        public int FoodEntryCount => _foodEntries.Count;
        public bool IsEmpty => _foodEntries.Count == 0 && CarriedVesselCount == 0;
        public bool IsClean => Systemic == null || !Systemic.IsDirty;
        public bool IsInFridge => Systemic != null && Systemic.CurrentZone == ThermalZoneKind.Fridge;

        // Forward ICleanable so GamchhaCloth and DishwasherUnit can clean PlainPlateItem directly
        public float DirtLevel01 => Systemic != null ? Systemic.DirtLevel01 : 0f;
        public bool IsDirty => Systemic != null && Systemic.IsDirty;
        public bool IsDisposable => Systemic != null && Systemic.IsDisposable;

        public override string PromptTitle
        {
            get
            {
                string baseName = Systemic != null && Systemic.Profile != null
                    ? Systemic.Profile.DisplayName
                    : DisplayName;

                if (_coveringReceiver != null)
                    return $"{baseName} (Covering Patila)";

                if (PlateStackCount > 1)
                    return $"{baseName} Stack (×{PlateStackCount}/{MaxPlateStack})";

                string tempTag = IsInFridge ? " · Chilled" : "";
                string dirtTag = IsDirty ? " · Dirty" : "";

                if (!IsEmpty)
                    return $"{baseName} ({_foodEntries.Count} food, {CarriedVesselCount} vessels{tempTag}{dirtTag})";

                return $"{baseName}{tempTag}{dirtTag}";
            }
        }

        public override string PromptAction
        {
            get
            {
                if (_coveringReceiver != null)
                    return "[E] Lift Plate Off Patila";

                var held = PlayerInteractor.Instance?.ActiveHeld;
                if (held != null && held != this)
                {
                    if (held is PlainPlateItem otherPlate && CanStackWithPlate(otherPlate))
                        return $"[E] / [Q] Stack Plate ({PlateStackCount + otherPlate.PlateStackCount}/{MaxPlateStack})";

                    if (TryResolveCarrierCategory(held, out PlateItemCategory cat))
                        return RemainingSurfacePoints >= GetCategoryCost(cat)
                            ? "[E] / [Q] Snap Onto Plate"
                            : "Plate Full (No Space)";
                }

                if (PlateStackCount > 1)
                    return "[E] Grab Whole Stack  ·  [RMB] Take 1 Plate";

                if (CarriedVesselCount > 0)
                    return "[E] Carry Plate  ·  [RMB] Take Top Vessel";

                return "[E] Pick Up Plate  ·  [Q] Place  ·  [G] Throw";
            }
        }

        protected override void Awake()
        {
            base.Awake();
            if (Systemic == null) Systemic = GetComponent<SystemicAssetController>();
            if (Systemic == null) Systemic = gameObject.AddComponent<SystemicAssetController>();
            _rootBoxCollider = GetComponent<BoxCollider>();

            PlaceableOnFloor = true;
            Kind = ToolKind.Tray;
            if (string.IsNullOrEmpty(DisplayName) || DisplayName == "Item")
                DisplayName = "Plain Steel Plate";

            EnsureVisualHierarchy();
            SyncFromProfile();
            Systemic.OnImpactTriggered += HandleSystemicImpact;
            Systemic.OnStateChanged += HandleSystemicStateChanged;
        }

        private void OnDestroy()
        {
            if (Systemic != null)
            {
                Systemic.OnImpactTriggered -= HandleSystemicImpact;
                Systemic.OnStateChanged -= HandleSystemicStateChanged;
            }
        }

        private void Update()
        {
            if (_shattered) return;

            // Held empty plate + [E] while aiming at a PatilaLidReceiver -> cover the Patila!
            if (IsHeld && IsEmpty && PlateStackCount == 1)
            {
                var kb = Keyboard.current;
                var interactor = PlayerInteractor.Instance;
                if (kb != null && kb.eKey.wasPressedThisFrame &&
                    interactor != null && interactor.ActiveHeld == this && interactor.RayOrigin != null)
                {
                    if (Physics.Raycast(interactor.RayOrigin.position, interactor.RayOrigin.forward, out RaycastHit hit, interactor.InteractRange))
                    {
                        var receiver = hit.collider.GetComponentInParent<PatilaLidReceiver>();
                        if (receiver != null && !receiver.IsCovered)
                        {
                            receiver.TryCoverWithPlate(this, interactor);
                            return;
                        }
                    }
                }
            }

            if (_foodEntries.Count == 0) return;

            float dt = Time.deltaTime;
            float targetTemp = IsInFridge ? 4f : (Systemic != null ? Systemic.TemperatureC : 26f);
            float decayPerSec = IsInFridge ? 0.0004f : 0.0045f;

            for (int i = 0; i < _foodEntries.Count; i++)
            {
                var entry = _foodEntries[i];
                entry.TemperatureC = Mathf.MoveTowards(entry.TemperatureC, targetTemp, 1.2f * dt);
                entry.Freshness01 = Mathf.Clamp01(entry.Freshness01 - decayPerSec * dt);
                _foodEntries[i] = entry;
            }
        }

        internal void SetCoveringReceiver(PatilaLidReceiver receiver)
        {
            _coveringReceiver = receiver;
        }

        // ==================== IPlacementSnapPreview (GREEN HOLOGRAM SNAP!) ====================

        public bool TryGetSnapPreviewPose(GrabbableItem heldItem, out Vector3 worldPos, out Quaternion worldRot)
        {
            worldPos = transform.position;
            worldRot = transform.rotation;
            if (heldItem == null || heldItem == this || _shattered || IsHeld) return false;

            // 1. Stacking another clean empty plate on top!
            if (heldItem is PlainPlateItem otherPlate && CanStackWithPlate(otherPlate))
            {
                float stepY = Systemic != null ? Systemic.StackVerticalStepM : 0.012f;
                worldPos = transform.position + transform.up * (PlateStackCount * stepY);
                worldRot = transform.rotation;
                return true;
            }

            // 2. Snapping a cup/glass/katori onto the next open concentric plate slot!
            if (PlateStackCount == 1 && TryResolveCarrierCategory(heldItem, out PlateItemCategory cat))
            {
                PruneNullCarriedVessels();
                if (RemainingSurfacePoints >= GetCategoryCost(cat))
                {
                    int nextSlot = _carriedVessels.Count + _foodEntries.Count;
                    Vector3 metersOffset = ComputeSlotLocalMeters(nextSlot, isChutney: false);
                    worldPos = transform.position + transform.rotation * metersOffset;
                    worldRot = transform.rotation;
                    return true;
                }
            }

            return false;
        }

        public bool TryCommitSnapPlacement(GrabbableItem heldItem, PlayerInteractor interactor)
        {
            if (heldItem == null || interactor == null || _shattered) return false;

            if (heldItem is PlainPlateItem otherPlate && CanStackWithPlate(otherPlate))
                return TryMergeStackFrom(otherPlate, interactor);

            if (PlateStackCount == 1 && TryResolveCarrierCategory(heldItem, out PlateItemCategory cat))
                return TrySnapCupOrVessel(heldItem.gameObject, cat, interactor);

            return false;
        }

        private bool TryResolveCarrierCategory(GrabbableItem held, out PlateItemCategory cat)
        {
            cat = PlateItemCategory.SmallCupOrStack;
            if (held == null || held == this) return false;
            if (held is CupItem) { cat = PlateItemCategory.SmallCupOrStack; return true; }

            var heldSys = held.GetComponent<SystemicAssetController>();
            if (heldSys != null && heldSys.Profile != null)
            {
                AssetKind k = heldSys.Profile.Kind;
                if (k == AssetKind.CuttingGlass || k == AssetKind.ClayKulhad || k == AssetKind.PaperCup || k == AssetKind.SteelTumbler)
                {
                    cat = PlateItemCategory.SmallCupOrStack;
                    return true;
                }
                if (k == AssetKind.SteelKatori || k == AssetKind.PaperDona)
                {
                    cat = PlateItemCategory.KatoriOrStack;
                    return true;
                }
            }
            return false;
        }

        // ==================== INTERACTION ====================

        public override bool CanInteract(PlayerInteractor interactor)
        {
            if (IsHeld || _shattered) return false;
            return true;
        }

        public override void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (interactor == null || _shattered) return;

            // 0. If this plate is currently acting as a lid on a Patila, lift it cleanly!
            if (_coveringReceiver != null)
            {
                if (interactor.FindFreeHand() != -1)
                {
                    var lifted = _coveringReceiver.RemoveLidPlate();
                    if (lifted != null) interactor.Grab(lifted);
                }
                else
                {
                    EconomyDomain.Instance?.RaiseToast("Free a hand to lift the plate off the patila!", GamePalette.UiBrass);
                }
                return;
            }

            var held = interactor.ActiveHeld;

            // 1. Holding another PlainPlateItem -> Stack them if both are empty & clean!
            if (held is PlainPlateItem incomingPlate && incomingPlate != this)
            {
                if (TryMergeStackFrom(incomingPlate, interactor))
                    return;
            }

            // 2. Holding a CupItem or Systemic vessel -> Snap onto plate carrier slots!
            if (TryResolveCarrierCategory(held, out PlateItemCategory cat))
            {
                TrySnapCupOrVessel(held.gameObject, cat, interactor);
                return;
            }

            // 3. Reject pouring free liquids onto a plain plate!
            if (held != null && held != this)
            {
                var heldSys = held.GetComponent<SystemicAssetController>();
                if (heldSys != null && (heldSys.AcceptedMatter & MatterStateMask.Liquid) != 0 && heldSys.CurrentMl > 1f)
                {
                    RejectLiquidPour();
                    return;
                }
                if (held.GetComponent<ChaiPatila>() != null)
                {
                    RejectLiquidPour();
                    return;
                }
            }

            // 4. Otherwise pick up this plate (or whole stack, or loaded plate with all items!)
            if (interactor.CanGrabItem(this))
                interactor.Grab(this);
        }

        public override void OnSecondaryInteract(PlayerInteractor interactor)
        {
            if (interactor == null || _shattered) return;

            if (PlateStackCount > 1)
            {
                if (interactor.FindFreeHand() == -1)
                {
                    EconomyDomain.Instance?.RaiseToast("Free a hand to take a plate from the stack!", GamePalette.UiBrass);
                    return;
                }
                var popped = PopSinglePlateFromStack();
                if (popped != null)
                    interactor.Grab(popped);
                return;
            }

            if (CarriedVesselCount > 0)
            {
                if (interactor.FindFreeHand() == -1)
                {
                    EconomyDomain.Instance?.RaiseToast("Free a hand to take item off plate!", GamePalette.UiBrass);
                    return;
                }
                var vessel = PopLastCarriedVessel();
                var grabbable = vessel != null ? vessel.GetComponent<GrabbableItem>() : null;
                if (grabbable != null)
                    interactor.Grab(grabbable);
            }
        }

        // ==================== FOOD & CHUTNEY (NO FREE LIQUIDS) ====================

        public bool TryAddSolidFood(string foodId, string displayName, float tempC = 55f, Color? visualColor = null)
        {
            if (_shattered || PlateStackCount > 1)
            {
                EconomyDomain.Instance?.RaiseToast("Unstack a single plate before serving food!", GamePalette.UiBrass);
                return false;
            }
            float cost = GetCategoryCost(PlateItemCategory.SolidFood);
            if (RemainingSurfacePoints < cost)
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast("Plate is full! Can't fit more food.", GamePalette.UiVermilion);
                return false;
            }

            int idx = _foodEntries.Count + CarriedVesselCount;
            Vector3 offset = ComputeSlotLocalMeters(idx, isChutney: false);
            var vis = SpawnFoodDollopVisual(displayName, offset, new Vector3(0.055f, 0.032f, 0.055f),
                visualColor ?? new Color(0.84f, 0.56f, 0.22f, 1f));

            _foodEntries.Add(new PlateFoodEntry
            {
                FoodId = foodId,
                DisplayName = displayName,
                Category = PlateItemCategory.SolidFood,
                PointCost = cost,
                TemperatureC = tempC,
                Freshness01 = 1f,
                VisualObj = vis
            });

            UsedSurfacePoints += cost;
            Systemic?.MarkDirty(0.25f);
            ProceduralAudioBank.Instance?.PlayClink();
            return true;
        }

        public bool TryAddChutneyOrSauce(string chutneyId, string displayName, Color? dollopColor = null)
        {
            if (_shattered || PlateStackCount > 1) return false;

            int chutneyCount = 0;
            for (int i = 0; i < _foodEntries.Count; i++)
                if (_foodEntries[i].Category == PlateItemCategory.ChutneyOrSauce) chutneyCount++;

            if (chutneyCount >= MaxChutneyDollops)
            {
                EconomyDomain.Instance?.RaiseToast("Plate already has 2 chutney dollops!", GamePalette.UiBrass);
                return false;
            }

            float cost = GetCategoryCost(PlateItemCategory.ChutneyOrSauce);
            if (RemainingSurfacePoints < cost) return false;

            Vector3 offset = ComputeSlotLocalMeters(chutneyCount, isChutney: true);
            var vis = SpawnFoodDollopVisual(displayName, offset, new Vector3(0.036f, 0.008f, 0.036f),
                dollopColor ?? new Color(0.22f, 0.58f, 0.24f, 1f));

            _foodEntries.Add(new PlateFoodEntry
            {
                FoodId = chutneyId,
                DisplayName = displayName,
                Category = PlateItemCategory.ChutneyOrSauce,
                PointCost = cost,
                TemperatureC = IsInFridge ? 4f : 22f,
                Freshness01 = 1f,
                VisualObj = vis
            });

            UsedSurfacePoints += cost;
            Systemic?.MarkDirty(0.35f);
            ProceduralAudioBank.Instance?.PlayPour();
            return true;
        }

        public bool TryAddLiquidDirect(string liquidId, float ml)
        {
            RejectLiquidPour();
            return false;
        }

        private void RejectLiquidPour()
        {
            ProceduralAudioBank.Instance?.PlayBad();
            EconomyDomain.Instance?.RaiseToast("Plain plate can't hold loose liquid — use a cup or katori!", GamePalette.UiVermilion);
        }

        // ==================== CARRIER SNAPPING (GLASSES, KATORIS & STACKS) ====================

        public bool TrySnapCupOrVessel(GameObject vesselObj, PlateItemCategory category, PlayerInteractor interactor = null)
        {
            if (vesselObj == null || vesselObj == gameObject || _shattered) return false;
            if (PlateStackCount > 1)
            {
                EconomyDomain.Instance?.RaiseToast("Unstack a single plate before using it as a tray!", GamePalette.UiBrass);
                return false;
            }

            PruneNullCarriedVessels();
            float cost = GetCategoryCost(category);
            if (RemainingSurfacePoints < cost)
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast("Not enough space on this 260mm plate!", GamePalette.UiVermilion);
                return false;
            }

            var grabbable = vesselObj.GetComponent<GrabbableItem>();
            if (interactor != null && grabbable != null && interactor.ActiveHeld == grabbable)
                interactor.DetachActiveForPlacement();

            int slotIdx = _carriedVessels.Count + _foodEntries.Count;
            Vector3 metersOffset = ComputeSlotLocalMeters(slotIdx, isChutney: false);
            Vector3 worldSlot = transform.position + transform.rotation * metersOffset;

            if (grabbable != null)
                grabbable.PlaceAt(worldSlot, transform.rotation, transform, keepKinematic: true);
            else
            {
                vesselObj.transform.SetParent(transform, true);
                vesselObj.transform.position = worldSlot;
                vesselObj.transform.rotation = transform.rotation;
                var rb = vesselObj.GetComponent<Rigidbody>();
                if (rb != null) rb.isKinematic = true;
            }

            // Disable carried vessel colliders while snapped so they don't obstruct plate raycasts/placement
            SetObjectCollidersEnabled(vesselObj, false);

            var childThermal = vesselObj.GetComponent<IThermalBody>();
            if (childThermal != null && Systemic != null)
                childThermal.CurrentZone = Systemic.CurrentZone;

            _carriedVessels.Add(vesselObj);
            _carriedVesselCosts.Add(cost);
            UsedSurfacePoints += cost;

            ProceduralAudioBank.Instance?.PlayClink();
            return true;
        }

        public GameObject PopLastCarriedVessel()
        {
            PruneNullCarriedVessels();
            if (_carriedVessels.Count == 0) return null;

            int last = _carriedVessels.Count - 1;
            GameObject go = _carriedVessels[last];
            float cost = _carriedVesselCosts[last];
            _carriedVessels.RemoveAt(last);
            _carriedVesselCosts.RemoveAt(last);
            UsedSurfacePoints = Mathf.Max(0f, UsedSurfacePoints - cost);

            if (go != null)
            {
                go.transform.SetParent(null, true);
                SetObjectCollidersEnabled(go, true);
                var rb = go.GetComponent<Rigidbody>();
                if (rb != null) rb.isKinematic = false;
                var childThermal = go.GetComponent<IThermalBody>();
                if (childThermal != null) childThermal.CurrentZone = ThermalZoneKind.Ambient;
            }
            return go;
        }

        // ==================== SELF-STACKING (UP TO 8 CLEAN EMPTY PLATES) ====================

        public bool CanStackWithPlate(PlainPlateItem other)
        {
            if (other == null || other == this || _shattered || other._shattered) return false;
            if (!IsEmpty || !other.IsEmpty) return false;
            if (IsDirty || other.IsDirty) return false;
            if (Systemic == null || other.Systemic == null) return false;
            return Systemic.CanStackWith(other.Systemic);
        }

        public bool TryMergeStackFrom(PlainPlateItem incoming, PlayerInteractor interactor = null)
        {
            if (!CanStackWithPlate(incoming)) return false;

            if (Systemic.TryPushOntoStack(incoming.Systemic))
            {
                StackCount = Systemic.StackCount;
                if (interactor != null && interactor.ActiveHeld == incoming)
                    interactor.ConsumeActiveHeld();
                else
                    SafeDestroy(incoming.gameObject);

                RefreshStackVisuals();
                ProceduralAudioBank.Instance?.PlayClink();
                EconomyDomain.Instance?.RaiseToast($"Stacked plates ({PlateStackCount}/{MaxPlateStack})", GamePalette.UiSage);
                return true;
            }
            return false;
        }

        public PlainPlateItem PopSinglePlateFromStack()
        {
            if (Systemic == null || !Systemic.TryPopOneFromStack()) return null;
            StackCount = Systemic.StackCount;
            RefreshStackVisuals();

            Vector3 spawnPos = transform.position + Vector3.up * (PlateStackCount * Systemic.StackVerticalStepM + 0.04f);
            var single = SpawnPlainPlate(spawnPos, Systemic.Profile, ShatterOnHardThrow);
            ProceduralAudioBank.Instance?.PlayClink();
            return single;
        }

        // ==================== CLEANING (GAMCHHA & DISHWASHER) ====================

        public void MarkDirty(float amount01)
        {
            Systemic?.MarkDirty(amount01);
            RefreshDirtVisual();
        }

        public bool TryWipeWithGamchha(float cleanStrength01 = 0.65f)
        {
            if (Systemic == null) return false;
            bool cleaned = Systemic.TryWipeWithGamchha(cleanStrength01);
            if (!IsDirty) ClearFoodVisuals();
            RefreshDirtVisual();
            return cleaned;
        }

        public void RunDishwasherClean()
        {
            ClearFoodVisuals();
            Systemic?.RunDishwasherClean();
            RefreshDirtVisual();
        }

        // ==================== THROW / IMPACT / SHATTER ====================

        private void HandleSystemicImpact(SystemicAssetController ctrl, Vector3 hitPoint, bool didShatter)
        {
            if (_shattered) return;

            ClearFoodVisuals();
            ScatterAllCarriedVessels();

            bool shouldShatter = didShatter || ShatterOnHardThrow;
            if (shouldShatter)
            {
                _shattered = true;
                SpawnShatterShards(hitPoint);
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast($"{DisplayName} shattered on impact!", GamePalette.UiVermilion);
                if (!didShatter)
                    Destroy(gameObject, 0.04f);
            }
            else
            {
                ProceduralAudioBank.Instance?.PlayClink();
            }
        }

        private void ScatterAllCarriedVessels()
        {
            while (_carriedVessels.Count > 0)
            {
                var child = PopLastCarriedVessel();
                if (child != null)
                {
                    var rb = child.GetComponent<Rigidbody>();
                    if (rb != null)
                    {
                        rb.isKinematic = false;
                        rb.AddForce((Vector3.up + UnityEngine.Random.insideUnitSphere) * 2.1f, ForceMode.Impulse);
                    }
                }
            }
        }

        private void SpawnShatterShards(Vector3 origin)
        {
            Color shardColor = _baseCleanColor;
            Material mat = GamePalette.MakeToon("Mat_PlateShard", shardColor, 0.25f, 0.35f, 0.001f);
            for (int i = 0; i < 6; i++)
            {
                var shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shard.name = $"PlateShard_{i}";
                shard.transform.position = origin + Vector3.up * 0.03f + UnityEngine.Random.insideUnitSphere * 0.05f;
                shard.transform.localScale = new Vector3(
                    UnityEngine.Random.Range(0.035f, 0.065f),
                    0.008f,
                    UnityEngine.Random.Range(0.025f, 0.055f));
                shard.transform.rotation = UnityEngine.Random.rotation;

                var r = shard.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = mat;

                var rb = shard.AddComponent<Rigidbody>();
                rb.mass = 0.04f;
                rb.AddForce((Vector3.up * 0.7f + UnityEngine.Random.insideUnitSphere) * 2.4f, ForceMode.Impulse);
                Destroy(shard, 4.0f);
            }
        }

        // ==================== FACTORY & VISUAL HELPERS ====================

        public static PlainPlateItem SpawnPlainPlate(Vector3 worldPos, AssetItemProfileSO profile = null, bool breakableCeramic = false)
        {
            var go = new GameObject(breakableCeramic ? "CeramicPlate_260mm" : "PlainPlate_260mm");
            go.transform.position = worldPos;

            var baseDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseDisc.name = "PlateMesh";
            baseDisc.transform.SetParent(go.transform, false);
            baseDisc.transform.localPosition = new Vector3(0f, 0.011f, 0f);
            baseDisc.transform.localScale = new Vector3(0.26f, 0.011f, 0.26f);
            SafeDestroy(baseDisc.GetComponent<Collider>());

            Color matColor = breakableCeramic ? new Color(0.95f, 0.93f, 0.88f, 1f) : new Color(0.82f, 0.85f, 0.88f, 1f);
            var rend = baseDisc.GetComponent<Renderer>();
            if (rend != null)
                rend.sharedMaterial = GamePalette.MakeToon(breakableCeramic ? "Mat_CeramicPlate" : "Mat_SteelPlate", matColor, 0.2f, 0.45f, 0.002f);

            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.011f, 0f);
            col.size = new Vector3(0.26f, 0.022f, 0.26f);

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = breakableCeramic ? 0.38f : 0.28f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            var sys = go.AddComponent<SystemicAssetController>();
            sys.Profile = profile;

            var plate = go.AddComponent<PlainPlateItem>();
            plate.Systemic = sys;
            plate.ShatterOnHardThrow = breakableCeramic;
            plate.DisplayName = breakableCeramic ? "Ceramic Plate (260mm)" : "Plain Steel Plate (260mm)";
            plate._baseCleanColor = matColor;
            plate.SyncFromProfile();
            return plate;
        }

        public void SyncFromProfile()
        {
            if (Systemic != null && Systemic.Profile != null)
            {
                DisplayName = Systemic.Profile.DisplayName;
                if (Systemic.Profile.MaterialKind == AssetMaterialKind.Ceramic ||
                    Systemic.Profile.MaterialKind == AssetMaterialKind.Glass)
                {
                    ShatterOnHardThrow = true;
                }
            }
            RefreshStackVisuals();
            RefreshDirtVisual();
        }

        private void EnsureVisualHierarchy()
        {
            _plateRenderer = GetComponentInChildren<Renderer>();
            if (_plateRenderer != null && _plateRenderer.sharedMaterial != null && _plateRenderer.sharedMaterial.HasProperty("_BaseColor"))
                _baseCleanColor = _plateRenderer.sharedMaterial.GetColor("_BaseColor");

            if (_foodVisualRoot == null)
            {
                var foodGo = new GameObject("FoodVisualRoot");
                foodGo.transform.SetParent(transform, false);
                _foodVisualRoot = foodGo.transform;
            }

            if (_stackVisualRoot == null)
            {
                var stackGo = new GameObject("StackVisualRoot");
                stackGo.transform.SetParent(transform, false);
                _stackVisualRoot = stackGo.transform;
            }
        }

        private void RefreshStackVisuals()
        {
            if (_stackVisualRoot == null) return;
            for (int i = _stackVisualClones.Count - 1; i >= 0; i--)
                SafeDestroy(_stackVisualClones[i]);
            _stackVisualClones.Clear();

            int extra = Mathf.Max(0, PlateStackCount - 1);
            float stepY = Systemic != null ? Systemic.StackVerticalStepM : 0.012f;
            Material mat = _plateRenderer != null ? _plateRenderer.sharedMaterial : null;

            for (int i = 1; i <= extra; i++)
            {
                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = $"StackedPlate_{i}";
                SafeDestroy(ring.GetComponent<Collider>());
                ring.transform.SetParent(_stackVisualRoot, false);
                ring.transform.localPosition = MetersToLocal(new Vector3(0f, 0.011f + i * stepY, 0f));
                ring.transform.localScale = MetersToLocal(new Vector3(0.26f, 0.006f, 0.26f));
                var r = ring.GetComponent<Renderer>();
                if (r != null && mat != null) r.sharedMaterial = mat;
                _stackVisualClones.Add(ring);
            }

            if (_rootBoxCollider != null)
            {
                float h = 0.022f + extra * stepY;
                _rootBoxCollider.size = new Vector3(0.26f, h, 0.26f);
                _rootBoxCollider.center = new Vector3(0f, h * 0.5f, 0f);
            }
        }

        private void RefreshDirtVisual()
        {
            if (!Application.isPlaying) return;
            if (_plateRenderer == null || _plateRenderer.material == null) return;
            if (!_plateRenderer.material.HasProperty("_BaseColor")) return;
            Color dirtyTint = new Color(0.56f, 0.44f, 0.30f, 1f);
            _plateRenderer.material.SetColor("_BaseColor", Color.Lerp(_baseCleanColor, dirtyTint, DirtLevel01 * 0.65f));
        }

        private void ClearFoodVisuals()
        {
            for (int i = 0; i < _foodEntries.Count; i++)
                SafeDestroy(_foodEntries[i].VisualObj);
            _foodEntries.Clear();
            RecomputeUsedPoints();
        }

        private void RecomputeUsedPoints()
        {
            float sum = 0f;
            for (int i = 0; i < _foodEntries.Count; i++) sum += _foodEntries[i].PointCost;
            for (int i = 0; i < _carriedVesselCosts.Count; i++) sum += _carriedVesselCosts[i];
            UsedSurfacePoints = sum;
        }

        private GameObject SpawnFoodDollopVisual(string label, Vector3 metersOffset, Vector3 sizeMeters, Color color)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            obj.name = $"PlateFood_{label}";
            SafeDestroy(obj.GetComponent<Collider>());
            obj.transform.SetParent(_foodVisualRoot, false);
            obj.transform.localPosition = MetersToLocal(metersOffset + new Vector3(0f, sizeMeters.y * 0.5f, 0f));
            obj.transform.localScale = MetersToLocal(sizeMeters);
            var r = obj.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = GamePalette.MakeToon($"Mat_Food_{label}", color, 0.25f, 0.35f, 0.001f);
            return obj;
        }

        private Vector3 ComputeSlotLocalMeters(int index, bool isChutney)
        {
            if (isChutney)
            {
                float angle = (index == 0 ? 0.65f : 2.45f);
                return new Vector3(Mathf.Cos(angle) * ChutneyRimRadiusM, SurfaceTopY, Mathf.Sin(angle) * ChutneyRimRadiusM);
            }

            if (index == 0) return new Vector3(0f, SurfaceTopY, 0f);
            float a = ((index - 1) / 4f) * Mathf.PI * 2f;
            return new Vector3(Mathf.Cos(a) * OuterSnapRadiusM, SurfaceTopY, Mathf.Sin(a) * OuterSnapRadiusM);
        }

        private Vector3 MetersToLocal(Vector3 m)
        {
            Vector3 ls = transform.localScale;
            return new Vector3(
                m.x / (Mathf.Abs(ls.x) > 1e-4f ? ls.x : 1f),
                m.y / (Mathf.Abs(ls.y) > 1e-4f ? ls.y : 1f),
                m.z / (Mathf.Abs(ls.z) > 1e-4f ? ls.z : 1f));
        }

        private void PruneNullCarriedVessels()
        {
            bool changed = false;
            for (int i = _carriedVessels.Count - 1; i >= 0; i--)
            {
                if (_carriedVessels[i] == null)
                {
                    _carriedVessels.RemoveAt(i);
                    if (i < _carriedVesselCosts.Count) _carriedVesselCosts.RemoveAt(i);
                    changed = true;
                }
            }
            if (changed) RecomputeUsedPoints();
        }

        private void HandleSystemicStateChanged(SystemicAssetController ctrl)
        {
            RefreshDirtVisual();
        }

        private static void SetObjectCollidersEnabled(GameObject go, bool enabled)
        {
            if (go == null) return;
            var cols = go.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
                if (cols[i] != null) cols[i].enabled = enabled;
        }

        private static void SafeDestroy(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        public static float GetCategoryCost(PlateItemCategory cat)
        {
            return cat switch
            {
                PlateItemCategory.SmallCupOrStack => 1.5f,
                PlateItemCategory.KatoriOrStack => 2.0f,
                PlateItemCategory.SolidFood => 1.5f,
                PlateItemCategory.ChutneyOrSauce => 0.5f,
                _ => 1.5f
            };
        }
    }
}
