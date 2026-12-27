using System;
using UnityEngine;
using UnityEngine.InputSystem;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Audio;

namespace ChaiThela.Sprint1
{
    /// <summary>
    /// Phase 2 Channi Strainer: dual-hand tea straining over CupItem rims!
    /// - Hold Channi in one hand and ChaiPatila or Jug in the other.
    /// - Aim at a CupItem/Glass/Kulhad/Stack and Tap [R] to park it flat on top (frees hand),
    ///   or Hold [R] to hover temporarily (returns to hand on release).
    /// - Press/hold [LMB] to pour tea (filtered +₹3 bonus) or Milk/Water straight through it.
    /// - Press [E] or [R] on the parked Channi (or the cup beneath it) to take it right back!
    /// - Spent wet tea leaves + crushed spices accumulate as a growing 3D mound (accumulatedResidue 0..1).
    /// - Tap over DustbinInteract (or wipe with GamchhaCloth) to dump accumulated leaves cleanly!
    /// </summary>
    public class ChanniStrainer : GrabbableItem
    {
        public const int MaxSludge = 3;
        public const int StrainBonusINR = 3;

        [Header("Channi State")]
        [Range(0, MaxSludge)]
        public int SludgeLevel = 0;

        [Range(0f, 1f)]
        public float accumulatedResidue = 0f;

        [Header("Visuals")]
        public Renderer MeshSludgeRenderer;
        public Transform ResidueMoundTransform;

        public bool IsClogged => SludgeLevel >= MaxSludge || accumulatedResidue >= 0.99f;
        public new bool HasResidue => accumulatedResidue > 0.01f || SludgeLevel > 0;
        public CupItem HoveredCup { get; private set; }
        public Transform HoveredTarget { get; private set; }
        public bool IsHoveringOverCup => HoveredCup != null || HoveredTarget != null;
        public bool IsParkedOnCup { get; private set; }
        public Transform ParkedTarget { get; private set; }
        private static readonly System.Collections.Generic.List<ChanniStrainer> _allChannis = new System.Collections.Generic.List<ChanniStrainer>();

        /// <summary>Fired when tea is strained through Channi into a cup: (channi, cup, accumulatedResidue).</summary>
        public static event Action<ChanniStrainer, CupItem, float> OnTeaStrained;

        /// <summary>Fired when accumulated tea leaves are dumped/wiped from Channi.</summary>
        public static event Action<ChanniStrainer> OnChanniEmptied;

        private Transform _originalHoldParent;
        private Vector3 _savedHeldPos;
        private Vector3 _savedHeldRot;
        private bool _isSnappedVisual;
        private bool _isParkingNow;
        private bool _wasTossed;

        public override string PromptTitle
        {
            get
            {
                if (IsClogged) return $"{DisplayName} (CLOGGED {SludgeLevel}/{MaxSludge})";
                if (HasResidue) return $"{DisplayName} (Leaves {Mathf.RoundToInt(accumulatedResidue * 100f)}%)";
                return $"{DisplayName} (Clean)";
            }
        }

        public override string PromptAction
        {
            get
            {
                if (IsParkedOnCup) return "[E] / [R] Take Channi Back  ·  [LMB] Pour Liquid Through";
                if (IsClogged) return "[E] Grab  ·  Press [T] at Dustbin to Empty!";
                return "[E] Grab  ·  Tap [R] Snap  ·  [T] at Dustbin to Clean";
            }
        }

        protected override void Awake()
        {
            base.Awake();
            Kind = ToolKind.Channi;
            if (string.IsNullOrEmpty(DisplayName) || DisplayName == "Item")
                DisplayName = "Channi Strainer";
            if (!_allChannis.Contains(this)) _allChannis.Add(this);
            EnsureSolidGrabCollider();
            EnsureResidueMound();
            RefreshSludgeVisual();
        }

        private void Start()
        {
            EnsureSolidGrabCollider();
        }

