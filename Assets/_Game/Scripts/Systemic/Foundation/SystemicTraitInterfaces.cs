using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.Systemic.Foundation
{
    [Flags]
    public enum MatterStateMask
    {
        None          = 0,
        Liquid        = 1 << 0, // Water, milk, chai, nimbu paani, cold coffee
        Paste         = 1 << 1, // Green/tamarind chutney, butter, sauce
        DryGranular   = 1 << 2, // Chai patti, sugar, gud, crushed masala, salt
        BulkFood      = 1 << 3, // Poha, maggi, sev
        DiscretePiece = 1 << 4, // Samosa, bun maska, bread pakoda, biscuits, jalebi
        SolidAndPaste = Paste | DryGranular | BulkFood | DiscretePiece,
        All           = Liquid | Paste | DryGranular | BulkFood | DiscretePiece
    }

    public enum AssetMaterialKind
    {
        Steel,
        Aluminum,
        Glass,
        Ceramic,
        Terracotta,
        Plastic,
        Paper,
        Wood,
        Cloth
    }

    public enum AssetKind
    {
        Custom = 0,
        // Plates, Thalis & Trays
        PlainPlate,
        CompartmentThali,
        ServingTray,
        Saucer,
        // Drinking Vessels & Bowls
        CuttingGlass,
        ClayKulhad,
        PaperCup,
        SteelTumbler,
        SteelKatori,
        PaperDona,
        GenericBowl,
        // Cooking & Pouring Vessels
        PatilaSmall,
        PatilaLarge,
        KetliThermos,
        MilkJug,
        WaterJug,
        TawaPan,
        Tiffin3Tier,
        Tiffin4Tier,
        // Dry Storage & Prep Tools
        DabbaSmall,
        DabbaMedium,
        DabbaLarge,
        BiscuitJar,
        ChanniStrainer,
        MortarPestle,
        ChutneyBottle,
        // Appliances & Cold Storage
        GasStove1Burner,
        GasStove2Burner,
        GasStove4Burner,
        LpgCylinder,
        GasLighter,
        MiniFridge,
        ColdDrinkCooler,
        WaterPurifier,
        DishwasherUnit,
        // Furniture, Cleaning & Storage Boxes
        PlasticStool,
        FoldingChair,
        GamchhaCloth,
        StorageBoxSmall,
        StorageBoxMedium,
        StorageBoxLarge
    }

    public enum ThermalZoneKind
    {
        Ambient,
        Burner,
        Fridge,
        WarmingCase,
        Insulated
    }

    /// <summary>Trait 1: Volumetric container with exact ml capacity and strict no-overflow transfers.</summary>
    public interface ILiquidVessel
    {
        float CapacityMl { get; }
        float CurrentMl { get; }
        float RemainingMl { get; }
        MatterStateMask AcceptedMatter { get; }
        string PrimarySubstanceId { get; }
        bool AcceptsState(MatterStateMask state);
        /// <summary>Adds up to requestedMl, clamped strictly to RemainingMl (zero overflow). Returns actual ml added.</summary>
        float AddSubstanceNoOverflow(string substanceId, MatterStateMask state, float requestedMl, float tempC);
        /// <summary>Transfers up to requestedMl into target, clamped strictly to min(requested, CurrentMl, target.RemainingMl).</summary>
        float TransferNoOverflowTo(ILiquidVessel target, float requestedMl);
        void EmptyContents();
    }

    /// <summary>Trait 2: Flat/grid surface capable of snapping and carrying food, cups, katoris, or stacks.</summary>
    public interface ISurfaceCarrier
    {
        int MaxSlots { get; }
        int OccupiedSlots { get; }
        bool CanAcceptCarriedItem(GameObject item);
        bool TrySnapCarriedItem(GameObject item);
        GameObject TryPopLastCarriedItem();
        IReadOnlyList<GameObject> GetCarriedItems();
    }

    /// <summary>Trait 3: Self-stacking item (plates, cups, katoris, trays).</summary>
    public interface IStackable
    {
        string StackTag { get; }
        int StackCount { get; }
        int MaxStackCount { get; }
        float StackVerticalStepM { get; }
        bool CanStackWith(IStackable other);
        bool TryPushOntoStack(IStackable incoming);
        bool TryPopOneFromStack();
    }

    /// <summary>Trait 4: Diameter-based lid covering (e.g. a 260mm Plain Plate covering a 200-250mm Patila).</summary>
    public interface ILidCoverable
    {
        float RimDiameterMm { get; }
        bool CanActAsLid { get; }
        bool AcceptsLidCover { get; }
        bool IsCovered { get; }
        ILidCoverable CurrentLid { get; }
        bool CanBeCoveredBy(ILidCoverable candidateLid);
        bool TryAttachLid(ILidCoverable candidateLid);
        void DetachLid();
    }

    /// <summary>Trait 5: Unified temperature and thermal zone participant (burner, fridge, warming case, ambient).</summary>
    public interface IThermalBody
    {
        float TemperatureC { get; }
        bool IsHeatSafe { get; }
        bool IsFridgeSafe { get; }
        bool IsInsulated { get; }
        ThermalZoneKind CurrentZone { get; set; }
        void ApplyThermalTick(float targetTempC, float rateCPerSec, float dt);
    }

    /// <summary>Trait 6: Hygiene & cleaning (two-hand Gamchha wipe, WaterJug rinse, Dishwasher cycle).</summary>
    public interface ICleanable
    {
        float DirtLevel01 { get; }
        bool IsDirty { get; }
        bool IsDisposable { get; }
        void MarkDirty(float amount01);
        bool TryWipeWithGamchha(float cleanStrength01 = 0.65f);
        void RunDishwasherClean();
    }

    /// <summary>Trait 7: Material-driven throw physics (glass/ceramic/terracotta shatter vs steel/plastic clang + mess).</summary>
    public interface IFragilePhysics
    {
        AssetMaterialKind MaterialKind { get; }
        float ShatterImpulseThreshold { get; }
        bool WillShatterOnHardImpact { get; }
        void HandleThrowImpact(float impactSpeed, Vector3 hitPoint);
    }

    /// <summary>Trait 8a: Item that can be stored inside a Minecraft-chest-style buyable Storage Box.</summary>
    public interface IStorableItem
    {
        string AssetId { get; }
        string DisplayName { get; }
        int StorageUnits { get; }
        bool CanBeStoredInBox(out string rejectReason);
    }

    /// <summary>Trait 8b: Buyable multi-item storage crate/trunk/chest using integer StorageUnits capacity.</summary>
    public interface IStorageBox
    {
        int BoxMaxUnits { get; }
        int BoxUsedUnits { get; }
        int BoxFreeUnits { get; }
        bool TryStoreItem(GameObject itemGo, out string reason);
        GameObject TryRetrieveItem(int slotIndex, Vector3 spawnPos);
    }

    /// <summary>Trait 9: Shop economy & lifecycle metadata.</summary>
    public interface IShopLifecycle
    {
        string AssetId { get; }
        string DisplayName { get; }
        int ShopPriceINR { get; }
        bool IsConsumable { get; }
    }
}
