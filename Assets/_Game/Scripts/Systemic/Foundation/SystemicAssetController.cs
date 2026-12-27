using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.Systemic.Foundation
{
    /// <summary>
    /// Unified, profile-driven systemic asset controller implementing all 9 core traits.
    /// Attach to any Plate, Cup, Jug, Tray, Katori, Patila, Dabba, or Storage Box prefab
    /// and assign an AssetItemProfileSO to get automatic real-world scaling, no-overflow
    /// liquid/food transfers, surface carrying, stacking, diameter lid-covering, thermal
    /// ticking, Gamchha/dishwasher cleaning, throw shatter/mess physics, and box storage.
    /// </summary>
    public class SystemicAssetController : MonoBehaviour,
        ILiquidVessel, ISurfaceCarrier, IStackable, ILidCoverable,
        IThermalBody, ICleanable, IFragilePhysics, IStorableItem, IShopLifecycle
    {
        [Header("Profile (Single Source of Truth)")]
        public AssetItemProfileSO Profile;

        [Header("Runtime State (Inspector Readout)")]
        [SerializeField] private float _currentMl;
        [SerializeField] private string _primarySubstanceId = "";
        [SerializeField] private MatterStateMask _currentMatterState = MatterStateMask.None;
        [SerializeField] private float _temperatureC = 26f;
        [SerializeField] private float _dirtLevel01;
        [SerializeField] private int _stackCount = 1;
        [SerializeField] private ThermalZoneKind _currentZone = ThermalZoneKind.Ambient;

        private readonly List<GameObject> _carriedItems = new List<GameObject>();
        private ILidCoverable _currentLid;
        private bool _isShattered;

        public event Action<SystemicAssetController> OnStateChanged;
        public event Action<SystemicAssetController, Vector3, bool> OnImpactTriggered; // (self, hitPoint, didShatter)

        private void Awake()
        {
            if (Profile == null) return;
            _temperatureC = Profile.InitialTempC;
            if (Profile.AutoNormalizeScaleOnAwake)
                RealWorldScaleRegistry.NormalizeToRealWorldMeters(transform, Profile.TargetSizeMeters, Profile.NonUniformScaleNormalize);
        }

        private void Update()
        {
            if (Profile == null || _isShattered) return;

            // Passive ambient drift toward room temperature (26°C); active zones (Burner/Fridge) call ApplyThermalTick externally.
            if (_currentZone == ThermalZoneKind.Ambient && Mathf.Abs(_temperatureC - 26f) > 0.05f)
            {
                float rate = Profile.IsInsulated ? 0.12f : (IsCovered ? 0.35f : 0.75f);
                ApplyThermalTick(26f, rate, Time.deltaTime);
            }
        }

        // ==================== 1. ILiquidVessel (Exact ml, Zero Overflow) ====================
        public float CapacityMl => Profile != null ? Profile.CapacityMl : 0f;
        public float CurrentMl => _currentMl;
        public float RemainingMl => Mathf.Max(0f, CapacityMl - _currentMl);
        public MatterStateMask AcceptedMatter => Profile != null ? Profile.AcceptedMatter : MatterStateMask.None;
        public string PrimarySubstanceId => _primarySubstanceId;
        public MatterStateMask CurrentMatterState => _currentMatterState;

        public bool AcceptsState(MatterStateMask state) => (AcceptedMatter & state) != 0;

        public float AddSubstanceNoOverflow(string substanceId, MatterStateMask state, float requestedMl, float tempC)
        {
            if (Profile == null || requestedMl <= 0.001f) return 0f;
            if (!AcceptsState(state)) return 0f;
            if (IsCovered) return 0f; // Must lift lid/plate first!

            float room = RemainingMl;
            if (room <= 0.001f) return 0f;

            float added = Mathf.Min(requestedMl, room);
            float totalAfter = _currentMl + added;
            _temperatureC = totalAfter > 0.001f
                ? ((_temperatureC * _currentMl) + (tempC * added)) / totalAfter
                : tempC;
            _currentMl = totalAfter;
            if (string.IsNullOrEmpty(_primarySubstanceId) || added >= _currentMl * 0.45f)
            {
                _primarySubstanceId = substanceId;
                _currentMatterState = state;
            }

            _dirtLevel01 = Mathf.Clamp01(_dirtLevel01 + 0.15f);
            OnStateChanged?.Invoke(this);
            return added;
        }

        public float TransferNoOverflowTo(ILiquidVessel target, float requestedMl)
        {
            if (target == null || target == (ILiquidVessel)this || requestedMl <= 0.001f) return 0f;
            if (_currentMl <= 0.001f || IsCovered) return 0f;

            MatterStateMask xferState = _currentMatterState != MatterStateMask.None
                ? _currentMatterState
                : ((AcceptedMatter & MatterStateMask.Liquid) != 0 ? MatterStateMask.Liquid : MatterStateMask.Paste);

            if (!target.AcceptsState(xferState)) return 0f;

            float clamped = Mathf.Min(requestedMl, Mathf.Min(_currentMl, target.RemainingMl));
            if (clamped <= 0.001f) return 0f;

            float moved = target.AddSubstanceNoOverflow(_primarySubstanceId, xferState, clamped, _temperatureC);
            if (moved > 0f)
            {
                _currentMl = Mathf.Max(0f, _currentMl - moved);
                if (_currentMl <= 0.001f)
                {
                    _currentMl = 0f;
                    _primarySubstanceId = "";
                    _currentMatterState = MatterStateMask.None;
                }
                OnStateChanged?.Invoke(this);
            }
            return moved;
        }

        public void EmptyContents()
        {
            _currentMl = 0f;
            _primarySubstanceId = "";
            _currentMatterState = MatterStateMask.None;
            OnStateChanged?.Invoke(this);
        }

        // ==================== 2. ISurfaceCarrier (Plate / Tray Snapping) ====================
        public int MaxSlots => Profile != null && Profile.CanCarryOtherItems ? Profile.CarrierMaxSlots : 0;
        public int OccupiedSlots { get { PruneNullCarried(); return _carriedItems.Count; } }

        public bool CanAcceptCarriedItem(GameObject item)
        {
            if (item == null || item == gameObject || MaxSlots <= 0) return false;
            if (item.transform.IsChildOf(transform) || transform.IsChildOf(item.transform)) return false;
            PruneNullCarried();
            return _carriedItems.Count < MaxSlots;
        }

        public bool TrySnapCarriedItem(GameObject item)
        {
            if (!CanAcceptCarriedItem(item)) return false;

            int slotIdx = _carriedItems.Count;
            Vector3 metersOffset = ComputeCarrierMetersOffset(slotIdx, MaxSlots);
            item.transform.SetParent(transform, true);
            item.transform.localPosition = MetersToLocalOffset(metersOffset);
            item.transform.localRotation = Quaternion.identity;

            var rb = item.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;

            var body = item.GetComponent<IThermalBody>();
            if (body != null) body.CurrentZone = _currentZone;

            _carriedItems.Add(item);
            OnStateChanged?.Invoke(this);
            return true;
        }

        public GameObject TryPopLastCarriedItem()
        {
            PruneNullCarried();
            if (_carriedItems.Count == 0) return null;
            int last = _carriedItems.Count - 1;
            GameObject go = _carriedItems[last];
            _carriedItems.RemoveAt(last);
            if (go != null)
            {
                go.transform.SetParent(null, true);
                var rb = go.GetComponent<Rigidbody>();
                if (rb != null) rb.isKinematic = false;
                var body = go.GetComponent<IThermalBody>();
                if (body != null) body.CurrentZone = ThermalZoneKind.Ambient;
            }
            OnStateChanged?.Invoke(this);
            return go;
        }

        public IReadOnlyList<GameObject> GetCarriedItems()
        {
            PruneNullCarried();
            return _carriedItems;
        }

        private Vector3 ComputeCarrierMetersOffset(int index, int total)
        {
            float y = Profile != null ? Profile.CarrierSurfaceTopOffsetM : 0.015f;
            if (total <= 1) return new Vector3(0f, y, 0f);

            // Use a clean 2D rectangular grid for non-circular trays (e.g. 420x300mm ServingTray)
            // and a concentric ring for circular plates/thalis.
            if (Profile != null && Mathf.Abs(Profile.DimensionsMm.x - Profile.DimensionsMm.z) > 30f)
            {
                int cols = Mathf.CeilToInt(Mathf.Sqrt(total));
                int rows = Mathf.CeilToInt(total / (float)cols);
                int c = index % cols;
                int r = index / cols;

                float usableHalfX = Mathf.Max(0.02f, (Profile.TargetSizeMeters.x * 0.5f) - 0.055f);
                float usableHalfZ = Mathf.Max(0.02f, (Profile.TargetSizeMeters.z * 0.5f) - 0.055f);
                float tx = cols > 1 ? (c / (float)(cols - 1)) * 2f - 1f : 0f;
                float tz = rows > 1 ? (r / (float)(rows - 1)) * 2f - 1f : 0f;
                return new Vector3(tx * usableHalfX, y, tz * usableHalfZ);
            }

            float radius = Profile != null ? Profile.CarrierRadiusM : 0.08f;
            float angle = (index / (float)total) * Mathf.PI * 2f;
            return new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
        }

        private Vector3 MetersToLocalOffset(Vector3 metersOffset)
        {
            Vector3 ls = transform.localScale;
            float sx = Mathf.Abs(ls.x) > 1e-4f ? ls.x : 1f;
            float sy = Mathf.Abs(ls.y) > 1e-4f ? ls.y : 1f;
            float sz = Mathf.Abs(ls.z) > 1e-4f ? ls.z : 1f;
            return new Vector3(metersOffset.x / sx, metersOffset.y / sy, metersOffset.z / sz);
        }

        private void PruneNullCarried()
        {
            for (int i = _carriedItems.Count - 1; i >= 0; i--)
                if (_carriedItems[i] == null) _carriedItems.RemoveAt(i);
        }

        // ==================== 3. IStackable ====================
        public string StackTag => Profile != null ? Profile.StackTag : "";
        public int StackCount => _stackCount;
        public int MaxStackCount => Profile != null ? Profile.MaxStackCount : 1;
        public float StackVerticalStepM => Profile != null ? Profile.StackVerticalStepM : 0.015f;

        public bool CanStackWith(IStackable other)
        {
            if (other == null || ReferenceEquals(other, this)) return false;
            if (string.IsNullOrEmpty(StackTag) || StackTag != other.StackTag) return false;
            if (_currentMl > 0.01f || OccupiedSlots > 0 || IsCovered) return false; // Only empty uncovered vessels self-stack!
            if (other is SystemicAssetController otherCtrl &&
                (otherCtrl.CurrentMl > 0.01f || otherCtrl.OccupiedSlots > 0 || otherCtrl.IsCovered))
                return false;
            return (_stackCount + other.StackCount) <= MaxStackCount;
        }

        public bool TryPushOntoStack(IStackable incoming)
        {
            if (!CanStackWith(incoming)) return false;
            _stackCount += incoming.StackCount;
            OnStateChanged?.Invoke(this);
            return true;
        }

        public bool TryPopOneFromStack()
        {
            if (_stackCount <= 1) return false;
            _stackCount--;
            OnStateChanged?.Invoke(this);
            return true;
        }

        // ==================== 4. ILidCoverable (Diameter Matching) ====================
        public float RimDiameterMm => Profile != null ? Profile.RimDiameterMm : 0f;
        public bool CanActAsLid => Profile != null && Profile.CanActAsLid;
        public bool AcceptsLidCover => Profile != null && Profile.AcceptsLidCover;

        public bool IsCovered
        {
            get
            {
                if (_currentLid is UnityEngine.Object uo && uo == null)
                    _currentLid = null;
                return _currentLid != null;
            }
        }

        public ILidCoverable CurrentLid => IsCovered ? _currentLid : null;

        public bool CanBeCoveredBy(ILidCoverable candidateLid)
        {
            if (!AcceptsLidCover || IsCovered || candidateLid == null || ReferenceEquals(candidateLid, this)) return false;
            if (!candidateLid.CanActAsLid) return false;
            if (candidateLid is Component c && (c.transform.IsChildOf(transform) || transform.IsChildOf(c.transform)))
                return false;
            // Any flat plate/lid with diameter >= rim diameter (with 5mm tolerance) covers the vessel!
            return candidateLid.RimDiameterMm >= (RimDiameterMm - 5f);
        }

        public bool TryAttachLid(ILidCoverable candidateLid)
        {
            if (!CanBeCoveredBy(candidateLid)) return false;
            _currentLid = candidateLid;
            if (candidateLid is Component lidComp)
            {
                float topY = Profile != null ? Profile.TargetSizeMeters.y : 0.14f;
                lidComp.transform.SetParent(transform, true);
                lidComp.transform.localPosition = MetersToLocalOffset(new Vector3(0f, topY, 0f));
                lidComp.transform.localRotation = Quaternion.identity;
                var rb = lidComp.GetComponent<Rigidbody>();
                if (rb != null) rb.isKinematic = true;
            }
            OnStateChanged?.Invoke(this);
            return true;
        }

        public void DetachLid()
        {
            if (_currentLid is Component lidComp && lidComp != null)
            {
                lidComp.transform.SetParent(null, true);
                var rb = lidComp.GetComponent<Rigidbody>();
                if (rb != null) rb.isKinematic = false;
            }
            _currentLid = null;
            OnStateChanged?.Invoke(this);
        }

        // ==================== 5. IThermalBody ====================
        public float TemperatureC => _temperatureC;
        public bool IsHeatSafe => Profile != null && Profile.IsHeatSafe;
        public bool IsFridgeSafe => Profile != null && Profile.IsFridgeSafe;
        public bool IsInsulated => Profile != null && Profile.IsInsulated;

        public ThermalZoneKind CurrentZone
        {
            get => _currentZone;
            set
            {
                _currentZone = value;
                for (int i = 0; i < _carriedItems.Count; i++)
                {
                    if (_carriedItems[i] == null) continue;
                    var body = _carriedItems[i].GetComponent<IThermalBody>();
                    if (body != null) body.CurrentZone = value;
                }
            }
        }

        public void ApplyThermalTick(float targetTempC, float rateCPerSec, float dt)
        {
            if (dt <= 0f) return;
            float lidMult = (_currentZone == ThermalZoneKind.Burner && IsCovered) ? 1.35f : 1f;
            _temperatureC = Mathf.MoveTowards(_temperatureC, targetTempC, rateCPerSec * lidMult * dt);

            // Propagate fridge/warming zone temperature to any snapped carried items (e.g. food/cups on a plate inside a fridge!)
            for (int i = 0; i < _carriedItems.Count; i++)
            {
                var child = _carriedItems[i];
                if (child == null) continue;
                var body = child.GetComponent<IThermalBody>();
                if (body != null)
                {
                    body.CurrentZone = _currentZone;
                    body.ApplyThermalTick(targetTempC, rateCPerSec * 0.9f, dt);
                }
            }
        }

        // ==================== 6. ICleanable ====================
        public float DirtLevel01 => _dirtLevel01;
        public bool IsDirty => _dirtLevel01 >= 0.1f;
        public bool IsDisposable => Profile != null && Profile.IsDisposable;

        public void MarkDirty(float amount01)
        {
            _dirtLevel01 = Mathf.Clamp01(_dirtLevel01 + Mathf.Max(0f, amount01));
            OnStateChanged?.Invoke(this);
        }

        public bool TryWipeWithGamchha(float cleanStrength01 = 0.65f)
        {
            if (!IsDirty) return false;
            _dirtLevel01 = Mathf.Clamp01(_dirtLevel01 - Mathf.Clamp01(cleanStrength01));
            OnStateChanged?.Invoke(this);
            return true;
        }

        public void RunDishwasherClean()
        {
            _dirtLevel01 = 0f;
            _currentMl = 0f;
            _primarySubstanceId = "";
            _currentMatterState = MatterStateMask.None;
            OnStateChanged?.Invoke(this);
        }

        // ==================== 7. IFragilePhysics ====================
        public AssetMaterialKind MaterialKind => Profile != null ? Profile.MaterialKind : AssetMaterialKind.Steel;
        public float ShatterImpulseThreshold => Profile != null ? Profile.ShatterImpulseThreshold : 4.2f;
        public bool WillShatterOnHardImpact =>
            MaterialKind == AssetMaterialKind.Glass ||
            MaterialKind == AssetMaterialKind.Ceramic ||
            MaterialKind == AssetMaterialKind.Terracotta;

        public void HandleThrowImpact(float impactSpeed, Vector3 hitPoint)
        {
            if (_isShattered || impactSpeed < ShatterImpulseThreshold) return;

            bool hadContents = _currentMl > 1f;
            if (hadContents) EmptyContents();

            // Detach any covering lid/plate before scattering or shattering so it is never destroyed with the vessel
            if (IsCovered) DetachLid();

            // Scatter carried items on hard throw impact
            while (_carriedItems.Count > 0)
            {
                var child = TryPopLastCarriedItem();
                if (child != null)
                {
                    var rb = child.GetComponent<Rigidbody>();
                    if (rb != null)
                    {
                        rb.isKinematic = false;
                        rb.AddForce((Vector3.up + UnityEngine.Random.insideUnitSphere) * 2.2f, ForceMode.Impulse);
                    }
                }
            }

            bool didShatter = WillShatterOnHardImpact;
            OnImpactTriggered?.Invoke(this, hitPoint, didShatter);

            if (didShatter)
            {
                _isShattered = true;
                Destroy(gameObject, 0.05f);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision == null || collision.contactCount == 0) return;
            float speed = collision.relativeVelocity.magnitude;
            if (speed >= ShatterImpulseThreshold)
                HandleThrowImpact(speed, collision.GetContact(0).point);
        }

        // ==================== 8. IStorableItem & 9. IShopLifecycle ====================
        public string AssetId => Profile != null ? Profile.AssetId : gameObject.name;
        public string DisplayName => Profile != null ? Profile.DisplayName : gameObject.name;
        public int ShopPriceINR => Profile != null ? Profile.ShopPriceINR : 0;
        public bool IsConsumable => Profile != null && Profile.IsConsumable;
        public int StorageUnits => Profile != null ? Profile.StorageUnits : 0;

        public bool CanBeStoredInBox(out string rejectReason)
        {
            if (StorageUnits <= 0) { rejectReason = $"{DisplayName} is too large to store in a box."; return false; }
            if (_currentMl > 1f && !IsCovered) { rejectReason = $"Empty or cover {DisplayName} before boxing!"; return false; }
            if (_temperatureC > 50f) { rejectReason = $"{DisplayName} is too hot ({_temperatureC:0}°C) to box!"; return false; }
            if (OccupiedSlots > 0) { rejectReason = $"Remove items from {DisplayName} before boxing!"; return false; }
            rejectReason = "";
            return true;
        }
    }
}
