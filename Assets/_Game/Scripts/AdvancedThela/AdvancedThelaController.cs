using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ChaiThela.Core;
using ChaiThela.Gameplay;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Advanced
{
    /// <summary>
    /// Interactable dual slatted wooden underside storage doors on the Advanced Thela.
    /// Aiming and pressing [E] swings both doors smoothly open or closed!
    /// </summary>
    public class AdvancedStorageDoors : MonoBehaviour, IInteractable
    {
        public AdvancedThelaController Owner;

        public string PromptTitle => (Owner != null && Owner.DoorsOpen)
            ? "Under-Deck Storage (Open)"
            : "Under-Deck Storage Doors";

        public string PromptAction => (Owner != null && Owner.DoorsOpen)
            ? "[E] Close Cabinet Doors"
            : "[E] Open Storage Compartment";

        public bool CanInteract(PlayerInteractor interactor) => Owner != null;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            Owner?.ToggleDoors();
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }

    /// <summary>
    /// Side/rear push handles for steering and rolling the 3.20m flagship thela!
    /// </summary>
    public class AdvancedPushHandle : MonoBehaviour, IInteractable
    {
        public AdvancedThelaController Owner;

        public string PromptTitle => (Owner != null && Owner.IsBeingPushed)
            ? "Pushing Flagship Thela"
            : "Thela Push Handles";

        public string PromptAction => (Owner != null && Owner.IsBeingPushed)
            ? "[E] Park Cart Here"
            : "[E] Grab & Push Cart";

        public bool CanInteract(PlayerInteractor interactor) => Owner != null && (Owner.IsBeingPushed || interactor.HeldItem == null);

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (Owner == null) return;
            Transform pusher = interactor != null ? interactor.transform : null;
            Owner.TogglePush(pusher);
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }

    /// <summary>
    /// Physical brass toggle switch mounted on the canopy post for roof & shelf lights.
    /// </summary>
    public class AdvancedLightSwitch : MonoBehaviour, IInteractable
    {
        public AdvancedThelaController Owner;

        public string PromptTitle => (Owner != null && Owner.LightsOn)
            ? "Canopy Light Switch (ON)"
            : "Canopy Light Switch (OFF)";

        public string PromptAction => (Owner != null && Owner.LightsOn)
            ? "[E] Turn Stall Lights OFF"
            : "[E] Turn Stall Lights ON";

        public bool CanInteract(PlayerInteractor interactor) => Owner != null;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            Owner?.ToggleLights();
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }

    /// <summary>
    /// Master controller for the modular Advanced Multi-Shelf Flagship Thela:
    /// - Upgradeable 1-to-5 burner stove bay (live swap preserving overlapping cookware!)
    /// - 6 named display shelf slots across 3 tiers (INR purchase & snap placement)
    /// - Independent slatted underside storage doors animation
    /// - Live roof bulb bar & shelf LED toggle switch
    /// - Smooth push-cart steering with accurate 0.28m spoked wheel rotation!
    /// </summary>
    public class AdvancedThelaController : MonoBehaviour
    {
        [Header("Stove Bay")]
        public Transform StoveBayAnchor;
        public MultiBurnerStove ActiveStove;
        public BuyableStoveTier CurrentStoveTier = BuyableStoveTier.ThreeBurner;

        [Header("Display Shelves (6 Slots)")]
        public List<FoodCaseSlot> ShelfSlots = new List<FoodCaseSlot>();

        [Header("Cabinet Doors")]
        public Transform LeftDoorPivot;
        public Transform RightDoorPivot;
        public bool DoorsOpen;

        [Header("Lighting")]
        public List<Light> RoofLights = new List<Light>();
        public List<Renderer> BulbRenderers = new List<Renderer>();
        public Transform LightSwitchLever;
        public bool LightsOn = true;

        [Header("Running Gear")]
        public List<Transform> Wheels = new List<Transform>();
        public float WheelRadius = 0.28f;

        public bool IsBeingPushed => _pusher != null;

        public event Action<BuyableStoveTier> OnStoveUpgraded;
        public event Action<FoodCaseSlot, DisplayCaseKind> OnCasePlaced;
        public event Action<bool> OnDoorsToggled;
        public event Action<bool> OnLightsToggled;

        private Quaternion _leftDoorBaseRot;
        private Quaternion _rightDoorBaseRot;
        private bool _doorRotCaptured;
        private Transform _pusher;
        private Vector3 _lastPos;
        private float _pushCooldown;

        private static readonly Color BulbOnEmission = GamePalette.WarmBulbGlow * 1.85f;
        private static readonly Color BulbOffEmission = Color.black;

        private void Awake()
        {
            _lastPos = transform.position;
            CaptureDoorBaseRotations();
            ApplyLightsImmediate();
        }

        public void CaptureDoorBaseRotations()
        {
            if (_doorRotCaptured) return;
            if (LeftDoorPivot != null) _leftDoorBaseRot = LeftDoorPivot.localRotation;
            if (RightDoorPivot != null) _rightDoorBaseRot = RightDoorPivot.localRotation;
            _doorRotCaptured = (LeftDoorPivot != null || RightDoorPivot != null);
        }

        /// <summary>
        /// Upgrades (or downgrades/swaps) the stove bay live to any 1..5 burner commercial cooktop.
        /// Preserves placed cookware across overlapping burner indices.
        /// </summary>
        public bool UpgradeStove(BuyableStoveTier tier, bool chargeCash = true)
        {
            int price = StoveTierCatalog.GetPriceINR(tier);
            if (chargeCash && EconomyDomain.Instance != null)
            {
                if (!EconomyDomain.Instance.TrySpend(price, StoveTierCatalog.GetDisplayName(tier)))
                    return false;
            }

            // Snapshot cookware currently sitting on burners
            var savedCookware = new List<CookwareType?>();
            var savedLit = new List<bool>();
            if (ActiveStove != null)
            {
                for (int i = 0; i < ActiveStove.BurnerCount; i++)
                {
                    var b = ActiveStove.GetBurner(i);
                    savedCookware.Add(b != null ? b.PlacedType : null);
                    savedLit.Add(b != null && b.IsOn);
                }

                GameObject oldObj = ActiveStove.gameObject;
                ActiveStove = null;
                if (Application.isPlaying) Destroy(oldObj);
                else DestroyImmediate(oldObj);
            }

            if (StoveBayAnchor == null)
            {
                var anchor = new GameObject("StoveBayAnchor").transform;
                anchor.SetParent(transform, false);
                anchor.localPosition = new Vector3(-0.74f, 0.945f, -0.02f);
                StoveBayAnchor = anchor;
            }

            ActiveStove = MultiBurnerStove.BuildStove(tier, StoveBayAnchor, Vector3.zero);
            CurrentStoveTier = tier;

            // Restore overlapping cookware & burner flame states cleanly
            for (int i = 0; i < ActiveStove.BurnerCount; i++)
            {
                if (i < savedCookware.Count && savedCookware[i].HasValue)
                    ActiveStove.PlaceCookware(i, savedCookware[i].Value);
                if (i < savedLit.Count && savedLit[i])
                    ActiveStove.SetBurnerOn(i, true);
            }

            if (Application.isPlaying)
            {
                ProceduralAudioBank.Instance?.PlayPerfect();
                EconomyDomain.Instance?.RaiseToast(
                    $"Installed {StoveTierCatalog.GetDisplayName(tier)}!",
                    GamePalette.UiSage);
            }

            RefreshCosmeticAppeal();
            OnStoveUpgraded?.Invoke(tier);
            return true;
        }

        /// <summary>
        /// Buys (or free-tests when chargeCash is false / no EconomyDomain exists)
        /// a food display case and snaps it onto the next open shelf slot.
        /// </summary>
        public bool BuyAndPlaceCase(DisplayCaseKind kind, bool chargeCash = true)
        {
            FoodCaseSlot openSlot = FindFirstOpenSlot();
            if (openSlot == null)
            {
                EconomyDomain.Instance?.RaiseToast("All 6 display shelves are full!", GamePalette.UiVermilion);
                return false;
            }
            return PlaceCaseInSlot(openSlot, kind, chargeCash);
        }

        /// <summary>
        /// Places a display case directly into a specific shelf slot (charges INR when enabled).
        /// </summary>
        public bool PlaceCaseInSlot(FoodCaseSlot slot, DisplayCaseKind kind, bool chargeCash = true)
        {
            if (slot == null) return false;
            int price = DisplayCaseCatalog.GetPriceINR(kind);
            if (chargeCash && EconomyDomain.Instance != null)
            {
                if (!EconomyDomain.Instance.TrySpend(price, DisplayCaseCatalog.GetDisplayName(kind)))
                    return false;
            }

            slot.SnapCase(kind);

            if (Application.isPlaying)
            {
                ProceduralAudioBank.Instance?.PlayBell();
                EconomyDomain.Instance?.RaiseToast(
                    $"Placed {DisplayCaseCatalog.GetDisplayName(kind)} on {slot.SlotLabel}",
                    GamePalette.UiBrass);
            }

            RefreshCosmeticAppeal();
            OnCasePlaced?.Invoke(slot, kind);
            return true;
        }

        public FoodCaseSlot FindFirstOpenSlot()
        {
            for (int i = 0; i < ShelfSlots.Count; i++)
            {
                if (ShelfSlots[i] != null && !ShelfSlots[i].IsOccupied)
                    return ShelfSlots[i];
            }
            return null;
        }

        public int GetOccupiedSlotCount()
        {
            int c = 0;
            for (int i = 0; i < ShelfSlots.Count; i++)
                if (ShelfSlots[i] != null && ShelfSlots[i].IsOccupied) c++;
            return c;
        }

        public int GetOpenSlotCount() => Mathf.Max(0, ShelfSlots.Count - GetOccupiedSlotCount());

        public void ToggleDoors()
        {
            SetDoorsOpen(!DoorsOpen);
        }

        public void SetDoorsOpen(bool open)
        {
            CaptureDoorBaseRotations();
            DoorsOpen = open;
            if (Application.isPlaying)
            {
                ProceduralAudioBank.Instance?.PlayClick();
                EconomyDomain.Instance?.RaiseToast(
                    open ? "Storage Doors Opened" : "Storage Doors Closed",
                    GamePalette.UiBrass);
            }
            OnDoorsToggled?.Invoke(open);
        }

        public void ToggleLights()
        {
            SetLightsOn(!LightsOn);
        }

        public void SetLightsOn(bool on)
        {
            LightsOn = on;
            ApplyLightsImmediate();
            if (Application.isPlaying)
            {
                ProceduralAudioBank.Instance?.PlayClick();
                EconomyDomain.Instance?.RaiseToast(
                    on ? "Canopy & Shelf Lights ON" : "Canopy & Shelf Lights OFF",
                    GamePalette.UiBrass);
            }
            OnLightsToggled?.Invoke(on);
        }

        public void TogglePush(Transform pusher = null)
        {
            if (_pushCooldown > 0f) return;
            _pushCooldown = 0.25f;

            if (_pusher != null)
            {
                StopPush();
                return;
            }

            if (pusher == null && PlayerController.Instance != null)
                pusher = PlayerController.Instance.transform;
            if (pusher == null) return;

            _pusher = pusher;
            _lastPos = transform.position;
            if (PlayerController.Instance != null)
                PlayerController.Instance.IsPushingThela = true;
            if (Application.isPlaying)
            {
                ProceduralAudioBank.Instance?.PlayClick();
                EconomyDomain.Instance?.RaiseToast("Pushing Flagship Thela · [E] / [M] to Park", GamePalette.UiBrass);
            }
        }

        public void StopPush()
        {
            _pusher = null;
            if (PlayerController.Instance != null)
                PlayerController.Instance.IsPushingThela = false;
            if (Application.isPlaying)
            {
                ProceduralAudioBank.Instance?.PlayClick();
                EconomyDomain.Instance?.RaiseToast("Flagship Thela Parked", GamePalette.UiSage);
            }
        }

        public string GetSummaryStatus()
        {
            return $"{StoveTierCatalog.GetDisplayName(CurrentStoveTier)} · {GetOccupiedSlotCount()}/{ShelfSlots.Count} Shelves Filled";
        }

        private void ApplyLightsImmediate()
        {
            if (LightSwitchLever != null)
                LightSwitchLever.localEulerAngles = new Vector3(LightsOn ? -28f : 28f, 0f, 0f);

            for (int i = 0; i < RoofLights.Count; i++)
            {
                if (RoofLights[i] != null)
                    RoofLights[i].enabled = LightsOn;
            }

            for (int i = 0; i < BulbRenderers.Count; i++)
            {
                var r = BulbRenderers[i];
                if (r == null) continue;
                var mat = r.sharedMaterial;
                if (mat == null) continue;
                if (mat.HasProperty("_EmissionColor"))
                    mat.SetColor("_EmissionColor", LightsOn ? BulbOnEmission : BulbOffEmission);
            }
        }

        private void RefreshCosmeticAppeal()
        {
            if (EconomyDomain.Instance == null) return;
            float score = 40f + (int)CurrentStoveTier * 5f + GetOccupiedSlotCount() * 6f;
            EconomyDomain.Instance.SetCosmeticAppeal(score);
        }

        private void Update()
        {
            if (_pushCooldown > 0f) _pushCooldown -= Time.deltaTime;

            // Smooth dual slatted cabinet door swing (~102 degrees outward around hinge Y)
            if (_doorRotCaptured)
            {
                float speed = Time.deltaTime * 6.5f;
                if (LeftDoorPivot != null)
                {
                    Quaternion targetL = _leftDoorBaseRot * Quaternion.Euler(0f, DoorsOpen ? 102f : 0f, 0f);
                    LeftDoorPivot.localRotation = Quaternion.Slerp(LeftDoorPivot.localRotation, targetL, speed);
                }
                if (RightDoorPivot != null)
                {
                    Quaternion targetR = _rightDoorBaseRot * Quaternion.Euler(0f, DoorsOpen ? -102f : 0f, 0f);
                    RightDoorPivot.localRotation = Quaternion.Slerp(RightDoorPivot.localRotation, targetR, speed);
                }
            }

            // Gentle dusk/day warm light intensity breathing
            if (LightsOn)
            {
                bool dusk = World.TimeCycleController.Instance != null
                    && (World.TimeCycleController.Instance.Hours >= 16.5f || World.TimeCycleController.Instance.IsNight);
                float baseIntensity = dusk ? 1.45f : 0.65f;
                for (int i = 0; i < RoofLights.Count; i++)
                {
                    if (RoofLights[i] != null)
                        RoofLights[i].intensity = baseIntensity * (0.96f + Mathf.Sin(Time.time * 3.5f + i * 1.1f) * 0.04f);
                }
            }

            // Self-contained smooth pushing + wheel rotation
            if (_pusher != null)
            {
                var kb = Keyboard.current;
                if (kb != null && _pushCooldown <= 0f && (kb.eKey.wasPressedThisFrame || kb.mKey.wasPressedThisFrame))
                {
                    StopPush();
                    return;
                }

                Vector3 targetPos = _pusher.position + _pusher.forward * 1.85f;
                targetPos.y = transform.position.y;
                targetPos.x = Mathf.Clamp(targetPos.x, -42f, 42f);
                targetPos.z = Mathf.Clamp(targetPos.z, -42f, 42f);

                transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * 5.2f);
                Quaternion targetRot = Quaternion.LookRotation(_pusher.forward, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 5.2f);

                float dist = Vector3.Distance(transform.position, _lastPos);
                if (dist > 0.002f && WheelRadius > 0.01f)
                {
                    float spin = (dist / (2f * Mathf.PI * WheelRadius)) * 360f;
                    for (int i = 0; i < Wheels.Count; i++)
                    {
                        if (Wheels[i] != null)
                            Wheels[i].Rotate(Vector3.forward, spin, Space.Self);
                    }
                }
                _lastPos = transform.position;
            }
        }
    }
}
