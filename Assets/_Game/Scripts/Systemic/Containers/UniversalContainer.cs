using System;
using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;

namespace ChaiThela.Systemic
{
    public enum VesselArchetype
    {
        // Original 17 values preserved in exact order for serialized asset & test-bench compatibility
        GenericJug,
        DabbaSmall,
        DabbaMedium,
        DabbaLarge,
        DabbaXL,
        SteelKatori,
        PaperDona,
        CuttingGlass,
        ClayKulhad,
        PaperCup,
        SteelPlate,
        CompartmentPlate,
        ServingTray,
        Patila,
        Kadhai,
        KetliThermos,
        GlassDisplayCase,
        // Extended Pro 3D & Appliance archetypes
        GenericBowl,
        Tawa,
        MilkJug,
        WaterJug,
        SteelDabbaSmall,
        SteelDabbaMedium,
        SteelDabbaLarge,
        PlasticBiscuitJar,
        MiniFridge,
        ColdDrinkCooler
    }

    public enum LidMotionType
    {
        HingedRotate,
        VerticalLiftAndTilt
    }

    [Serializable]
    public struct MixtureEntry
    {
        public SubstanceData Substance;
        public float Amount;
    }

    [Serializable]
    public class ContainerCompartment
    {
        public string SlotLabel = "Main";
        public SubstanceState AcceptedStates = SubstanceState.Liquid | SubstanceState.Paste | SubstanceState.DryGranular | SubstanceState.BulkFood | SubstanceState.DiscretePiece;
        public float MaxCapacity = 500f;

        [Header("Runtime Contents")]
        public SubstanceData CurrentSubstance;
        public float CurrentAmount = 0f;
        public FoodQualityState Quality = new FoodQualityState();
        public List<MixtureEntry> Mixture = new List<MixtureEntry>();
        public Color BlendedColor = Color.white;
        public bool IsBoiling;
        public float OverboilSeconds;
        public bool HasWarnedOverboil;
        public bool IsBurnt;
        public bool IsStrained;
        public string ResolvedRecipeId;
        public string ResolvedRecipeName;

        [Header("Dynamic Fill Visual")]
        public Transform FillMeshTransform;
        public Renderer FillRenderer;
        public float FillMinLocalY = 0.012f;
        public float FillMaxLocalY = 0.085f;
        public Vector2 FillScaleXZRange = new Vector2(1f, 1f);

        [Header("Dynamic Discrete Piece Slots")]
        public Transform[] DiscreteSlotAnchors;
        public GameObject FallbackPiecePrefab;

        private readonly List<GameObject> _spawnedPieces = new List<GameObject>();
        private string _spawnedSubstanceId;
        private bool _fillOffsetCached;
        private float _bakedFillCenterY;