        private void EnsureSolidGrabCollider()
        {
            // Keep root & all visual children on Default layer (never Ignore Raycast)
            gameObject.layer = 0;

            var box = GetComponent<BoxCollider>();
            if (box == null)
                box = gameObject.AddComponent<BoxCollider>();

            // Compute tight local-space bounds directly from MeshFilter.sharedMesh (zero rotation inflation!)
            var mfs = GetComponentsInChildren<MeshFilter>(false);
            bool hasBounds = false;
            Bounds localBounds = default;
            Matrix4x4 worldToRoot = transform.worldToLocalMatrix;
            for (int i = 0; i < mfs.Length; i++)
            {
                var mf = mfs[i];
                if (mf == null || mf.sharedMesh == null) continue;
                if (mf.gameObject.name == "TeaLeafResidueMound" || mf.gameObject.name == "_AimOutlineShell") continue;
                Bounds mb = mf.sharedMesh.bounds;
                Matrix4x4 mat = worldToRoot * mf.transform.localToWorldMatrix;
                for (int cx = -1; cx <= 1; cx += 2)
                for (int cy = -1; cy <= 1; cy += 2)
                for (int cz = -1; cz <= 1; cz += 2)
                {
                    Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3(cx, cy, cz));
                    Vector3 lp = mat.MultiplyPoint3x4(corner);
                    if (!hasBounds) { localBounds = new Bounds(lp, Vector3.zero); hasBounds = true; }
                    else localBounds.Encapsulate(lp);
                }
            }

            if (hasBounds)
            {
                box.center = localBounds.center;
                box.size = new Vector3(
                    Mathf.Max(localBounds.size.x, 0.16f),
                    Mathf.Max(localBounds.size.y, 0.08f),
                    Mathf.Max(localBounds.size.z, 0.28f));
            }
            else
            {
                box.center = new Vector3(0f, -0.01f, -0.05f);
                box.size = new Vector3(0.16f, 0.08f, 0.28f);
            }
            box.isTrigger = false;
            box.enabled = !IsHeld;

