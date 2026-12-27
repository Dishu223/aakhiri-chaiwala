using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Systemic.Plates;
using ChaiThela.UI;

namespace ChaiThela.Sprint1
{
    public enum DishwasherSize
    {
        Small = 4,
        Medium = 8,
        Large = 14
    }

    /// <summary>
    /// #48: Countertop/under-thela Dishwasher unit.
    /// Holds dirty cups AND PlainPlateItems, washes on a timer scaled by SpeedLevel (1..5),
    /// and dispenses sparkling clean cups & plates ready to grab with [E].
    /// </summary>
    public class DishwasherUnit : MonoBehaviour, IInteractable
    {
        [Header("Configuration")]
        [SerializeField] private DishwasherSize unitSize = DishwasherSize.Small;
        [SerializeField] [Range(1, 5)] private int speedLevel = 1;
        [SerializeField] private float baseSecondsPerCup = 4.5f;
        [SerializeField] private CupType dispensedCupType = CupType.CuttingGlass;
        [SerializeField] private Transform cleanCupVisualRoot;

        public DishwasherSize UnitSize => unitSize;
        public int Capacity => (int)unitSize;
        public int SpeedLevel => speedLevel;
        public int DirtyCupCount { get; private set; }
        public int CleanCupCount { get; private set; }
        public int DirtyPlateCount => _washingPlates.Count;
        public int CleanPlateCount => _cleanPlates.Count;
        public int TotalUsedSlots => DirtyCupCount + CleanCupCount + _washingPlates.Count + _cleanPlates.Count;
        public bool IsWashing => DirtyCupCount > 0 || _washingPlates.Count > 0;
        public float WashProgress01 => IsWashing ? Mathf.Clamp01(_washTimer / GetSecondsPerCup()) : 0f;

        private readonly List<PlainPlateItem> _washingPlates = new List<PlainPlateItem>();
        private readonly List<PlainPlateItem> _cleanPlates = new List<PlainPlateItem>();
        private float _washTimer;

        public string PromptTitle => $"Dishwasher ({unitSize} · Lv.{speedLevel})";
        public string PromptAction
        {
            get
            {
                if (_cleanPlates.Count > 0)
                    return $"[E] Grab {_cleanPlates.Count} Clean Plate(s) · [RMB] {GetUpgradePrompt()}";
                if (CleanCupCount > 0)
                    return $"[E] Grab {CleanCupCount} Clean Cups · [RMB] {GetUpgradePrompt()}";
                if (IsWashing)
                    return $"Washing {DirtyCupCount + _washingPlates.Count} ({Mathf.RoundToInt(WashProgress01 * 100)}%) · [RMB] {GetUpgradePrompt()}";
                return $"[E] Load Dirty Cup/Plate ({TotalUsedSlots}/{Capacity}) · [RMB] {GetUpgradePrompt()}";
            }
        }

        private void Awake()
        {
            if (GetComponentInChildren<Renderer>() == null)
                BuildFallbackVisual();
        }