        private void EnsureFillOffsetCached()
        {
            if (_fillOffsetCached || FillMeshTransform == null) return;
            _fillOffsetCached = true;
            var mf = FillMeshTransform.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
                _bakedFillCenterY = mf.sharedMesh.bounds.center.y;
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private static MaterialPropertyBlock _mpb;

        public bool IsEmpty => CurrentSubstance == null || CurrentAmount <= 0.001f;
        public bool IsFull => CurrentAmount >= MaxCapacity - 0.001f;
        public float FillRatio => MaxCapacity > 0f ? Mathf.Clamp01(CurrentAmount / MaxCapacity) : 0f;

        public string DisplayLabel
        {
            get
            {
                if (IsEmpty) return "Empty";
                if (!string.IsNullOrEmpty(ResolvedRecipeName)) return ResolvedRecipeName;
                if (Quality.IsCursedMix && !string.IsNullOrEmpty(Quality.CursedRecipeName)) return Quality.CursedRecipeName;
                return CurrentSubstance != null ? CurrentSubstance.DisplayName : "Unknown";
            }
        }

        public bool CanAccept(SubstanceData incoming)
        {
            if (incoming == null) return false;
            return (AcceptedStates & incoming.State) != 0;
        }

        public float AddSubstance(SubstanceData incoming, float amount, float incomingTempC, float incomingFreshness = 1f, float incomingCraft = 0.7f)
        {
            if (!CanAccept(incoming) || amount <= 0f) return 0f;
            float space = Mathf.Max(0f, MaxCapacity - CurrentAmount);
            float added = Mathf.Min(space, amount);
            if (added <= 0f) return 0f;

            if (IsEmpty)
            {
                CurrentSubstance = incoming;
                CurrentAmount = added;
                BlendedColor = incoming.VisualColor;
                Mixture.Clear();
                Mixture.Add(new MixtureEntry { Substance = incoming, Amount = added });
                Quality.TemperatureC = incomingTempC;
                Quality.Freshness01 = incomingFreshness;
                Quality.CraftScore01 = incomingCraft;
                Quality.IsCursedMix = false;
                Quality.CursedRecipeName = "";
                Quality.IsWetFromRain = false;
                Quality.ToppingIds.Clear();
                IsBurnt = false;
                IsStrained = false;
                OverboilSeconds = 0f;
                HasWarnedOverboil = false;
                ResolvedRecipeId = "";
                ResolvedRecipeName = "";
            }
            else
            {
                float prevAmount = CurrentAmount;
                float newTotal = prevAmount + added;

                // Blend temperature, freshness, craft, and visual color proportionally
                Quality.TemperatureC = (Quality.TemperatureC * prevAmount + incomingTempC * added) / newTotal;
                Quality.Freshness01 = (Quality.Freshness01 * prevAmount + incomingFreshness * added) / newTotal;
                Quality.CraftScore01 = (Quality.CraftScore01 * prevAmount + incomingCraft * added) / newTotal;
                BlendedColor = Color.Lerp(BlendedColor, incoming.VisualColor, added / newTotal);
                CurrentAmount = newTotal;

                // Layering topping on BulkFood (e.g., Sev / Jalebi on Poha!)
                if (CurrentSubstance != null && CurrentSubstance.State == SubstanceState.BulkFood &&
                    incoming.Tags.HasFlag(SubstanceTag.Topping))
                {
                    if (!Quality.ToppingIds.Contains(incoming.Id))
                    {
                        Quality.ToppingIds.Add(incoming.Id);
                        Quality.CraftScore01 = Mathf.Min(1f, Quality.CraftScore01 + 0.08f);
                    }
                }

                // Track multi-ingredient mixture (up to 6 ingredients)
                bool found = false;
                for (int i = 0; i < Mixture.Count; i++)
                {
                    if (Mixture[i].Substance != null && Mixture[i].Substance.Id == incoming.Id)
                    {
                        var m = Mixture[i];
                        m.Amount += added;
                        Mixture[i] = m;
                        found = true;
                        break;
                    }
                }
                if (!found && Mixture.Count < ThermalRecipeEngine.MaxMixtureIngredients)
                    Mixture.Add(new MixtureEntry { Substance = incoming, Amount = added });

                // Evaluate live recipes & cursed concoctions
                ThermalRecipeEngine.Evaluate(this, 0f);
            }

            RefreshVisual();
            return added;
        }

        /// <summary>
        /// Transfers a proportional slice of the full multi-ingredient Mixture (plus recipe, temperature,
        /// strained status, toppings, and cursed/burnt state) from this compartment to dst.
        /// </summary>
        public float TransferMixtureTo(ContainerCompartment dst, float requestedAmount)
        {
            if (dst == null || IsEmpty || requestedAmount <= 0f) return 0f;
            if (!dst.CanAccept(CurrentSubstance)) return 0f;

            float space = Mathf.Max(0f, dst.MaxCapacity - dst.CurrentAmount);
            float actual = Mathf.Min(requestedAmount, Mathf.Min(CurrentAmount, space));
            if (actual <= 0.0001f) return 0f;

            bool dstWasEmpty = dst.IsEmpty;
            float dstPrevAmount = dst.CurrentAmount;

            if (Mixture != null && Mixture.Count > 1)
            {
                float mixTotal = 0f;
                for (int i = 0; i < Mixture.Count; i++)
                    if (Mixture[i].Substance != null && Mixture[i].Amount > 0f)
                        mixTotal += Mixture[i].Amount;

                float totalAdded = 0f;
                if (mixTotal > 0.0001f)
                {
                    for (int i = 0; i < Mixture.Count; i++)
                    {
                        var entry = Mixture[i];
                        if (entry.Substance == null || entry.Amount <= 0f) continue;
                        float slice = actual * (entry.Amount / mixTotal);
                        if (slice <= 0.0001f) continue;
                        if (dst.CanAccept(entry.Substance))
                            totalAdded += dst.AddSubstance(entry.Substance, slice, Quality.TemperatureC, Quality.Freshness01, Quality.CraftScore01);
                        else
                            totalAdded += dst.AddSubstance(CurrentSubstance, slice, Quality.TemperatureC, Quality.Freshness01, Quality.CraftScore01);
                    }
                }

                if (totalAdded <= 0.0001f)
                    totalAdded = dst.AddSubstance(CurrentSubstance, actual, Quality.TemperatureC, Quality.Freshness01, Quality.CraftScore01);

                actual = totalAdded;
            }
            else
            {
                actual = dst.AddSubstance(CurrentSubstance, actual, Quality.TemperatureC, Quality.Freshness01, Quality.CraftScore01);
            }

            if (actual <= 0.0001f) return 0f;

            // Preserve resolved recipe identity, visual tint, strained status, toppings, and cursed/burnt state
            if (dstWasEmpty)
            {
                dst.CurrentSubstance = CurrentSubstance;
                dst.ResolvedRecipeId = ResolvedRecipeId;
                dst.ResolvedRecipeName = ResolvedRecipeName;
                dst.BlendedColor = BlendedColor;
                dst.IsStrained = IsStrained;
                dst.IsBurnt = IsBurnt;
                dst.Quality.IsCursedMix = Quality.IsCursedMix;
                dst.Quality.CursedRecipeName = Quality.CursedRecipeName;
                dst.Quality.CraftScore01 = Quality.CraftScore01;
            }
            else
            {
                float newTotal = Mathf.Max(0.001f, dstPrevAmount + actual);
                dst.BlendedColor = Color.Lerp(dst.BlendedColor, BlendedColor, actual / newTotal);
                if (!IsStrained) dst.IsStrained = false;
                if (IsBurnt) dst.IsBurnt = true;
                if (Quality.IsCursedMix)
                {
                    dst.Quality.IsCursedMix = true;
                    dst.Quality.CursedRecipeName = Quality.CursedRecipeName;
                }
            }

            for (int t = 0; t < Quality.ToppingIds.Count; t++)
            {
                if (!dst.Quality.ToppingIds.Contains(Quality.ToppingIds[t]))
                    dst.Quality.ToppingIds.Add(Quality.ToppingIds[t]);
            }

            RemoveAmount(actual);
            dst.RefreshVisual();
            return actual;
        }

        public float RemoveAmount(float amount)
        {
            if (IsEmpty || amount <= 0f) return 0f;
            float prevAmount = CurrentAmount;
            float taken = Mathf.Min(CurrentAmount, amount);
            CurrentAmount -= taken;
            if (CurrentAmount <= 0.001f)
            {
                Clear();
            }
            else
            {
                float keepRatio = Mathf.Clamp01(CurrentAmount / Mathf.Max(0.001f, prevAmount));
                for (int i = 0; i < Mixture.Count; i++)
                {
                    var m = Mixture[i];
                    m.Amount *= keepRatio;
                    Mixture[i] = m;
                }
                RefreshVisual();
            }
            return taken;
        }

        public bool HasIngredient(string id)
        {
            if (Mixture == null || string.IsNullOrEmpty(id)) return false;
            for (int i = 0; i < Mixture.Count; i++)
            {
                var s = Mixture[i].Substance;
                if (s != null && string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public void Clear()
        {
            CurrentSubstance = null;
            CurrentAmount = 0f;
            Mixture.Clear();
            Quality.IsCursedMix = false;
            Quality.CursedRecipeName = "";
            Quality.IsWetFromRain = false;
            Quality.ToppingIds.Clear();
            Quality.TemperatureC = 26f;
            IsBoiling = false;
            OverboilSeconds = 0f;
            HasWarnedOverboil = false;
            IsBurnt = false;
            IsStrained = false;
            ResolvedRecipeId = "";
            ResolvedRecipeName = "";
            RefreshVisual();
        }

        public void RefreshVisual()
        {
            bool useDiscrete = !IsEmpty && CurrentSubstance != null &&
                               (CurrentSubstance.State == SubstanceState.DiscretePiece ||
                                (CurrentSubstance.State == SubstanceState.BulkFood && DiscreteSlotAnchors != null && DiscreteSlotAnchors.Length > 0)) &&
                               DiscreteSlotAnchors != null && DiscreteSlotAnchors.Length > 0;

            // 1. Dynamic FillMesh (liquids, pastes, dry granulars, or fallback bulk)
            if (FillMeshTransform != null)
            {
                bool showFill = !IsEmpty && !useDiscrete;
                FillMeshTransform.gameObject.SetActive(showFill);
                if (showFill)
                {
                    EnsureFillOffsetCached();
                    float r = FillRatio;
                    Vector3 lp = FillMeshTransform.localPosition;
                    // Compensate for baked OBJ vertex height so liquid sits INSIDE the vessel instead of floating above the rim!
                    lp.y = Mathf.Lerp(FillMinLocalY, FillMaxLocalY, r) - _bakedFillCenterY;
                    FillMeshTransform.localPosition = lp;

                    if (Mathf.Abs(FillScaleXZRange.x - 1f) > 0.001f || Mathf.Abs(FillScaleXZRange.y - 1f) > 0.001f)
                    {
                        float xz = Mathf.Lerp(FillScaleXZRange.x, FillScaleXZRange.y, r);
                        FillMeshTransform.localScale = new Vector3(xz, 1f, xz);
                    }

                    if (FillRenderer != null)
                    {
                        if (_mpb == null) _mpb = new MaterialPropertyBlock();
                        FillRenderer.GetPropertyBlock(_mpb);
                        Color c = Quality.IsCursedMix
                            ? new Color(0.42f, 0.78f, 0.22f, 0.96f)
                            : IsBurnt
                                ? new Color(0.16f, 0.11f, 0.08f, 1f)
                                : BlendedColor;
                        _mpb.SetColor(BaseColorId, c);
                        _mpb.SetColor(ColorId, c);
                        bool wet = CurrentSubstance != null &&
                                   (CurrentSubstance.State == SubstanceState.Liquid || CurrentSubstance.State == SubstanceState.Paste);
                        _mpb.SetFloat(SmoothnessId, wet ? 0.85f : 0.08f);
                        FillRenderer.SetPropertyBlock(_mpb);
                    }
                }
            }

            // 2. Dynamic Discrete Piece Slot Visuals (Biscuits in Parle-G Jar, Soda Bottles in Cooler, Samosas/Jalebis on Plate)
            if (DiscreteSlotAnchors != null && DiscreteSlotAnchors.Length > 0)
            {
                int targetCount = 0;
                if (useDiscrete && CurrentSubstance != null)
                {
                    float portion = Mathf.Max(1f, CurrentSubstance.StandardPortionUnits);
                    targetCount = Mathf.Clamp(Mathf.CeilToInt(CurrentAmount / portion), 0, DiscreteSlotAnchors.Length);
                }

                string subId = CurrentSubstance != null ? CurrentSubstance.Id : "";
                if (useDiscrete && _spawnedSubstanceId != subId)
                {
                    for (int i = 0; i < _spawnedPieces.Count; i++)
                        if (_spawnedPieces[i] != null) UnityEngine.Object.Destroy(_spawnedPieces[i]);
                    _spawnedPieces.Clear();
                    _spawnedSubstanceId = subId;
                }

                GameObject prefab = CurrentSubstance != null && CurrentSubstance.PieceVisualPrefab != null
                    ? CurrentSubstance.PieceVisualPrefab
                    : FallbackPiecePrefab;

                for (int i = 0; i < DiscreteSlotAnchors.Length; i++)
                {
                    if (i < targetCount)
                    {
                        while (_spawnedPieces.Count <= i)
                        {
                            GameObject piece = CreatePieceVisual(prefab, DiscreteSlotAnchors[i], CurrentSubstance);
                            _spawnedPieces.Add(piece);
                        }
                        if (_spawnedPieces[i] != null)
                        {
                            _spawnedPieces[i].SetActive(true);
                            TintPiece(_spawnedPieces[i], BlendedColor);
                        }
                    }
                    else if (i < _spawnedPieces.Count && _spawnedPieces[i] != null)
                    {
                        _spawnedPieces[i].SetActive(false);
                    }
                }
            }
        }

        private static GameObject CreatePieceVisual(GameObject prefab, Transform anchor, SubstanceData sub)
        {
            GameObject go;
            if (prefab != null)
            {
                go = UnityEngine.Object.Instantiate(prefab, anchor);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
            }
            else
            {
                // Clean procedural fallback geometry if prefab isn't bound yet
                PrimitiveType pt = (sub != null && sub.Id == "soda_bottle") ? PrimitiveType.Cylinder
                    : (sub != null && sub.Id == "parle_g") ? PrimitiveType.Cube
                    : PrimitiveType.Sphere;
                go = GameObject.CreatePrimitive(pt);
                UnityEngine.Object.Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(anchor, false);
                go.transform.localPosition = Vector3.zero;
                go.transform.localScale = sub != null && sub.Id == "soda_bottle"
                    ? new Vector3(0.052f, 0.082f, 0.052f)
                    : sub != null && sub.Id == "parle_g"
                        ? new Vector3(0.095f, 0.022f, 0.056f)
                        : new Vector3(0.068f, 0.048f, 0.068f);
                var r = go.GetComponent<Renderer>();
                if (r != null)
                    r.sharedMaterial = GamePalette.MakeToon("Mat_DynamicPiece", sub != null ? sub.VisualColor : GamePalette.Marigold);
            }
            return go;
        }

        private static void TintPiece(GameObject go, Color c)
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            var rends = go.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < rends.Length; i++)
            {
                rends[i].GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, c);
                _mpb.SetColor(ColorId, c);
                rends[i].SetPropertyBlock(_mpb);
            }
        }
    }

