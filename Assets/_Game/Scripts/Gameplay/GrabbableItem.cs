using UnityEngine;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Any object the player can pick up, carry, place cleanly, or toss in first person.
    /// Anchors nicely inside a moving thela when not held!
    /// </summary>
    public class GrabbableItem : MonoBehaviour, IInteractable
    {
        public string DisplayName = "Item";
        public ToolKind Kind = ToolKind.None;
        public IngredientId LoadedSpice = IngredientId.ChaiPatti;
        public bool HasLoadedScoop = false;
        public bool PlaceableOnFloor = false;

        public Vector3 HeldLocalPos = new Vector3(0.32f, -0.26f, 0.52f);
        public Vector3 HeldLocalRot = new Vector3(0f, 15f, 0f);

        public Transform HomeAnchor;
        public Vector3 HomeLocalPos;
        public Vector3 HomeLocalRot;
        public bool IsHeld { get; private set; }

        private Rigidbody _rb;
        private Collider[] _colliders;
        private Transform _originalParent;
        private Renderer[] _renderers;

        public virtual string PromptTitle => HasLoadedScoop ? $"{DisplayName} ({LoadedSpice})" : DisplayName;
        public virtual string PromptAction => PlaceableOnFloor ? "[E] Pick Up / Move" : "[E] Grab";

        protected virtual void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _colliders = GetComponentsInChildren<Collider>();
            _renderers = GetComponentsInChildren<Renderer>();
            _originalParent = transform.parent;
            HomeLocalPos = transform.localPosition;
            HomeLocalRot = transform.localEulerAngles;
        }

        public void SetHomeAnchor(Transform anchor)
        {
            HomeAnchor = anchor;
            transform.SetParent(anchor, true);
            HomeLocalPos = transform.localPosition;
            HomeLocalRot = transform.localEulerAngles;
        }

        public virtual bool CanInteract(PlayerInteractor interactor) => !IsHeld && interactor.HeldItem == null;

        public virtual void OnPrimaryInteract(PlayerInteractor interactor)
        {
            interactor.Grab(this);
        }

        public virtual void OnSecondaryInteract(PlayerInteractor interactor) { }

        public virtual void OnGrabbed(Transform holdPoint)
        {
            IsHeld = true;
            _originalParent = transform.parent;
            if (_rb != null)
            {
                _rb.isKinematic = true;
                _rb.useGravity = false;
            }
            SetCollidersEnabled(false);
            transform.SetParent(holdPoint, false);
            transform.localPosition = HeldLocalPos;
            transform.localEulerAngles = HeldLocalRot;
            ProceduralAudioBank.Instance?.PlayClick();
        }

        public virtual void OnDropped(Vector3 worldPos, Quaternion worldRot, Vector3 throwVelocity)
        {
            IsHeld = false;
            transform.SetParent(PlaceableOnFloor ? null : (HomeAnchor != null ? HomeAnchor : _originalParent), true);
            transform.position = worldPos;
            transform.rotation = worldRot;
            SetCollidersEnabled(true);

            if (_rb != null)
            {
                _rb.isKinematic = PlaceableOnFloor;
                _rb.useGravity = !PlaceableOnFloor;
                if (!_rb.isKinematic)
                {
                    _rb.linearVelocity = throwVelocity;
                    _rb.angularVelocity = Random.insideUnitSphere * 2.2f;
                }
            }
        }

        public void SnapHome()
        {
            if (HomeAnchor == null) return;
            IsHeld = false;
            SetCollidersEnabled(true);
            transform.SetParent(HomeAnchor, false);
            transform.localPosition = HomeLocalPos;
            transform.localEulerAngles = HomeLocalRot;
            if (_rb != null)
            {
                _rb.isKinematic = true;
                _rb.useGravity = false;
            }
        }

        public void SetCollidersEnabled(bool enabled)
        {
            if (_colliders == null) return;
            for (int i = 0; i < _colliders.Length; i++)
                if (_colliders[i] != null) _colliders[i].enabled = enabled;
        }
    }
}
