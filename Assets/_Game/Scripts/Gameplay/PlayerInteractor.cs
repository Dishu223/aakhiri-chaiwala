using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;
using ChaiThela.Sprint1;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Dual-hand first-person interaction controller:
    /// - ONLY [E] button for world interaction! (LMB stays strictly for Broom swing, Water spray & Timing bar!)
    /// - Real mesh placement hologram preview (NOT a cube!) with in-place rotation ([Z]/[X] or Ctrl+Scroll),
    ///   green snap-to-slot previews on Shelf/Plate/Fridge/Patila receivers, and free placement anywhere on flat tables/floors!
    /// - Invisible-object guard: never targets or grabs hidden/unrendered anchors or invisible colliders.
    /// - [R] picks up whole cup stack; holding [R] opens the exact Stack Quantity Picker UI!
    /// - [Q] / [F] places held item at preview; [G] tosses; [M] pushes thela!
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public static PlayerInteractor Instance { get; private set; }

        public Transform RayOrigin;
        public Transform HoldPoint;
        public float InteractRange = 3.5f;
        public float ThrowForce = 6.2f;

        public int ActiveHand { get; private set; } = 0; // 0 = Right, 1 = Left
        private readonly GrabbableItem[] _hands = new GrabbableItem[2];

        public GrabbableItem ActiveHeld => _hands[ActiveHand];
        public GrabbableItem HeldItem => _hands[ActiveHand];
        public GrabbableItem GetHand(int idx) => (idx >= 0 && idx < 2) ? _hands[idx] : null;

        public IInteractable CurrentTarget { get; private set; }
        public CustomerAgent AimedCustomer { get; private set; }
        public string ActivePromptTitle { get; private set; } = "";
        public string ActivePromptAction { get; private set; } = "";
        public bool IsUsingTimingNeedle { get; set; }

        public event Action<string, string> OnPromptChanged;
        public event Action<GrabbableItem> OnHeldChanged;
        public event Action OnHandsChanged;
        public event Action<CustomerAgent> OnAimedCustomerChanged;

        private ThelaController _pushedThela;

        // Real-mesh placement preview hologram!
        private GameObject _ghostRoot;
        private GrabbableItem _ghostSourceItem;
        private int _ghostSourceStackCount = -1;
        private readonly List<Renderer> _ghostRenderers = new List<Renderer>();
        private Material _ghostMatValid;
        private Material _ghostMatBlocked;
        private Vector3 _lastValidPlacePos;
        private Quaternion _lastValidPlaceRot;
        private Transform _lastPlaceSurface;
        private bool _hasValidPlacement;
        private bool _placementBlocked;
        private float _placeYawOffset;
        private float _ghostBottomOffset;
        private SnapAnchor _activeSnapAnchor;
        private IPlacementSnapPreview _activeSnapPreview;

        // Hold [R] stack picker timer
        private float _rHoldTimer;
        private float _channiRPressTime = -1f;
        private Transform _channiRTargetTf;
        private bool _rMenuOpened;

        // Broom swing animation
        private float _swingTimer;
        private Vector3 _swingBasePos;
        private Vector3 _swingBaseRot;
        private GrabbableItem _swingItem;

        private Collider _playerCol;
        private readonly RaycastHit[] _hitBuf = new RaycastHit[24];
        private readonly Collider[] _overlapBuf = new Collider[24];

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _playerCol = GetComponent<Collider>();
            _ghostMatValid = GamePalette.MakeLitTransparent("Mat_GhostValid", new Color(0.28f, 0.88f, 0.50f, 0.42f));
            _ghostMatBlocked = GamePalette.MakeLitTransparent("Mat_GhostBlocked", new Color(0.92f, 0.28f, 0.24f, 0.48f));
        }

        public int FindFreeHand()
        {
            if (_hands[ActiveHand] == null) return ActiveHand;
            int other = 1 - ActiveHand;
            if (_hands[other] == null) return other;
            return -1;
        }

        public bool CanGrabItem(GrabbableItem item)
        {
            if (item == null) return false;
            if (item.IsStackableEmptyCup && item is CupItem incoming && !incoming.IsFilled)
            {
                for (int h = 0; h < 2; h++)
                {
                    if (_hands[h] is CupItem existing && !existing.IsFilled && existing.Type == incoming.Type && existing.StackCount < 6)
                        return true;
                }
            }
            return FindFreeHand() != -1;
        }

        public void Grab(GrabbableItem item)
        {
            if (item == null) return;
            if (item.IsBlockedByActiveFlame())
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast("Turn off the gas burner before picking up the stove!", GamePalette.UiVermilion);
                return;
            }

            if (item.IsStackableEmptyCup && item is CupItem incoming && !incoming.IsFilled)
            {
                for (int h = 0; h < 2; h++)
                {
                    if (_hands[h] is CupItem existing && !existing.IsFilled && existing.Type == incoming.Type && existing.StackCount < 6)
                    {
                        int room = 6 - existing.StackCount;
                        int take = Mathf.Min(room, incoming.StackCount);
                        existing.AddToStack(take);
                        ProceduralAudioBank.Instance?.PlayClink();
                        if (take >= incoming.StackCount)
                        {
                            Destroy(incoming.gameObject);
                        }
                        else
                        {
                            var leftover = incoming.PopMultipleFromStack(take);
                            if (leftover != null && leftover != incoming)
                                Destroy(leftover.gameObject);
                        }
                        NotifyHands();
                        return;
                    }
                }
            }

            int slot = FindFreeHand();
            if (slot == -1)
            {
                EconomyDomain.Instance?.RaiseToast("Both hands full! Place an item [Q] or use Tray.", GamePalette.UiVermilion);
                return;
            }
            ActiveHand = slot;
            _hands[slot] = item;
            _placeYawOffset = 0f;
            item.OnGrabbed(HoldPoint != null ? HoldPoint : RayOrigin, slot);
            NotifyHands();
        }

        public void ConsumeActiveHeld()
        {
            var cur = _hands[ActiveHand];
            if (cur == null) return;
            _hands[ActiveHand] = null;
            ClearGhost();
            NotifyHands();
            Destroy(cur.gameObject);
        }

        public void ConsumeHeldItem() => ConsumeActiveHeld();

        public GrabbableItem DetachActiveForPlacement()
        {
            var cur = _hands[ActiveHand];
            if (cur == null) return null;
            _hands[ActiveHand] = null;
            ClearGhost();
            NotifyHands();
            return cur;
        }

        private void NotifyHands()
        {
            ClearGhost();
            OnHeldChanged?.Invoke(_hands[ActiveHand]);
            OnHandsChanged?.Invoke();
        }

        public void PlaceActiveAtPreview()
        {
            var item = _hands[ActiveHand];
            if (item == null) return;

            if (_activeSnapPreview != null && _activeSnapPreview.TryCommitSnapPlacement(item, this))
            {
                _activeSnapPreview = null;
                return;
            }

            if (!_hasValidPlacement)
            {
                EconomyDomain.Instance?.RaiseToast("Aim at the Thela deck, table, or floor to place!", GamePalette.UiParchmentDark);
                return;
            }
            if (_placementBlocked)
            {
                EconomyDomain.Instance?.RaiseToast("Blocked by another object! Move or rotate [Z/X].", GamePalette.UiVermilion);
                return;
            }

            _hands[ActiveHand] = null;
            ClearGhost();
            NotifyHands();

            Transform newParent = null;
            if (_lastPlaceSurface != null)
            {
                var thela = _lastPlaceSurface.GetComponentInParent<ThelaController>();
                if (thela != null) newParent = thela.transform;
                else
                {
                    var adv = _lastPlaceSurface.GetComponentInParent<ChaiThela.Advanced.AdvancedThelaController>();
                    if (adv != null) newParent = _activeSnapAnchor != null ? _activeSnapAnchor.transform : adv.transform;
                }
            }

            item.PlaceAt(_lastValidPlacePos, _lastValidPlaceRot, newParent, true);
            if (_activeSnapAnchor != null)
            {
                var burnerStove = _activeSnapAnchor.GetComponentInParent<ChaiThela.Advanced.MultiBurnerStove>();
                if (burnerStove != null)
                {
                    var patila = item.GetComponent<ChaiPatila>();
                    for (int i = 0; i < burnerStove.BurnerCount; i++)
                    {
                        var bs = burnerStove.GetBurner(i);
                        if (bs != null && bs.CookwareAnchor == _activeSnapAnchor.transform)
                        {
                            if (patila != null) patila.SetHeat(bs.IsOn);
                            break;
                        }
                    }
                }
            }
            ProceduralAudioBank.Instance?.PlayClick();
            EconomyDomain.Instance?.RaiseToast($"Placed {item.DisplayName}", GamePalette.UiSage);
        }

        public void ReleaseHeldThrow()
        {
            var item = _hands[ActiveHand];
            if (item == null) return;
            _hands[ActiveHand] = null;
            ClearGhost();
            NotifyHands();

            Vector3 dropPos = RayOrigin.position + RayOrigin.forward * 0.9f;
            Vector3 vel = RayOrigin.forward * ThrowForce + Vector3.up * 1.35f;
            item.OnDropped(dropPos, Quaternion.Euler(0, RayOrigin.eulerAngles.y, 0), vel);
            var proj = item.gameObject.GetComponent<ThrownProjectile>();
            if (proj == null) proj = item.gameObject.AddComponent<ThrownProjectile>();
            proj.ThrowOrigin = transform.position;
            ProceduralAudioBank.Instance?.PlayPop();
        }

        public void TogglePushThela(ThelaController thela)
        {
            if (thela == null) return;
            if (_pushedThela == thela)
            {
                _pushedThela = null;
                if (PlayerController.Instance != null) PlayerController.Instance.IsPushingThela = false;
                EconomyDomain.Instance?.RaiseToast("Thela parked!", GamePalette.UiBrass);
            }
            else
            {
                _pushedThela = thela;
                if (PlayerController.Instance != null) PlayerController.Instance.IsPushingThela = true;
                EconomyDomain.Instance?.RaiseToast("Pushing Thela · WASD to move · [E] / [M] to park", GamePalette.UiBrass);
            }
        }

        private void Update()
        {
            if (PlayerController.Instance == null || PlayerController.Instance.IsCursorFree || IsUsingTimingNeedle)
            {
                SetPrompt("", "");
                AimHighlighter.Instance?.Clear();
                UpdateAimedCustomer(null);
                if (_ghostRoot != null) _ghostRoot.SetActive(false);
                return;
            }

            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null || mouse == null) return;

            UpdateSwingAnim();

            // Hand switching: [1], [2], or Scroll (when Ctrl NOT held)
            bool ctrlHeld = kb.leftCtrlKey.isPressed;
            if (kb.digit1Key.wasPressedThisFrame) { ActiveHand = 0; NotifyHands(); }
            else if (kb.digit2Key.wasPressedThisFrame) { ActiveHand = 1; NotifyHands(); }
            else if (!ctrlHeld && Mathf.Abs(mouse.scroll.ReadValue().y) > 0.1f) { ActiveHand = 1 - ActiveHand; NotifyHands(); }

            // In-place placement rotation ([Z] / [X] or Ctrl + Scroll!)
            if (ActiveHeld != null)
            {
                if (kb.zKey.isPressed) _placeYawOffset -= 95f * Time.deltaTime;
                if (kb.xKey.isPressed) _placeYawOffset += 95f * Time.deltaTime;
                if (ctrlHeld && Mathf.Abs(mouse.scroll.ReadValue().y) > 0.1f)
                    _placeYawOffset += Mathf.Sign(mouse.scroll.ReadValue().y) * 15f;
            }

            // [M] quick Push/Park ANY nearby Thela (Starter OR Advanced Flagship!)
            if (kb.mKey.wasPressedThisFrame)
            {
                var adv = FindAnyObjectByType<ChaiThela.Advanced.AdvancedThelaController>();
                if (adv != null && adv.IsBeingPushed)
                {
                    adv.StopPush();
                }
                else if (_pushedThela != null)
                {
                    TogglePushThela(_pushedThela);
                }
                else
                {
                    float dStart = ThelaController.Instance != null ? Vector3.Distance(transform.position, ThelaController.Instance.transform.position) : 999f;
                    float dAdv = adv != null ? Vector3.Distance(transform.position, adv.transform.position) : 999f;
                    if (dAdv < dStart && dAdv < 5.8f)
                        adv.TogglePush(PlayerController.Instance.transform);
                    else if (dStart < 5.8f && ThelaController.Instance != null)
                        TogglePushThela(ThelaController.Instance);
                }
            }

            if (_pushedThela != null)
            {
                _pushedThela.DriveFromPlayer(PlayerController.Instance.transform);
                SetPrompt("Pushing Thela", "[E] or [M] Park Cart Here");
                AimHighlighter.Instance?.Clear();
                if (_ghostRoot != null) _ghostRoot.SetActive(false);
                if (kb.eKey.wasPressedThisFrame)
                    TogglePushThela(_pushedThela);
                return;
            }

            DetectInteractable(out IInteractable bestTarget, out GameObject bestRoot, out CustomerAgent hitCust);
            CurrentTarget = bestTarget;
            AimHighlighter.Instance?.SetHighlighted(bestRoot);
            UpdateAimedCustomer(hitCust);

            UpdateRealMeshGhost();

            // Phase 2 Dual-Hand Helpers
            GamchhaCloth heldGamcha = FindHeldComponent<GamchhaCloth>(out int gamchaHand);
            GrabbableItem gamchaOther = heldGamcha != null ? GetHand(1 - gamchaHand) : null;
            ChanniStrainer heldChanni = FindHeldComponent<ChanniStrainer>(out int channiHand);
            ChaiPatila heldPatila = FindHeldComponent<ChaiPatila>(out int patilaHand);
            bool hasDualChanniPatila = heldChanni != null && heldPatila != null && channiHand != patilaHand;
            LiquidJugVisual heldJug = FindHeldComponent<LiquidJugVisual>(out int jugHand);
            bool hasDualChanniJug = heldChanni != null && heldJug != null && channiHand != jugHand;
            CupItem aimedEmptyCup = FindBestChanniCupTarget(out Transform aimedVesselTf, allowProximity: heldChanni != null);

            // Strict crosshair-only parked Channi detection: NEVER hijack prompts from across the cart!
            ChanniStrainer aimedParkedChanni = (CurrentTarget is ChanniStrainer pc && pc.IsParkedOnCup)
                ? pc
                : (CurrentTarget is CupItem ccParked
                    ? ChanniStrainer.FindParkedOnTarget(ccParked.transform)
                    : (CurrentTarget is CupStackDispenser sdParked
                        ? ChanniStrainer.FindParkedOnTarget(sdParked.transform)
                        : null));

            if (heldChanni != null && (aimedVesselTf != null || heldChanni.IsHoveringOverCup))
            {
                string cupName = aimedEmptyCup != null ? aimedEmptyCup.DisplayName
                    : (heldChanni.HoveredCup != null ? heldChanni.HoveredCup.DisplayName
                    : (aimedVesselTf != null ? aimedVesselTf.name.Replace("Prop_", "").Replace("_", " ") : "Cup"));
                if (heldChanni.IsHoveringOverCup)
                {
                    string actionHint = hasDualChanniPatila
                        ? "[LMB] Pour Chai Through Channi (Filtered +₹3)  ·  Release [R]"
                        : (hasDualChanniJug
                            ? $"[LMB] Pour {heldJug.Ingredient} Through Channi  ·  Release [R]"
                            : "Hold Patila or Jug in other hand to pour  ·  Release [R]");
                    SetPrompt($"Channi Snapped -> {cupName}", actionHint);
                }
                else
                {
                    SetPrompt($"Channi Ready -> {cupName}", "Tap [R] Snap & Leave  ·  Hold [R] Hover");
                }
            }
            else if (heldChanni == null && aimedParkedChanni != null)
            {
                string cupName = aimedEmptyCup != null ? aimedEmptyCup.DisplayName
                    : (aimedParkedChanni.ParkedTarget != null ? aimedParkedChanni.ParkedTarget.name.Replace("Prop_", "").Replace("_", " ") : "Cup");
                bool canPour = heldPatila != null || heldJug != null || (ActiveHeld is CupItem activeCup && activeCup.IsFilled);
                string actionHint = canPour
                    ? "[LMB] Pour Liquid Through  ·  [R] / [E] Take Channi Back"
                    : "[E] / [R] Take Channi Back";
                SetPrompt($"Channi on {cupName}", actionHint);
            }
            else if (heldGamcha != null && gamchaOther != null)
            {
                SetPrompt($"Gamchha + {gamchaOther.DisplayName}", "[R] / [LMB] Scrub Clean (100%)");
            }
            else if (CurrentTarget != null)
            {
                SetPrompt(CurrentTarget.PromptTitle, CurrentTarget.PromptAction);
            }
            else if (ActiveHeld != null)
            {
                if (ActiveHeld.Kind == ToolKind.Broom)
                    SetPrompt(ActiveHeld.PromptTitle, "[LMB] Sweep / Swing  ·  [Q] Place  ·  [G] Toss");
                else if (ActiveHeld.Kind == ToolKind.WaterPipe)
                    SetPrompt(ActiveHeld.PromptTitle, "[Hold LMB] Spray Clean  ·  [Q] Place");
                else if (ActiveHeld.Kind == ToolKind.Gamcha)
                    SetPrompt(ActiveHeld.PromptTitle, "[R] / [LMB] Wipe Counter or Utensil  ·  [Q] Place");
                else if (ActiveHeld.Kind == ToolKind.Channi)
                    SetPrompt(ActiveHeld.PromptTitle, "Hold [R] Snap Over Any Cup/Stack  ·  [LMB] Pour Liquid Through");
                else if (_hasValidPlacement)
                    SetPrompt(ActiveHeld.PromptTitle, _placementBlocked ? "BLOCKED · Rotate [Z/X] or Aim Elsewhere" : "[Q] Place Here  ·  [Z/X] Rotate  ·  [G] Toss");
                else
                    SetPrompt(ActiveHeld.PromptTitle, "[1/2] Switch Hand  ·  [G] Toss");
            }
            else
            {
                SetPrompt("", "");
            }

            // === ONLY [E] FOR INTERACTION! ===
            if (kb.eKey.wasPressedThisFrame)
            {
                if (heldChanni == null && aimedParkedChanni != null && aimedParkedChanni.IsParkedOnCup)
                {
                    if (ChaiThela.Sprint1.ChhotuHelperAI.IsAnyPourerBusyAtThela)
                    {
                        ProceduralAudioBank.Instance?.PlayBad();
                        EconomyDomain.Instance?.RaiseToast("Chhotu is brewing at the thela! Unassign Chhotu first to cook.", GamePalette.UiVermilion);
                    }
                    else if (CanGrabItem(aimedParkedChanni))
                    {
                        Grab(aimedParkedChanni);
                    }
                    else
                    {
                        ProceduralAudioBank.Instance?.PlayBad();
                        EconomyDomain.Instance?.RaiseToast("Free a hand first to take back the Channi!", GamePalette.UiVermilion);
                    }
                }
                else if (CurrentTarget != null)
                {
                    if (ChaiThela.Sprint1.ChhotuHelperAI.IsAnyPourerBusyAtThela && IsThelaCookingTarget(CurrentTarget))
                    {
                        ProceduralAudioBank.Instance?.PlayBad();
                        EconomyDomain.Instance?.RaiseToast("Chhotu is brewing at the thela! Unassign Chhotu first to cook.", GamePalette.UiVermilion);
                    }
                    else
                    {
                        CurrentTarget.OnPrimaryInteract(this);
                    }
                }
            }

            // === Phase 2 Channi [R]: HOLD [R] = Snap (returns to hand on release) · TAP [R] = Park & Unequip! ===
            bool consumedRForPhase2 = false;
            if (heldChanni != null)
            {
                if (kb.rKey.wasPressedThisFrame)
                {
                    _channiRPressTime = Time.time;
                    _channiRTargetTf = aimedVesselTf;
                    if (_channiRTargetTf != null)
                    {
                        CupItem snapCup = _channiRTargetTf.GetComponent<CupItem>();
                        if (snapCup != null) heldChanni.HoverOverCup(snapCup);
                        else heldChanni.HoverOverTransform(_channiRTargetTf);
                    }
                    else
                    {
                        EconomyDomain.Instance?.RaiseToast("Aim closer to a cup, glass, kulhad, or stack to snap Channi!", GamePalette.UiBrass);
                    }
                    consumedRForPhase2 = true;
                }
                else if (kb.rKey.isPressed && _channiRPressTime >= 0f)
                {
                    Transform snapTf = aimedVesselTf != null ? aimedVesselTf : _channiRTargetTf;
                    if (snapTf != null)
                    {
                        _channiRTargetTf = snapTf;
                        if (!heldChanni.IsHoveringTarget(snapTf))
                        {
                            CupItem snapCup = snapTf.GetComponent<CupItem>();
                            if (snapCup != null) heldChanni.HoverOverCup(snapCup);
                            else heldChanni.HoverOverTransform(snapTf);
                        }
                    }
                    consumedRForPhase2 = true;
                }
                else if (kb.rKey.wasReleasedThisFrame && _channiRPressTime >= 0f)
                {
                    float heldDur = Time.time - _channiRPressTime;
                    Transform parkTf = aimedVesselTf != null ? aimedVesselTf : _channiRTargetTf;
                    _channiRPressTime = -1f;
                    _channiRTargetTf = null;

                    if (heldDur < 0.35f && parkTf != null)
                    {
                        // TAP [R] -> Snap Channi flat onto cup/glass/stack AND unequip from hand!
                        heldChanni.ParkOnTarget(parkTf);
                        _hands[channiHand] = null;
                        NotifyHands();
                        EconomyDomain.Instance?.RaiseToast("Channi snapped on top! Hand freed — pour anything through it!", GamePalette.UiSage);
                    }
                    else
                    {
                        // HOLD [R] released -> immediately return Channi right back to hand!
                        heldChanni.ClearHover();
                    }
                    consumedRForPhase2 = true;
                }
                else if (!kb.rKey.isPressed && heldChanni.IsHoveringOverCup && !heldChanni.IsParkedOnCup)
                {
                    heldChanni.ClearHover();
                }
            }
            else
            {
                _channiRPressTime = -1f;
                _channiRTargetTf = null;
            }

            // === [T] Dump collected Channi tea leaves at nearby Dustbin ===
            if (kb.tKey.wasPressedThisFrame && heldChanni != null)
            {
                bool nearOrAimingBin = CurrentTarget is DustbinInteract;
                if (!nearOrAimingBin)
                {
#if UNITY_6000_4_OR_NEWER
                    var bins = FindObjectsByType<DustbinInteract>();
#else
                    var bins = FindObjectsByType<DustbinInteract>(FindObjectsSortMode.None);
#endif
                    for (int bi = 0; bi < bins.Length; bi++)
                    {
                        if (bins[bi] != null && Vector3.Distance(transform.position, bins[bi].transform.position) <= 2.6f)
                        {
                            nearOrAimingBin = true;
                            break;
                        }
                    }
                }
                if (nearOrAimingBin)
                {
                    heldChanni.CleanSludge();
                }
                else
                {
                    EconomyDomain.Instance?.RaiseToast("Move closer to the Dustbin beside the Thela and press [T]!", GamePalette.UiBrass);
                }
            }

            if (!consumedRForPhase2 && kb.rKey.wasPressedThisFrame)
            {
                ChanniStrainer parkedPick = aimedParkedChanni;
                if (heldChanni == null && parkedPick != null && parkedPick.IsParkedOnCup)
                {
                    if (CanGrabItem(parkedPick))
                    {
                        Grab(parkedPick);
                    }
                    else
                    {
                        ProceduralAudioBank.Instance?.PlayBad();
                        EconomyDomain.Instance?.RaiseToast("Free a hand first to take back the Channi!", GamePalette.UiVermilion);
                    }
                    consumedRForPhase2 = true;
                }
                else if (heldGamcha != null && gamchaOther != null)
                {
                    heldGamcha.TryCleanUtensil(gamchaOther);
                    consumedRForPhase2 = true;
                }
                else if (heldGamcha != null && heldGamcha.TryCleanAimedWorldTarget(this))
                {
                    consumedRForPhase2 = true;
                }
            }

            // === Universal [LMB] Pour: Patila / Milk Jug / Water Jug / Filled Cup -> ANY Cup/Glass/Kulhad! ===
            // Automatically routes through ANY Channi currently held-snapped OR parked on top of the target cup!
            if (mouse.leftButton.wasPressedThisFrame)
            {
                CupItem heldSourceCup = (ActiveHeld is CupItem hc && hc.IsFilled) ? hc : null;
                ChanniStrainer snappedOnTarget = (heldChanni != null && heldChanni.IsHoveringOverCup)
                    ? heldChanni
                    : ChanniStrainer.FindParkedOnTarget(aimedVesselTf);

                Transform pourTargetTf = snappedOnTarget != null
                    ? (snappedOnTarget.HoveredCup != null ? snappedOnTarget.HoveredCup.transform
                        : (snappedOnTarget.ParkedTarget != null ? snappedOnTarget.ParkedTarget : snappedOnTarget.HoveredTarget))
                    : aimedVesselTf;
                CupItem pourTargetCup = pourTargetTf != null ? pourTargetTf.GetComponent<CupItem>() : aimedEmptyCup;

                if (pourTargetTf != null)
                {
                    // 1. PATILA -> Cup/Glass (filtered if Channi is on top, unstrained warning otherwise!)
                    if (heldPatila != null && (heldChanni == null || snappedOnTarget != null || !kb.rKey.isPressed))
                    {
                        if (pourTargetCup != null && !pourTargetCup.IsFilled && heldPatila.IsBrewComplete && heldPatila.ServingsRemaining > 0)
                        {
                            if (snappedOnTarget != null)
                                heldPatila.PourThroughChanni(pourTargetCup, snappedOnTarget);
                            else
                                heldPatila.PourIntoCup(pourTargetCup);
                        }
                        else if (pourTargetCup == null && snappedOnTarget != null)
                        {
                            ProceduralAudioBank.Instance?.PlayBad();
                            EconomyDomain.Instance?.RaiseToast("Grab/place a single cup [E] to fill it with chai!", GamePalette.UiBrass);
                        }
                        else if (pourTargetCup != null && pourTargetCup.IsFilled && snappedOnTarget != null)
                        {
                            ProceduralAudioBank.Instance?.PlayBad();
                            EconomyDomain.Instance?.RaiseToast("Cup is already full!", GamePalette.UiBrass);
                        }
                        else if (snappedOnTarget != null && (!heldPatila.IsBrewComplete || heldPatila.ServingsRemaining <= 0))
                        {
                            ProceduralAudioBank.Instance?.PlayBad();
                            EconomyDomain.Instance?.RaiseToast(heldPatila.ServingsRemaining <= 0 ? "Patila is empty! Brew chai first." : "Finish brewing chai in Patila first!", GamePalette.UiVermilion);
                        }
                    }
                    // 2. MILK / WATER JUG -> Glass/Cup/Kulhad (passes right through Channi with zero residue!)
                    else if (heldJug != null)
                    {
                        if (pourTargetCup == null)
                        {
                            ProceduralAudioBank.Instance?.PlayBad();
                            EconomyDomain.Instance?.RaiseToast("Grab/place a single glass or cup [E] to pour into!", GamePalette.UiBrass);
                        }
                        else if (pourTargetCup.IsFilled)
                        {
                            ProceduralAudioBank.Instance?.PlayBad();
                            EconomyDomain.Instance?.RaiseToast("Cup is already full!", GamePalette.UiBrass);
                        }
                        else if (heldJug.TryPour(150f, 1000f, out float pouredMl))
                        {
                            Color streamCol = heldJug.Ingredient == IngredientId.Milk ? Effects.FluidPourStream.MilkColor : Effects.FluidPourStream.WaterColor;
                            if (snappedOnTarget != null)
                            {
                                Vector3 cPos = snappedOnTarget.transform.position;
                                Effects.FluidPourStream.PlayPour(heldJug.transform.position + Vector3.up * 0.14f, cPos + Vector3.up * 0.02f, streamCol, 0.55f);
                                Effects.FluidPourStream.PlayPour(cPos + Vector3.down * 0.02f, pourTargetTf.position + Vector3.up * 0.07f, streamCol, 0.55f);
                            }
                            else
                            {
                                Effects.FluidPourStream.PlayPour(heldJug.transform.position + Vector3.up * 0.14f, pourTargetTf.position + Vector3.up * 0.08f, streamCol, 0.55f);
                            }
                            if (pourTargetCup != null)
                                pourTargetCup.FillWithLiquid(heldJug.Ingredient, pouredMl);
                            ProceduralAudioBank.Instance?.PlayPour();
                            EconomyDomain.Instance?.RaiseToast(
                                snappedOnTarget != null
                                    ? $"Poured {heldJug.Ingredient} ({Mathf.RoundToInt(pouredMl)} ml) cleanly through Channi!"
                                    : $"Poured {heldJug.Ingredient} ({Mathf.RoundToInt(pouredMl)} ml) into {(pourTargetCup != null ? pourTargetCup.DisplayName : "cup")}!",
                                GamePalette.UiSage);
                        }
                    }
                    // 3. FILLED CUP / KULHAD / GLASS -> Empty Cup/Glass/Kulhad!
                    else if (heldSourceCup != null && pourTargetCup != null && pourTargetCup != heldSourceCup && !pourTargetCup.IsFilled)
                    {
                        Color streamCol = heldSourceCup.IsPlainLiquid
                            ? (heldSourceCup.LiquidIngredient == IngredientId.Milk ? Effects.FluidPourStream.MilkColor : Effects.FluidPourStream.WaterColor)
                            : Effects.FluidPourStream.ChaiColor;
                        if (heldSourceCup.TransferLiquidTo(pourTargetCup, snappedOnTarget))
                        {
                            if (snappedOnTarget != null)
                            {
                                Vector3 cPos = snappedOnTarget.transform.position;
                                Effects.FluidPourStream.PlayPour(heldSourceCup.transform.position + Vector3.up * 0.09f, cPos + Vector3.up * 0.02f, streamCol, 0.50f);
                                Effects.FluidPourStream.PlayPour(cPos + Vector3.down * 0.02f, pourTargetCup.transform.position + Vector3.up * 0.07f, streamCol, 0.50f);
                            }
                            else
                            {
                                Effects.FluidPourStream.PlayPour(heldSourceCup.transform.position + Vector3.up * 0.09f, pourTargetCup.transform.position + Vector3.up * 0.07f, streamCol, 0.50f);
                            }
                            ProceduralAudioBank.Instance?.PlayPour();
                            EconomyDomain.Instance?.RaiseToast("Poured liquid between cups!", GamePalette.UiSage);
                        }
                    }
                }
            }

            // [R] tap = take whole cup stack OR PICK UP PATILA! · Hold [R] = open exact quantity picker!
            CupStackDispenser disp = CurrentTarget as CupStackDispenser;
            CupItem worldCupStack = (disp == null && CurrentTarget is CupItem wc && !wc.IsFilled && wc.StackCount > 1) ? wc : null;
            ChaiPatila targetPatila = (disp == null && worldCupStack == null) ? (CurrentTarget as ChaiPatila) : null;

            if (!consumedRForPhase2 && targetPatila != null && kb.rKey.wasPressedThisFrame)
            {
                var pg = targetPatila.GetComponent<GrabbableItem>();
                if (pg != null && CanGrabItem(pg))
                    Grab(pg);
            }
            else if (!consumedRForPhase2 && (disp != null || worldCupStack != null))
            {
                if (kb.rKey.isPressed)
                {
                    _rHoldTimer += Time.deltaTime;
                    if (!_rMenuOpened && _rHoldTimer >= 0.36f)
                    {
                        _rMenuOpened = true;
                        if (disp != null) UI.PrototypeUIController.Instance?.OpenStackPicker(disp);
                        else UI.PrototypeUIController.Instance?.OpenWorldCupStackPicker(worldCupStack);
                    }
                }
                else if (kb.rKey.wasReleasedThisFrame)
                {
                    if (!_rMenuOpened)
                    {
                        if (disp != null)
                        {
                            int maxTake = disp.GetMaxTakeable(this);
                            if (maxTake > 0) disp.TakeAmount(this, maxTake);
                        }
                        else if (worldCupStack != null)
                        {
                            Grab(worldCupStack);
                        }
                    }
                    _rHoldTimer = 0f;
                    _rMenuOpened = false;
                }
            }
            else
            {
                _rHoldTimer = 0f;
                _rMenuOpened = false;
            }

            // Left-Click reserved strictly for TOOL ACTIONS (Broom swing & Water spray)!
            if (mouse.leftButton.wasPressedThisFrame && ActiveHeld != null && ActiveHeld.Kind == ToolKind.Broom)
            {
                PerformBroomSwing();
            }
            if (ActiveHeld != null && ActiveHeld.Kind == ToolKind.WaterPipe && mouse.leftButton.isPressed)
            {
                CleaningSystem.Instance?.SprayWater(RayOrigin.position, RayOrigin.forward);
                Effects.ProceduralAnimDirector.ApplyHoseRecoil(ActiveHeld.transform);
            }
            else if (CleaningSystem.Instance != null && CleaningSystem.Instance.WaterSprayFx != null && CleaningSystem.Instance.WaterSprayFx.isPlaying)
            {
                CleaningSystem.Instance.WaterSprayFx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            // Free placement at preview ([Q] or [F]) / Secondary take-cup ([RMB] on tray/patila)
            if (kb.qKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame)
            {
                if (ActiveHeld != null) PlaceActiveAtPreview();
                else if (CurrentTarget != null) CurrentTarget.OnSecondaryInteract(this);
            }
            else if (mouse.rightButton.wasPressedThisFrame && CurrentTarget != null)
            {
                CurrentTarget.OnSecondaryInteract(this);
            }

            if (kb.gKey.wasPressedThisFrame && ActiveHeld != null)
                ReleaseHeldThrow();
        }

        private void PerformBroomSwing()
        {
            CleaningSystem.Instance?.TrySweep(RayOrigin.position, RayOrigin.forward);
            ProceduralAudioBank.Instance?.PlaySweep();

            if (_swingTimer <= 0f && ActiveHeld != null)
            {
                _swingItem = ActiveHeld;
                _swingBasePos = _swingItem.transform.localPosition;
                _swingBaseRot = _swingItem.transform.localEulerAngles;
                _swingTimer = 0.28f;
            }

            int count = Physics.SphereCastNonAlloc(RayOrigin.position, 0.45f, RayOrigin.forward, _hitBuf, 3.0f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var h = _hitBuf[i];
                if (h.collider == _playerCol || h.collider.transform.IsChildOf(transform)) continue;
                var react = h.collider.GetComponentInParent<NpcHitReaction>();
                if (react != null) { react.TakeHit(transform.position); break; }
            }
        }

        private void UpdateSwingAnim()
        {
            if (_swingTimer <= 0f) return;
            _swingTimer -= Time.deltaTime;
            if (_swingItem == null || !_swingItem.IsHeld) { _swingTimer = 0f; return; }
            float t = 1f - Mathf.Clamp01(_swingTimer / 0.28f);
            float swing = Mathf.Sin(t * Mathf.PI);
            _swingItem.transform.localPosition = _swingBasePos + new Vector3(-swing * 0.28f, swing * 0.08f, swing * 0.18f);
            _swingItem.transform.localEulerAngles = _swingBaseRot + new Vector3(swing * 38f, -swing * 56f, swing * 22f);
            if (_swingTimer <= 0f)
            {
                _swingItem.transform.localPosition = _swingBasePos;
                _swingItem.transform.localEulerAngles = _swingBaseRot;
            }
        }

        private void DetectInteractable(out IInteractable best, out GameObject bestRoot, out CustomerAgent hitCustomer)
        {
            best = null;
            bestRoot = null;
            hitCustomer = null;

            Vector3 start = RayOrigin.position - RayOrigin.forward * 0.22f;
            float range = InteractRange + 0.22f;

            int hitCount = Physics.RaycastNonAlloc(start, RayOrigin.forward, _hitBuf, range, ~0, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            for (int i = 0; i < hitCount; i++)
            {
                var col = _hitBuf[i].collider;
                if (ShouldIgnoreCollider(col)) continue;

                var cust = col.GetComponentInParent<CustomerAgent>();
                if (cust != null && hitCustomer == null && cust.Order != null)
                    hitCustomer = cust;

                var inter = col.GetComponentInParent<IInteractable>();
                if (inter != null && IsInteractableVisibleAtHit(inter, _hitBuf[i].point) && inter.CanInteract(this) && _hitBuf[i].distance < bestDist)
                {
                    bestDist = _hitBuf[i].distance;
                    best = inter;
                    bestRoot = ((Component)inter).gameObject;
                }
            }

            // Strict crosshair-only selection: only if the primary ray didn't hit a Channi directly,
            // run a tight 0.065m SphereCast strictly for unheld ChanniStrainer so its thin mesh is always selectable.
            if (best == null || !(best is ChanniStrainer))
            {
                int scCount = Physics.SphereCastNonAlloc(start, 0.065f, RayOrigin.forward, _hitBuf, range, ~0, QueryTriggerInteraction.Ignore);
                float primaryBestDist = bestDist;
                float bestChDist = float.MaxValue;
                for (int i = 0; i < scCount; i++)
                {
                    float chDist = _hitBuf[i].distance;
                    if (chDist <= 0f) continue;
                    var col = _hitBuf[i].collider;
                    if (ShouldIgnoreCollider(col)) continue;
                    var ch = col.GetComponentInParent<ChanniStrainer>();
                    if (ch == null || !ch.CanInteract(this)) continue;
                    if (chDist < bestChDist && (best == null || chDist <= primaryBestDist + 0.08f))
                    {
                        bestChDist = chDist;
                        best = ch;
                        bestRoot = ch.gameObject;
                    }
                }
            }
        }

        /// <summary>
        /// Prevents invisible/unrendered ghost objects, orphan structural anchors (like StoveBayAnchor),
        /// AND detached/offset colliders (whose visible mesh sits > 1.25m away from the raycast hit)
        /// from ever being targeted or grabbed when aiming at empty space!
        /// </summary>
        private static bool IsInteractableVisibleAtHit(IInteractable inter, Vector3 hitPoint)
        {
            if (!(inter is Component comp) || comp == null) return false;
            if (inter is ChaiThela.Advanced.AdvancedStorageDoors) return true;
            if (inter is ChaiThela.Sprint1.ChanniStrainer) return true;
            string n = comp.gameObject.name;
            if (n.Contains("Anchor") && inter is GrabbableItem) return false;

            bool hasVisual = false;
            Bounds visualBounds = default;
            var renderers = comp.GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (r.transform.lossyScale.sqrMagnitude <= 1e-6f) continue;
                string rn = r.gameObject.name;
                if (rn.Contains("Highlight") || rn.Contains("Ghost")) continue;

                if (!hasVisual)
                {
                    visualBounds = r.bounds;
                    hasVisual = true;
                }
                else
                {
                    visualBounds.Encapsulate(r.bounds);
                }
            }

            if (!hasVisual) return false;

            Vector3 closestOnVisual = visualBounds.ClosestPoint(hitPoint);
            float distToVisual = Vector3.Distance(hitPoint, closestOnVisual);
            return distToVisual <= 0.35f;
        }

        private bool ShouldIgnoreCollider(Collider col)
        {
            if (col == null || col == _playerCol || col.transform.IsChildOf(transform)) return true;
            if (col.GetComponentInParent<PlayerController>() != null) return true;
            var g = col.GetComponentInParent<GrabbableItem>();
            if (g != null && g.IsHeld && (_hands[0] == g || _hands[1] == g)) return true;
            return false;
        }

        private void ClearGhost()
        {
            if (_ghostRoot != null) Destroy(_ghostRoot);
            _ghostRoot = null;
            _ghostSourceItem = null;
            _ghostSourceStackCount = -1;
            _ghostRenderers.Clear();
            _activeSnapPreview = null;
        }

        private void EnsureGhostClonedFor(GrabbableItem item)
        {
            if (_ghostRoot != null && _ghostSourceItem == item && _ghostSourceStackCount == item.StackCount) return;
            ClearGhost();
            _ghostSourceItem = item;
            _ghostSourceStackCount = item.StackCount;

            _ghostRoot = new GameObject("RealObjectPlacementGhost");
            var mfs = item.GetComponentsInChildren<MeshFilter>(false);
            float minY = 0f;
            bool hasMin = false;
            for (int i = 0; i < mfs.Length; i++)
            {
                var mf = mfs[i];
                if (mf.sharedMesh == null) continue;
                var srcMr = mf.GetComponent<MeshRenderer>();
                if (srcMr == null || !srcMr.enabled) continue;
                var part = new GameObject($"GP_{i}");
                part.transform.SetParent(_ghostRoot.transform, false);
                Vector3 localPos = item.transform.InverseTransformPoint(mf.transform.position);
                Quaternion localRot = Quaternion.Inverse(item.transform.rotation) * mf.transform.rotation;
                Vector3 ls = item.transform.lossyScale;
                Vector3 localScale = new Vector3(
                    ls.x != 0 ? mf.transform.lossyScale.x / ls.x : 1f,
                    ls.y != 0 ? mf.transform.lossyScale.y / ls.y : 1f,
                    ls.z != 0 ? mf.transform.lossyScale.z / ls.z : 1f);
                part.transform.localPosition = localPos;
                part.transform.localRotation = localRot;
                part.transform.localScale = localScale;
                var gmf = part.AddComponent<MeshFilter>();
                gmf.sharedMesh = mf.sharedMesh;
                var gmr = part.AddComponent<MeshRenderer>();
                int subCount = Mathf.Max(1, mf.sharedMesh.subMeshCount);
                var ghostMats = new Material[subCount];
                for (int s = 0; s < subCount; s++) ghostMats[s] = _ghostMatValid;
                gmr.sharedMaterials = ghostMats;
                gmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _ghostRenderers.Add(gmr);

                Bounds mb = mf.sharedMesh.bounds;
                Vector3 ext = Vector3.Scale(mb.extents, localScale);
                Vector3 center = localPos + localRot * Vector3.Scale(mb.center, localScale);
                float worldDownExtent =
                    Mathf.Abs((localRot * Vector3.right).y) * ext.x +
                    Mathf.Abs((localRot * Vector3.up).y) * ext.y +
                    Mathf.Abs((localRot * Vector3.forward).y) * ext.z;
                float bottomY = center.y - worldDownExtent;
                if (!hasMin || bottomY < minY) { minY = bottomY; hasMin = true; }
            }
            _ghostBottomOffset = hasMin ? Mathf.Max(0f, -minY) : 0f;
        }

        private void UpdateRealMeshGhost()
        {
            _activeSnapPreview = null;
            _activeSnapAnchor = null;

            var item = _hands[ActiveHand];
            var activeChanni = FindHeldComponent<ChanniStrainer>(out _);
            bool channiSnapping = activeChanni != null && (activeChanni.IsHoveringOverCup || (Keyboard.current != null && Keyboard.current.rKey.isPressed));
            if (item == null || item.Kind == ToolKind.RawSpice || channiSnapping)
            {
                if (_ghostRoot != null) _ghostRoot.SetActive(false);
                _hasValidPlacement = false;
                _placementBlocked = false;
                return;
            }

            // 1. Check if CurrentTarget (Shelf, Plate, Fridge, Patila Lid Receiver) offers an exact GREEN snap slot!
            if (CurrentTarget is Component targetComp && targetComp != null)
            {
                var snapPreview = targetComp.GetComponentInParent<IPlacementSnapPreview>();
                if (snapPreview != null && snapPreview.TryGetSnapPreviewPose(item, out Vector3 snapPos, out Quaternion snapRot))
                {
                    EnsureGhostClonedFor(item);
                    _activeSnapPreview = snapPreview;
                    _lastPlaceSurface = targetComp.transform;
                    _lastValidPlacePos = snapPos;
                    _lastValidPlaceRot = snapRot;
                    _ghostRoot.transform.position = snapPos;
                    _ghostRoot.transform.rotation = snapRot;
                    _ghostRoot.SetActive(true);
                    _hasValidPlacement = true;
                    _placementBlocked = false;
                    SetGhostMaterial(_ghostMatValid);
                    return;
                }
            }

            int hits = Physics.RaycastNonAlloc(RayOrigin.position, RayOrigin.forward, _hitBuf, 4.8f, ~0, QueryTriggerInteraction.Ignore);
            float closest = float.MaxValue;
            bool found = false;
            RaycastHit validHit = default;

            for (int i = 0; i < hits; i++)
            {
                var h = _hitBuf[i];
                if (ShouldIgnoreCollider(h.collider)) continue;
                if (h.normal.y < 0.72f) continue;
                if (h.distance < closest)
                {
                    closest = h.distance;
                    validHit = h;
                    found = true;
                }
            }

            if (!found)
            {
                if (_ghostRoot != null) _ghostRoot.SetActive(false);
                _hasValidPlacement = false;
                _placementBlocked = false;
                return;
            }

            var hitSnapPreview = validHit.collider.GetComponentInParent<IPlacementSnapPreview>();
            if (hitSnapPreview != null && hitSnapPreview.TryGetSnapPreviewPose(item, out Vector3 hitSnapPos, out Quaternion hitSnapRot))
            {
                EnsureGhostClonedFor(item);
                _activeSnapPreview = hitSnapPreview;
                _lastPlaceSurface = validHit.collider.transform;
                _lastValidPlacePos = hitSnapPos;
                _lastValidPlaceRot = hitSnapRot;
                _ghostRoot.transform.position = hitSnapPos;
                _ghostRoot.transform.rotation = hitSnapRot;
                _ghostRoot.SetActive(true);
                _hasValidPlacement = true;
                _placementBlocked = false;
                SetGhostMaterial(_ghostMatValid);
                return;
            }

            EnsureGhostClonedFor(item);
            _activeSnapAnchor = SnapAnchor.FindBest(validHit.point, item.Kind);
            if (_activeSnapAnchor != null)
            {
                _lastPlaceSurface = _activeSnapAnchor.transform;
                _lastValidPlacePos = _activeSnapAnchor.transform.position;
                _lastValidPlaceRot = _activeSnapAnchor.transform.rotation;
                _ghostRoot.transform.position = _lastValidPlacePos;
                _ghostRoot.transform.rotation = _lastValidPlaceRot;
                _ghostRoot.SetActive(true);
                _hasValidPlacement = true;
                _placementBlocked = false;
                SetGhostMaterial(_ghostMatValid);
                return;
            }

            // 2. Free placement anywhere on flat tables, counters, thela deck, or ground (NO slots!)
            _lastPlaceSurface = validHit.collider.transform;
            _lastValidPlacePos = validHit.point + Vector3.up * (_ghostBottomOffset + 0.004f);
            _lastValidPlaceRot = Quaternion.Euler(0f, PlayerController.Instance.transform.eulerAngles.y + _placeYawOffset, 0f);
            _ghostRoot.transform.position = _lastValidPlacePos;
            _ghostRoot.transform.rotation = _lastValidPlaceRot;
            _ghostRoot.SetActive(true);
            _hasValidPlacement = true;

            Vector3 rawHalf = GetItemHalfExtents(item);
            Vector3 halfExt = new Vector3(
                Mathf.Max(0.015f, rawHalf.x * 0.78f),
                Mathf.Max(0.012f, rawHalf.y * 0.80f),
                Mathf.Max(0.015f, rawHalf.z * 0.78f));
            Vector3 checkCenter = validHit.point + Vector3.up * (halfExt.y + 0.032f);

            int overlapCount = Physics.OverlapBoxNonAlloc(checkCenter, halfExt, _overlapBuf, _lastValidPlaceRot, ~0, QueryTriggerInteraction.Ignore);
            bool blocked = false;
            for (int i = 0; i < overlapCount; i++)
            {
                var c = _overlapBuf[i];
                if (ShouldIgnoreCollider(c)) continue;
                if (c == validHit.collider || c.isTrigger) continue;
                if (c.bounds.max.y <= validHit.point.y + 0.025f) continue;

                Vector3 cSize = c.bounds.size;
                if (cSize.x > 5.0f && cSize.z > 5.0f) continue;

                blocked = true;
                break;
            }
            _placementBlocked = blocked;
            SetGhostMaterial(blocked ? _ghostMatBlocked : _ghostMatValid);
        }

        private Vector3 GetItemHalfExtents(GrabbableItem item)
        {
            var bc = item.GetComponent<BoxCollider>();
            if (bc != null) return Vector3.Scale(bc.size * 0.5f, AbsVec(item.transform.lossyScale));

            var cap = item.GetComponent<CapsuleCollider>();
            if (cap != null)
            {
                Vector3 s = AbsVec(item.transform.lossyScale);
                float r = cap.radius * Mathf.Max(s.x, s.z);
                float h = Mathf.Max(r, (cap.height * 0.5f) * s.y);
                return new Vector3(r, h, r);
            }

            var sph = item.GetComponent<SphereCollider>();
            if (sph != null)
            {
                Vector3 s = AbsVec(item.transform.lossyScale);
                float r = sph.radius * Mathf.Max(s.x, Mathf.Max(s.y, s.z));
                return new Vector3(r, r, r);
            }

            if (item is CupItem) return new Vector3(0.034f, 0.045f, 0.034f);
            return new Vector3(0.06f, 0.05f, 0.06f);
        }

        private static Vector3 AbsVec(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        private void UpdateAimedCustomer(CustomerAgent cust)
        {
            if (cust == AimedCustomer) return;
            AimedCustomer = cust;
            OnAimedCustomerChanged?.Invoke(cust);
        }

        private void SetGhostMaterial(Material mat)
        {
            for (int i = 0; i < _ghostRenderers.Count; i++)
            {
                var r = _ghostRenderers[i];
                if (r == null) continue;
                int count = Mathf.Max(1, r.sharedMaterials.Length);
                var arr = new Material[count];
                for (int s = 0; s < count; s++) arr[s] = mat;
                r.sharedMaterials = arr;
            }
        }

        private static bool IsThelaCookingTarget(IInteractable target)
        {
            return target is IngredientDabba
                || target is ChaiPatila
                || target is GasKnob
                || target is CupStackDispenser
                || target is MortarPestle
                || target is ChaiThela.Sprint1.KetliThermos
                || target is ChaiThela.Sprint1.ChanniStrainer;
        }

        
        private CupItem FindBestChanniCupTarget(out Transform targetTf, bool allowProximity = false)
        {
            targetTf = null;
            if (CurrentTarget is ChanniStrainer parkedCh && parkedCh.IsParkedOnCup && parkedCh.ParkedTarget != null)
            {
                targetTf = parkedCh.ParkedTarget;
                return parkedCh.ParkedTarget.GetComponent<CupItem>();
            }
            if (CurrentTarget is CupItem cc)
            {
                targetTf = cc.transform;
                return cc;
            }
            if (CurrentTarget is CupStackDispenser disp)
            {
                targetTf = disp.transform;
                return null;
            }
            // Tight proximity snap ONLY when actively holding a Channi (never hijacks normal crosshair prompts!)
            if (allowProximity && RayOrigin != null)
            {
                Vector3 rayStart = RayOrigin.position - RayOrigin.forward * 0.10f;
                int rayCount = Physics.RaycastNonAlloc(rayStart, RayOrigin.forward, _hitBuf, InteractRange + 0.10f, ~0, QueryTriggerInteraction.Ignore);
                float closestHit = float.MaxValue;
                bool hasValidHit = false;
                Vector3 aimPoint = Vector3.zero;
                for (int i = 0; i < rayCount; i++)
                {
                    var h = _hitBuf[i];
                    if (ShouldIgnoreCollider(h.collider)) continue;
                    if (h.distance < closestHit)
                    {
                        closestHit = h.distance;
                        aimPoint = h.point;
                        hasValidHit = true;
                    }
                }
                if (!hasValidHit)
                {
                    int sphCount = Physics.SphereCastNonAlloc(rayStart, 0.08f, RayOrigin.forward, _hitBuf, InteractRange + 0.10f, ~0, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < sphCount; i++)
                    {
                        var h = _hitBuf[i];
                        if (ShouldIgnoreCollider(h.collider) || h.distance <= 0f) continue;
                        if (h.distance < closestHit)
                        {
                            closestHit = h.distance;
                            aimPoint = h.point;
                            hasValidHit = true;
                        }
                    }
                }
                if (hasValidHit)
                {
                    int overlapHits = Physics.OverlapSphereNonAlloc(aimPoint, 0.14f, _overlapBuf, ~0, QueryTriggerInteraction.Ignore);
                    float bestDist = float.MaxValue;
                    CupItem bestCup = null;
                    Transform bestTf = null;
                    for (int i = 0; i < overlapHits; i++)
                    {
                        var ch = _overlapBuf[i].GetComponentInParent<ChanniStrainer>();
                        if (ch != null && ch.IsParkedOnCup && ch.ParkedTarget != null)
                        {
                            float d = Vector3.Distance(aimPoint, ch.transform.position);
                            if (d < bestDist)
                            {
                                bestDist = d;
                                bestTf = ch.ParkedTarget;
                                bestCup = ch.ParkedTarget.GetComponent<CupItem>();
                            }
                            continue;
                        }
                        var c = _overlapBuf[i].GetComponentInParent<CupItem>();
                        if (c != null && !c.IsHeld)
                        {
                            float d = Vector3.Distance(aimPoint, c.transform.position);
                            if (d < bestDist) { bestDist = d; bestCup = c; bestTf = c.transform; }
                            continue;
                        }
                        var sd = _overlapBuf[i].GetComponentInParent<CupStackDispenser>();
                        if (sd != null)
                        {
                            float d = Vector3.Distance(aimPoint, sd.transform.position);
                            if (d < bestDist) { bestDist = d; bestCup = null; bestTf = sd.transform; }
                        }
                    }
                    if (bestTf != null)
                    {
                        targetTf = bestTf;
                        return bestCup;
                    }
                }
            }
            return null;
        }

        
        private void ReleaseHandKeepWorld(int handIndex, GrabbableItem item)
        {
            if (handIndex < 0 || handIndex >= _hands.Length) return;
            _hands[handIndex] = null;
            if (item != null)
                item.OnDropped(item.transform.position, item.transform.rotation, Vector3.zero);
            NotifyHands();
        }

        private T FindHeldComponent<T>(out int handIndex) where T : Component
        {
            handIndex = -1;
            for (int h = 0; h < 2; h++)
            {
                if (_hands[h] == null) continue;
                var comp = _hands[h].GetComponent<T>();
                if (comp != null)
                {
                    handIndex = h;
                    return comp;
                }
            }
            return null;
        }

        private void SetPrompt(string title, string action)
        {
            if (title == ActivePromptTitle && action == ActivePromptAction) return;
            ActivePromptTitle = title;
            ActivePromptAction = action;
            OnPromptChanged?.Invoke(title, action);
        }
    }
}