    /// <summary>
    /// Universal systemic container for Aakhiri Chai.
    /// Starts EMPTY by default (1 empty 3D shell + dynamic FillMesh / LidPivot / DiscreteSlotAnchors),
    /// supports full multi-ingredient Mixture transfer, active fridge cooling toward 4°C,
    /// smooth spring-damped lids/doors, closed-lid gating, live temperature steam/boil/frost VFX,
    /// and routes ALL interactions through SystemicInteractionResolver!
    /// </summary>
    public class UniversalContainer : GrabbableItem
    {
        public const float FridgeTargetTempC = 4f;
        public const float FridgeCoolRateCPerSec = 2.8f;

        [Header("Vessel Identity")]
        public VesselArchetype Archetype = VesselArchetype.GenericBowl;
        public List<ContainerCompartment> Compartments = new List<ContainerCompartment>();

        [Header("Lid / Door Animation & Gating")]
        public bool HasLid = false;
        public bool IsLidOpen = false;
        public bool AllowAutoOpenLid = false;
        public LidMotionType LidMotion = LidMotionType.HingedRotate;
        public Transform LidPivot;
        public Vector3 LidClosedLocalEuler = Vector3.zero;
        public Vector3 LidOpenLocalEuler = new Vector3(95f, 0f, 0f);
        public Vector3 LidClosedLocalPos = Vector3.zero;
        public Vector3 LidOpenLocalPos = new Vector3(0.03f, 0.095f, 0f);
        public float LidSmoothTime = 0.14f;

