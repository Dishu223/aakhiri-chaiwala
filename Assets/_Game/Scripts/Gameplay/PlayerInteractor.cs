using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ChaiThela.Core;
using ChaiThela.Systemic;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Dual-hand first-person interaction controller:
    /// - ONLY [E] button for world interaction! (LMB stays strictly for Broom swing, Water spray & Timing bar!)
    /// - Real mesh placement hologram preview (NOT a cube!) with in-place rotation ([Z]/[X] or Ctrl+Scroll)
    ///   and live overlap check (green = clear, red = blocked — can NEVER place inside another item!)
    /// - [R] picks up whole cup stack; holding [R] opens the exact Stack Quantity Picker UI!
    /// - [Q] / [RMB] places held item at preview; [G] tosses; [M] pushes thela!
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
        private SnapShelfSlot _activeShelfSlot;

        // Hold [R] stack picker timer
        private float _rHoldTimer;
        private bool _rMenuOpened;

        // Broom swing animation
        private float _swingTimer;
        private Vector3 _swingBasePos;
        private Vector3 _swingBaseRot;
        private GrabbableItem _swingItem;

        private Collider _playerCol;
        private readonly RaycastHit[] _hitBuf = new RaycastHit[24];
        private readonly Collider[] _overlapBuf = new Collider[16];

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
            if (item != null)
            {
                var placeable = item.GetComponent<PlaceableItem>();
                if (placeable != null)
                {
                    if (placeable.CurrentShelfSlot != null) placeable.CurrentShelfSlot.ClearSlot();
                    if (placeable.CurrentFreeSurface != null) placeable.CurrentFreeSurface.RemoveItem(placeable);
                }
            }
            if (item == null) return;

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
                            // Keep leftover cups safely in the world stack instead of destroying them!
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

            if (!_hasValidPlacement)
            {
                EconomyDomain.Instance?.RaiseToast("Aim at the Thela deck, table, or floor to place!", GamePalette.UiParchmentDark);
                return;
            }
            if (_placementBlocked)
            {
                string blockMsg = (_lastPlaceSurface != null && _lastPlaceSurface.GetComponentInParent<AttachableShelf>() != null)
                    ? "Shelf full or wrong shelf type! (Cases need an empty Big Shelf)"
                    : "Blocked by another object! Move or rotate [Z/X].";
                EconomyDomain.Instance?.RaiseToast(blockMsg, GamePalette.UiVermilion);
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

            if (_activeShelfSlot != null)
            {
                var placeable = item.GetComponent<PlaceableItem>();
                var slot = _activeShelfSlot;
                _activeShelfSlot = null;
            ChaiThela.Effects.SnapGlowRingVFX.HideHoverRing();
                item.PlaceAt(slot.transform.position, slot.transform.rotation, slot.transform, true);
                if (placeable != null) slot.SnapItem(placeable);
                ProceduralAudioBank.Instance?.PlaySnapPlace(true);
                ChaiThela.Effects.ProceduralAnimDirector.PlaySquashStretch(item.transform, 0.22f, 0.26f);
                ChaiThela.Effects.SnapGlowRingVFX.HideHoverRing();
                ChaiThela.Effects.SnapGlowRingVFX.PlaySnapLockPulse(slot.transform.position, GamePalette.Marigold, slot.ExclusiveForDisplayCase ? 0.52f : 0.24f);
                ChaiThela.UI.GameJuiceFX.Instance?.BurstGoldAt(slot.transform.position + Vector3.up * 0.10f);
                EconomyDomain.Instance?.RaiseToast($"Snapped {item.DisplayName} -> {slot.SlotLabel}", GamePalette.UiSage);
                return;
            }

            if (newParent == null && _lastPlaceSurface != null)
            {
                var modThela = _lastPlaceSurface.GetComponentInParent<ThelaLoadAndWobbleController>();
                if (modThela != null) newParent = modThela.transform;
            }

            item.PlaceAt(_lastValidPlacePos, _lastValidPlaceRot, newParent, true);
            if (_lastPlaceSurface != null)
            {
                var freeSurf = _lastPlaceSurface.GetComponent<FreePlaceSurface>() ?? _lastPlaceSurface.GetComponentInParent<FreePlaceSurface>();
                var placeable = item.GetComponent<PlaceableItem>();
                if (freeSurf != null && placeable != null)
                    freeSurf.PlaceItem(placeable, _lastValidPlacePos, _lastValidPlaceRot);
            }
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
            var proj = item.gameObject.GetComponent<ThrownProjectile>() ?? item.gameObject.AddComponent<ThrownProjectile>();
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

            if (CurrentTarget != null)
            {
                SetPrompt(CurrentTarget.PromptTitle, CurrentTarget.PromptAction);
            }
            else if (ActiveHeld != null)
            {
                if (ActiveHeld.Kind == ToolKind.Broom)
                    SetPrompt(ActiveHeld.PromptTitle, "[LMB] Sweep / Swing  ·  [Q] Place  ·  [G] Toss");
                else if (ActiveHeld.Kind == ToolKind.WaterPipe)
                    SetPrompt(ActiveHeld.PromptTitle, "[Hold LMB] Spray Clean  ·  [Q] Place");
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
            if (kb.eKey.wasPressedThisFrame && _activeShelfSlot != null && ActiveHeld != null)
            {
                PlaceActiveAtPreview();
                return;
            }
            if (kb.eKey.wasPressedThisFrame && CurrentTarget != null)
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

            // [R] tap = take whole cup stack OR PICK UP PATILA! · Hold [R] = open exact quantity picker!
            CupStackDispenser disp = CurrentTarget as CupStackDispenser;
            CupItem worldCupStack = (disp == null && CurrentTarget is CupItem wc && !wc.IsFilled && wc.StackCount > 1) ? wc : null;
            ChaiPatila targetPatila = (disp == null && worldCupStack == null) ? (CurrentTarget as ChaiPatila) : null;

            if (targetPatila != null && kb.rKey.wasPressedThisFrame)
            {
                var pg = targetPatila.GetComponent<GrabbableItem>();
                if (pg != null && CanGrabItem(pg))
                    Grab(pg);
            }
            else if (disp == null && worldCupStack == null && CurrentTarget is Component targetComp && kb.rKey.wasPressedThisFrame)
            {
                // [R] picks up ANY existing station/prop (Dabba, Mortar, Stove, Soundbox, Bell, Case) to move onto shelves or new carts!
                var grabbableStation = targetComp.GetComponent<GrabbableItem>() ?? targetComp.GetComponentInParent<GrabbableItem>();
                if (grabbableStation != null && !grabbableStation.IsHeld && CanGrabItem(grabbableStation))
                    Grab(grabbableStation);
            }
            else if (disp != null || worldCupStack != null)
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
                            Grab(worldCupStack); // whole stack into hand!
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
                if (inter != null && inter.CanInteract(this) && _hitBuf[i].distance < bestDist)
                {
                    bestDist = _hitBuf[i].distance;
                    best = inter;
                    bestRoot = ((Component)inter).gameObject;
                }
            }

            if (best != null) return;

            hitCount = Physics.SphereCastNonAlloc(start, 0.08f, RayOrigin.forward, _hitBuf, range, ~0, QueryTriggerInteraction.Ignore);
            bestDist = float.MaxValue;
            for (int i = 0; i < hitCount; i++)
            {
                var col = _hitBuf[i].collider;
                if (ShouldIgnoreCollider(col)) continue;

                var inter = col.GetComponentInParent<IInteractable>();
                if (inter != null && inter.CanInteract(this) && _hitBuf[i].distance < bestDist)
                {
                    bestDist = _hitBuf[i].distance;
                    best = inter;
                    bestRoot = ((Component)inter).gameObject;
                }
            }
        }

        private bool ShouldIgnoreCollider(Collider col)
        {
            if (col == null || col == _playerCol || col.transform.IsChildOf(transform)) return true;
            var g = col.GetComponentInParent<GrabbableItem>();
            if (g != null && g.IsHeld) return true;
            return false;
        }

        private void ClearGhost()
        {
            _activeShelfSlot = null;
            ChaiThela.Effects.SnapGlowRingVFX.HideHoverRing();
            if (_ghostRoot != null) Destroy(_ghostRoot);
            _ghostRoot = null;
            _ghostSourceItem = null;
            _ghostRenderers.Clear();
        }

        private void EnsureGhostClonedFor(GrabbableItem item)
        {
            if (_ghostRoot != null && _ghostSourceItem == item) return;
            ClearGhost();
            _ghostSourceItem = item;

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
            var item = _hands[ActiveHand];
            if (item == null || item.Kind == ToolKind.RawSpice)
            {
                if (_ghostRoot != null) _ghostRoot.SetActive(false);
                _hasValidPlacement = false;
                _placementBlocked = false;
                return;
            }

            _activeShelfSlot = null;
            ChaiThela.Effects.SnapGlowRingVFX.HideHoverRing();
            var heldPlaceable = item.GetComponent<PlaceableItem>();
            if (heldPlaceable != null)
            {
                var bestSlot = SnapShelfSlot.FindBestForAim(new Ray(RayOrigin.position, RayOrigin.forward), heldPlaceable, 4.8f, 0.48f);
                if (bestSlot != null)
                {
                    EnsureGhostClonedFor(item);
                    _activeShelfSlot = bestSlot;
                    _activeSnapAnchor = null;
                    _lastPlaceSurface = bestSlot.transform;
                    _lastValidPlacePos = bestSlot.transform.position;
                    _lastValidPlaceRot = bestSlot.transform.rotation;
                    _ghostRoot.transform.position = _lastValidPlacePos;
                    _ghostRoot.transform.rotation = _lastValidPlaceRot;
                    _ghostRoot.SetActive(true);
                    _hasValidPlacement = true;
                    _placementBlocked = false;
                    SetGhostMaterial(_ghostMatValid);
                    ChaiThela.Effects.SnapGlowRingVFX.ShowHoverRing(bestSlot.transform.position, bestSlot.ExclusiveForDisplayCase ? 0.54f : 0.24f, GamePalette.Marigold);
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

            _lastPlaceSurface = validHit.collider.transform;
            _lastValidPlacePos = validHit.point + Vector3.up * (_ghostBottomOffset + 0.006f);
            _lastValidPlaceRot = Quaternion.Euler(0f, PlayerController.Instance.transform.eulerAngles.y + _placeYawOffset, 0f);
            _ghostRoot.transform.position = _lastValidPlacePos;
            _ghostRoot.transform.rotation = _lastValidPlaceRot;
            _ghostRoot.SetActive(true);
            _hasValidPlacement = true;

            Vector3 halfExt = GetItemHalfExtents(item) * 0.85f;
            Vector3 checkCenter = validHit.point + Vector3.up * (halfExt.y + 0.03f);
            int overlapCount = Physics.OverlapBoxNonAlloc(checkCenter, halfExt, _overlapBuf, _lastValidPlaceRot, ~0, QueryTriggerInteraction.Ignore);
            bool blocked = false;
            // Never allow free-stacking raw items on top of an AttachableShelf or an already-slotted shelf item!
            if (validHit.collider.GetComponentInParent<AttachableShelf>() != null)
            {
                blocked = true;
            }
            else
            {
                var hitPlaceable = validHit.collider.GetComponentInParent<PlaceableItem>();
                if (hitPlaceable != null && hitPlaceable.CurrentShelfSlot != null)
                    blocked = true;
            }
            for (int i = 0; i < overlapCount; i++)
            {
                var c = _overlapBuf[i];
                if (ShouldIgnoreCollider(c)) continue;
                if (c == validHit.collider) continue;
                if (c.gameObject.name.Contains("Floor") || c.gameObject.name.Contains("Ground") || c.gameObject.name.Contains("Sidewalk") || c.gameObject.name.Contains("SteelDeck")) continue;
                blocked = true;
                break;
            }
            _placementBlocked = blocked;
            SetGhostMaterial(blocked ? _ghostMatBlocked : _ghostMatValid);
        }

        private Vector3 GetItemHalfExtents(GrabbableItem item)
        {
            var bc = item.GetComponent<BoxCollider>();
            if (bc != null) return bc.size * 0.5f;
            return new Vector3(0.10f, 0.10f, 0.10f);
        }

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

        private void SetPrompt(string title, string action)
        {
            if (title == ActivePromptTitle && action == ActivePromptAction) return;
            ActivePromptTitle = title;
            ActivePromptAction = action;
            OnPromptChanged?.Invoke(title, action);
        }
    }
}
