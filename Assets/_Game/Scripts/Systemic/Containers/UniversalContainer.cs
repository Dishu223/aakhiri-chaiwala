using System;
using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Gameplay;

namespace ChaiThela.Systemic
{
    public enum VesselArchetype
    {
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
        GlassDisplayCase
    }

    /// <summary>
    /// A single logical pocket inside a container.
    /// Jugs/Katoris/Dabbe have 1 compartment; CompartmentPlates (Thalis) have 3-4!
    /// </summary>
    [Serializable]
    public class ContainerCompartment
    {
        public string SlotLabel = "Main";
        public SubstanceState AcceptedStates = SubstanceState.Liquid;
        public float MaxCapacity = 250f;
        public SubstanceData CurrentSubstance;
        public float CurrentAmount = 0f;
        public FoodQualityState Quality = new FoodQualityState();

        [Header("Optional Live Visuals")]
        [Tooltip("Mesh whose localPosition.y / scale scales from 0..1 with fill ratio.")]
        public Transform FillMeshTransform;
        public Renderer FillRenderer;
        public float FillMinLocalY = 0.01f;
        public float FillMaxLocalY = 0.12f;

        public bool IsEmpty => CurrentSubstance == null || CurrentAmount <= 0.01f;
        public float FillRatio => MaxCapacity > 0f ? Mathf.Clamp01(CurrentAmount / MaxCapacity) : 0f;
        public float RemainingRoom => Mathf.Max(0f, MaxCapacity - CurrentAmount);

        public bool CanAccept(SubstanceData incoming)
        {
            if (incoming == null) return false;
            if ((AcceptedStates & incoming.State) == 0) return false;

            // Empty compartment accepts anything of a valid state
            if (IsEmpty) return true;

            // Same substance stacks cleanly
            if (CurrentSubstance == incoming) return RemainingRoom > 0.01f;

            // Toppings (e.g. Jalebi or Sev on top of Poha in a paper dona!)
            if (CurrentSubstance.State == SubstanceState.BulkFood && (incoming.Tags & SubstanceTag.Topping) != 0)
                return true;

            // Allow mixing liquids/pastes/spices (may create a hilarious Cursed Concoction!)
            if (incoming.State == SubstanceState.Liquid || incoming.State == SubstanceState.Paste || incoming.State == SubstanceState.DryGranular)
                return RemainingRoom > 0.01f;

            return false;
        }

        public float AddSubstance(SubstanceData incoming, float amount, FoodQualityState sourceQuality)
        {
            if (!CanAccept(incoming) || amount <= 0f) return 0f;

            // Case 1: Topping on top of BulkFood (e.g., Jalebi on Poha!)
            if (!IsEmpty && CurrentSubstance != incoming &&
                CurrentSubstance.State == SubstanceState.BulkFood &&
                (incoming.Tags & SubstanceTag.Topping) != 0)
            {
                if (!Quality.ToppingIds.Contains(incoming.Id))
                    Quality.ToppingIds.Add(incoming.Id);
                RefreshVisual();
                return amount;
            }

            float added = Mathf.Min(amount, RemainingRoom);
            if (added <= 0f) return 0f;

            if (IsEmpty)
            {
                CurrentSubstance = incoming;
                CurrentAmount = added;
                Quality = sourceQuality != null ? sourceQuality.Clone() : new FoodQualityState { TemperatureC = incoming.IdealServeTempC };
            }
            else if (CurrentSubstance == incoming)
            {
                // Weighted temperature & freshness blend
                float total = CurrentAmount + added;
                if (sourceQuality != null)
                {
                    Quality.TemperatureC = (Quality.TemperatureC * CurrentAmount + sourceQuality.TemperatureC * added) / total;
                    Quality.Freshness01 = (Quality.Freshness01 * CurrentAmount + sourceQuality.Freshness01 * added) / total;
                    Quality.CraftScore01 = (Quality.CraftScore01 * CurrentAmount + sourceQuality.CraftScore01 * added) / total;
                }
                CurrentAmount = total;
            }
            else
            {
                // Cross-substance mix! Detect Cursed Concoctions (e.g., Chutney inside Chai!)
                CurrentAmount += added;
                bool chutneyIntoDrink =
                    ((CurrentSubstance.Tags & SubstanceTag.Drinkable) != 0 && (incoming.Tags & SubstanceTag.Chutney) != 0) ||
                    ((CurrentSubstance.Tags & SubstanceTag.Chutney) != 0 && (incoming.Tags & SubstanceTag.Drinkable) != 0);

                if (chutneyIntoDrink || (incoming.Tags & SubstanceTag.CursedTrigger) != 0)
                {
                    Quality.IsCursedMix = true;
                    Quality.CursedRecipeName = $"Radioactive {incoming.HinglishName}-{CurrentSubstance.HinglishName}";
                }
            }

            RefreshVisual();
            return added;
        }