        [Header("Environmental Modifiers")]
        public bool IsInsulatedOrWarmingCase = false;
        public bool IsInsideRefrigerator = false;
        public bool IsShelteredFromRain = true;
        public float AmbientTempC = 26f;

        [Header("Dual-Mode Pour Settings")]
        public float SlowPourRatePerSec = 140f;

        [Header("Live Thermal VFX (Auto-Created if Empty)")]
        public ParticleSystem SteamVfx;
        public ParticleSystem ChillMistVfx;

        public ContainerCompartment Primary => Compartments != null && Compartments.Count > 0 ? Compartments[0] : null;
        public bool IsStationaryAppliance => Archetype == VesselArchetype.MiniFridge || Archetype == VesselArchetype.ColdDrinkCooler || Archetype == VesselArchetype.GlassDisplayCase;

        private Vector3 _lidCurrentEuler;
        private Vector3 _lidEulerVel;
        private Vector3 _lidCurrentPos;
        private Vector3 _lidPosVel;
        private float _rattleTimer;

        protected override void Awake()
        {
            base.Awake();
            SubstanceCatalogBootstrap.EnsureCatalogLoaded();
            if (Compartments == null || Compartments.Count == 0)
                Compartments = new List<ContainerCompartment> { new ContainerCompartment() };

            // Ensure every vessel starts visually synced (empty = FillMesh hidden!)
            for (int i = 0; i < Compartments.Count; i++)
                Compartments[i].RefreshVisual();

            if (LidPivot != null)
            {
                if (LidClosedLocalPos == Vector3.zero)
                    LidClosedLocalPos = LidPivot.localPosition;
                _lidCurrentEuler = IsLidOpen ? LidOpenLocalEuler : LidClosedLocalEuler;
                _lidCurrentPos = IsLidOpen ? LidOpenLocalPos : LidClosedLocalPos;
                LidPivot.localEulerAngles = _lidCurrentEuler;
                LidPivot.localPosition = _lidCurrentPos;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            bool raining = IsRainingNow();

            float fridgeRate = 0f;
            if (IsInsideRefrigerator)
            {
                fridgeRate = FridgeCoolRateCPerSec;
                var parentAppliance = transform.parent != null ? transform.parent.GetComponentInParent<UniversalContainer>() : null;
                if (parentAppliance != null && parentAppliance != this && parentAppliance.HasLid && parentAppliance.IsLidOpen)
                    fridgeRate *= 0.5f;
            }

            for (int i = 0; i < Compartments.Count; i++)
            {
                var c = Compartments[i];
                if (c.IsEmpty) continue;
                bool covered = HasLid && !IsLidOpen;
                c.Quality.TickDecay(c.CurrentSubstance, dt, AmbientTempC,
                    IsInsulatedOrWarmingCase || covered, IsInsideRefrigerator, raining && !IsShelteredFromRain && !covered);

                if (fridgeRate > 0f && c.Quality.TemperatureC > FridgeTargetTempC)
                    c.Quality.TemperatureC = Mathf.MoveTowards(c.Quality.TemperatureC, FridgeTargetTempC, fridgeRate * dt);

                ThermalRecipeEngine.Evaluate(c, dt);
            }

            UpdateLidAnimation(dt);
            UpdateThermalVfx();
        }

        public float GetContentsWeightKg()
        {
            float kg = 0f;
            for (int i = 0; i < Compartments.Count; i++)
            {
                var c = Compartments[i];
                if (!c.IsEmpty && c.CurrentSubstance != null)
                    kg += c.CurrentAmount * c.CurrentSubstance.WeightPerUnitKg;
            }
            return kg;
        }

        public ContainerCompartment GetFirstNonEmptyCompartment()
        {
            for (int i = 0; i < Compartments.Count; i++)
                if (!Compartments[i].IsEmpty) return Compartments[i];
            return null;
        }

        public ContainerCompartment FindCompatibleCompartment(SubstanceData incoming)
        {
            if (incoming == null) return null;
            for (int i = 0; i < Compartments.Count; i++)
                if (!Compartments[i].IsEmpty && Compartments[i].CurrentSubstance == incoming && !Compartments[i].IsFull)
                    return Compartments[i];
            for (int i = 0; i < Compartments.Count; i++)
                if (Compartments[i].IsEmpty && Compartments[i].CanAccept(incoming))
                    return Compartments[i];
            for (int i = 0; i < Compartments.Count; i++)
                if (Compartments[i].CanAccept(incoming) && !Compartments[i].IsFull)
                    return Compartments[i];
            return null;
        }

        /// <summary>
        /// Aggregates this container's own contents plus all nested child items/containers
        /// (e.g. on a Thali, Serving Tray, or Tiffin) into a readable summary like:
        /// "1 Glass Water, 1 Katori (Empty), 1 Poha".
        /// </summary>
        public string GetCompositeContentsSummary()
        {
            var counts = new Dictionary<string, int>();
            var order = new List<string>();
            void AddEntry(string label)
            {
                if (string.IsNullOrWhiteSpace(label)) return;
                if (!counts.ContainsKey(label)) { counts[label] = 0; order.Add(label); }
                counts[label]++;
            }

            // 1. Own compartments
            for (int i = 0; i < Compartments.Count; i++)
            {
                var comp = Compartments[i];
                if (comp != null && !comp.IsEmpty)
                    AddEntry(comp.DisplayLabel);
            }

            // 2. Child snapped or direct-parented PlaceableItems (deduplicated)
            var seen = new HashSet<PlaceableItem>();
            var myPl = GetComponent<PlaceableItem>();
            if (myPl != null) seen.Add(myPl);

            var childSlots = GetComponentsInChildren<SnapShelfSlot>(true);
            for (int i = 0; i < childSlots.Length; i++)
            {
                var occ = childSlots[i]?.Occupant;
                if (occ != null && seen.Add(occ))
                    AddEntry(DescribeNestedItem(occ));
            }
            var childItems = GetComponentsInChildren<PlaceableItem>(true);
            for (int i = 0; i < childItems.Length; i++)
            {
                var ch = childItems[i];
                if (ch == null || !seen.Add(ch)) continue;
                // Skip items belonging to a deeper nested container already summarized by its parent
                var parentPl = ch.transform.parent != null ? ch.transform.parent.GetComponentInParent<PlaceableItem>() : null;
                if (parentPl != null && parentPl != myPl && seen.Contains(parentPl)) continue;
                AddEntry(DescribeNestedItem(ch));
            }

            if (order.Count == 0) return "";
            var parts = new List<string>(order.Count);
            for (int i = 0; i < order.Count; i++)
            {
                string key = order[i];
                parts.Add($"{counts[key]} {key}");
            }
            return string.Join(", ", parts);
        }

        private static string DescribeNestedItem(PlaceableItem item)
        {
            var uc = item.GetComponent<UniversalContainer>();
            if (uc != null)
            {
                var p = uc.Primary;
                if (p == null || p.IsEmpty) return $"{uc.DisplayName} (Empty)";
                return $"{uc.DisplayName} ({p.DisplayLabel})";
            }
            var grab = item.GetComponent<GrabbableItem>();
            if (grab != null && !string.IsNullOrEmpty(grab.DisplayName))
                return grab.DisplayName;
            return string.IsNullOrEmpty(item.ItemId) ? item.name : item.ItemId;
        }

        public override string PromptTitle
        {
            get
            {
                string lidTag = HasLid ? (IsLidOpen ? " [Open]" : " [Closed]") : "";
                bool isCompositeCarrier = Archetype == VesselArchetype.SteelPlate ||
                                          Archetype == VesselArchetype.CompartmentPlate ||
                                          Archetype == VesselArchetype.ServingTray ||
                                          Archetype == VesselArchetype.GlassDisplayCase ||
                                          Archetype == VesselArchetype.MiniFridge ||
                                          Archetype == VesselArchetype.ColdDrinkCooler ||
                                          (DisplayName != null && DisplayName.ToLowerInvariant().Contains("tiffin"));
                if (isCompositeCarrier)
                {
                    string composite = GetCompositeContentsSummary();
                    if (!string.IsNullOrEmpty(composite))
                        return $"{DisplayName}: {composite}{lidTag}";
                }

                var p = Primary;
                if (p == null || p.IsEmpty)
                    return $"{DisplayName} (Empty){lidTag}";

                int pct = Mathf.RoundToInt(p.FillRatio * 100f);
                int temp = Mathf.RoundToInt(p.Quality.TemperatureC);
                string strainTag = p.IsStrained ? " [Strained]" : "";
                string qualityTag = p.Quality.IsCursedMix ? " [CURSED!]"
                    : p.IsBurnt ? " [BURNT!]"
                    : p.OverboilSeconds > 0.25f ? " [OVERBOILING!]"
                    : "";
                return $"{DisplayName} — {p.DisplayLabel} ({pct}% · {temp}°C){strainTag}{qualityTag}{lidTag}";
            }
        }

        public override string PromptAction
        {
            get
            {
                var interactor = PlayerInteractor.Instance;
                var held = interactor != null ? interactor.ActiveHeld : null;

                string contextual = SystemicInteractionResolver.GetPromptAction(held, this, interactor);
                if (!string.IsNullOrEmpty(contextual))
                {
                    if (HasLid)
                        return contextual + (IsLidOpen ? "  ·  [RMB] Close" : "  ·  [RMB] Open");
                    return contextual;
                }

                if (IsStationaryAppliance)
                {
                    if (HasLid)
                        return IsLidOpen ? "[E]/[RMB] Close Door  ·  [R] Pick Up" : "[E]/[RMB] Open Door  ·  [R] Pick Up";
                    return "[R] Pick Up";
                }

                if (HasLid)
                    return IsLidOpen ? "[E] Pick Up  ·  [RMB] Close Lid" : "[E] Pick Up  ·  [RMB] Open Lid";
                return "[E] Pick Up";
            }
        }

        public override bool CanInteract(PlayerInteractor interactor)
        {
            if (IsHeld) return false;
            return true;
        }

        public void ToggleLid()
        {
            var hingedDoor = GetComponentInChildren<HingedApplianceDoor>(true);
            if (hingedDoor != null)
            {
                hingedDoor.Toggle();
                return;
            }
            if (!HasLid) return;
            IsLidOpen = !IsLidOpen;
            ProceduralAudioBank.Instance?.PlayClick();
            EconomyDomain.Instance?.RaiseToast(
                IsLidOpen ? $"Opened {DisplayName}!" : $"Closed {DisplayName}.",
                GamePalette.UiParchment);
        }

        public bool CheckLidAccessible(bool showToast = true)
        {
            if (!HasLid || IsLidOpen) return true;
            if (AllowAutoOpenLid)
            {
                IsLidOpen = true;
                return true;
            }
            _rattleTimer = 0.22f;
            if (showToast)
            {
                ProceduralAudioBank.Instance?.PlayClick();
                EconomyDomain.Instance?.RaiseToast($"Open {DisplayName} lid first! [RMB]", GamePalette.UiVermilion);
            }
            return false;
        }

        public void TasteOrSip()
        {
            var p = Primary;
            if (p == null || p.IsEmpty)
            {
                EconomyDomain.Instance?.RaiseToast($"{DisplayName} is empty.", GamePalette.UiParchmentDark);
                return;
            }

            int temp = Mathf.RoundToInt(p.Quality.TemperatureC);
            int craftPct = Mathf.RoundToInt(p.Quality.CraftScore01 * 100f);
            string status = p.Quality.IsCursedMix ? "CURSED — do not serve!"
                : p.IsBurnt ? "Burnt & bitter!"
                : p.IsStrained ? $"Smooth & strained ({craftPct}% Craft)"
                : $"Unstrained ({craftPct}% Craft)";

            ProceduralAudioBank.Instance?.PlayPour();
            EconomyDomain.Instance?.RaiseToast(
                $"Tasted {p.DisplayLabel}: {temp}°C · {status}",
                p.Quality.IsCursedMix || p.IsBurnt ? GamePalette.UiVermilion : GamePalette.Marigold);
        }

        public bool TryInstantTransferTo(UniversalContainer target, bool fillAll = false)
        {
            if (target == null || target == this) return false;
            if (!CheckLidAccessible(true)) return false;
            if (!target.CheckLidAccessible(true)) return false;

            var src = GetFirstNonEmptyCompartment();
            if (src == null || src.IsEmpty) return false;

            var dst = target.FindCompatibleCompartment(src.CurrentSubstance);
            if (dst == null) return false;

            string labelBefore = src.DisplayLabel;
            float portion = fillAll
                ? Mathf.Min(src.CurrentAmount, Mathf.Max(0f, dst.MaxCapacity - dst.CurrentAmount))
                : Mathf.Min(src.CurrentAmount, src.CurrentSubstance.StandardPortionUnits);

            float added = src.TransferMixtureTo(dst, portion);
            if (added > 0f)
            {
                ProceduralAudioBank.Instance?.PlayPour();
                string amtStr = SystemicInteractionResolver.FormatAmount(dst.CurrentSubstance, added);
                EconomyDomain.Instance?.RaiseToast(
                    $"Transferred {amtStr} {labelBefore} -> {target.DisplayName}!",
                    GamePalette.UiSage);
                return true;
            }
            return false;
        }

        public float TryContinuousPourTo(UniversalContainer target, float deltaTime)
        {
            if (target == null || target == this || deltaTime <= 0f) return 0f;
            if (!CheckLidAccessible(false) || !target.CheckLidAccessible(false)) return 0f;

            var src = GetFirstNonEmptyCompartment();
            if (src == null || src.IsEmpty) return 0f;
            if ((src.CurrentSubstance.State & (SubstanceState.Liquid | SubstanceState.Paste | SubstanceState.DryGranular)) == 0)
                return 0f;

            var dst = target.FindCompatibleCompartment(src.CurrentSubstance);
            if (dst == null) return 0f;

            float visc = Mathf.Max(0.4f, src.CurrentSubstance.Viscosity);
            float step = Mathf.Min(src.CurrentAmount, (SlowPourRatePerSec / visc) * deltaTime);
            return src.TransferMixtureTo(dst, step);
        }

        /// <summary>
        /// Uses `override` so IInteractable calls from PlayerInteractor dispatch to UniversalContainer & SystemicInteractionResolver,
        /// while guarding stationary appliances (MiniFridge / ColdDrinkCooler) from accidental pickup into hand.
        /// </summary>
        public override void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (interactor == null) return;
            if (SystemicInteractionResolver.TryInteract(interactor.ActiveHeld, this, interactor, InteractionInputMode.Primary))
                return;

            if (IsStationaryAppliance)
            {
                if (HasLid) ToggleLid();
                return;
            }

            base.OnPrimaryInteract(interactor);
        }

