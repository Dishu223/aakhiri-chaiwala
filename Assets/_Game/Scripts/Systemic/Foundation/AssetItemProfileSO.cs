using UnityEngine;

namespace ChaiThela.Systemic.Foundation
{
    /// <summary>
    /// Zero-code extensibility ScriptableObject for any current or future asset
    /// (Plates, Trays, Cups, Jugs, Katoris, Patilas, Dabbas, Storage Boxes).
    /// Create via: Right-Click -> Create -> Chai Thela -> Asset Item Profile.
    /// </summary>
    [CreateAssetMenu(fileName = "NewAssetProfile", menuName = "Chai Thela/Asset Item Profile", order = 1)]
    public class AssetItemProfileSO : ScriptableObject
    {
        [Header("1. Identity & Economy")]
        public string AssetId = "asset_plain_plate";
        public string DisplayName = "Plain Steel Plate";
        public AssetKind Kind = AssetKind.PlainPlate;
        [Min(0)] public int ShopPriceINR = 60;
        public bool IsConsumable = false;

        [Header("2. Real-World Metric Scale (mm)")]
        public Vector3 DimensionsMm = new Vector3(260f, 22f, 260f);
        [Min(0f)] public float RimDiameterMm = 260f;
        public bool AutoNormalizeScaleOnAwake = true;
        public bool NonUniformScaleNormalize = false;

        [Header("3. Contents & Volumetric Capacity (Zero Overflow)")]
        [Min(0f)] public float CapacityMl = 0f;
        [Min(0f)] public float StandardPortionMl = 100f;
        public MatterStateMask AcceptedMatter = MatterStateMask.SolidAndPaste;

        [Header("4. Surface Carrying (Plate / Tray / Shelf)")]
        public bool CanCarryOtherItems = true;
        [Min(0)] public int CarrierMaxSlots = 4;
        [Min(0.02f)] public float CarrierRadiusM = 0.09f;
        public float CarrierSurfaceTopOffsetM = 0.015f;

        [Header("5. Stacking Rules")]
        public string StackTag = "plain_plate";
        [Min(1)] public int MaxStackCount = 8;
        [Min(0.005f)] public float StackVerticalStepM = 0.012f;

        [Header("6. Diameter Lid-Covering")]
        public bool CanActAsLid = true;
        public bool AcceptsLidCover = false;

        [Header("7. Thermal & Storage Rules")]
        public bool IsHeatSafe = false;
        public bool IsFridgeSafe = true;
        public bool IsInsulated = false;
        public float InitialTempC = 26f;

        [Header("8. Material, Hygiene & Throw Physics")]
        public AssetMaterialKind MaterialKind = AssetMaterialKind.Steel;
        public bool IsDisposable = false;
        [Min(0.5f)] public float ShatterImpulseThreshold = 4.2f;

        [Header("9. Buyable Inventory Box (StorageUnits)")]
        [Min(0)] public int StorageUnits = 2;
        public bool IsStorageBox = false;
        [Min(0)] public int BoxMaxUnits = 0;

        public Vector3 TargetSizeMeters => RealWorldScaleRegistry.MmToMeters(DimensionsMm);

        [ContextMenu("Apply Real-World Metric Defaults From Kind")]
        public void ApplyRealWorldDefaultsFromKind()
        {
            var spec = RealWorldScaleRegistry.GetSpec(Kind);
            DimensionsMm = spec.SizeMm;
            RimDiameterMm = spec.RimDiameterMm;
            CapacityMl = spec.CapacityMl;
            StorageUnits = spec.StorageUnits;
        }
    }
}