        private void Update()
        {
            if (!IsWashing) return;

            _washTimer += Time.deltaTime;
            float needed = GetSecondsPerCup();
            if (_washTimer >= needed)
            {
                _washTimer -= needed;

                if (_washingPlates.Count > 0)
                {
                    var plate = _washingPlates[0];
                    _washingPlates.RemoveAt(0);
                    if (plate != null)
                    {
                        plate.RunDishwasherClean();
                        _cleanPlates.Add(plate);
                    }
                    ProceduralAudioBank.Instance?.PlayClink();
                }
                else if (DirtyCupCount > 0)
                {
                    DirtyCupCount--;
                    CleanCupCount++;
                    ProceduralAudioBank.Instance?.PlayClink();
                    RefreshCleanCupVisuals();
                }

                if (!IsWashing)
                {
                    _washTimer = 0f;
                    EconomyDomain.Instance?.RaiseToast(
                        $"Dishwasher done! {CleanCupCount} cup(s) & {_cleanPlates.Count} plate(s) sparkling clean.",
                        GamePalette.UiSage);
                }
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (_cleanPlates.Count > 0)
            {
                TakeCleanPlate(interactor);
                return;
            }

            if (CleanCupCount > 0)
            {
                TakeCleanCups();
                return;
            }

            if (TotalUsedSlots >= Capacity)
            {
                EconomyDomain.Instance?.RaiseToast("Dishwasher is full! Wait for wash cycle.", GamePalette.UiBrass);
                return;
            }

            var held = interactor != null ? interactor.ActiveHeld : null;

            // Load PlainPlateItem (reject if stacked OR carrying vessels so cups don't get trapped inside!)
            if (held is PlainPlateItem heldPlate)
            {
                if (heldPlate.PlateStackCount > 1)
                {
                    EconomyDomain.Instance?.RaiseToast("Load one plate at a time (unstack with [RMB])!", GamePalette.UiBrass);
                    return;
                }
                if (heldPlate.CarriedVesselCount > 0)
                {
                    ProceduralAudioBank.Instance?.PlayBad();
                    EconomyDomain.Instance?.RaiseToast("Remove cups/katoris off the plate ([RMB]) before washing!", GamePalette.UiVermilion);
                    return;
                }
                interactor.DetachActiveForPlacement();
                heldPlate.gameObject.SetActive(false);
                heldPlate.transform.SetParent(transform, false);
                _washingPlates.Add(heldPlate);
                ProceduralAudioBank.Instance?.PlayPour();
                EconomyDomain.Instance?.RaiseToast($"Loaded {heldPlate.DisplayName} into Dishwasher!", GamePalette.UiBrass);
                return;
            }

            var heldCup = held != null ? held.GetComponent<CupItem>() : null;
            if (heldCup == null || heldCup.IsFilled)
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast("Hold empty/dirty cups or plates to load into Dishwasher!", GamePalette.UiVermilion);
                return;
            }

            int loadCount = Mathf.Min(heldCup.StackCount, Capacity - TotalUsedSlots);
            if (loadCount > 0 && AddDirtyCup(loadCount))
            {
                if (loadCount >= heldCup.StackCount)
                    interactor.ConsumeActiveHeld();
                else
                    heldCup.RemoveFromStack(loadCount);
            }
        }

        public void OnSecondaryInteract(PlayerInteractor interactor)
        {
            TryUpgradeSpeed();
        }

        private void TakeCleanPlate(PlayerInteractor interactor)
        {
            if (_cleanPlates.Count == 0) return;
            var plate = _cleanPlates[_cleanPlates.Count - 1];
            _cleanPlates.RemoveAt(_cleanPlates.Count - 1);
            if (plate == null) return;

            plate.transform.SetParent(null, true);
            plate.transform.position = transform.position + Vector3.up * 0.72f;
            plate.gameObject.SetActive(true);

            var rb = plate.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = false;

            if (interactor != null && interactor.FindFreeHand() != -1)
                interactor.Grab(plate);

            ProceduralAudioBank.Instance?.PlayClink();
            EconomyDomain.Instance?.RaiseToast($"Took sparkling clean {plate.DisplayName}!", GamePalette.UiSage);
        }

        public float GetSecondsPerCup()
        {
            float mult = Mathf.Lerp(1.0f, 0.38f, (speedLevel - 1) / 4f);
            return Mathf.Max(0.8f, baseSecondsPerCup * mult);
        }

        public int GetUpgradeCostINR()
        {
            if (speedLevel >= 5) return 0;
            return 250 * speedLevel;
        }

        public bool AddDirtyCup(int amount = 1)
        {
            int space = Capacity - TotalUsedSlots;
            if (space <= 0)
            {
                EconomyDomain.Instance?.RaiseToast($"Dishwasher full ({Capacity}/{Capacity})!", GamePalette.UiVermilion);
                return false;
            }
            int added = Mathf.Min(space, Mathf.Max(1, amount));
            DirtyCupCount += added;
            ProceduralAudioBank.Instance?.PlayPour();
            EconomyDomain.Instance?.RaiseToast($"Loaded +{added} dirty cup(s) into dishwasher", GamePalette.UiBrass);
            return true;
        }

