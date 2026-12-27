using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.Systemic
{
    public enum ItemSizeTier
    {
        Tiny       = 0,
        Small      = 1,
        Medium     = 2,
        Large      = 3,
        ExtraLarge = 4
    }

    public enum ProductCategory
    {
        General           = 0,
        DisplayCase       = 1, // Glass Samosa / Bun Maska Cases -> 1 exclusive per Single Big Shelf
        CookwareAndKettle = 2, // Patilas, Kettles, Kadhai -> up to 3 on Big Shelf or free on Open Deck
        JugAndBottle      = 3, // Milk Jugs, Water Jugs, Cold Drink Bottles -> 3 on Big Shelf or 6 on Multi-Tier
        DabbaAndCup       = 4  // Masala Dabbe, Sugar/Tea Dabbe, Kulhad Stacks -> 3 on Big Shelf or 6 on Multi-Tier
    }

    /// <summary>
    /// Marks any prop, vessel, dabba, stove, or glass case as placeable on a FreePlaceSurface
    /// or SnapShelfSlot, with real-world WeightKg, FootprintMeters, ProductCategory, wobble sensitivity,
    /// and nested child-slot hierarchy persistence when carried or placed.
    /// </summary>
    public class PlaceableItem : MonoBehaviour
    {
        [Header("Physical Spec")]
        public string ItemId = "item_generic";
        public ItemSizeTier SizeTier = ItemSizeTier.Small;
        public ProductCategory Category = ProductCategory.General;
        public float EmptyWeightKg = 0.5f;
        public Vector2 FootprintMeters = new Vector2(0.18f, 0.18f);

        [Header("Cart-Move Wobble Juice")]
        public Transform VisualRoot;
        [Range(0f, 2f)]
        public float WobbleSensitivity = 1.0f;
        public bool MakesMetallicClink = true;

        private UniversalContainer _container;
        private Vector3 _baseVisualLocalPos;
        private Quaternion _baseVisualLocalRot;
        private bool _capturedBase;

        public Vector3 OriginalWorldScale { get; private set; } = Vector3.one;
        public bool HasCapturedOriginalScale { get; private set; }

        public static readonly List<PlaceableItem> AllItems = new List<PlaceableItem>();

        private void OnEnable()
        {
            if (!AllItems.Contains(this)) AllItems.Add(this);
        }

        private void OnDisable()
        {
            AllItems.Remove(this);
        }

        public FreePlaceSurface CurrentFreeSurface { get; internal set; }
        public SnapShelfSlot CurrentShelfSlot { get; internal set; }

        private void Awake()
        {
            _container = GetComponent<UniversalContainer>();
            if (VisualRoot == null && transform.childCount > 0)
                VisualRoot = transform.GetChild(0);
            CaptureVisualBase();
            CaptureOriginalScale();
        }

        public void CaptureOriginalScale()
        {
            if (HasCapturedOriginalScale) return;
            Vector3 s = transform.lossyScale;
            if (Mathf.Abs(s.x) > 0.0001f && Mathf.Abs(s.y) > 0.0001f && Mathf.Abs(s.z) > 0.0001f)
            {
                OriginalWorldScale = s;
                HasCapturedOriginalScale = true;
            }
        }

        public void CaptureVisualBase()
        {
            if (VisualRoot != null && !_capturedBase)
            {
                _baseVisualLocalPos = VisualRoot.localPosition;
                _baseVisualLocalRot = VisualRoot.localRotation;
                _capturedBase = true;
            }
        }

        /// <summary>
        /// Keeps all items snapped into child SnapShelfSlots or BurnerMountSlots parented to their slots,
        /// preserves scale, keeps Rigidbodies kinematic, and disables/re-enables their colliders
        /// when this parent item is picked up or placed down so nested items never detach, float, or block raycasts.
        /// </summary>
        private readonly List<(Collider a, Collider b)> _ignoredCollisionPairs = new List<(Collider, Collider)>();

        public void SetPhysicsLockedToParent(bool locked)
        {
            var rbs = GetComponentsInChildren<Rigidbody>(true);
            for (int i = 0; i < rbs.Length; i++)
            {
                var rb = rbs[i];
                if (rb == null) continue;
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.isKinematic = locked;
                rb.interpolation = locked ? RigidbodyInterpolation.None : RigidbodyInterpolation.Interpolate;
            }
        }

        public void IgnoreCollisionsWith(Collider[] otherCols, bool ignore)
        {
            if (!ignore) { RestoreIgnoredCollisions(); return; }
            if (otherCols == null) return;
            var myCols = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < myCols.Length; i++)
            {
                for (int j = 0; j < otherCols.Length; j++)
                {
                    if (myCols[i] == null || otherCols[j] == null || myCols[i] == otherCols[j]) continue;
                    Physics.IgnoreCollision(myCols[i], otherCols[j], true);
                    _ignoredCollisionPairs.Add((myCols[i], otherCols[j]));
                }
            }
        }

        public void RestoreIgnoredCollisions()
        {
            for (int i = 0; i < _ignoredCollisionPairs.Count; i++)
            {
                var pair = _ignoredCollisionPairs[i];
                if (pair.a != null && pair.b != null)
                    Physics.IgnoreCollision(pair.a, pair.b, false);
            }
            _ignoredCollisionPairs.Clear();
        }

        public void SetNestedHierarchyHeld(bool isHeld)
        {
            SetNestedHierarchyHeld(isHeld, new HashSet<PlaceableItem>());
        }

        public void SetNestedHierarchyHeld(bool isHeld, HashSet<PlaceableItem> visited)
        {
            if (visited == null) visited = new HashSet<PlaceableItem>();
            if (!visited.Add(this)) return;

            // Ensure appliance door & hollow chassis colliders don't block raycasts while carrying a Fridge/Case
            var chassis = transform.Find("Chassis_HollowColliders");
            if (chassis != null)
            {
                var chCols = chassis.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < chCols.Length; i++)
                    if (chCols[i] != null) chCols[i].enabled = !isHeld;
            }
            var doors = GetComponentsInChildren<HingedApplianceDoor>(true);
            for (int i = 0; i < doors.Length; i++)
            {
                if (doors[i] == null) continue;
                var dCols = doors[i].GetComponentsInChildren<Collider>(true);
                for (int c = 0; c < dCols.Length; c++)
                    if (dCols[c] != null) dCols[c].enabled = !isHeld;
            }

            // Also sync any direct free-placed child PlaceableItems (e.g. food/katori sitting directly on a plate!)
            var directChildren = GetComponentsInChildren<PlaceableItem>(true);
            for (int i = 0; i < directChildren.Length; i++)
            {
                var ch = directChildren[i];
                if (ch == null || ch == this || visited.Contains(ch)) continue;
                if (ch.CurrentShelfSlot == null)
                {
                    ch.SetPhysicsLockedToParent(true);
                    var cCols = ch.GetComponentsInChildren<Collider>(true);
                    for (int c = 0; c < cCols.Length; c++)
                        if (cCols[c] != null && !cCols[c].isTrigger) cCols[c].enabled = !isHeld;
                    ch.SetNestedHierarchyHeld(isHeld, visited);
                }
            }
            var childSlots = GetComponentsInChildren<SnapShelfSlot>(true);
            for (int i = 0; i < childSlots.Length; i++)
            {
                var slot = childSlots[i];
                if (slot == null || slot.Occupant == null || slot.Occupant == this) continue;
                SyncNestedTransform(slot.Occupant.transform, slot.transform, slot.Occupant, isHeld);
                slot.Occupant.SetNestedHierarchyHeld(isHeld, visited);
            }

            var childBurners = GetComponentsInChildren<BurnerMountSlot>(true);
            for (int i = 0; i < childBurners.Length; i++)
            {
                var bms = childBurners[i];
                if (bms == null || !bms.IsOccupied) continue;
                Transform anchor = bms.MountPoint != null ? bms.MountPoint : bms.transform;
                PlaceableItem mountedPl = bms.MountedPlaceable;
                Transform mountedTf = mountedPl != null ? mountedPl.transform
                    : bms.MountedContainer != null ? bms.MountedContainer.transform
                    : bms.LegacyPatila != null ? bms.LegacyPatila.transform
                    : null;
                if (mountedTf == null || mountedTf == transform) continue;
                SyncNestedTransform(mountedTf, anchor, mountedPl, isHeld);
                if (mountedPl != null)
                    mountedPl.SetNestedHierarchyHeld(isHeld, visited);
            }
        }

        private static void SyncNestedTransform(Transform childTf, Transform slotAnchor, PlaceableItem childPlaceable, bool isHeld)
        {
            if (childTf == null || slotAnchor == null) return;

            if (childTf.parent != slotAnchor)
                childTf.SetParent(slotAnchor, false);

            childTf.localPosition = Vector3.zero;
            childTf.localRotation = Quaternion.identity;

            if (childPlaceable != null && childPlaceable.HasCapturedOriginalScale)
            {
                Vector3 pScale = slotAnchor.lossyScale;
                Vector3 target = childPlaceable.OriginalWorldScale;
                childTf.localScale = new Vector3(
                    Mathf.Abs(pScale.x) > 0.0001f ? target.x / pScale.x : target.x,
                    Mathf.Abs(pScale.y) > 0.0001f ? target.y / pScale.y : target.y,
                    Mathf.Abs(pScale.z) > 0.0001f ? target.z / pScale.z : target.z);
            }

            var rbs = childTf.GetComponentsInChildren<Rigidbody>(true);
            for (int r = 0; r < rbs.Length; r++)
            {
                if (rbs[r] != null) { if (!rbs[r].isKinematic) { rbs[r].linearVelocity = Vector3.zero; rbs[r].angularVelocity = Vector3.zero; } rbs[r].isKinematic = true; rbs[r].interpolation = RigidbodyInterpolation.None; }
            }

            var cols = childTf.GetComponentsInChildren<Collider>(true);
            for (int c = 0; c < cols.Length; c++)
            {
                if (cols[c] != null) cols[c].enabled = !isHeld;
            }
        }

        public float GetTotalWeightKg()
        {
            float total = EmptyWeightKg;
            if (_container != null) total += _container.GetContentsWeightKg();

            var childSlots = GetComponentsInChildren<SnapShelfSlot>(true);
            for (int i = 0; i < childSlots.Length; i++)
            {
                var occ = childSlots[i] != null ? childSlots[i].Occupant : null;
                if (occ != null && occ != this)
                    total += occ.GetTotalWeightKg();
            }
            return total;
        }

        public void ApplyVisualWobble(Vector3 tiltEulerOffset, float verticalBounceOffset)
        {
            if (VisualRoot == null) return;
            if (!_capturedBase) CaptureVisualBase();
            VisualRoot.localRotation = _baseVisualLocalRot * Quaternion.Euler(tiltEulerOffset * WobbleSensitivity);
            VisualRoot.localPosition = _baseVisualLocalPos + new Vector3(0f, verticalBounceOffset * WobbleSensitivity, 0f);
        }

        public void ResetVisualWobble()
        {
            if (VisualRoot == null || !_capturedBase) return;
            VisualRoot.localPosition = _baseVisualLocalPos;
            VisualRoot.localRotation = _baseVisualLocalRot;
        }
    }
}