        public float RemoveAmount(float amount)
        {
            if (IsEmpty || amount <= 0f) return 0f;
            float taken = Mathf.Min(CurrentAmount, amount);
            CurrentAmount -= taken;
            if (CurrentAmount <= 0.01f)
            {
                CurrentAmount = 0f;
                CurrentSubstance = null;
                Quality.Reset();
            }
            RefreshVisual();
            return taken;
        }

        public void Clear()
        {
            CurrentSubstance = null;
            CurrentAmount = 0f;
            Quality.Reset();
            RefreshVisual();
        }

        public void RefreshVisual()
        {
            if (FillMeshTransform != null)
            {
                bool show = !IsEmpty;
                FillMeshTransform.gameObject.SetActive(show);
                if (show)
                {
                    Vector3 lp = FillMeshTransform.localPosition;
                    lp.y = Mathf.Lerp(FillMinLocalY, FillMaxLocalY, FillRatio);
                    FillMeshTransform.localPosition = lp;
                }
            }

            if (FillRenderer != null && CurrentSubstance != null)
            {
                Color c = Quality.IsCursedMix
                    ? new Color(0.42f, 0.78f, 0.22f, 0.95f) // Cartoonish radioactive green!
                    : CurrentSubstance.VisualColor;

                var mat = FillRenderer.material;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                else if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
            }
        }
    }

    /// <summary>
    /// Universal systemic container usable for Jugs, S/M/L/XL Dabbe, Katoris, Paper Donas,
    /// Plates, Compartmentalized Thalis, Ketlis, and Glass Display Cases.
    /// Supports Tap [E] instant fill, Hold LMB slow precision pour, lid toggle, decay, and dynamic weight.
    /// </summary>
    public class UniversalContainer : GrabbableItem
    {
        [Header("Universal Container Spec")]
        public VesselArchetype Archetype = VesselArchetype.GenericJug;
        public List<ContainerCompartment> Compartments = new List<ContainerCompartment>();

        [Header("Lid & Environment Protection")]
        public bool HasLid = false;
        public bool IsLidOpen = true;
        public Transform LidPivot;
        public Vector3 LidOpenLocalEuler = new Vector3(-95f, 0f, 0f);
        public Vector3 LidClosedLocalEuler = Vector3.zero;
        public bool IsInsulatedOrWarmingCase = false;
        public bool IsInsideRefrigerator = false;
        public bool IsShelteredFromRain = false;

        [Header("Pouring & Weight")]
        [Tooltip("Units per second when holding Left Mouse Button to pour slowly.")]
        public float SlowPourRatePerSec = 140f;
        public float AmbientTempC = 28f;
        public bool IsRainingOutside = false;

        public event Action<UniversalContainer> OnContentsChanged;

        public ContainerCompartment Primary => Compartments.Count > 0 ? Compartments[0] : null;

