using System;
using UnityEngine;
using UnityEngine.InputSystem;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    public class PlayerInteractor : MonoBehaviour
    {
        public static PlayerInteractor Instance { get; private set; }

        public Transform RayOrigin;
        public Transform HoldPoint;
        public float InteractRange = 3.2f;
        public float ThrowForce = 6.2f;

        public GrabbableItem HeldItem { get; private set; }
        public IInteractable CurrentTarget { get; private set; }
        public string ActivePromptTitle { get; private set; } = "";
        public string ActivePromptAction { get; private set; } = "";
        public bool IsUsingTimingNeedle { get; set; }

        public event Action<string, string> OnPromptChanged;
        public event Action<GrabbableItem> OnHeldChanged;

        private ThelaController _pushedThela;
        private GameObject _placementGhost;
        private MeshFilter _ghostFilter;
        private Renderer _ghostRenderer;
        private Material _ghostMatValid;
        private Vector3 _lastValidPlacePos;
        private Quaternion _lastValidPlaceRot;
        private bool _hasValidPlacement;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            CreateGhost();
        }

        private void CreateGhost()
        {
            _placementGhost = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _placementGhost.name = "PlacementGhost";
            Destroy(_placementGhost.GetComponent<Collider>());
            _ghostFilter = _placementGhost.GetComponent<MeshFilter>();
            _ghostRenderer = _placementGhost.GetComponent<Renderer>();
            _ghostMatValid = GamePalette.MakeLitTransparent("Mat_PlacementGhost", new Color(0.31f, 0.78f, 0.48f, 0.42f));
            _ghostRenderer.sharedMaterial = _ghostMatValid;
            _placementGhost.SetActive(false);
        }

        public void Grab(GrabbableItem item)
        {
            if (HeldItem != null || item == null) return;
            HeldItem = item;
            item.OnGrabbed(HoldPoint != null ? HoldPoint : RayOrigin);
            OnHeldChanged?.Invoke(HeldItem);
        }

        public void ConsumeHeldItem()
        {
            if (HeldItem == null) return;
            var old = HeldItem;
            HeldItem = null;
            OnHeldChanged?.Invoke(null);
            Destroy(old.gameObject);
        }

        public void ReleaseHeld(bool snapHomeIfTool, Vector3? throwVelocity = null)
        {
            if (HeldItem == null) return;
            var item = HeldItem;
            HeldItem = null;
            OnHeldChanged?.Invoke(null);

            if (snapHomeIfTool && item.HomeAnchor != null && !item.PlaceableOnFloor)
            {
                item.SnapHome();
                ProceduralAudioBank.Instance?.PlayClick();
                return;
            }

            Vector3 dropPos = RayOrigin.position + RayOrigin.forward * 1.15f;
            if (Physics.Raycast(RayOrigin.position, RayOrigin.forward, out RaycastHit hit, 1.8f, ~0, QueryTriggerInteraction.Ignore))
                dropPos = hit.point + hit.normal * 0.14f;

            item.OnDropped(dropPos, Quaternion.Euler(0, RayOrigin.eulerAngles.y, 0), throwVelocity ?? Vector3.zero);
        }

        public void TogglePushThela(ThelaController thela)
        {
            if (_pushedThela == thela)
            {
                _pushedThela = null;
                if (PlayerController.Instance != null) PlayerController.Instance.IsPushingThela = false;
                EconomyDomain.Instance?.RaiseToast("Thela parked.", GamePalette.UiBrass);
            }
            else
            {
                _pushedThela = thela;
                if (PlayerController.Instance != null) PlayerController.Instance.IsPushingThela = true;
                EconomyDomain.Instance?.RaiseToast("Pushing Thela · Walk with WASD · Press [E] to park", GamePalette.UiBrass);
            }
        }

        private void Update()
        {
            if (PlayerController.Instance == null || PlayerController.Instance.IsCursorFree || IsUsingTimingNeedle)
            {
                SetPrompt("", "");
                _placementGhost.SetActive(false);
                return;
            }

            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null || mouse == null) return;

            // Update pushed thela movement smoothly in front of player
            if (_pushedThela != null)
            {
                _pushedThela.DriveFromPlayer(PlayerController.Instance.transform);
                SetPrompt("Pushing Thela", "[E] Park Cart Here");
                if (kb.eKey.wasPressedThisFrame || mouse.leftButton.wasPressedThisFrame)
                    TogglePushThela(_pushedThela);
                return;
            }

            // Placement ghost for furniture (stools / tables)
            UpdateFurnitureGhost();

            // Raycast for interactables
            CurrentTarget = null;
            Ray ray = new Ray(RayOrigin.position, RayOrigin.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, InteractRange, ~0, QueryTriggerInteraction.Ignore))
            {
                var interactable = hit.collider.GetComponentInParent<IInteractable>();
                if (interactable != null && interactable.CanInteract(this))
                {
                    CurrentTarget = interactable;
                }
            }

            if (CurrentTarget != null)
            {
                SetPrompt(CurrentTarget.PromptTitle, CurrentTarget.PromptAction);
            }
            else if (HeldItem != null)
            {
                if (HeldItem.PlaceableOnFloor && _hasValidPlacement)
                    SetPrompt(HeldItem.PromptTitle, "[RMB] Place Here  ·  [Q] Toss");
                else if (HeldItem.Kind == ToolKind.Broom)
                    SetPrompt("Phool Jhaadu (Broom)", "[LMB] Sweep Litter  ·  [Q] Put Back");
                else if (HeldItem.Kind == ToolKind.WaterPipe)
                    SetPrompt("Water Pipe", "[Hold LMB] Spray Clean  ·  [Q] Put Back");
                else
                    SetPrompt(HeldItem.PromptTitle, "[Q] Put Back / Toss");
            }
            else
            {
                SetPrompt("", "");
            }

            // Primary interact (E or Left Click)
            if (kb.eKey.wasPressedThisFrame || mouse.leftButton.wasPressedThisFrame)
            {
                if (CurrentTarget != null)
                {
                    CurrentTarget.OnPrimaryInteract(this);
                }
                else if (HeldItem != null && HeldItem.Kind == ToolKind.Broom)
                {
                    CleaningSystem.Instance?.TrySweep(RayOrigin.position, RayOrigin.forward);
                }
                else if (HeldItem != null && HeldItem.Kind == ToolKind.Cup)
                {
                    // Quick check if looking near a floor/table to put cup down
                }
            }

            // Continuous spray for water pipe
            if (HeldItem != null && HeldItem.Kind == ToolKind.WaterPipe && mouse.leftButton.isPressed)
            {
                CleaningSystem.Instance?.SprayWater(RayOrigin.position, RayOrigin.forward);
            }

            // Secondary interact (Right Click or F) -> precise place for stools/tables/cups
            if (mouse.rightButton.wasPressedThisFrame || kb.fKey.wasPressedThisFrame)
            {
                if (HeldItem != null && HeldItem.PlaceableOnFloor && _hasValidPlacement)
                {
                    var item = HeldItem;
                    HeldItem = null;
                    OnHeldChanged?.Invoke(null);
                    item.OnDropped(_lastValidPlacePos, _lastValidPlaceRot, Vector3.zero);
                    ProceduralAudioBank.Instance?.PlayClick();
                    EconomyDomain.Instance?.RaiseToast($"Placed {item.DisplayName}", GamePalette.UiSage);
                }
                else if (CurrentTarget != null)
                {
                    CurrentTarget.OnSecondaryInteract(this);
                }
            }

            // Put back / toss (Q or G)
            if (kb.qKey.wasPressedThisFrame)
            {
                ReleaseHeld(true);
            }
            else if (kb.gKey.wasPressedThisFrame && HeldItem != null)
            {
                Vector3 vel = RayOrigin.forward * ThrowForce + Vector3.up * 1.4f;
                ReleaseHeld(false, vel);
                ProceduralAudioBank.Instance?.PlayClick();
            }
        }

        private void UpdateFurnitureGhost()
        {
            if (HeldItem == null || !HeldItem.PlaceableOnFloor)
            {
                _placementGhost.SetActive(false);
                _hasValidPlacement = false;
                return;
            }

            Ray ray = new Ray(RayOrigin.position, RayOrigin.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, 5.0f, ~0, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.85f)
            {
                _lastValidPlacePos = hit.point;
                _lastValidPlaceRot = Quaternion.Euler(0f, PlayerController.Instance.transform.eulerAngles.y, 0f);
                _placementGhost.transform.position = _lastValidPlacePos + Vector3.up * 0.22f;
                _placementGhost.transform.rotation = _lastValidPlaceRot;
                _placementGhost.transform.localScale = HeldItem.DisplayName.Contains("Table")
                    ? new Vector3(0.75f, 0.44f, 0.75f)
                    : new Vector3(0.36f, 0.42f, 0.36f);
                _placementGhost.SetActive(true);
                _hasValidPlacement = true;
            }
            else
            {
                _placementGhost.SetActive(false);
                _hasValidPlacement = false;
            }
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