        public override void OnSecondaryInteract(PlayerInteractor interactor)
        {
            if (HasLid)
            {
                ToggleLid();
                return;
            }
            if (interactor != null &&
                SystemicInteractionResolver.TryInteract(interactor.ActiveHeld, this, interactor, InteractionInputMode.Secondary))
                return;
        }

        private void UpdateLidAnimation(float dt)
        {
            if (!HasLid || LidPivot == null) return;
            if (GetComponentInChildren<HingedApplianceDoor>(true) != null) return;

            Vector3 targetEuler = IsLidOpen ? LidOpenLocalEuler : LidClosedLocalEuler;
            Vector3 targetPos = (LidMotion == LidMotionType.VerticalLiftAndTilt && IsLidOpen)
                ? LidOpenLocalPos
                : LidClosedLocalPos;

            if (_rattleTimer > 0f)
            {
                _rattleTimer -= dt;
                targetEuler.z += Mathf.Sin(_rattleTimer * 55f) * 5f;
            }

            _lidCurrentEuler.x = Mathf.SmoothDampAngle(_lidCurrentEuler.x, targetEuler.x, ref _lidEulerVel.x, LidSmoothTime);
            _lidCurrentEuler.y = Mathf.SmoothDampAngle(_lidCurrentEuler.y, targetEuler.y, ref _lidEulerVel.y, LidSmoothTime);
            _lidCurrentEuler.z = Mathf.SmoothDampAngle(_lidCurrentEuler.z, targetEuler.z, ref _lidEulerVel.z, LidSmoothTime);
            LidPivot.localEulerAngles = _lidCurrentEuler;

            if (LidMotion == LidMotionType.VerticalLiftAndTilt)
            {
                _lidCurrentPos = Vector3.SmoothDamp(_lidCurrentPos, targetPos, ref _lidPosVel, LidSmoothTime);
                LidPivot.localPosition = _lidCurrentPos;
            }
        }

