using UnityEngine;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Any object the player can pick up in Left OR Right hand, place anywhere with ghost preview,
    /// toss with G, or stack (empty cups up to 6 per hand!).
    /// </summary>
    public class GrabbableItem : MonoBehaviour, IInteractable
    {
        public string DisplayName = "Item";
        public ToolKind Kind = ToolKind.None;
        public IngredientId LoadedSpice = IngredientId.ChaiPatti;
        public bool HasLoadedScoop = false;
        public bool PlaceableOnFloor = false;
        public bool IsStackableEmptyCup = false;
        public int StackCount = 1;
        public GameObject ScoopVisual;

        public Vector3 HeldLocalPos = new Vector3(0.32f, -0.25f, 0.52f);
        public Vector3 HeldLocalRot = new Vector3(0f, 15f, 0f);

        public Transform HomeAnchor;
        public Vector3 HomeLocalPos;
        public Vector3 HomeLocalRot;
        public bool IsHeld { get; private set; }
        public int HeldHandIndex { get; private set; } = -1; // 0 = Right, 1 = Left

        private Rigidbody _rb;
        private Collider[] _colliders;
        private Transform _originalParent;

        public virtual string PromptTitle
        {
            get
            {
                if (Kind == ToolKind.Spoon && HasLoadedScoop)
                    return $"{DisplayName} ({LoadedSpice})";
                if (Kind == ToolKind.RawSpice)
                    return $"Raw {LoadedSpice} (Crush in Mortar!)";
                if (Kind == ToolKind.CrushedSpice)
                    return $"Crushed {LoadedSpice} (Ready!)";
                if (IsStackableEmptyCup && StackCount > 1)
                    return $"{DisplayName} ×{StackCount}";
                return DisplayName;
            }
        }

        public virtual string PromptAction => PlaceableOnFloor ? "[E] Pick Up  ·  [Q] Place" : "[E] Grab";

        protected virtual void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _colliders = GetComponentsInChildren<Collider>(true);
            _originalParent = transform.parent;
            HomeLocalPos = transform.localPosition;
            HomeLocalRot = transform.localEulerAngles;
            RefreshScoopVisual();
        }

        public void SetHomeAnchor(Transform anchor)
        {
            HomeAnchor = anchor;
            transform.SetParent(anchor, true);
            HomeLocalPos = transform.localPosition;
            HomeLocalRot = transform.localEulerAngles;
        }

        public void RefreshScoopVisual()
        {
            if (ScoopVisual != null)
            {
                ScoopVisual.SetActive(HasLoadedScoop);
                if (HasLoadedScoop)
                {
                    var r = ScoopVisual.GetComponent<Renderer>();
                    if (r != null && r.material != null && r.material.HasProperty("_BaseColor"))
                        r.material.SetColor("_BaseColor", GetSpiceColor(LoadedSpice));
                }
            }
        }

        public static Color GetSpiceColor(IngredientId id)
        {
            return id switch
            {
                IngredientId.ChaiPatti => Core.GamePalette.ChaiPattiDark,
                IngredientId.Sugar => Core.GamePalette.SugarCream,
                IngredientId.Gud => Core.GamePalette.Saffron,
                IngredientId.Adrak => Core.GamePalette.AdrakTan,
                IngredientId.Elaichi => Core.GamePalette.ElaichiGreen,
                IngredientId.KaliMirch => Core.GamePalette.PepperDark,
                IngredientId.Milk => Core.GamePalette.ChaiMilk,
                _ => Core.GamePalette.ChaiWater
            };
        }

        public virtual bool CanInteract(PlayerInteractor interactor)
        {
            if (IsHeld) return false;
            return interactor.CanGrabItem(this);
        }

        public virtual void OnPrimaryInteract(PlayerInteractor interactor)
        {
            interactor.Grab(this);
        }

        public virtual void OnSecondaryInteract(PlayerInteractor interactor) { }

        public virtual void OnGrabbed(Transform holdPoint, int handIndex)
        {
            // If someone is sitting on this stool/chair, knock them off dramatically!
            var seat = GetComponent<SeatSpot>();
            if (seat != null && seat.Occupant != null)
                seat.ForceEvictOccupant(holdPoint != null ? holdPoint.position : transform.position);

            IsHeld = true;
            HeldHandIndex = handIndex;
            _originalParent = transform.parent;
            if (_rb != null)
            {
                _rb.isKinematic = true;
                _rb.useGravity = false;
            }
            SetCollidersEnabled(false);
            transform.SetParent(holdPoint, false);
            Vector3 p = HeldLocalPos;
            Vector3 r = HeldLocalRot;
            if (handIndex == 1) // Mirror cleanly for Left Hand!
            {
                p.x = -Mathf.Abs(p.x == 0f ? 0.28f : p.x);
                r.y = -r.y;
                r.z = -r.z;
            }
            transform.localPosition = p;
            transform.localEulerAngles = r;
            ProceduralAudioBank.Instance?.PlayClick();
        }

        public virtual void PlaceAt(Vector3 worldPos, Quaternion worldRot, Transform newParent, bool keepKinematic = true)
        {
            IsHeld = false;
            HeldHandIndex = -1;
            transform.SetParent(newParent, true);
            transform.position = worldPos;
            transform.rotation = worldRot;
            SetCollidersEnabled(true);

            if (_rb != null)
            {
                _rb.isKinematic = keepKinematic;
                _rb.useGravity = !keepKinematic;
            }
        }

        public virtual void OnDropped(Vector3 worldPos, Quaternion worldRot, Vector3 throwVelocity)
        {
            IsHeld = false;
            HeldHandIndex = -1;
            transform.SetParent(null, true);
            transform.position = worldPos;
            transform.rotation = worldRot;
            SetCollidersEnabled(true);

            if (_rb != null)
            {
                bool isThrow = throwVelocity.sqrMagnitude > 0.10f;
                bool staticDrop = !isThrow && PlaceableOnFloor;
                _rb.isKinematic = staticDrop;
                _rb.useGravity = !staticDrop;
                if (!_rb.isKinematic)
                {
                    _rb.linearVelocity = throwVelocity;
                    _rb.angularVelocity = Random.insideUnitSphere * 2.8f;
                }
            }
        }

        public void SetCollidersEnabled(bool enabled)
        {
            if (_colliders == null)
                _colliders = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < _colliders.Length; i++)
                if (_colliders[i] != null) _colliders[i].enabled = enabled;
        }
    }
}
