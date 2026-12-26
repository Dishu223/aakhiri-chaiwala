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
    /// or SnapShelfSlot, with real-world WeightKg, FootprintMeters, ProductCategory, and wobble sensitivity.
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

        public FreePlaceSurface CurrentFreeSurface { get; internal set; }
        public SnapShelfSlot CurrentShelfSlot { get; internal set; }

        private void Awake()
        {
            _container = GetComponent<UniversalContainer>();
            if (VisualRoot == null && transform.childCount > 0)
                VisualRoot = transform.GetChild(0);
            CaptureVisualBase();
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

        public float GetTotalWeightKg()
        {
            float total = EmptyWeightKg;
            if (_container != null) total += _container.GetContentsWeightKg();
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