        private void UpdateThermalVfx()
        {
            var p = Primary;
            bool openAndFilled = p != null && !p.IsEmpty && (!HasLid || IsLidOpen);
            bool hotSteam = openAndFilled && p.Quality.TemperatureC >= 70f;
            bool coldMist = openAndFilled && p.Quality.TemperatureC <= 8f;

            if (hotSteam && SteamVfx == null)
                SteamVfx = CreateThermalEmitter("VFX_Steam", new Color(0.96f, 0.94f, 0.90f, 0.35f), 0.16f);
            if (SteamVfx != null)
            {
                var em = SteamVfx.emission;
                em.enabled = hotSteam;
                if (hotSteam) em.rateOverTime = Mathf.Lerp(4f, 16f, Mathf.InverseLerp(70f, 100f, p.Quality.TemperatureC));
            }

            if (coldMist && ChillMistVfx == null)
                ChillMistVfx = CreateThermalEmitter("VFX_ChillMist", new Color(0.70f, 0.92f, 1.0f, 0.25f), -0.05f);
            if (ChillMistVfx != null)
            {
                var em = ChillMistVfx.emission;
                em.enabled = coldMist;
            }
        }

        private ParticleSystem CreateThermalEmitter(string goName, Color tint, float speed)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.11f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 1.1f;
            main.startSpeed = speed;
            main.startSize = 0.045f;
            main.startColor = tint;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.03f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var rend = go.GetComponent<ParticleSystemRenderer>();
            if (rend != null)
                rend.sharedMaterial = GamePalette.MakeLitTransparent("Mat_ThermalPuff", tint);
            return ps;
        }

        private static bool IsRainingNow()
        {
            return false;
        }
    }
}