            // Ensure any extra colliders on non-mound children also stay raycastable when unheld
            var allCols = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < allCols.Length; i++)
            {
                var c = allCols[i];
                if (c == null || c.gameObject.name == "TeaLeafResidueMound") continue;
                c.gameObject.layer = 0;
                if (c == box) c.isTrigger = false;
                c.enabled = !IsHeld;
            }
            if (!IsHeld) Physics.SyncTransforms();
        }

        private void OnDestroy()
        {
            _allChannis.Remove(this);
        }

        public override bool CanInteract(PlayerInteractor interactor)
        {
            // Always allow targeting any unheld Channi on the cart/cup so pickup prompts & feedback never disappear.
            return !IsHeld;
        }

        /// <summary>Finds any Channi currently parked (tap-[R]) on top of the given cup/glass/stack.</summary>
        public static ChanniStrainer FindParkedOnTarget(Transform targetTf)
        {
            if (targetTf == null) return null;
            for (int i = 0; i < _allChannis.Count; i++)
            {
                var c = _allChannis[i];
                if (c != null && c.IsParkedOnCup && c.ParkedTarget == targetTf)
                    return c;
            }
            return null;
        }

        /// <summary>Finds the nearest parked Channi within maxDist meters of worldPos.</summary>
        public static ChanniStrainer FindNearestParked(Vector3 worldPos, float maxDist = 0.25f)
        {
            ChanniStrainer best = null;
            float bestDist = maxDist;
            for (int i = 0; i < _allChannis.Count; i++)
            {
                var c = _allChannis[i];
                if (c == null || !c.IsParkedOnCup || c.IsHeld) continue;
                float d = Vector3.Distance(worldPos, c.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = c;
                }
            }
            return best;
        }

        private void Update()
        {
            // Self-recover if a Channi somehow lost its hand reference while IsHeld stayed true
            if (IsHeld && PlayerInteractor.Instance != null)
            {
                var h0 = PlayerInteractor.Instance.GetHand(0);
                var h1 = PlayerInteractor.Instance.GetHand(1);
                if (h0 != this && h1 != this)
                {
                    PlaceAt(transform.position, transform.rotation, null, true);
                }
            }

            if (IsParkedOnCup)
            {
                GrabbableItem targetGrab = ParkedTarget != null ? ParkedTarget.GetComponent<GrabbableItem>() : null;
                if (ParkedTarget == null || (targetGrab != null && targetGrab.IsHeld))
                {
                    ClearParked();
                    var rbUnpark = GetComponent<Rigidbody>();
                    if (!IsHeld && rbUnpark != null)
                    {
                        rbUnpark.isKinematic = false;
                        rbUnpark.useGravity = true;
                    }
                    EnsureSolidGrabCollider();
                }
                else
                {
                    // Stay cleanly snapped flat on top of the cup/kulhad/glass/stack even if player walks away!
                    transform.position = GetVesselRimWorldPos(ParkedTarget);
                    var rb = GetComponent<Rigidbody>();
                    if (rb != null && !rb.isKinematic)
                    {
                        rb.linearVelocity = Vector3.zero;
                        rb.angularVelocity = Vector3.zero;
                        rb.isKinematic = true;
                        rb.useGravity = false;
                    }
                    return;
                }
            }

            if (!IsHeld && !IsParkedOnCup && !_isSnappedVisual && _wasTossed)
            {
                var rbFree = _rb != null ? _rb : GetComponent<Rigidbody>();
                if (rbFree != null && (rbFree.isKinematic || !rbFree.useGravity || rbFree.constraints != RigidbodyConstraints.None))
                {
                    rbFree.constraints = RigidbodyConstraints.None;
                    rbFree.isKinematic = false;
                    rbFree.useGravity = true;
                    rbFree.detectCollisions = true;
                    rbFree.WakeUp();
                }
            }

            if (_isSnappedVisual)
            {
                Transform targetTf = HoveredCup != null ? HoveredCup.transform : HoveredTarget;
                if (!IsHeld || targetTf == null)
                {
                    ClearHover();
                }
                else
                {
                    // Snap cleanly & FLAT horizontally right above the cup/kulhad/glass/stack rim!
                    Vector3 rimWorld = GetVesselRimWorldPos(targetTf);
                    transform.position = Vector3.Lerp(transform.position, rimWorld, Time.deltaTime * 28f);
                    float yaw = PlayerController.Instance != null ? PlayerController.Instance.transform.eulerAngles.y : 0f;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, yaw, 0f), Time.deltaTime * 28f);
                }
            }

            if (!IsHeld) return;
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;

            var interactor = PlayerInteractor.Instance;
            if (interactor == null) return;

            // Let PlayerInteractor own all [R]-snapped dual-hand pours (Patila OR Milk/Water Jug) — prevents double-fire!
            if (_isSnappedVisual)
                return;
            var otherItem = interactor.GetHand(1 - HeldHandIndex);
            if (otherItem != null && (otherItem.GetComponent<ChaiPatila>() != null || otherItem.GetComponent<LiquidJugVisual>() != null))
                return;

            if (interactor.CurrentTarget is CupItem cup && cup.IsFilled)
            {
                if (TryStrain(cup, out int bonus) && bonus > 0)
                    EconomyDomain.Instance?.RecordSale(0, bonus, "Channi Strained Bonus");
            }
            else if (IsAimingAtDustbin(interactor))
            {
                CleanSludge();
            }
        }

        public bool IsHoveringCup(CupItem cup) => cup != null && HoveredCup == cup;
        public bool IsHoveringTarget(Transform tf) => tf != null && (HoveredTarget == tf || (HoveredCup != null && HoveredCup.transform == tf));

        /// <summary>Computes exact top-center rim point of any cup, kulhad, glass, or dispenser stack.</summary>
        public static Vector3 GetVesselRimWorldPos(Transform targetTf)
        {
            if (targetTf == null) return Vector3.zero;
            var topCol = targetTf.GetComponent<Collider>();
            if (topCol != null)
                return new Vector3(topCol.bounds.center.x, topCol.bounds.max.y + 0.025f, topCol.bounds.center.z);
            var rends = targetTf.GetComponentsInChildren<Renderer>(false);
            if (rends != null && rends.Length > 0)
            {
                bool hasBounds = false;
                Bounds b = default;
                for (int i = 0; i < rends.Length; i++)
                {
                    var r = rends[i];
                    if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                    if (!hasBounds) { b = r.bounds; hasBounds = true; }
                    else b.Encapsulate(r.bounds);
                }
                if (hasBounds)
                    return new Vector3(b.center.x, b.max.y + 0.022f, b.center.z);
            }
            var col = targetTf.GetComponentInChildren<Collider>();
            if (col != null)
                return new Vector3(col.bounds.center.x, col.bounds.max.y + 0.022f, col.bounds.center.z);
            return targetTf.position + Vector3.up * 0.115f;
        }

        private void BeginHoverSnap(Transform targetTf, CupItem cup)
        {
            if (targetTf == null)
            {
                ClearHover();
                return;
            }
            if (!_isSnappedVisual)
            {
                _originalHoldParent = transform.parent;
                _savedHeldPos = transform.localPosition;
                _savedHeldRot = transform.localEulerAngles;
                _isSnappedVisual = true;
                transform.SetParent(null, true);
                transform.localScale = PreGrabLocalScale;
            }
            HoveredCup = cup;
            HoveredTarget = targetTf;
            transform.position = GetVesselRimWorldPos(targetTf);
            float yaw = PlayerController.Instance != null ? PlayerController.Instance.transform.eulerAngles.y : 0f;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.isKinematic = true;
                rb.useGravity = false;
            }
            ProceduralAudioBank.Instance?.PlayClick();
        }

        /// <summary>Snaps/hovers the Channi cleanly over the target cup's rim (regardless of Patila state!).</summary>
        public void HoverOverCup(CupItem cup) => BeginHoverSnap(cup != null ? cup.transform : null, cup);

        /// <summary>Snaps/hovers the Channi cleanly over any cup stack dispenser top rim.</summary>
        public void HoverOverTransform(Transform tf) => BeginHoverSnap(tf, tf != null ? tf.GetComponent<CupItem>() : null);

        /// <summary>Parks the Channi flat on top of the target cup/stack and releases it from the player's hand.</summary>
        public void ParkOnTarget(Transform targetTf)
        {
            if (targetTf == null) { ClearHover(); return; }
            _isParkingNow = true;
            IsParkedOnCup = true;
            ParkedTarget = targetTf;
            HoveredCup = targetTf.GetComponent<CupItem>();
            HoveredTarget = targetTf;
            _isSnappedVisual = false;
            _wasTossed = false;

            var rb = GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            // Place cleanly at world scale, flat on rim, and locked kinematic so gravity NEVER drops it!
            PlaceAt(GetVesselRimWorldPos(targetTf),
                Quaternion.Euler(0f, PlayerController.Instance != null ? PlayerController.Instance.transform.eulerAngles.y : 0f, 0f),
                null,
                keepKinematic: true);
            EnsureSolidGrabCollider();
            SetCollidersEnabled(true);
            Physics.SyncTransforms();
            _isParkingNow = false;
            ProceduralAudioBank.Instance?.PlayClink();
        }

        public void ClearParked()
        {
            IsParkedOnCup = false;
            ParkedTarget = null;
            HoveredCup = null;
            HoveredTarget = null;
        }

        public override void OnGrabbed(Transform holdPoint, int handIndex)
        {
            // Only clear parked state once the Channi is actually being grabbed into a hand!
            if (IsParkedOnCup)
                ClearParked();
            _isSnappedVisual = false;
            _wasTossed = false;
            base.OnGrabbed(holdPoint, handIndex);
        }

        public override void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (interactor == null) return;
            if (!interactor.CanGrabItem(this))
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast("Free a hand first to pick up the Channi!", GamePalette.UiVermilion);
                return;
            }
            base.OnPrimaryInteract(interactor);
        }

        public void ClearHover()
        {
            HoveredCup = null;
            HoveredTarget = null;
            if (_isSnappedVisual)
            {
                _isSnappedVisual = false;
                if (IsHeld && _originalHoldParent != null)
                {
                    transform.SetParent(_originalHoldParent, false);
                    transform.localPosition = _savedHeldPos;
                    transform.localEulerAngles = _savedHeldRot;
                    transform.localScale = PreGrabLocalScale;
                }
            }
        }

        public override void OnDropped(Vector3 worldPos, Quaternion worldRot, Vector3 throwVelocity)
        {
            // ALWAYS clear parked/hover state on [G] toss so Channi never freezes in mid-air!
            if (IsParkedOnCup) ClearParked();
            ClearHover();
            _wasTossed = true;
            transform.SetParent(null, true);
            gameObject.SetActive(true);
            base.OnDropped(worldPos, worldRot, throwVelocity);
            EnsureSolidGrabCollider();
            SetCollidersEnabled(true);

            var rb = _rb != null ? _rb : GetComponent<Rigidbody>();
            if (rb == null)
            {
                rb = gameObject.AddComponent<Rigidbody>();
                _rb = rb;
            }
            rb.constraints = RigidbodyConstraints.None;
            rb.mass = 0.085f;
            rb.linearDamping = 0.12f;
            rb.angularDamping = 0.35f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.detectCollisions = true;
            rb.linearVelocity = throwVelocity.sqrMagnitude > 0.01f ? throwVelocity : Vector3.down * 0.25f;
            rb.angularVelocity = UnityEngine.Random.insideUnitSphere * 4.0f;
            rb.WakeUp();
        }

        public override void PlaceAt(Vector3 worldPos, Quaternion worldRot, Transform newParent, bool keepKinematic = true)
        {
            if (!_isParkingNow && IsParkedOnCup)
                ClearParked();
            ClearHover();

            bool allowKinematic = keepKinematic;
            if (keepKinematic && !_isParkingNow && newParent == null)
            {
                // Safety net: never lock the Channi floating in mid-air if no surface is directly below it!
                bool hasSupportBelow = false;
                var hits = Physics.RaycastAll(worldPos + Vector3.up * 0.06f, Vector3.down, 0.26f, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < hits.Length; i++)
                {
                    var hCol = hits[i].collider;
                    if (hCol != null && !hCol.transform.IsChildOf(transform))
                    {
                        hasSupportBelow = true;
                        break;
                    }
                }
                if (!hasSupportBelow)
                    allowKinematic = false;
            }

            _wasTossed = !allowKinematic;

            var rb = _rb != null ? _rb : GetComponent<Rigidbody>();
            if (rb != null && allowKinematic && !rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            base.PlaceAt(worldPos, worldRot, newParent, allowKinematic);
            EnsureSolidGrabCollider();
            SetCollidersEnabled(true);

            if (!allowKinematic && rb != null)
            {
                rb.constraints = RigidbodyConstraints.None;
                rb.isKinematic = false;
                rb.useGravity = true;
                rb.detectCollisions = true;
                rb.WakeUp();
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision != null && collision.gameObject != null && _wasTossed)
                _wasTossed = false;
            if (!HasResidue || collision.gameObject == null) return;
            string hitName = collision.gameObject.name;
            if (hitName.Contains("Prop_Dustbin") || hitName.Contains("Dustbin"))
            {
                CleanSludge();
            }
        }

        /// <summary>
        /// Accumulates spent wet tea leaves + crushed spice residue during a Patila-through-Channi pour.
        /// </summary>
        public bool ReceiveStrainedPour(CupItem cup, ChaiPatila patila, float residueDelta, out int bonusINR)
        {
            bonusINR = 0;
            if (IsClogged)
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast("Channi clogged! Tap on Dustbin or wipe with Gamcha!", GamePalette.UiVermilion);
                return false;
            }

            accumulatedResidue = Mathf.Clamp01(accumulatedResidue + Mathf.Max(0.15f, residueDelta));
            SludgeLevel = Mathf.Clamp(Mathf.CeilToInt(accumulatedResidue * MaxSludge), 0, MaxSludge);
            ApplyResidue(0.28f);
            if (cup != null) cup.SetStrained(true);
            bonusINR = StrainBonusINR;
            RefreshSludgeVisual();

            OnTeaStrained?.Invoke(this, cup, accumulatedResidue);
            return true;
        }

        /// <summary>
        /// Strains a poured brew for a cleaner cup (+₹3 bonus) and increments sludge.
        /// </summary>
        public bool TryStrain(CupItem cup, out int bonusINR)
        {
            bonusINR = 0;
            if (IsClogged)
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast("Channi clogged! Smack it on the Dustbin (*thak-thak*)!", GamePalette.UiVermilion);
                return false;
            }

            accumulatedResidue = Mathf.Clamp01(accumulatedResidue + (1f / MaxSludge));
            SludgeLevel = Mathf.Min(MaxSludge, SludgeLevel + 1);
            ApplyResidue(0.28f);
            if (cup != null) cup.SetStrained(true);
            bonusINR = StrainBonusINR;
            RefreshSludgeVisual();
            ProceduralAudioBank.Instance?.PlayPour();
            EconomyDomain.Instance?.RaiseToast($"Strained clean brew! (+₹{bonusINR} bonus · Leaves {Mathf.RoundToInt(accumulatedResidue * 100f)}%)", GamePalette.UiSage);
            OnTeaStrained?.Invoke(this, cup, accumulatedResidue);
            return true;
        }

        /// <summary>
        /// Dumps accumulated spent tea leaves cleanly with a satisfying *thak-thak* toast.
        /// </summary>
        public void CleanSludge(bool silent = false)
        {
            if (!HasResidue)
            {
                EconomyDomain.Instance?.RaiseToast("Channi is already spotless!", GamePalette.UiParchmentDark);
                return;
            }
            SludgeLevel = 0;
            accumulatedResidue = 0f;
            RestoreCleanliness();
            RefreshSludgeVisual();
            ProceduralAudioBank.Instance?.PlayClick();
            ProceduralAudioBank.Instance?.PlayClink();
            EconomyDomain.Instance?.RaiseToast("*thak-thak* Channi tea leaves dumped clean!", GamePalette.UiBrass);
            OnChanniEmptied?.Invoke(this);
        }

        private bool IsAimingAtDustbin(PlayerInteractor interactor)
        {
            if (interactor.RayOrigin == null) return false;
            if (Physics.Raycast(interactor.RayOrigin.position, interactor.RayOrigin.forward, out RaycastHit hit, interactor.InteractRange))
            {
                if (hit.collider.GetComponentInParent<DustbinInteract>() != null) return true;
                string n = hit.collider.gameObject.name;
                return n.Contains("Prop_Dustbin") || n.Contains("Dustbin");
            }
            return false;
        }

        private void EnsureResidueMound()
        {
            if (ResidueMoundTransform != null) return;
            var existing = transform.Find("TeaLeafResidueMound");
            if (existing != null)
            {
                ResidueMoundTransform = existing;
                return;
            }
            var mound = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mound.name = "TeaLeafResidueMound";
            mound.transform.SetParent(transform, false);
            mound.transform.localPosition = new Vector3(0f, -0.022f, 0f);
            mound.transform.localScale = Vector3.zero;
            var col = mound.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mr = mound.GetComponent<Renderer>();
            if (mr != null)
                mr.material = GamePalette.MakeToon("Mat_ChanniResidue", new Color(0.24f, 0.16f, 0.09f), 0.15f, 0.12f, 0f);
            ResidueMoundTransform = mound.transform;
        }

        private void RefreshSludgeVisual()
        {
            float t = Mathf.Clamp01(Mathf.Max(accumulatedResidue, (float)SludgeLevel / MaxSludge));
            if (MeshSludgeRenderer != null && MeshSludgeRenderer.material != null && MeshSludgeRenderer.material.HasProperty("_BaseColor"))
            {
                MeshSludgeRenderer.material.SetColor("_BaseColor", Color.Lerp(GamePalette.Steel, GamePalette.ChaiPattiDark, t));
            }
            if (ResidueMoundTransform != null)
            {
                bool show = t > 0.01f;
                ResidueMoundTransform.gameObject.SetActive(show);
                if (show)
                {
                    float w = Mathf.Lerp(0.028f, 0.072f, t);
                    float h = Mathf.Lerp(0.010f, 0.030f, t);
                    ResidueMoundTransform.localPosition = new Vector3(0f, Mathf.Lerp(-0.030f, -0.015f, t), 0f);
                    ResidueMoundTransform.localScale = new Vector3(w, h, w);
                }
            }
        }
    }
}