        public int TakeCleanCups()
        {
            if (CleanCupCount <= 0) return 0;
            int count = CleanCupCount;
            CleanCupCount = 0;

            var interactor = PlayerInteractor.Instance;
            if (interactor != null && interactor.FindFreeHand() != -1)
            {
                var cup = CupStackDispenser.SpawnSingleCup(dispensedCupType);
                if (count > 1) cup.AddToStack(count - 1);
                interactor.Grab(cup);
                ProceduralAudioBank.Instance?.PlayClink();
                EconomyDomain.Instance?.RaiseToast($"Holding {count} sparkling clean {dispensedCupType} cup(s)!", GamePalette.UiSage);
            }
            else
            {
                EconomyDomain.Instance?.AddCups(dispensedCupType, count);
                ProceduralAudioBank.Instance?.PlayClink();
                EconomyDomain.Instance?.RaiseToast($"Added {count} clean {dispensedCupType} cup(s) to thela stack!", GamePalette.UiSage);
            }

            RefreshCleanCupVisuals();
            return count;
        }

        public bool TryUpgradeSpeed()
        {
            if (speedLevel >= 5)
            {
                EconomyDomain.Instance?.RaiseToast("Dishwasher already at MAX Speed Lv.5!", GamePalette.UiBrass);
                return false;
            }
            int cost = GetUpgradeCostINR();
            if (EconomyDomain.Instance != null && !EconomyDomain.Instance.TrySpend(cost, $"Dishwasher Speed Lv.{speedLevel + 1}"))
                return false;

            speedLevel++;
            ProceduralAudioBank.Instance?.PlayPerfect();
            SpeechBubble.Show(transform, $"Speed Lv.{speedLevel}!", 2.0f, 1.15f);
            EconomyDomain.Instance?.RaiseToast($"Dishwasher upgraded to Speed Lv.{speedLevel} (-₹{cost})!", GamePalette.UiSage);
            return true;
        }

        public void SetSize(DishwasherSize size)
        {
            unitSize = size;
        }

        private string GetUpgradePrompt()
        {
            return speedLevel >= 5 ? "MAX Lv.5" : $"Upgrade ₹{GetUpgradeCostINR()}";
        }

        private void RefreshCleanCupVisuals()
        {
            if (cleanCupVisualRoot == null) return;
            for (int i = cleanCupVisualRoot.childCount - 1; i >= 0; i--)
                Destroy(cleanCupVisualRoot.GetChild(i).gameObject);

            int shown = Mathf.Min(CleanCupCount, 6);
            var cupMesh = ProceduralMeshFactory.CreateCuttingGlassMesh();
            var cupMat = GamePalette.MakeToon("Mat_CleanGlass", GamePalette.GlassTint, 0.25f, 0.35f, 0.002f);
            for (int i = 0; i < shown; i++)
            {
                var cup = new GameObject($"CleanCup_{i}");
                cup.transform.SetParent(cleanCupVisualRoot, false);
                cup.transform.localPosition = new Vector3((i % 3 - 1) * 0.11f, 0f, (i / 3) * 0.11f - 0.05f);
                cup.AddComponent<MeshFilter>().sharedMesh = cupMesh;
                cup.AddComponent<MeshRenderer>().sharedMaterial = cupMat;
            }
        }

        private void BuildFallbackVisual()
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "DishwasherBody";
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 0.32f, 0f);
            body.transform.localScale = new Vector3(0.62f, 0.64f, 0.52f);
            body.GetComponent<Renderer>().sharedMaterial = GamePalette.MakeToon("Mat_DishwasherSteel", GamePalette.Steel, 0.22f, 0.38f, 0.003f);

            var rack = new GameObject("CleanCupRack");
            rack.transform.SetParent(transform, false);
            rack.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            cleanCupVisualRoot = rack.transform;
        }
    }
}
