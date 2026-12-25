using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Dual-hand first-person interaction controller:
    /// - Smart close-range ray + SphereCast (never fails when nose-to-counter!)
    /// - Warm marigold AimHighlighter outline on targeted interactable
    /// - Left & Right hands ([1]/[2] or Scroll to switch active hand!)
    /// - Stack up to 6 empty cups per hand; strictly 1 filled cup per hand!
    /// - Free drop-anywhere placement with live preview ghost ([Q] / [RMB]) onto thela, trays, tables, or floor!
    /// - Broom/stick swing attack animation ([LMB]) with hit detection & NPC white flash + flee!
    /// - [M] quick Move-Thela toggle near cart!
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
        public GrabbableItem HeldItem => _hands[ActiveHand]; // backwards compat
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
        private GameObject _placementGhost;
        private Renderer _ghostRenderer;
        private Material _ghostMatValid;
        private Vector3 _lastValidPlacePos;
        private Quaternion _lastValidPlaceRot;
        private Transform _lastPlaceSurface;
        private bool _hasValidPlacement;

        private float _swingTimer;
        private Vector3 _swingBasePos;
        private Vector3 _swingBaseRot;
        private GrabbableItem _swingItem;

        private Collider _playerCol;
        private readonly RaycastHit[] _hitBuf = new RaycastHit[16];

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _playerCol = GetComponent<Collider>();
            CreateGhost();
        }

        private void CreateGhost()
        {
            _placementGhost = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _placementGhost.name = "PlacementGhost";
            Destroy(_placementGhost.GetComponent<Collider>());
            _ghostRenderer = _placementGhost.GetComponent<Renderer>();
            _ghostMatValid = GamePalette.MakeLitTransparent("Mat_PlacementGhost", new Color(0.28f, 0.85f, 0.48f, 0.45f));
            _ghostRenderer.sharedMaterial = _ghostMatValid;
            _placementGhost.SetActive(false);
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
            // Can stack empty cup onto matching empty cup in active or other hand!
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

            // Stack empty cups onto matching hand stack (up to 6!)
            if (item.IsStackableEmptyCup && item is CupItem incoming && !incoming.IsFilled)
            {
                for (int h = 0; h < 2; h++)
                {
                    if (_hands[h] is CupItem existing && !existing.IsFilled && existing.Type == incoming.Type && existing.StackCount < 6)
                    {
                        existing.AddToStack(1);
                        ProceduralAudioBank.Instance?.PlayClink();
                        Destroy(incoming.gameObject);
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
            item.OnGrabbed(HoldPoint != null ? HoldPoint : RayOrigin, slot);
            NotifyHands();
        }

        public void ConsumeActiveHeld()
        {
            var cur = _hands[ActiveHand];
            if (cur == null) return;
            _hands[ActiveHand] = null;
            NotifyHands();
            Destroy(cur.gameObject);
        }

        public void ConsumeHeldItem() => ConsumeActiveHeld();

        public GrabbableItem DetachActiveForPlacement()
        {
            var cur = _hands[ActiveHand];
            if (cur == null) return null;
            _hands[ActiveHand] = null;
            NotifyHands();
            return cur;
        }

        private void NotifyHands()
        {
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

            // If placing a cup stack onto a surface, pop 1 cup OR drop whole stack
            _hands[ActiveHand] = null;
            NotifyHands();

            // Parent to thela if placed on thela so pushing the cart carries it cleanly!
            Transform newParent = null;
            if (_lastPlaceSurface != null)
            {
                var thela = _lastPlaceSurface.GetComponentInParent<ThelaController>();
                if (thela != null) newParent = thela.transform;
            }

            item.PlaceAt(_lastValidPlacePos, _lastValidPlaceRot, newParent, true);
            ProceduralAudioBank.Instance?.PlayClick();
            EconomyDomain.Instance?.RaiseToast($"Placed {item.DisplayName}", GamePalette.UiSage);
        }

        public void ReleaseHeldThrow()
        {
            var item = _hands[ActiveHand];
            if (item == null) return;
            _hands[ActiveHand] = null;
            NotifyHands();

            Vector3 dropPos = RayOrigin.position + RayOrigin.forward * 0.9f;
            Vector3 vel = RayOrigin.forward * ThrowForce + Vector3.up * 1.35f;
            item.OnDropped(dropPos, Quaternion.Euler(0, RayOrigin.eulerAngles.y, 0), vel);
            ProceduralAudioBank.Instance?.PlayClick();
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
                _placementGhost.SetActive(false);
                return;
            }

            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null || mouse == null) return;

            // Update broom/stick swing animation
            UpdateSwingAnim();

            // Hand switching: [1], [2], or Scroll wheel
            if (kb.digit1Key.wasPressedThisFrame) { ActiveHand = 0; NotifyHands(); }
            else if (kb.digit2Key.wasPressedThisFrame) { ActiveHand = 1; NotifyHands(); }
            else if (Mathf.Abs(mouse.scroll.ReadValue().y) > 0.1f) { ActiveHand = 1 - ActiveHand; NotifyHands(); }

            // [M] quick Push/Park Thela convenience!
            if (kb.mKey.wasPressedThisFrame && ThelaController.Instance != null)
            {
                if (_pushedThela != null || Vector3.Distance(transform.position, ThelaController.Instance.transform.position) < 4.5f)
                    TogglePushThela(ThelaController.Instance);
            }

            // Active push-cart steering
            if (_pushedThela != null)
            {
                _pushedThela.DriveFromPlayer(PlayerController.Instance.transform);
                SetPrompt("Pushing Thela", "[E] or [M] Park Cart Here");
                AimHighlighter.Instance?.Clear();
                if (kb.eKey.wasPressedThisFrame || mouse.leftButton.wasPressedThisFrame)
                    TogglePushThela(_pushedThela);
                return;
            }

            // Smart close-range interaction detection (Ray + SphereCast fallback!)
            DetectInteractable(out IInteractable bestTarget, out GameObject bestRoot, out CustomerAgent hitCust);
            CurrentTarget = bestTarget;
            AimHighlighter.Instance?.SetHighlighted(bestRoot);
            UpdateAimedCustomer(hitCust);

            // Free placement preview for ANY held item!
            UpdatePlacementGhost();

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
                    SetPrompt(ActiveHeld.PromptTitle, "[Q] / [RMB] Place Here  ·  [G] Toss");
                else
                    SetPrompt(ActiveHeld.PromptTitle, "[1/2] Switch Hand  ·  [G] Toss");
            }
            else
            {
                SetPrompt("", "");
            }

            // Primary Interact ([E] or [LMB])
            if (kb.eKey.wasPressedThisFrame || mouse.leftButton.wasPressedThisFrame)
            {
                if (CurrentTarget != null)
                {
                    CurrentTarget.OnPrimaryInteract(this);
                }
                else if (ActiveHeld != null && ActiveHeld.Kind == ToolKind.Broom)
                {
                    PerformBroomSwing();
                }
            }

            // Water pipe continuous spray
            if (ActiveHeld != null && ActiveHeld.Kind == ToolKind.WaterPipe && mouse.leftButton.isPressed)
            {
                CleaningSystem.Instance?.SprayWater(RayOrigin.position, RayOrigin.forward);
            }

            // Free placement at preview ([Q], [RMB], or [F])
            if (kb.qKey.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || kb.fKey.wasPressedThisFrame)
            {
                if ((mouse.rightButton.wasPressedThisFrame || kb.fKey.wasPressedThisFrame) && CurrentTarget != null && (ActiveHeld == null || !ActiveHeld.PlaceableOnFloor))
                {
                    CurrentTarget.OnSecondaryInteract(this);
                }
                else if (ActiveHeld != null)
                {
                    PlaceActiveAtPreview();
                }
                else if (CurrentTarget != null)
                {
                    CurrentTarget.OnSecondaryInteract(this);
                }
            }

            // Physics Toss ([G])
            if (kb.gKey.wasPressedThisFrame && ActiveHeld != null)
            {
                ReleaseHeldThrow();
            }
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

            // Attack hit detection on any NPC or Customer within reach!
            int count = Physics.SphereCastNonAlloc(RayOrigin.position, 0.45f, RayOrigin.forward, _hitBuf, 3.0f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var h = _hitBuf[i];
                if (h.collider == _playerCol || h.collider.transform.IsChildOf(transform)) continue;
                var react = h.collider.GetComponentInParent<NpcHitReaction>();
                if (react != null)
                {
                    react.TakeHit(transform.position);
                    break;
                }
            }
        }

        private void UpdateSwingAnim()
        {
            if (_swingTimer <= 0f) return;
            _swingTimer -= Time.deltaTime;
            if (_swingItem == null || !_swingItem.IsHeld)
            {
                _swingTimer = 0f;
                return;
            }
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

            // Pull ray origin 0.25m back along camera forward so standing nose-to-counter NEVER starts inside a dabba collider!
            Vector3 start = RayOrigin.position - RayOrigin.forward * 0.22f;
            float range = InteractRange + 0.22f;

            // Pass 1: Crisp center ray preferring small/specific interactables over giant table bodies
            int hitCount = Physics.RaycastNonAlloc(start, RayOrigin.forward, _hitBuf, range, ~0, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            for (int i = 0; i < hitCount; i++)
            {
                var col = _hitBuf[i].collider;
                if (col == _playerCol || col.transform.IsChildOf(transform)) continue;

                var cust = col.GetComponentInParent<CustomerAgent>();
                if (cust != null && hitCustomer == null && cust.Order != null)
                    hitCustomer = cust;

                var inter = col.GetComponentInParent<IInteractable>();
                if (inter != null && inter.CanInteract(this))
                {
                    if (_hitBuf[i].distance < bestDist)
                    {
                        bestDist = _hitBuf[i].distance;
                        best = inter;
                        bestRoot = ((Component)inter).gameObject;
                    }
                }
            }

            if (best != null) return;

            // Pass 2: Generous SphereCast fallback so thin spoons, knobs, and dabbe feel effortless!
            hitCount = Physics.SphereCastNonAlloc(start, 0.08f, RayOrigin.forward, _hitBuf, range, ~0, QueryTriggerInteraction.Ignore);
            bestDist = float.MaxValue;
            for (int i = 0; i < hitCount; i++)
            {
                var col = _hitBuf[i].collider;
                if (col == _playerCol || col.transform.IsChildOf(transform)) continue;

                var inter = col.GetComponentInParent<IInteractable>();
                if (inter != null && inter.CanInteract(this) && _hitBuf[i].distance < bestDist)
                {
                    bestDist = _hitBuf[i].distance;
                    best = inter;
                    bestRoot = ((Component)inter).gameObject;
                }
            }
        }

        private void UpdatePlacementGhost()
        {
            var item = _hands[ActiveHand];
            if (item == null || item.Kind == ToolKind.RawSpice)
            {
                _placementGhost.SetActive(false);
                _hasValidPlacement = false;
                return;
            }

            int hits = Physics.RaycastNonAlloc(RayOrigin.position, RayOrigin.forward, _hitBuf, 4.8f, ~0, QueryTriggerInteraction.Ignore);
            float closest = float.MaxValue;
            bool found = false;
            RaycastHit validHit = default;

            for (int i = 0; i < hits; i++)
            {
                var h = _hitBuf[i];
                if (h.collider == _playerCol || h.collider.transform.IsChildOf(transform)) continue;
                if (h.normal.y < 0.72f) continue; // upward-facing surface only!
                if (h.distance < closest)
                {
                    closest = h.distance;
                    validHit = h;
                    found = true;
                }
            }

            if (found)
            {
                Vector3 ghostSize = item.Kind == ToolKind.Tray ? new Vector3(0.42f, 0.04f, 0.30f)
                                  : item.Kind == ToolKind.Cup ? new Vector3(0.09f, 0.10f, 0.09f)
                                  : item.Kind == ToolKind.Furniture ? (item.DisplayName.Contains("Table") ? new Vector3(0.76f, 0.56f, 0.76f) : new Vector3(0.36f, 0.43f, 0.36f))
                                  : new Vector3(0.18f, 0.18f, 0.18f);

                _lastPlaceSurface = validHit.collider.transform;
                _lastValidPlacePos = validHit.point;
                _lastValidPlaceRot = Quaternion.Euler(0f, PlayerController.Instance.transform.eulerAngles.y, 0f);
                _placementGhost.transform.position = _lastValidPlacePos + Vector3.up * (ghostSize.y * 0.5f);
                _placementGhost.transform.rotation = _lastValidPlaceRot;
                _placementGhost.transform.localScale = ghostSize;
                _placementGhost.SetActive(true);
                _hasValidPlacement = true;
            }
            else
            {
                _placementGhost.SetActive(false);
                _hasValidPlacement = false;
            }
        }

        private void UpdateAimedCustomer(CustomerAgent cust)
        {
            if (cust == AimedCustomer) return;
            AimedCustomer = cust;
            OnAimedCustomerChanged?.Invoke(cust);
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