        public bool IsCompletelyEmpty
        {
            get
            {
                for (int i = 0; i < Compartments.Count; i++)
                    if (!Compartments[i].IsEmpty) return false;
                return true;
            }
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

        protected override void Awake()
        {
            base.Awake();
            if (Compartments.Count == 0)
                Compartments.Add(new ContainerCompartment());

            for (int i = 0; i < Compartments.Count; i++)
                Compartments[i].RefreshVisual();
            ApplyLidVisual();
        }

        private void Update()
        {
            bool exposedToRain = IsRainingOutside && !IsShelteredFromRain && (!HasLid || IsLidOpen);
            for (int i = 0; i < Compartments.Count; i++)
            {
                var c = Compartments[i];
                if (!c.IsEmpty)
                {
                    c.Quality.TickDecay(
                        c.CurrentSubstance,
                        Time.deltaTime,
                        AmbientTempC,
                        IsInsulatedOrWarmingCase || (HasLid && !IsLidOpen),
                        IsInsideRefrigerator,
                        exposedToRain);
                }
            }
        }

        public override string PromptTitle
        {
            get
            {
                if (IsCompletelyEmpty) return $"{DisplayName} (Empty)";
                var p = Primary;
                if (p != null && p.CurrentSubstance != null)
                {
                    if (p.Quality.IsCursedMix)
                        return $"{DisplayName} ({p.Quality.CursedRecipeName}!)";

                    string toppings = p.Quality.ToppingIds.Count > 0
                        ? " + " + string.Join(", ", p.Quality.ToppingIds)
                        : "";
                    string lidHint = HasLid ? (IsLidOpen ? " [Open]" : " [Closed]") : "";
                    return $"{DisplayName} — {p.CurrentSubstance.DisplayName}{toppings} ({Mathf.RoundToInt(p.FillRatio * 100)}%){lidHint}";
                }
                return DisplayName;
            }
        }

        public override string PromptAction
        {
            get
            {
                var interactor = PlayerInteractor.Instance;
                if (interactor != null && interactor.HeldItem is UniversalContainer held && held != this)
                {
                    if (!held.IsCompletelyEmpty)
                        return "[E] Instant Fill  ·  [Hold LMB] Slow Pour";
                    if (!IsCompletelyEmpty)
                        return "[E] Fill Held Vessel  ·  [Hold LMB] Slow Pour";
                }
                if (HasLid)
                    return "[E] Pick Up  ·  [RMB] Toggle Lid";
                return "[E] Pick Up  ·  [Q] Place";
            }
        }

        public void ToggleLid()
        {
            if (!HasLid) return;
            IsLidOpen = !IsLidOpen;
            ApplyLidVisual();
        }

        private void ApplyLidVisual()
        {
            if (LidPivot != null)
                LidPivot.localEulerAngles = IsLidOpen ? LidOpenLocalEuler : LidClosedLocalEuler;
        }

        /// <summary>
        /// Tap [E] — Instant 100% fill / transfer into the first compatible compartment.
        /// </summary>
        public bool TryInstantTransferTo(UniversalContainer target)
        {
            if (target == null || target == this || IsCompletelyEmpty) return false;
            if (HasLid && !IsLidOpen) ToggleLid(); // Smart auto-pop lid for smooth flow!
            if (target.HasLid && !target.IsLidOpen) target.ToggleLid();

            var src = GetFirstNonEmptyCompartment();
            if (src == null) return false;

            var dst = target.FindCompatibleCompartment(src.CurrentSubstance);
            if (dst == null) return false;

            float desired = Mathf.Min(src.CurrentAmount, dst.RemainingRoom);
            if (src.CurrentSubstance.State == SubstanceState.DiscretePiece)
                desired = Mathf.Min(src.CurrentAmount, Mathf.Max(1f, Mathf.Floor(dst.RemainingRoom)));

            float moved = dst.AddSubstance(src.CurrentSubstance, desired, src.Quality);
            if (moved > 0f)
            {
                src.RemoveAmount(moved);
                OnContentsChanged?.Invoke(this);
                target.OnContentsChanged?.Invoke(target);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Hold LMB — Slow, tactile precision pour (liquids, chutneys, granulars).
        /// </summary>
        public float TryContinuousPourTo(UniversalContainer target, float deltaTime)
        {
            if (target == null || target == this || IsCompletelyEmpty || deltaTime <= 0f) return 0f;
            if (HasLid && !IsLidOpen) ToggleLid();
            if (target.HasLid && !target.IsLidOpen) target.ToggleLid();

            var src = GetFirstNonEmptyCompartment();
            if (src == null || src.CurrentSubstance == null) return 0f;

            // Only continuous-pour liquids, pastes/chutneys, or dry granulars
            if (src.CurrentSubstance.State == SubstanceState.DiscretePiece) return 0f;

            var dst = target.FindCompatibleCompartment(src.CurrentSubstance);
            if (dst == null) return 0f;

            float chunk = Mathf.Min(SlowPourRatePerSec * deltaTime, src.CurrentAmount);
            float moved = dst.AddSubstance(src.CurrentSubstance, chunk, src.Quality);
            if (moved > 0f)
            {
                src.RemoveAmount(moved);
                OnContentsChanged?.Invoke(this);
                target.OnContentsChanged?.Invoke(target);
            }
            return moved;
        }

        public ContainerCompartment GetFirstNonEmptyCompartment()
        {
            for (int i = 0; i < Compartments.Count; i++)
                if (!Compartments[i].IsEmpty) return Compartments[i];
            return null;
        }

        public ContainerCompartment FindCompatibleCompartment(SubstanceData incoming)
        {
            // Pass 1: prefer compartment already holding the same substance or compatible base
            for (int i = 0; i < Compartments.Count; i++)
                if (!Compartments[i].IsEmpty && Compartments[i].CanAccept(incoming))
                    return Compartments[i];

            // Pass 2: use first empty compatible compartment (great for CompartmentPlate!)
            for (int i = 0; i < Compartments.Count; i++)
                if (Compartments[i].IsEmpty && Compartments[i].CanAccept(incoming))
                    return Compartments[i];

            return null;
        }

        public new void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (interactor == null) return;

            // If player is holding another UniversalContainer, Tap [E] = Instant Fill!
            if (interactor.HeldItem is UniversalContainer held && held != this)
            {
                if (!held.IsCompletelyEmpty && held.TryInstantTransferTo(this))
                    return;
                if (!IsCompletelyEmpty && TryInstantTransferTo(held))
                    return;
            }

            // Otherwise pick up this container
            if (interactor.CanGrabItem(this))
                interactor.Grab(this);
        }

        public new void OnSecondaryInteract(PlayerInteractor interactor)
        {
            if (HasLid)
            {
                ToggleLid();
                return;
            }
        }
    }
}
