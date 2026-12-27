using UnityEngine;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Any object the player can pick up in Left OR Right hand, place anywhere with ghost preview,
    /// toss with G, or stack (empty cups up to 6 per hand!).
    /// Phase 2: tracks per-utensil cleanliness (0..1) so Gamcha can scrub tea residue off any utensil,
    /// plus ergonomic held poses for Gamcha, Channi, and Gas Lighter.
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

        public Vector3 HeldLocalPos = new Vector3(0.28f, -0.22f, 0.50f);
        public Vector3 HeldLocalRot = new Vector3(4f, -12f, 0f);

        [Header("Phase 2 Cleanliness")]
        [Range(0f, 1f)]
        public float Cleanliness01 = 1f;
        public bool HasResidue => Cleanliness01 < 0.99f;

        [Header("Uniform Held Visual Scale")]
        [Tooltip("Clamps largest held dimension to this size (meters) so big appliances/pots never block the screen. 0 = disabled.")]
        public float MaxHeldDimensionMeters = 0.26f;
        private Vector3 _preGrabLocalScale = Vector3.one;
        private bool _hasCapturedPreGrabScale;
        public Vector3 PreGrabLocalScale => _hasCapturedPreGrabScale ? _preGrabLocalScale : transform.localScale;

        public Transform HomeAnchor;
        public Vector3 HomeLocalPos;
        public Vector3 HomeLocalRot;
        public bool IsHeld { get; private set; }
        public int HeldHandIndex { get; private set; } = -1; // 0 = Right, 1 = Left

        protected Rigidbody _rb;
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
                if (HasResidue)
                    return $"{DisplayName} (Stained {Mathf.RoundToInt(Cleanliness01 * 100f)}%)";
                return DisplayName;
            }
        }

        public virtual string PromptAction
        {
            get
            {
                if (IsBlockedByActiveFlame())
                    return "Turn OFF Gas Burner First!";
                return PlaceableOnFloor ? "[E] Pick Up  ·  [Q] Place" : "[E] Grab";
            }
        }

        public bool IsBlockedByActiveFlame()
        {
            // Never block lifting cookware (e.g. ChaiPatila) off a burning stove
            if (GetComponent<ChaiPatila>() != null) return false;

            var knobs = GetComponentsInChildren<GasKnob>(true);
            for (int i = 0; i < knobs.Length; i++)
                if (knobs[i] != null && knobs[i].IsGasOn) return true;

            var burners = GetComponentsInChildren<ChaiThela.Systemic.ModularGasBurner>(true);
            for (int i = 0; i < burners.Length; i++)
                if (burners[i] != null && burners[i].GasState == ChaiThela.Systemic.BurnerGasState.Lit) return true;

            var multi = GetComponent<ChaiThela.Advanced.MultiBurnerStove>();
            if (multi != null)
            {
                for (int i = 0; i < multi.BurnerCount; i++)
                {
                    var bs = multi.GetBurner(i);
                    if (bs != null && bs.IsOn) return true;
                }
            }
            return false;
        }

        public virtual void ApplyResidue(float amount01)
        {
            if (amount01 <= 0f) return;
            Cleanliness01 = Mathf.Clamp01(Cleanliness01 - amount01);
        }

        public virtual void RestoreCleanliness()
        {
            Cleanliness01 = 1f;
        }

        protected virtual void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _colliders = GetComponentsInChildren<Collider>(true);
            _originalParent = transform.parent;
            _preGrabLocalScale = transform.localScale;
            _hasCapturedPreGrabScale = true;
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
            if (IsBlockedByActiveFlame())
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast("Turn off the gas burner before picking up the stove!", Core.GamePalette.UiVermilion);
                return;
            }
            interactor.Grab(this);
        }

        public virtual void OnSecondaryInteract(PlayerInteractor interactor) { }

        public virtual void OnGrabbed(Transform holdPoint, int handIndex)
        {
            var seat = GetComponent<SeatSpot>();
            if (seat != null && seat.Occupant != null)
                seat.ForceEvictOccupant(holdPoint != null ? holdPoint.position : transform.position);

            if (!IsHeld)
            {
                _preGrabLocalScale = transform.localScale;
                _hasCapturedPreGrabScale = true;
            }

            float scaleNorm = ComputeHeldVisualScaleFactor();

            IsHeld = true;
            HeldHandIndex = handIndex;
            _originalParent = transform.parent;
            if (_rb != null)
            {
                if (!_rb.isKinematic)
                {
                    _rb.linearVelocity = Vector3.zero;
                    _rb.angularVelocity = Vector3.zero;
                }
                _rb.isKinematic = true;
                _rb.useGravity = false;
            }
            SetCollidersEnabled(false);
            transform.SetParent(holdPoint, false);

            Vector3 p = HeldLocalPos;
            Vector3 r = HeldLocalRot;
            if (Kind == ToolKind.Patila)
            {
                // Base pose for Right hand (handIndex == 1 mirroring below flips x & y cleanly -> wait, skip auto-flip for Patila!)
                p = new Vector3(0.26f, -0.22f, 0.52f);
                r = new Vector3(6f, -115f, 0f);
            }
            else if (Kind == ToolKind.Gamcha)
            {
                p = new Vector3(0.26f, -0.22f, 0.44f);
                r = new Vector3(18f, -24f, 10f);
            }
            else if (Kind == ToolKind.Channi)
            {
                p = new Vector3(0.26f, -0.20f, 0.50f);
                r = new Vector3(10f, -15f, 0f);
            }
            else if (Kind == ToolKind.Lighter)
            {
                p = new Vector3(0.25f, -0.20f, 0.46f);
                r = new Vector3(-6f, -10f, 0f);
            }

            // NEVER center held objects over the crosshair: strictly +X for Right Hand (0), -X for Left Hand (1)!
            float absX = Mathf.Max(0.24f, Mathf.Abs(p.x));
            if (handIndex == 1)
            {
                p.x = -absX;
                if (Kind == ToolKind.Patila)
                {
                    // Exact Left-hand patila grip: handle points back-LEFT (-65 deg) into player's left hand!
                    r.y = -65f;
                    r.z = -r.z;
                }
                else
                {
                    r.y = -r.y;
                    r.z = -r.z;
                }
            }
            else
            {
                p.x = absX;
            }

            if (scaleNorm < 0.85f)
            {
                p.y = Mathf.Min(p.y, -0.27f);
                p.z = Mathf.Max(p.z, 0.56f);
            }
            transform.localPosition = p;
            transform.localEulerAngles = r;
            transform.localScale = _preGrabLocalScale * scaleNorm;
            ProceduralAudioBank.Instance?.PlayClick();
        }

        public virtual void PlaceAt(Vector3 worldPos, Quaternion worldRot, Transform newParent, bool keepKinematic = true)
        {
            IsHeld = false;
            HeldHandIndex = -1;
            transform.SetParent(newParent, false);
            if (_hasCapturedPreGrabScale)
                transform.localScale = _preGrabLocalScale;
            transform.position = worldPos;
            transform.rotation = worldRot;
            gameObject.layer = 0; // Always keep placed items on Default raycastable layer
            SetCollidersEnabled(true);

            if (_rb != null)
            {
                if (keepKinematic && !_rb.isKinematic)
                {
                    _rb.linearVelocity = Vector3.zero;
                    _rb.angularVelocity = Vector3.zero;
                }
                _rb.isKinematic = keepKinematic;
                _rb.useGravity = !keepKinematic;
            }
        }

        public virtual void OnDropped(Vector3 worldPos, Quaternion worldRot, Vector3 throwVelocity)
        {
            IsHeld = false;
            HeldHandIndex = -1;
            transform.SetParent(null, false);
            if (_hasCapturedPreGrabScale)
                transform.localScale = _preGrabLocalScale;
            transform.position = worldPos;
            transform.rotation = worldRot;
            gameObject.layer = 0; // Always keep dropped items on Default raycastable layer
            SetCollidersEnabled(true);

            if (_rb != null)
            {
                bool isThrow = throwVelocity.sqrMagnitude > 0.10f;
                bool staticDrop = !isThrow && PlaceableOnFloor;
                if (staticDrop && !_rb.isKinematic)
                {
                    _rb.linearVelocity = Vector3.zero;
                    _rb.angularVelocity = Vector3.zero;
                }
                _rb.isKinematic = staticDrop;
                _rb.useGravity = !staticDrop;
                if (!_rb.isKinematic)
                {
                    _rb.linearVelocity = throwVelocity;
                    _rb.angularVelocity = Random.insideUnitSphere * 2.8f;
                }
            }
        }

        private float ComputeHeldVisualScaleFactor()
        {
            if (MaxHeldDimensionMeters <= 0.001f) return 1f;
            var rends = GetComponentsInChildren<Renderer>(false);
            if (rends.Length == 0) return 1f;
            bool has = false;
            Bounds b = default;
            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                if (r == null || r is ParticleSystemRenderer || r is LineRenderer) continue;
                var ownerGrab = r.GetComponentInParent<GrabbableItem>();
                if (ownerGrab != null && ownerGrab != this) continue;
                if (!has) { b = r.bounds; has = true; }
                else b.Encapsulate(r.bounds);
            }
            if (!has) return 1f;
            float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            float cap = Mathf.Min(MaxHeldDimensionMeters, 0.30f);
            if (maxDim <= cap) return 1f;
            return Mathf.Clamp(cap / maxDim, 0.14f, 1f);
        }

        public void SetCollidersEnabled(bool enabled)
        {
            var allCols = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < allCols.Length; i++)
            {
                var c = allCols[i];
                if (c == null) continue;
                c.enabled = enabled;
            }
        }
    
        protected virtual void LateUpdate()
        {
            // Anti-disappear safeguard: if a placed/tossed jug or tool ever clips below the street/world, return it to the thela counter!
            if (IsHeld) return;
            Vector3 p = transform.position;
            if (!float.IsFinite(p.x) || !float.IsFinite(p.y) || !float.IsFinite(p.z) || p.y < -0.6f)
            {
                Vector3 safePos = new Vector3(0f, 1.08f, 0f);
                if (ThelaController.Instance != null)
                    safePos = ThelaController.Instance.transform.TransformPoint(new Vector3(UnityEngine.Random.Range(-0.25f, 0.25f), 1.08f, UnityEngine.Random.Range(-0.15f, 0.15f)));
                transform.SetParent(null, true);
                transform.position = safePos;
                transform.rotation = Quaternion.identity;
                if (_rb != null)
                {
                    if (!_rb.isKinematic)
                    {
                        _rb.linearVelocity = Vector3.zero;
                        _rb.angularVelocity = Vector3.zero;
                    }
                    _rb.useGravity = true;
                }
                SetCollidersEnabled(true);
            }
        }
}
}
