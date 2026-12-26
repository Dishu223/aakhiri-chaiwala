using System;
using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;
using ChaiThela.UI;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Full-step chai kettle/patila cooking state machine:
    /// Pour Water/Milk -> Add Chai Patti, Sugar, Adrak/Elaichi/Kali Mirch -> Ignite Gas ->
    /// Stop Genshin-style Timing Needle -> Fill Cups -> (or Boil-Over spill if ignored!)
    /// </summary>
    public class ChaiPatila : MonoBehaviour, IInteractable
    {
        public static ChaiPatila Instance { get; private set; }

        public Transform LiquidDisc;
        public Renderer LiquidRenderer;
        public ParticleSystem SteamParticles;
        public GasKnob LinkedGasKnob;

        public float BoilTimeSeconds = 30.0f;
        public float BoilOverGraceSeconds = 12.0f;

        public bool IsHeating { get; private set; }
        public float BrewProgress { get; private set; } // 0..1
        public bool IsReadyForNeedle { get; private set; }
        public bool IsBrewComplete { get; private set; }
        public BrewQuality FinalQuality { get; private set; } = BrewQuality.None;
        public int ServingsRemaining { get; private set; }

        private readonly Dictionary<IngredientId, int> _added = new Dictionary<IngredientId, int>();
        private float _boilOverTimer;
        private bool _hasBoiledOver;
        private GrabbableItem _grabbable;
        private static ChaiPatila _activeBoilSource;

        public Dictionary<IngredientId, int> AddedIngredients => _added;

        public event Action<ChaiPatila> OnPatilaChanged;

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
                if (total == 0) return "Empty Patila";
                return IsHeating ? $"Brewing... {Mathf.RoundToInt(BrewProgress * 100f)}%" : $"Patila ({GetSummary()})";
            }
        }

        public string PromptAction
        {
            get
            {
                var held = PlayerInteractor.Instance?.ActiveHeld;
                if (held != null && held.Kind == ToolKind.Spoon && held.HasLoadedScoop)
                    return $"[E] Add {held.LoadedSpice}";
                if (held != null && held.Kind == ToolKind.CrushedSpice)
                    return $"[E] Drop Crushed {held.LoadedSpice}";
                if (held != null && held.Kind == ToolKind.WaterJug)
                    return "[E] Pour Water";
                if (held != null && held.Kind == ToolKind.MilkJug)
                    return "[E] Pour Milk";
                if (held != null && held.Kind == ToolKind.Cup)
                {
                    var cup = held.GetComponent<CupItem>();
                    if (cup != null && !cup.IsFilled && IsBrewComplete && ServingsRemaining > 0)
                        return "[E] Pour Chai into Cup";
                }
                if (IsReadyForNeedle)
                    return "[E] Stop Brew (Timing Bar!)";
                if (IsBrewComplete && ServingsRemaining > 0)
                    return "Cup to Pour  ·  [R] Pick Up Patila";
                return "[R] Pick Up Patila  ·  [RMB] Rinse";
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            var held = interactor.ActiveHeld;

            if (held != null && held.Kind == ToolKind.Spoon && held.HasLoadedScoop)
            {
                // Stock was already deducted on scoop from dabba / mortar — never double-charge!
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

            if (held != null && held.Kind == ToolKind.WaterJug)
            {
                if (TryAddIngredient(IngredientId.Water))
                {
                    ProceduralAudioBank.Instance?.PlayPour();
                    Effects.ProceduralAnimDirector.PlayPourTilt(held.transform, 0.55f);
                    Effects.FluidPourStream.PlayPour(held.transform.position + Vector3.up * 0.08f, transform.position + Vector3.up * 0.12f, Effects.FluidPourStream.WaterColor, 0.55f);
                }
                return;
            }

            if (held != null && held.Kind == ToolKind.MilkJug)
            {
                if (TryAddIngredient(IngredientId.Milk))
                {
                    ProceduralAudioBank.Instance?.PlayPour();
                    Effects.ProceduralAnimDirector.PlayPourTilt(held.transform, 0.55f);
                    Effects.FluidPourStream.PlayPour(held.transform.position + Vector3.up * 0.08f, transform.position + Vector3.up * 0.12f, Effects.FluidPourStream.MilkColor, 0.55f);
                }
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
                            // Pop 1 cup off the stack if the other hand is free!
                            int free = (interactor.GetHand(1 - interactor.ActiveHand) == null) ? (1 - interactor.ActiveHand) : -1;
                            if (free == -1)
                            {
                                EconomyDomain.Instance?.RaiseToast("Free your other hand [Q] or place stack first! (1 filled cup per hand)", GamePalette.UiVermilion);
                                return;
                            }
                            var popped = cup.PopOneFromStack();
                            popped.Fill(_added, FinalQuality);
                            interactor.Grab(popped);
                        }
                        else
                        {
                            cup.Fill(_added, FinalQuality);
                        }
                        ServingsRemaining--;
                        ProceduralAudioBank.Instance?.PlayPour();
                        Effects.ProceduralAnimDirector.PlayPourTilt(transform, 0.6f);
                        Effects.FluidPourStream.PlayPour(transform.position + Vector3.up * 0.14f, cup.transform.position + Vector3.up * 0.07f,
                            FinalQuality == BrewQuality.Perfect ? Effects.FluidPourStream.KadakChaiColor : Effects.FluidPourStream.ChaiColor, 0.6f);
                        EconomyDomain.Instance?.RaiseToast($"Poured {FinalQuality} Chai ({ServingsRemaining} left)", GamePalette.UiBrass);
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
                return;
            }

            if (IsReadyForNeedle)
            {
                TriggerTimingNeedle();
            }
            else if (GetTotalIngredientCount() == 0)
            {
                var pg = GetComponent<GrabbableItem>();
                if (pg != null && interactor.CanGrabItem(pg))
                {
                    interactor.Grab(pg);
                    return;
                }
                EconomyDomain.Instance?.RaiseToast("Pour Water/Milk & add Chai Patti from Dabbe!", GamePalette.UiParchmentDark);
            }
            else if (IsBrewComplete && ServingsRemaining > 0 && held == null)
            {
                var pg = GetComponent<GrabbableItem>();
                if (pg != null && interactor.CanGrabItem(pg))
                    interactor.Grab(pg);
            }
        }

        public void OnSecondaryInteract(PlayerInteractor interactor)
        {
            if (GetTotalIngredientCount() > 0 || IsBrewComplete)
            {
                // Safety confirmation prompt so player never accidentally dumps chai!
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
            if (ServingsRemaining <= 0) ResetPatila();
            else { UpdateVisuals(); OnPatilaChanged?.Invoke(this); }
        }

        public void PourIntoCup(CupItem cup)
        {
            if (cup == null || cup.IsFilled || !IsBrewComplete || ServingsRemaining <= 0) return;
            cup.Fill(_added, FinalQuality);
            ServingsRemaining--;
            ProceduralAudioBank.Instance?.PlayPour();
            GameJuiceFX.Instance?.BurstGoldAt(cup.transform.position + Vector3.up * 0.08f);
            GameJuiceFX.Instance?.SpawnFloatingText($"Poured {FinalQuality}!", GamePalette.UiBrass, null, 20);
            if (ServingsRemaining <= 0) ResetPatila();
            OnPatilaChanged?.Invoke(this);
        }

        public bool TryAddIngredient(IngredientId id, bool consumeStock = true)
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
            ProceduralAudioBank.Instance?.PlayClink();
            EconomyDomain.Instance?.RaiseToast($"+ {id}", GamePalette.UiSage);
            UpdateVisuals();
            OnPatilaChanged?.Invoke(this);
            return true;
        }

        public void SetHeat(bool on)
        {
            IsHeating = on;
            if (!on && _activeBoilSource == this)
            {
                _activeBoilSource = null;
                ProceduralAudioBank.Instance?.SetBoiling(false, 0f);
            }
            OnPatilaChanged?.Invoke(this);
        }

        private void Update()
        {
            bool heldNow = _grabbable != null && _grabbable.IsHeld;
            if (heldNow && IsHeating)
            {
                IsHeating = false;
                if (LinkedGasKnob != null && LinkedGasKnob.IsGasOn)
                    LinkedGasKnob.SetGas(false);
            }

            if (IsHeating && !heldNow && !IsBrewComplete && GetLiquidCount() > 0)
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
            // Verify essential base ingredients (milk + chai patti)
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
            ServingsRemaining = Mathf.Clamp(GetLiquidCount() + 1, 2, 4);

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
            bool isEmpty = GetTotalIngredientCount() == 0 && !IsBrewComplete;

            // Hide baked chai liquid meshes inside Blender Vessel_Patila_Chai.fbx when empty!
            var vis = transform.Find(BlenderAssetIntegrator.VisualContainerName);
            if (vis != null)
            {
                var rs = vis.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rs.Length; i++)
                {
                    string n = rs[i].gameObject.name.ToLowerInvariant();
                    if (n.Contains("liquid") || n.Contains("fill") || n.Contains("brew") || n.Contains("surface"))
                        rs[i].enabled = !isEmpty;
                }
            }

            if (LiquidDisc != null)
            {
                float countNorm = Mathf.Clamp01(GetLiquidCount() / 3f);
                if (isEmpty)
                {
                    LiquidDisc.gameObject.SetActive(false);
                }
                else
                {
                    LiquidDisc.gameObject.SetActive(true);
                    float y = Mathf.Lerp(0.032f, 0.108f, Mathf.Max(0.2f, countNorm));
                    if (IsBrewComplete)
                        y = Mathf.Lerp(0.032f, 0.106f, Mathf.Clamp01(ServingsRemaining / 4f));
                    // Vessel_Patila_Chai.fbx is now 100% empty & bowl-centered at (0,0,0)!
                    float dia = vis != null ? 0.198f : 0.225f;
                    LiquidDisc.localPosition = new Vector3(0f, y, 0f);
                    LiquidDisc.localScale = new Vector3(dia, 0.008f, dia);
                }
            }

            if (LiquidRenderer != null && LiquidRenderer.material != null)
            {
                bool hasMilk = _added.ContainsKey(IngredientId.Milk);
                bool hasPatti = _added.ContainsKey(IngredientId.ChaiPatti);
                Color col = GamePalette.ChaiWater;
                if (hasMilk && !hasPatti) col = GamePalette.ChaiMilk;
                else if (hasMilk && hasPatti) col = Color.Lerp(GamePalette.ChaiMilk, GamePalette.ChaiBrew, Mathf.Clamp01(0.25f + BrewProgress * 0.75f));
                else if (hasPatti) col = GamePalette.ChaiPattiDark;

                if (FinalQuality == BrewQuality.Perfect) col = GamePalette.ChaiPerfect;
                else if (FinalQuality == BrewQuality.Bad && IsBrewComplete) col = GamePalette.DarkWood;

                if (LiquidRenderer.material.HasProperty("_BaseColor"))
                    LiquidRenderer.material.SetColor("_BaseColor", col);
            }

            if (SteamParticles != null)
            {
                bool emit = (IsHeating && GetLiquidCount() > 0 && BrewProgress > 0.25f) || (IsBrewComplete && ServingsRemaining > 0);
                var em = SteamParticles.emission;
                em.enabled = emit;
            }
        }
    }
}
