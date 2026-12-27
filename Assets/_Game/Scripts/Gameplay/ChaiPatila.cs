using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;
using ChaiThela.UI;
using ChaiThela.Sprint1;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Full-step chai kettle/patila cooking state machine (Step 2.24):
    /// - Scalable Cup-based volume system (1 Base Cup = 150 ml; Patila capacity = 5.0 cups = 750 ml).
    /// - [E] tap fills exactly 1.0 cup (zero-overflow math); hold [LMB] continuously pours 1.25 cups/sec!
    /// - Animated 4x4 SmokePuff flipbook steam particles.
    /// - Preserves mid-brew pickup pause/resume, 10s boil-over grace timer, and Unity 6.5 compatibility.
    /// </summary>
    public class ChaiPatila : MonoBehaviour, IInteractable
    {
        public static ChaiPatila Instance { get; private set; }

        public Transform LiquidDisc;
        public Renderer LiquidRenderer;
        public ParticleSystem SteamParticles;
        public GasKnob LinkedGasKnob;

        public float BoilTimeSeconds = 30.0f;
        public float BoilOverGraceSeconds = 10.0f;
        public float PatilaCapacityCups = ChaiVolumeUnits.PatilaCapacityCups;

        public float PatilaCapacityMl => ChaiVolumeUnits.CupsToMl(PatilaCapacityCups);
        public bool IsHeating { get; private set; }
        public float BrewProgress { get; private set; }
        public bool IsReadyForNeedle { get; private set; }
        public bool IsBrewComplete { get; private set; }
        public BrewQuality FinalQuality { get; private set; } = BrewQuality.None;
        public int ServingsRemaining { get; private set; }

        public float CurrentVolumeCups => Mathf.Min(PatilaCapacityCups, _liquidCups);
        public float RemainingCapacityCups => Mathf.Max(0f, PatilaCapacityCups - CurrentVolumeCups);
        public float CurrentVolumeMl => ChaiVolumeUnits.CupsToMl(CurrentVolumeCups);
        public float RemainingCapacityMl => ChaiVolumeUnits.CupsToMl(RemainingCapacityCups);

        private readonly Dictionary<IngredientId, int> _added = new Dictionary<IngredientId, int>();
        private float _liquidCups;
        private float _holdPourAccumCups;
        private float _holdPourFxCooldown;
        private float _boilOverTimer;
        private bool _hasBoiledOver;
        private GrabbableItem _grabbable;
        private float _burnerScanTimer;
        private static ChaiPatila _activeBoilSource;
        private Vector3 _liquidBasePos = new Vector3(0f, 0.04f, 0f);
        private Vector3 _liquidBaseScale = new Vector3(0.228f, 0.008f, 0.228f);
        private ParticleSystem _bubblePS;
        private ParticleSystem _autoSteamPS;
        private Material _bubbleMat;

        public Dictionary<IngredientId, int> AddedIngredients => _added;

        public event Action<ChaiPatila> OnPatilaChanged;
        public static event Action<ChaiPatila, CupItem, bool> OnChaiPoured;

        private void Awake()
        {
            Instance = this;
            _grabbable = GetComponent<GrabbableItem>();
            UpdateVisuals();
        }

        private void OnDestroy()
        {
            if (_activeBoilSource == this)
            {
                _activeBoilSource = null;
                ProceduralAudioBank.Instance?.SetBoiling(false, 0f);
            }
            if (_bubbleMat != null) Destroy(_bubbleMat);
        }

        public string PromptTitle
        {
            get
            {
                if (IsBrewComplete && ServingsRemaining > 0)
                    return $"Chai Ready · {FinalQuality} ({ServingsRemaining} cups)";
                if (IsReadyForNeedle)
                    return "Chai at Peak Heat!";
                int total = GetTotalIngredientCount();
                if (total == 0 && _liquidCups < 0.02f) return $"Empty Patila (0 / {ChaiVolumeUnits.FormatCups(PatilaCapacityCups)})";
                if (IsHeating) return $"Brewing... {Mathf.RoundToInt(BrewProgress * 100f)}% ({ChaiVolumeUnits.FormatCups(CurrentVolumeCups)})";
                if (BrewProgress > 0.01f) return $"Patila · Paused ({Mathf.RoundToInt(BrewProgress * 100f)}%)";
                return $"Patila ({GetSummary()} · {CurrentVolumeCups:F1}/{PatilaCapacityCups:F0} cups)";
            }
        }

        public string PromptAction
        {
            get
            {
                var held = PlayerInteractor.Instance?.ActiveHeld;
                if (held != null && held.Kind == ToolKind.Gamcha)
                    return "[R] / [LMB] Wipe Patila Clean with Gamcha";
                if (held != null && held.Kind == ToolKind.Spoon && held.HasLoadedScoop)
                    return $"[E] Add {held.LoadedSpice}";
                if (held != null && held.Kind == ToolKind.CrushedSpice)
                    return $"[E] Drop Crushed {held.LoadedSpice}";
                if (held != null && held.Kind == ToolKind.WaterJug)
                    return RemainingCapacityCups > 0.05f ? "[E] +1 Cup Water  ·  Hold [LMB] Pour" : "Patila Full (5 cups)";
                if (held != null && held.Kind == ToolKind.MilkJug)
                    return RemainingCapacityCups > 0.05f ? "[E] +1 Cup Milk  ·  Hold [LMB] Pour" : "Patila Full (5 cups)";
                if (held != null && held.Kind == ToolKind.Cup)
                {
                    var cup = held.GetComponent<CupItem>();
                    if (cup != null && !cup.IsFilled && IsBrewComplete && ServingsRemaining > 0)
                        return "[E] Pour Chai into Cup";
                    if (cup != null && cup.IsFilled)
                    {
                        if (cup.IsPlainLiquid && !IsBrewComplete)
                            return $"[E] Pour {cup.LiquidIngredient} into Patila";
                        if (!cup.IsPlainLiquid && (GetTotalIngredientCount() == 0 || (IsBrewComplete && ServingsRemaining < Mathf.RoundToInt(PatilaCapacityCups))))
                            return "[E] Pour Chai Back into Patila";
                    }
                }
                if (IsReadyForNeedle)
                    return "[E] Stop Brew (Timing Bar!)";
                if (IsBrewComplete && ServingsRemaining > 0)
                    return "Cup to Pour  ·  [E] / [R] Pick Up Patila";
                return "[E] / [R] Pick Up Patila  ·  [RMB] Rinse";
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            var held = interactor.ActiveHeld;

            if (held != null && held.Kind == ToolKind.Spoon && held.HasLoadedScoop)
            {
                if (TryAddIngredient(held.LoadedSpice, consumeStock: false))
                {
                    held.HasLoadedScoop = false;
                    held.RefreshScoopVisual();
                }
                return;
            }

            if (held != null && held.Kind == ToolKind.CrushedSpice)
            {
                int cur = _added.TryGetValue(held.LoadedSpice, out int v) ? v : 0;
                _added[held.LoadedSpice] = cur + 1;
                ProceduralAudioBank.Instance?.PlayClink();
                EconomyDomain.Instance?.RaiseToast($"+ Crushed {held.LoadedSpice}!", GamePalette.UiSage);
                interactor.ConsumeActiveHeld();
                UpdateVisuals();
                OnPatilaChanged?.Invoke(this);
                return;
            }

            if (held != null && (held.Kind == ToolKind.WaterJug || held.Kind == ToolKind.MilkJug))
            {
                IngredientId liqId = held.Kind == ToolKind.MilkJug ? IngredientId.Milk : IngredientId.Water;
                Color streamCol = liqId == IngredientId.Milk ? Effects.FluidPourStream.MilkColor : Effects.FluidPourStream.WaterColor;
                TryPourFromJug(held, liqId, ChaiVolumeUnits.TapPourAmountCups, streamCol, playAnim: true, isContinuousHold: false);
                return;
            }

            if (held != null && held.Kind == ToolKind.Cup)
            {
                var cup = held.GetComponent<CupItem>();
                if (cup != null && !cup.IsFilled)
                {
                    if (IsBrewComplete && ServingsRemaining > 0)
                    {
                        if (cup.StackCount > 1)
                        {
                            int free = (interactor.GetHand(1 - interactor.ActiveHand) == null) ? (1 - interactor.ActiveHand) : -1;
                            if (free == -1)
                            {
                                EconomyDomain.Instance?.RaiseToast("Free your other hand [Q] or place stack first! (1 filled cup per hand)", GamePalette.UiVermilion);
                                return;
                            }
                            var popped = cup.PopOneFromStack();
                            popped.Fill(_added, FinalQuality, strained: false);
                            interactor.Grab(popped);
                            OnChaiPoured?.Invoke(this, popped, false);
                        }
                        else
                        {
                            cup.Fill(_added, FinalQuality, strained: false);
                            OnChaiPoured?.Invoke(this, cup, false);
                        }
                        ServingsRemaining--;
                        _liquidCups = Mathf.Max(0f, ServingsRemaining);
                        _grabbable?.ApplyResidue(0.20f);
                        ProceduralAudioBank.Instance?.PlayPour();
                        Effects.ProceduralAnimDirector.PlayPatilaPourOverCup(transform, cup != null ? cup.transform : null, 1.35f);
                        Effects.FluidPourStream.PlayPour(transform.position + Vector3.up * 0.14f, cup.transform.position + Vector3.up * 0.07f,
                            FinalQuality == BrewQuality.Perfect ? Effects.FluidPourStream.KadakChaiColor : Effects.FluidPourStream.ChaiColor, 0.6f);
                        EconomyDomain.Instance?.RaiseToast($"Poured UNSTRAINED {FinalQuality} Chai — leaves slipped in! Hold [R] with Channi next time ({ServingsRemaining} left)", GamePalette.UiVermilion);
                        if (ServingsRemaining <= 0)
                            ResetPatila();
                        OnPatilaChanged?.Invoke(this);
                    }
                    else if (IsReadyForNeedle)
                    {
                        TriggerTimingNeedle();
                    }
                    else
                    {
                        EconomyDomain.Instance?.RaiseToast("Finish brewing first! Ignite Gas Knob.", GamePalette.UiVermilion);
                    }
                }
                else if (cup != null && cup.IsFilled)
                {
                    TryPourCupBackIntoPatila(cup);
                }
                return;
            }

            if (IsReadyForNeedle)
            {
                TriggerTimingNeedle();
            }
            else if (held == null)
            {
                var pg = GetComponent<GrabbableItem>();
                if (pg != null && interactor.CanGrabItem(pg))
                {
                    interactor.Grab(pg);
                    return;
                }
            }
        }

        private bool TryPourFromJug(GrabbableItem held, IngredientId liqId, float requestedCups, Color streamCol, bool playAnim, bool isContinuousHold)
        {
            if (IsBrewComplete)
            {
                if (!isContinuousHold)
                    EconomyDomain.Instance?.RaiseToast("Pour remaining chai or rinse [RMB] first.", GamePalette.UiVermilion);
                return false;
            }

            float targetHeadroomCups = RemainingCapacityCups;
            if (targetHeadroomCups <= 0.01f)
            {
                if (!isContinuousHold)
                    EconomyDomain.Instance?.RaiseToast($"Patila is full ({ChaiVolumeUnits.FormatCups(PatilaCapacityCups)})!", GamePalette.UiBrass);
                return false;
            }

            float actualCups = Mathf.Min(requestedCups, targetHeadroomCups);

            // Check & deduct stock BEFORE draining the jug so zero liquid is lost if stock runs out
            int chargeCount = 0;
            bool needFirstHoldCharge = false;
            if (!isContinuousHold)
            {
                chargeCount = 1;
            }
            else
            {
                if (!_added.ContainsKey(liqId))
                {
                    chargeCount = 1;
                    needFirstHoldCharge = true;
                }
                else if (_holdPourAccumCups + actualCups >= 1.0f)
                {
                    chargeCount = Mathf.FloorToInt(_holdPourAccumCups + actualCups);
                }
            }

            if (chargeCount > 0 && EconomyDomain.Instance != null && !EconomyDomain.Instance.ConsumeIngredient(liqId, chargeCount))
                return false;

            var jug = held.GetComponent<LiquidJugVisual>();
            if (jug != null)
            {
                float reqMl = ChaiVolumeUnits.CupsToMl(actualCups);
                float roomMl = ChaiVolumeUnits.CupsToMl(targetHeadroomCups);
                if (!jug.TryPour(reqMl, roomMl, out float pouredMl) || pouredMl <= 0.05f)
                    return false;
                actualCups = ChaiVolumeUnits.MlToCups(pouredMl);
            }

            if (!isContinuousHold)
            {
                int cur = _added.TryGetValue(liqId, out int v) ? v : 0;
                _added[liqId] = cur + Mathf.Max(1, Mathf.RoundToInt(actualCups));
                EconomyDomain.Instance?.RaiseToast($"+{ChaiVolumeUnits.FormatCups(actualCups)} {liqId} ({CurrentVolumeCups + actualCups:F1}/{PatilaCapacityCups:F0})", GamePalette.UiSage);
            }
            else
            {
                _holdPourAccumCups += actualCups;
                if (needFirstHoldCharge)
                {
                    _added[liqId] = 1;
                    _holdPourAccumCups -= 1.0f;
                }
                else if (chargeCount > 0)
                {
                    _holdPourAccumCups -= chargeCount;
                    _added[liqId] = _added[liqId] + chargeCount;
                }
            }

            _liquidCups = Mathf.Min(PatilaCapacityCups, _liquidCups + actualCups);

            if (playAnim)
            {
                ProceduralAudioBank.Instance?.PlayPour();
                Effects.ProceduralAnimDirector.PlayLiquidPourOverTarget(held.transform, transform, 1.05f);
                Effects.FluidPourStream.PlayPour(held.transform.position + Vector3.up * 0.08f, transform.position + Vector3.up * 0.12f, streamCol, 0.55f);
            }
            else if (_holdPourFxCooldown <= 0f)
            {
                _holdPourFxCooldown = 0.22f;
                ProceduralAudioBank.Instance?.PlayPour();
                Effects.FluidPourStream.PlayPour(held.transform.position + Vector3.up * 0.08f, transform.position + Vector3.up * 0.12f, streamCol, 0.26f);
            }

            UpdateVisuals();
            OnPatilaChanged?.Invoke(this);
            return true;
        }

        public void OnSecondaryInteract(PlayerInteractor interactor)
        {
            if (GetTotalIngredientCount() > 0 || _liquidCups > 0.01f || IsBrewComplete)
            {
                if (PrototypeUIController.Instance != null)
                {
                    PrototypeUIController.Instance.RequestConfirmEmptyPatila(this);
                    return;
                }
                ResetPatila();
            }
        }

        public void ConsumeServings(int count)
        {
            if (count <= 0) return;
            ServingsRemaining = Mathf.Max(0, ServingsRemaining - count);
            _liquidCups = Mathf.Max(0f, ServingsRemaining);
            if (ServingsRemaining <= 0) ResetPatila();
            else { UpdateVisuals(); OnPatilaChanged?.Invoke(this); }
        }

        public bool TryPourCupBackIntoPatila(CupItem cup)
        {
            if (cup == null || !cup.IsFilled) return false;

            float cupVol = ChaiVolumeUnits.GetCupCapacity(cup.Type);
            if (cup.IsPlainLiquid)
            {
                if (IsBrewComplete)
                {
                    EconomyDomain.Instance?.RaiseToast("Pour remaining chai or rinse [RMB] first.", GamePalette.UiVermilion);
                    return false;
                }
                if (RemainingCapacityCups < 0.05f)
                {
                    EconomyDomain.Instance?.RaiseToast("Patila is already full!", GamePalette.UiBrass);
                    return false;
                }
                float transferred = ChaiVolumeUnits.ComputeSafeTransferCups(cupVol, cupVol, RemainingCapacityCups);
                _liquidCups = Mathf.Min(PatilaCapacityCups, _liquidCups + transferred);
                if (TryAddIngredient(cup.LiquidIngredient, consumeStock: false, addVolume: false))
                {
                    Color col = cup.LiquidIngredient == IngredientId.Milk ? Effects.FluidPourStream.MilkColor : Effects.FluidPourStream.WaterColor;
                    Effects.ProceduralAnimDirector.PlayLiquidPourOverTarget(cup.transform, transform, 0.95f);
                    Effects.FluidPourStream.PlayPour(cup.transform.position + Vector3.up * 0.08f, transform.position + Vector3.up * 0.12f, col, 0.50f);
                    ProceduralAudioBank.Instance?.PlayPour();
                    cup.EmptyLiquid();
                    EconomyDomain.Instance?.RaiseToast("Poured liquid back into Patila!", GamePalette.UiSage);
                    return true;
                }
                return false;
            }

            int maxServings = Mathf.RoundToInt(PatilaCapacityCups);
            if (GetTotalIngredientCount() == 0 && !IsBrewComplete)
            {
                _added.Clear();
                foreach (var kv in cup.BrewIngredients)
                    _added[kv.Key] = kv.Value;
                FinalQuality = cup.Quality;
                IsReadyForNeedle = false;
                IsBrewComplete = true;
                ServingsRemaining = 1;
                _liquidCups = 1f;
                BrewProgress = 1f;
            }
            else if (IsBrewComplete)
            {
                if (ServingsRemaining >= maxServings)
                {
                    EconomyDomain.Instance?.RaiseToast($"Patila is already full ({maxServings} cups)!", GamePalette.UiBrass);
                    return false;
                }
                ServingsRemaining++;
                _liquidCups = Mathf.Min(PatilaCapacityCups, ServingsRemaining);
            }
            else
            {
                EconomyDomain.Instance?.RaiseToast("Finish or rinse Patila [RMB] before pouring chai back!", GamePalette.UiVermilion);
                return false;
            }

            Color teaCol = FinalQuality == BrewQuality.Perfect ? new Color(0.70f, 0.35f, 0.12f, 1f) : new Color(0.76f, 0.44f, 0.19f, 1f);
            Effects.ProceduralAnimDirector.PlayLiquidPourOverTarget(cup.transform, transform, 0.95f);
            Effects.FluidPourStream.PlayPour(cup.transform.position + Vector3.up * 0.08f, transform.position + Vector3.up * 0.12f, teaCol, 0.55f);
            ProceduralAudioBank.Instance?.PlayPour();
            cup.EmptyLiquid();
            UpdateVisuals();
            OnPatilaChanged?.Invoke(this);
            EconomyDomain.Instance?.RaiseToast($"Poured chai back into Patila ({ServingsRemaining} cup{(ServingsRemaining == 1 ? "" : "s")} ready)", GamePalette.UiSage);
            return true;
        }

        public void PourIntoCup(CupItem cup)
        {
            if (cup == null || cup.IsFilled || !IsBrewComplete || ServingsRemaining <= 0) return;
            cup.Fill(_added, FinalQuality, strained: false);
            ServingsRemaining--;
            _liquidCups = Mathf.Max(0f, ServingsRemaining);
            _grabbable?.ApplyResidue(0.20f);
            ProceduralAudioBank.Instance?.PlayPour();
            GameJuiceFX.Instance?.BurstGoldAt(cup.transform.position + Vector3.up * 0.08f);
            GameJuiceFX.Instance?.SpawnFloatingText("Unstrained! (Leaves in cup)", GamePalette.UiVermilion, null, 22);
            EconomyDomain.Instance?.RaiseToast($"Poured UNSTRAINED {FinalQuality} Chai — leaves slipped in! Hold [R] with Channi next time ({ServingsRemaining} left)", GamePalette.UiVermilion);
            OnChaiPoured?.Invoke(this, cup, false);
            if (ServingsRemaining <= 0) ResetPatila();
            OnPatilaChanged?.Invoke(this);
        }

        public bool PourThroughChanni(CupItem cup, ChanniStrainer channi)
        {
            if (cup == null || channi == null || cup.IsFilled || !IsBrewComplete || ServingsRemaining <= 0) return false;

            if (!channi.ReceiveStrainedPour(cup, this, 1f / ChanniStrainer.MaxSludge, out int bonusINR))
                return false;

            cup.Fill(_added, FinalQuality, strained: true);
            ServingsRemaining--;
            _liquidCups = Mathf.Max(0f, ServingsRemaining);
            _grabbable?.ApplyResidue(0.18f);

            ProceduralAudioBank.Instance?.PlayPour();
            Effects.ProceduralAnimDirector.PlayPatilaPourOverCup(transform, cup != null ? cup.transform : null, 0.68f);
            Vector3 strainPt = channi.transform.position;
            Color teaCol = FinalQuality == BrewQuality.Perfect ? Effects.FluidPourStream.KadakChaiColor : Effects.FluidPourStream.ChaiColor;
            Effects.FluidPourStream.PlayPour(transform.position + Vector3.up * 0.14f, strainPt + Vector3.up * 0.02f, teaCol, 0.55f);
            Effects.FluidPourStream.PlayPour(strainPt + Vector3.down * 0.02f, cup.transform.position + Vector3.up * 0.07f, teaCol, 0.55f);

            if (bonusINR > 0)
                EconomyDomain.Instance?.RecordSale(0, bonusINR, "Channi Strained Bonus");

            GameJuiceFX.Instance?.BurstGoldAt(cup.transform.position + Vector3.up * 0.09f);
            GameJuiceFX.Instance?.SpawnFloatingText($"Strained! +₹{bonusINR}", GamePalette.Marigold, null, 24);
            EconomyDomain.Instance?.RaiseToast($"Strained {FinalQuality} Chai! (+₹{bonusINR} bonus · {ServingsRemaining} left)", GamePalette.UiSage);
            OnChaiPoured?.Invoke(this, cup, true);

            if (ServingsRemaining <= 0) ResetPatila();
            OnPatilaChanged?.Invoke(this);
            return true;
        }

        public bool TryAddIngredient(IngredientId id, bool consumeStock = true, bool addVolume = true)
        {
            if (IsBrewComplete)
            {
                EconomyDomain.Instance?.RaiseToast("Pour remaining chai or rinse [RMB] first.", GamePalette.UiVermilion);
                return false;
            }

            if (consumeStock && EconomyDomain.Instance != null && !EconomyDomain.Instance.ConsumeIngredient(id, 1))
                return false;

            int cur = _added.TryGetValue(id, out int v) ? v : 0;
            _added[id] = cur + 1;
            if (addVolume && (id == IngredientId.Water || id == IngredientId.Milk))
                _liquidCups = Mathf.Min(PatilaCapacityCups, _liquidCups + ChaiVolumeUnits.TapPourAmountCups);

            ProceduralAudioBank.Instance?.PlayClink();
            EconomyDomain.Instance?.RaiseToast($"+ {id}", GamePalette.UiSage);
            UpdateVisuals();
            OnPatilaChanged?.Invoke(this);
            return true;
        }

        private void OnEnable() { if (BoilOverGraceSeconds > 10.0f) BoilOverGraceSeconds = 10.0f; }

        public void SetHeat(bool on)
        {
            _burnerScanTimer = 0f;
            bool heldNow = _grabbable != null && _grabbable.IsHeld;
            bool shouldHeat = on && !heldNow && IsRestingOnLitBurner();
            IsHeating = shouldHeat;
            if (!shouldHeat && _activeBoilSource == this)
            {
                _activeBoilSource = null;
                ProceduralAudioBank.Instance?.SetBoiling(false, 0f);
            }
            UpdateVisuals();
            OnPatilaChanged?.Invoke(this);
        }

        private bool IsNearKnobBurner(GasKnob knob)
        {
            if (knob == null || !knob.IsGasOn) return false;
            Transform stoveRoot = knob.transform.parent != null ? knob.transform.parent : knob.transform;
            Transform snap = stoveRoot.Find("Snap_BurnerCenter");
            Vector3 burnerPos = snap != null ? snap.position : (stoveRoot.position + stoveRoot.up * 0.102f);
            Vector2 xzDelta = new Vector2(transform.position.x - burnerPos.x, transform.position.z - burnerPos.z);
            float yDelta = Mathf.Abs(transform.position.y - burnerPos.y);
            return xzDelta.magnitude <= 0.24f && yDelta <= 0.16f;
        }

        private bool IsRestingOnLitBurner()
        {
            if (IsNearKnobBurner(LinkedGasKnob))
                return true;

            _burnerScanTimer -= Time.deltaTime;
            if (_burnerScanTimer <= 0f)
            {
                _burnerScanTimer = 0.20f;
#if UNITY_6000_4_OR_NEWER
                var knobs = FindObjectsByType<GasKnob>();
#else
                var knobs = FindObjectsByType<GasKnob>(FindObjectsSortMode.None);
#endif
                for (int i = 0; i < knobs.Length; i++)
                {
                    if (IsNearKnobBurner(knobs[i]))
                    {
                        LinkedGasKnob = knobs[i];
                        return true;
                    }
                }
            }
            return false;
        }

        private void Update()
        {
            if (_holdPourFxCooldown > 0f) _holdPourFxCooldown -= Time.deltaTime;

            // Step 2.24: Hold [LMB] while aiming at Patila with a Water/Milk jug to smoothly fill continuously!
            var mouse = Mouse.current;
            var interactor = PlayerInteractor.Instance;
            if (mouse != null && mouse.leftButton.isPressed && interactor != null && ReferenceEquals(interactor.CurrentTarget, this))
            {
                var held = interactor.ActiveHeld;
                if (held != null && (held.Kind == ToolKind.WaterJug || held.Kind == ToolKind.MilkJug))
                {
                    IngredientId liqId = held.Kind == ToolKind.MilkJug ? IngredientId.Milk : IngredientId.Water;
                    Color streamCol = liqId == IngredientId.Milk ? Effects.FluidPourStream.MilkColor : Effects.FluidPourStream.WaterColor;
                    float dtCups = ChaiVolumeUnits.HoldPourCupsPerSecond * Mathf.Clamp(Time.deltaTime, 0f, 0.05f);
                    TryPourFromJug(held, liqId, dtCups, streamCol, playAnim: false, isContinuousHold: true);
                }
            }

            bool heldNow = _grabbable != null && _grabbable.IsHeld;
            bool shouldHeat = !heldNow && !IsBrewComplete && IsRestingOnLitBurner();
            if (IsHeating != shouldHeat)
            {
                IsHeating = shouldHeat;
                UpdateVisuals();
                OnPatilaChanged?.Invoke(this);
            }

            if (IsHeating && !heldNow && !IsBrewComplete && HasLiquid())
            {
                _activeBoilSource = this;
                if (!IsReadyForNeedle)
                {
                    BrewProgress += Time.deltaTime / BoilTimeSeconds;
                    ProceduralAudioBank.Instance?.SetBoiling(true, Mathf.Clamp01(BrewProgress));
                    if (BrewProgress >= 1f)
                    {
                        BrewProgress = 1f;
                        IsReadyForNeedle = true;
                        _boilOverTimer = 0f;
                        EconomyDomain.Instance?.RaiseToast("Chai boiling! Press [E] on Patila for Timing Bar!", GamePalette.Marigold);
                        OnPatilaChanged?.Invoke(this);
                    }
                    UpdateVisuals();
                }
                else
                {
                    _boilOverTimer += Time.deltaTime;
                    ProceduralAudioBank.Instance?.SetBoiling(true, 1f);
                    if (!_hasBoiledOver && _boilOverTimer >= BoilOverGraceSeconds)
                    {
                        _hasBoiledOver = true;
                        CleaningSystem.Instance?.SpawnSpill(transform.position + Vector3.down * 0.9f + transform.forward * 0.45f);
                        ProceduralAudioBank.Instance?.PlayBad();
                        EconomyDomain.Instance?.RaiseToast("Chai boiled over! Turn off gas & clean spill!", GamePalette.UiVermilion);
                        FinalQuality = BrewQuality.Bad;
                        CompleteBrew(BrewQuality.Bad);
                    }
                }
            }
            else if (_activeBoilSource == this)
            {
                _activeBoilSource = null;
                ProceduralAudioBank.Instance?.SetBoiling(false, 0f);
            }

            if (LiquidDisc != null && LiquidDisc.gameObject.activeSelf)
            {
                bool simmering = IsHeating && !heldNow && BrewProgress > 0.15f;
                Effects.LiquidMaterialUtility.AnimateLiquidSurface(
                    LiquidDisc,
                    _liquidBasePos,
                    _liquidBaseScale,
                    phaseOffset: 0.7f,
                    isSimmering: simmering,
                    isMoving: heldNow);
            }
        }

        private void TriggerTimingNeedle()
        {
            if (TimingNeedleUI.Instance == null)
            {
                CompleteBrew(BrewQuality.Good);
                return;
            }
            TimingNeedleUI.Instance.Begin(OnNeedleStopped);
        }

        private void OnNeedleStopped(BrewQuality hitQuality)
        {
            int milk = _added.TryGetValue(IngredientId.Milk, out int m) ? m : 0;
            int patti = _added.TryGetValue(IngredientId.ChaiPatti, out int p) ? p : 0;
            if (milk < 1 || patti < 1)
            {
                hitQuality = BrewQuality.Bad;
                EconomyDomain.Instance?.RaiseToast("Missing Milk or Chai Patti! Bad brew.", GamePalette.UiVermilion);
            }
            CompleteBrew(hitQuality);
        }

        private void CompleteBrew(BrewQuality quality)
        {
            FinalQuality = quality;
            IsReadyForNeedle = false;
            IsBrewComplete = true;
            _hasBoiledOver = false;
            int maxCap = Mathf.Max(1, Mathf.RoundToInt(PatilaCapacityCups));
            ServingsRemaining = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(1f, CurrentVolumeCups)), 1, maxCap);
            _grabbable?.ApplyResidue(0.35f);

            if (LinkedGasKnob != null && LinkedGasKnob.IsGasOn)
                LinkedGasKnob.SetGas(false);

            if (quality == BrewQuality.Perfect)
            {
                ProceduralAudioBank.Instance?.PlayPerfect();
                GameJuiceFX.Instance?.BurstGoldAt(transform.position + Vector3.up * 0.25f);
                GameJuiceFX.Instance?.Shake(0.035f, 0.16f);
                GameJuiceFX.Instance?.SpawnFloatingText("KADAK!", GamePalette.Marigold, new Vector2(0, 80), 34);
                EconomyDomain.Instance?.RaiseToast($"KADAK! Perfect Chai ({ServingsRemaining} cups ready)", GamePalette.UiBrass);
            }
            else if (quality == BrewQuality.Good)
            {
                ProceduralAudioBank.Instance?.PlayBell();
                EconomyDomain.Instance?.RaiseToast($"Good Chai ready ({ServingsRemaining} cups)", GamePalette.UiSage);
            }
            else
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast($"Weak/Burnt Chai ({ServingsRemaining} cups)", GamePalette.UiVermilion);
            }

            UpdateVisuals();
            OnPatilaChanged?.Invoke(this);
        }

        public void ResetPatila()
        {
            _added.Clear();
            _liquidCups = 0f;
            _holdPourAccumCups = 0f;
            BrewProgress = 0f;
            IsReadyForNeedle = false;
            IsBrewComplete = false;
            FinalQuality = BrewQuality.None;
            ServingsRemaining = 0;
            _boilOverTimer = 0f;
            _hasBoiledOver = false;
            UpdateVisuals();
            OnPatilaChanged?.Invoke(this);
        }

        private bool HasLiquid() => _liquidCups > 0.02f || GetLiquidCount() > 0;

        private int GetLiquidCount()
        {
            int w = _added.TryGetValue(IngredientId.Water, out int wv) ? wv : 0;
            int m = _added.TryGetValue(IngredientId.Milk, out int mv) ? mv : 0;
            return w + m;
        }

        private int GetTotalIngredientCount()
        {
            int sum = 0;
            foreach (var kv in _added) sum += kv.Value;
            return sum;
        }

        public string GetSummary()
        {
            var parts = new List<string>();
            foreach (var kv in _added)
                parts.Add($"{kv.Key}×{kv.Value}");
            return parts.Count == 0 ? "Empty" : string.Join(", ", parts);
        }

        private void Start() => UpdateVisuals();

        private void UpdateVisuals()
        {
            bool hasLiquid = HasLiquid() || IsBrewComplete;

            var vis = transform.Find(BlenderAssetIntegrator.VisualContainerName);
            if (vis != null)
            {
                var rs = vis.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rs.Length; i++)
                {
                    string n = rs[i].gameObject.name.ToLowerInvariant();
                    if (n.Contains("liquid") || n.Contains("fill") || n.Contains("brew") || n.Contains("surface"))
                        rs[i].enabled = hasLiquid;
                }
            }

            if (LiquidDisc != null)
            {
                float fillNorm = Mathf.Clamp01(CurrentVolumeCups / Mathf.Max(0.1f, PatilaCapacityCups));
                if (!hasLiquid)
                {
                    LiquidDisc.gameObject.SetActive(false);
                }
                else
                {
                    LiquidDisc.gameObject.SetActive(true);
                    float y = Mathf.Lerp(0.044f, 0.112f, Mathf.Max(0.12f, fillNorm));
                    if (IsBrewComplete)
                        y = Mathf.Lerp(0.050f, 0.112f, Mathf.Clamp01(ServingsRemaining / Mathf.Max(1f, PatilaCapacityCups)));
                    float fallbackDia = vis != null ? 0.236f : 0.240f;
                    float dia = Effects.LiquidMaterialUtility.TryMeasureInnerWallDiameter(
                        transform, LiquidDisc, y, out float measuredDia, bandHeightLocal: 0.032f, wallTuck: 0.99f)
                        ? Mathf.Max(measuredDia, 0.215f)
                        : fallbackDia;
                    _liquidBasePos = new Vector3(0f, y, 0f);
                    _liquidBaseScale = new Vector3(dia, 0.008f, dia);
                    LiquidDisc.localPosition = _liquidBasePos;
                    LiquidDisc.localScale = _liquidBaseScale;
                }
            }

            if (LiquidRenderer != null && hasLiquid)
            {
                bool hasMilk = _added.ContainsKey(IngredientId.Milk);
                bool hasPatti = _added.ContainsKey(IngredientId.ChaiPatti);
                bool hasAdrak = _added.ContainsKey(IngredientId.Adrak);
                bool hasGud = _added.ContainsKey(IngredientId.Gud);
                bool hasElaichi = _added.ContainsKey(IngredientId.Elaichi);
                bool hasMirch = _added.ContainsKey(IngredientId.KaliMirch);

                Color col = new Color(0.74f, 0.90f, 0.96f, 1f);
                float smooth = 0.95f;
                float alpha = 0.76f;
                float metallic = 0.10f;

                if (hasMilk && !hasPatti)
                {
                    col = new Color(0.99f, 0.96f, 0.89f, 1f);
                    smooth = 0.80f;
                    alpha = 0.98f;
                    metallic = 0.03f;
                }
                else if (hasMilk && hasPatti)
                {
                    Color milkyBiscuit = new Color(0.91f, 0.77f, 0.57f, 1f);
                    Color richMasala = new Color(0.74f, 0.42f, 0.17f, 1f);
                    col = Color.Lerp(milkyBiscuit, richMasala, Mathf.Clamp01(0.22f + BrewProgress * 0.78f));
                    smooth = 0.90f;
                    alpha = 0.98f;
                    metallic = 0.06f;
                }
                else if (hasPatti)
                {
                    col = new Color(0.38f, 0.14f, 0.05f, 1f);
                    smooth = 0.92f;
                    alpha = 0.93f;
                    metallic = 0.08f;
                }
                else if (hasAdrak || hasGud || hasElaichi || hasMirch)
                {
                    Color spiceTint = hasGud ? new Color(0.76f, 0.48f, 0.18f, 1f)
                                    : hasAdrak ? new Color(0.86f, 0.74f, 0.40f, 1f)
                                    : hasElaichi ? new Color(0.68f, 0.80f, 0.52f, 1f)
                                    : new Color(0.62f, 0.64f, 0.58f, 1f);
                    col = Color.Lerp(col, spiceTint, 0.62f);
                    smooth = 0.94f;
                    alpha = 0.82f;
                    metallic = 0.08f;
                }

                if (FinalQuality == BrewQuality.Perfect)
                {
                    col = new Color(0.70f, 0.35f, 0.12f, 1f);
                    smooth = 0.92f;
                    alpha = 0.98f;
                }
                else if (FinalQuality == BrewQuality.Good && IsBrewComplete)
                {
                    col = new Color(0.76f, 0.44f, 0.19f, 1f);
                    smooth = 0.90f;
                    alpha = 0.98f;
                }
                else if (FinalQuality == BrewQuality.Bad && IsBrewComplete)
                {
                    col = new Color(0.30f, 0.16f, 0.08f, 1f);
                    smooth = 0.78f;
                    alpha = 0.97f;
                }

                float simmer = IsHeating ? Mathf.Clamp01(0.20f + BrewProgress * 0.80f) : (IsBrewComplete ? 0.18f : 0.05f);
                float foam = (hasMilk && IsHeating) ? Mathf.Clamp01(0.18f + BrewProgress * 0.72f)
                           : (hasMilk && IsBrewComplete ? 0.42f
                           : (hasMilk ? 0.16f : 0.0f));
                Effects.LiquidMaterialUtility.ApplyLiquidStyle(LiquidRenderer, col, smooth, alpha, metallic, foam, simmer);
            }

            EnsureBoilingAndSteamFX();

            float surfaceY = LiquidDisc != null ? _liquidBasePos.y : 0.08f;
            float boilRadius = LiquidDisc != null ? Mathf.Clamp(_liquidBaseScale.x * 0.42f, 0.055f, 0.105f) : 0.085f;

            bool emitSteam = (IsHeating && hasLiquid && BrewProgress > 0.18f) || (IsBrewComplete && ServingsRemaining > 0);
            if (SteamParticles != null)
            {
                var em = SteamParticles.emission;
                em.enabled = emitSteam;
            }
            if (_autoSteamPS != null)
            {
                _autoSteamPS.transform.localPosition = new Vector3(0f, surfaceY + 0.012f, 0f);
                var sh = _autoSteamPS.shape;
                sh.radius = boilRadius * 0.82f;
                var em = _autoSteamPS.emission;
                em.enabled = emitSteam && SteamParticles == null;
                float steamRate = IsHeating ? Mathf.Lerp(2.8f, 8.0f, BrewProgress) : 3.5f;
                em.rateOverTime = emitSteam ? steamRate : 0f;
            }

            if (_bubblePS != null)
            {
                bool emitBubbles = (IsHeating && hasLiquid && BrewProgress > 0.08f) || (IsBrewComplete && ServingsRemaining > 0);
                _bubblePS.transform.localPosition = new Vector3(0f, surfaceY + 0.004f, 0f);
                var sh = _bubblePS.shape;
                sh.radius = boilRadius;
                var em = _bubblePS.emission;
                em.enabled = emitBubbles;
                float bubbleRate = IsHeating ? Mathf.Lerp(6f, 34f, BrewProgress) : 5f;
                em.rateOverTime = emitBubbles ? bubbleRate : 0f;
            }
        }

        private void EnsureBoilingAndSteamFX()
        {
            if (_bubblePS == null)
            {
                var existingB = transform.Find("ChaiBoilingBubbles");
                GameObject bGo = existingB != null ? existingB.gameObject : new GameObject("ChaiBoilingBubbles");
                if (existingB == null) bGo.transform.SetParent(transform, false);
                _bubblePS = bGo.GetComponent<ParticleSystem>();
                if (_bubblePS == null) _bubblePS = bGo.AddComponent<ParticleSystem>();
                _bubblePS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                var main = _bubblePS.main;
                main.playOnAwake = false;
                main.loop = true;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.52f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.015f, 0.055f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.007f, 0.017f);
                main.startColor = new Color(0.98f, 0.94f, 0.86f, 0.88f);
                main.maxParticles = 48;

                var em = _bubblePS.emission;
                em.enabled = false;
                em.rateOverTime = 0f;

                var sh = _bubblePS.shape;
                sh.enabled = true;
                sh.shapeType = ParticleSystemShapeType.Circle;
                sh.radius = 0.085f;
                sh.rotation = new Vector3(-90f, 0f, 0f);

                var sol = _bubblePS.sizeOverLifetime;
                sol.enabled = true;
                sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.2f),
                    new Keyframe(0.7f, 1.0f),
                    new Keyframe(1f, 0.0f)));

                var psr = _bubblePS.GetComponent<ParticleSystemRenderer>();
                psr.renderMode = ParticleSystemRenderMode.Mesh;
                var sph = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                psr.mesh = sph.GetComponent<MeshFilter>().sharedMesh;
                Destroy(sph);
                psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                psr.receiveShadows = false;
                Shader lit = Shader.Find("Universal Render Pipeline/Lit");
                if (lit == null) lit = Shader.Find("Standard");
                if (lit != null)
                {
                    _bubbleMat = new Material(lit) { name = "Mat_ChaiBubble" };
                    Color bc = new Color(0.98f, 0.95f, 0.88f, 0.82f);
                    if (_bubbleMat.HasProperty("_Surface")) _bubbleMat.SetFloat("_Surface", 1f);
                    if (_bubbleMat.HasProperty("_SrcBlend")) _bubbleMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    if (_bubbleMat.HasProperty("_DstBlend")) _bubbleMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    if (_bubbleMat.HasProperty("_ZWrite")) _bubbleMat.SetInt("_ZWrite", 0);
                    if (_bubbleMat.HasProperty("_Blend")) _bubbleMat.SetFloat("_Blend", 0f);
                    if (_bubbleMat.HasProperty("_AlphaClip")) _bubbleMat.SetFloat("_AlphaClip", 0f);
                    _bubbleMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    _bubbleMat.DisableKeyword("_ALPHATEST_ON");
                    _bubbleMat.SetOverrideTag("RenderType", "Transparent");
                    _bubbleMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                    if (_bubbleMat.HasProperty("_BaseColor")) _bubbleMat.SetColor("_BaseColor", bc);
                    if (_bubbleMat.HasProperty("_Smoothness")) _bubbleMat.SetFloat("_Smoothness", 0.95f);
                    psr.sharedMaterial = _bubbleMat;
                }
                _bubblePS.Play();
            }

            if (_autoSteamPS == null && SteamParticles == null)
            {
                var existingS = transform.Find("ChaiSubtleSteam");
                GameObject sGo = existingS != null ? existingS.gameObject : new GameObject("ChaiSubtleSteam");
                if (existingS == null) sGo.transform.SetParent(transform, false);
                _autoSteamPS = sGo.GetComponent<ParticleSystem>();
                if (_autoSteamPS == null) _autoSteamPS = sGo.AddComponent<ParticleSystem>();
                _autoSteamPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                var main = _autoSteamPS.main;
                main.playOnAwake = false;
                main.loop = true;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.9f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.075f, 0.145f);
                main.startColor = new Color(1f, 0.97f, 0.92f, 0.30f);
                main.maxParticles = 28;

                var em = _autoSteamPS.emission;
                em.enabled = false;
                em.rateOverTime = 0f;

                var sh = _autoSteamPS.shape;
                sh.enabled = true;
                sh.shapeType = ParticleSystemShapeType.Circle;
                sh.radius = 0.072f;
                sh.rotation = new Vector3(-90f, 0f, 0f);

                var col = _autoSteamPS.colorOverLifetime;
                col.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(
                    new[] { new GradientColorKey(new Color(1f, 0.97f, 0.92f), 0f), new GradientColorKey(new Color(1f, 0.97f, 0.92f), 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.32f, 0.25f), new GradientAlphaKey(0f, 1f) });
                col.color = grad;

                var sol = _autoSteamPS.sizeOverLifetime;
                sol.enabled = true;
                sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.55f, 1f, 1.65f));

                var psr = _autoSteamPS.GetComponent<ParticleSystemRenderer>();
                psr.renderMode = ParticleSystemRenderMode.Billboard;
                psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                psr.receiveShadows = false;

                Effects.FlipbookParticleUtility.ApplyFlipbook(_autoSteamPS, Effects.FlipbookKind.SmokePuff);
                _autoSteamPS.Play();
            }
        }
    }
}
