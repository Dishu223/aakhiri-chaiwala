using UnityEngine;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;

namespace ChaiThela.Systemic
{
    public enum EquipmentMotionKind { HingeY, HingeX, HingeZ, SlideZ, LiftAndTilt }

    /// <summary>
    /// Smooth animated interactable door/lid/flap/drawer leaf for Mini-Fridge, Cold-Drink Cooler,
    /// Glass Display Case, and hinged cabinets. Placed on the door collider so the appliance chassis
    /// stays hollow and interior shelves/items become reachable once opened!
    /// </summary>
    public class HingedApplianceDoor : MonoBehaviour, IInteractable
    {
        public string EquipmentLabel = "Fridge Door";
        public EquipmentMotionKind Motion = EquipmentMotionKind.HingeY;
        public Transform Pivot;
        public Vector3 ClosedLocalEuler;
        public Vector3 OpenLocalEuler = new Vector3(0f, -105f, 0f);
        public Vector3 ClosedLocalPos;
        public Vector3 OpenLocalPos;
        public float SmoothTime = 0.14f;
        public bool IsOpen;

        public UniversalContainer LinkedContainer;
        public Light InteriorLight;
        public Collider ProxyBlockerCollider;

        private Vector3 _curEuler, _eulerVel, _curPos, _posVel;
        private bool _bound;

        public string PromptTitle => $"{EquipmentLabel} ({(IsOpen ? "Open" : "Closed")})";
        public string PromptAction => IsOpen ? "[E] / [RMB] Close" : "[E] / [RMB] Open";

        private void Awake()
        {
            if (!_bound)
            {
                if (Pivot == null) Pivot = transform;
                ClosedLocalEuler = Pivot.localEulerAngles;
                ClosedLocalPos = Pivot.localPosition;
                _curEuler = ClosedLocalEuler;
                _curPos = ClosedLocalPos;
                _bound = true;
            }
        }

        public void Bind(
            UniversalContainer container,
            Transform pivot,
            Vector3 openEulerDelta,
            Vector3 openPosDelta = default,
            EquipmentMotionKind motion = EquipmentMotionKind.HingeY,
            string label = null)
        {
            LinkedContainer = container;
            Pivot = pivot != null ? pivot : transform;
            Motion = motion;
            if (!string.IsNullOrEmpty(label)) EquipmentLabel = label;

            ClosedLocalEuler = Pivot.localEulerAngles;
            OpenLocalEuler = ClosedLocalEuler + openEulerDelta;
            ClosedLocalPos = Pivot.localPosition;
            OpenLocalPos = ClosedLocalPos + openPosDelta;
            IsOpen = container != null && container.IsLidOpen;
            _curEuler = IsOpen ? OpenLocalEuler : ClosedLocalEuler;
            _curPos = IsOpen ? OpenLocalPos : ClosedLocalPos;
            _bound = true;
        }

        public bool CanInteract(PlayerInteractor interactor) => true;
        public void OnPrimaryInteract(PlayerInteractor interactor) => Toggle();
        public void OnSecondaryInteract(PlayerInteractor interactor) => Toggle();

        public void Toggle() => SetOpen(!IsOpen);

        public void SetOpen(bool open)
        {
            IsOpen = open;
            if (LinkedContainer != null)
                LinkedContainer.IsLidOpen = open;
            if (InteriorLight != null)
                InteriorLight.enabled = open;
            if (ProxyBlockerCollider != null)
                ProxyBlockerCollider.enabled = !open;

            ProceduralAudioBank.Instance?.PlayClick();
            EconomyDomain.Instance?.RaiseToast(open ? $"Opened {EquipmentLabel}" : $"Closed {EquipmentLabel}", GamePalette.UiParchment);
        }

        private void Update()
        {
            if (Pivot == null) return;
            Vector3 tgtE = IsOpen ? OpenLocalEuler : ClosedLocalEuler;
            _curEuler.x = Mathf.SmoothDampAngle(_curEuler.x, tgtE.x, ref _eulerVel.x, SmoothTime);
            _curEuler.y = Mathf.SmoothDampAngle(_curEuler.y, tgtE.y, ref _eulerVel.y, SmoothTime);
            _curEuler.z = Mathf.SmoothDampAngle(_curEuler.z, tgtE.z, ref _eulerVel.z, SmoothTime);
            Pivot.localEulerAngles = _curEuler;

            if (Motion == EquipmentMotionKind.SlideZ || Motion == EquipmentMotionKind.LiftAndTilt)
            {
                Vector3 tgtP = IsOpen ? OpenLocalPos : ClosedLocalPos;
                _curPos = Vector3.SmoothDamp(_curPos, tgtP, ref _posVel, SmoothTime);
                Pivot.localPosition = _curPos;
            }
        }
    }
}
