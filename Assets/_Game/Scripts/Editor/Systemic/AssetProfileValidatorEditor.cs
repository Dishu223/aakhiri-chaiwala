#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using ChaiThela.Systemic.Foundation;

namespace ChaiThela.EditorTools.Systemic
{
    /// <summary>
    /// Step 0 Editor Utilities:
    /// 1. `Chai Thela -> Step 0: Generate Default Real-World Asset Profiles`
    ///    Creates missing AssetItemProfileSO assets with unified real-world mm dimensions (never overwrites existing tweaks).
    /// 2. `Chai Thela -> Step 0: Normalize Selected Objects To Real-World Scale`
    ///    Normalizes any selected GameObjects that have a SystemicAssetController + Profile to exact real-world meters.
    /// 3. `Chai Thela -> Validate All Asset Profiles`
    ///    Audits every AssetItemProfileSO in the project for scale, capacity, and rule sanity.
    /// </summary>
    public static class AssetProfileValidatorEditor
    {
        private const string ProfilesRoot = "Assets/_Game/Data/AssetProfiles";

        [MenuItem("Chai Thela/Step 0: Generate Default Real-World Asset Profiles")]
        public static void GenerateDefaultProfiles()
        {
            EnsureFolderPath(ProfilesRoot);

            int created = 0;
            int skipped = 0;

            CreateIfMissing("Profile_PlainPlate", "plain_plate", "Plain Steel Plate", AssetKind.PlainPlate, 60, false,
                MatterStateMask.SolidAndPaste, AssetMaterialKind.Steel, canCarry: true, maxSlots: 4, carrierRadius: 0.085f,
                stackTag: "plain_plate", maxStack: 8, stepM: 0.012f, canLid: true, acceptsLid: false, heatSafe: false, fridgeSafe: true, insulated: false, disposable: false,
                ref created, ref skipped);

            CreateIfMissing("Profile_CompartmentThali", "compartment_thali", "Compartment Thali", AssetKind.CompartmentThali, 120, false,
                MatterStateMask.SolidAndPaste, AssetMaterialKind.Steel, canCarry: true, maxSlots: 4, carrierRadius: 0.105f,
                stackTag: "compartment_thali", maxStack: 6, stepM: 0.016f, canLid: true, acceptsLid: false, heatSafe: false, fridgeSafe: true, insulated: false, disposable: false,
                ref created, ref skipped);

            CreateIfMissing("Profile_ServingTray", "serving_tray", "Serving Tray", AssetKind.ServingTray, 180, false,
                MatterStateMask.None, AssetMaterialKind.Steel, canCarry: true, maxSlots: 4, carrierRadius: 0.095f,
                stackTag: "serving_tray", maxStack: 4, stepM: 0.018f, canLid: true, acceptsLid: false, heatSafe: false, fridgeSafe: true, insulated: false, disposable: false,
                ref created, ref skipped);

            CreateIfMissing("Profile_Saucer", "saucer", "Steel Saucer", AssetKind.Saucer, 35, false,
                MatterStateMask.SolidAndPaste, AssetMaterialKind.Steel, canCarry: true, maxSlots: 1, carrierRadius: 0.02f,
                stackTag: "saucer", maxStack: 10, stepM: 0.010f, canLid: true, acceptsLid: false, heatSafe: false, fridgeSafe: true, insulated: false, disposable: false,
                ref created, ref skipped);

            CreateIfMissing("Profile_CuttingGlass", "cutting_glass", "Cutting Chai Glass (100ml)", AssetKind.CuttingGlass, 25, false,
                MatterStateMask.Liquid, AssetMaterialKind.Glass, canCarry: false, maxSlots: 0, carrierRadius: 0.02f,
                stackTag: "cutting_glass", maxStack: 6, stepM: 0.036f, canLid: false, acceptsLid: true, heatSafe: false, fridgeSafe: true, insulated: false, disposable: false,
                ref created, ref skipped);

            CreateIfMissing("Profile_ClayKulhad", "clay_kulhad", "Clay Kulhad (150ml)", AssetKind.ClayKulhad, 8, true,
                MatterStateMask.Liquid, AssetMaterialKind.Terracotta, canCarry: false, maxSlots: 0, carrierRadius: 0.02f,
                stackTag: "clay_kulhad", maxStack: 6, stepM: 0.038f, canLid: false, acceptsLid: true, heatSafe: false, fridgeSafe: true, insulated: true, disposable: true,
                ref created, ref skipped);

            CreateIfMissing("Profile_PaperCup", "paper_cup", "Paper Cup (150ml)", AssetKind.PaperCup, 4, true,
                MatterStateMask.Liquid, AssetMaterialKind.Paper, canCarry: false, maxSlots: 0, carrierRadius: 0.02f,
                stackTag: "paper_cup", maxStack: 10, stepM: 0.022f, canLid: false, acceptsLid: true, heatSafe: false, fridgeSafe: true, insulated: false, disposable: true,
                ref created, ref skipped);

            CreateIfMissing("Profile_SteelKatori", "steel_katori", "Steel Katori (150ml)", AssetKind.SteelKatori, 30, false,
                MatterStateMask.All, AssetMaterialKind.Steel, canCarry: false, maxSlots: 0, carrierRadius: 0.02f,
                stackTag: "steel_katori", maxStack: 8, stepM: 0.018f, canLid: true, acceptsLid: true, heatSafe: false, fridgeSafe: true, insulated: false, disposable: false,
                ref created, ref skipped);

            CreateIfMissing("Profile_PatilaSmall", "patila_small", "Small Chai Patila (600ml)", AssetKind.PatilaSmall, 220, false,
                MatterStateMask.All, AssetMaterialKind.Aluminum, canCarry: false, maxSlots: 0, carrierRadius: 0.02f,
                stackTag: "patila_small", maxStack: 3, stepM: 0.045f, canLid: false, acceptsLid: true, heatSafe: true, fridgeSafe: true, insulated: false, disposable: false,
                ref created, ref skipped);

            CreateIfMissing("Profile_PatilaLarge", "patila_large", "Large Chai Patila (1200ml)", AssetKind.PatilaLarge, 380, false,
                MatterStateMask.All, AssetMaterialKind.Aluminum, canCarry: false, maxSlots: 0, carrierRadius: 0.02f,
                stackTag: "patila_large", maxStack: 3, stepM: 0.055f, canLid: false, acceptsLid: true, heatSafe: true, fridgeSafe: true, insulated: false, disposable: false,
                ref created, ref skipped);

            CreateIfMissing("Profile_KetliThermos", "ketli_thermos", "Ketli Thermos (900ml)", AssetKind.KetliThermos, 650, false,
                MatterStateMask.Liquid, AssetMaterialKind.Steel, canCarry: false, maxSlots: 0, carrierRadius: 0.02f,
                stackTag: "", maxStack: 1, stepM: 0.02f, canLid: false, acceptsLid: false, heatSafe: false, fridgeSafe: false, insulated: true, disposable: false,
                ref created, ref skipped);

            CreateIfMissing("Profile_MilkJug", "milk_jug", "Milk Jug (1000ml)", AssetKind.MilkJug, 160, false,
                MatterStateMask.Liquid, AssetMaterialKind.Steel, canCarry: false, maxSlots: 0, carrierRadius: 0.02f,
                stackTag: "", maxStack: 1, stepM: 0.02f, canLid: false, acceptsLid: true, heatSafe: false, fridgeSafe: true, insulated: false, disposable: false,
                ref created, ref skipped);

            CreateIfMissing("Profile_WaterJug", "water_jug", "Water Jug (1000ml)", AssetKind.WaterJug, 140, false,
                MatterStateMask.Liquid, AssetMaterialKind.Plastic, canCarry: false, maxSlots: 0, carrierRadius: 0.02f,
                stackTag: "", maxStack: 1, stepM: 0.02f, canLid: false, acceptsLid: true, heatSafe: false, fridgeSafe: true, insulated: false, disposable: false,
                ref created, ref skipped);

            CreateBoxProfileIfMissing("Profile_StorageBoxSmall", "storage_box_small", "Small Plastic Crate (16 Units)", AssetKind.StorageBoxSmall, 250, 16, ref created, ref skipped);
            CreateBoxProfileIfMissing("Profile_StorageBoxMedium", "storage_box_medium", "Medium Metal Trunk (32 Units)", AssetKind.StorageBoxMedium, 550, 32, ref created, ref skipped);
            CreateBoxProfileIfMissing("Profile_StorageBoxLarge", "storage_box_large", "Large Godown Chest (64 Units)", AssetKind.StorageBoxLarge, 1100, 64, ref created, ref skipped);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Step 0 Foundation] Created {created} new real-world AssetItemProfileSO assets in {ProfilesRoot} (preserved {skipped} existing).");
        }

        [MenuItem("Chai Thela/Step 0: Normalize Selected Objects To Real-World Scale")]
        public static void NormalizeSelectedObjects()
        {
            var selected = Selection.gameObjects;
            if (selected == null || selected.Length == 0)
            {
                Debug.LogWarning("[Step 0 Scale] Select one or more GameObjects with a SystemicAssetController + Profile first.");
                return;
            }

            int normalized = 0;
            for (int i = 0; i < selected.Length; i++)
            {
                var ctrl = selected[i].GetComponent<SystemicAssetController>();
                if (ctrl == null || ctrl.Profile == null) continue;

                Undo.RecordObject(ctrl.transform, "Normalize To Real-World Scale");
                if (RealWorldScaleRegistry.NormalizeToRealWorldMeters(ctrl.transform, ctrl.Profile.TargetSizeMeters, ctrl.Profile.NonUniformScaleNormalize))
                {
                    EditorUtility.SetDirty(ctrl.transform);
                    normalized++;
                }
            }

            Debug.Log($"[Step 0 Scale] Normalized {normalized} selected object(s) to unified real-world metric dimensions.");
        }

        [MenuItem("Chai Thela/Validate All Asset Profiles")]
        public static void ValidateAllProfiles()
        {
            string[] guids = AssetDatabase.FindAssets("t:AssetItemProfileSO");
            int warnings = 0;

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var p = AssetDatabase.LoadAssetAtPath<AssetItemProfileSO>(path);
                if (p == null) continue;

                if (p.DimensionsMm.x <= 5f || p.DimensionsMm.y <= 2f || p.DimensionsMm.z <= 5f)
                {
                    Debug.LogWarning($"[AssetValidator] '{p.name}' has unrealistic DimensionsMm: {p.DimensionsMm}", p);
                    warnings++;
                }
                if ((p.AcceptedMatter & MatterStateMask.Liquid) != 0 && p.CapacityMl <= 0f)
                {
                    Debug.LogWarning($"[AssetValidator] '{p.name}' accepts Liquid but CapacityMl is 0!", p);
                    warnings++;
                }
                if (p.CanActAsLid && p.RimDiameterMm <= 0f)
                {
                    Debug.LogWarning($"[AssetValidator] '{p.name}' has CanActAsLid=true but RimDiameterMm is 0!", p);
                    warnings++;
                }
                if (p.IsStorageBox && p.BoxMaxUnits <= 0)
                {
                    Debug.LogWarning($"[AssetValidator] '{p.name}' is marked IsStorageBox=true but BoxMaxUnits <= 0!", p);
                    warnings++;
                }
            }

            Debug.Log($"[AssetValidator] Checked {guids.Length} AssetItemProfileSO assets. Warnings: {warnings}.");
        }

        private static void CreateIfMissing(string fileName, string id, string displayName, AssetKind kind, int price, bool consumable,
            MatterStateMask matter, AssetMaterialKind matKind, bool canCarry, int maxSlots, float carrierRadius,
            string stackTag, int maxStack, float stepM, bool canLid, bool acceptsLid, bool heatSafe, bool fridgeSafe, bool insulated, bool disposable,
            ref int created, ref int skipped)
        {
            string path = $"{ProfilesRoot}/{fileName}.asset";
            if (AssetDatabase.LoadAssetAtPath<AssetItemProfileSO>(path) != null)
            {
                skipped++;
                return;
            }

            var asset = ScriptableObject.CreateInstance<AssetItemProfileSO>();
            asset.AssetId = id;
            asset.DisplayName = displayName;
            asset.Kind = kind;
            asset.ApplyRealWorldDefaultsFromKind();
            asset.ShopPriceINR = price;
            asset.IsConsumable = consumable;
            asset.AcceptedMatter = matter;
            asset.MaterialKind = matKind;
            asset.CanCarryOtherItems = canCarry;
            asset.CarrierMaxSlots = maxSlots;
            asset.CarrierRadiusM = carrierRadius;
            asset.StackTag = stackTag;
            asset.MaxStackCount = maxStack;
            asset.StackVerticalStepM = stepM;
            asset.CanActAsLid = canLid;
            asset.AcceptsLidCover = acceptsLid;
            asset.IsHeatSafe = heatSafe;
            asset.IsFridgeSafe = fridgeSafe;
            asset.IsInsulated = insulated;
            asset.IsDisposable = disposable;
            asset.IsStorageBox = false;
            asset.BoxMaxUnits = 0;

            AssetDatabase.CreateAsset(asset, path);
            created++;
        }

        private static void CreateBoxProfileIfMissing(string fileName, string id, string displayName, AssetKind kind, int price, int maxUnits,
            ref int created, ref int skipped)
        {
            string path = $"{ProfilesRoot}/{fileName}.asset";
            if (AssetDatabase.LoadAssetAtPath<AssetItemProfileSO>(path) != null)
            {
                skipped++;
                return;
            }

            var asset = ScriptableObject.CreateInstance<AssetItemProfileSO>();
            asset.AssetId = id;
            asset.DisplayName = displayName;
            asset.Kind = kind;
            asset.ApplyRealWorldDefaultsFromKind();
            asset.ShopPriceINR = price;
            asset.IsConsumable = false;
            asset.AcceptedMatter = MatterStateMask.None;
            asset.MaterialKind = kind == AssetKind.StorageBoxSmall ? AssetMaterialKind.Plastic : AssetMaterialKind.Steel;
            asset.CanCarryOtherItems = false;
            asset.CarrierMaxSlots = 0;
            asset.StackTag = "";
            asset.MaxStackCount = 1;
            asset.CanActAsLid = false;
            asset.AcceptsLidCover = false;
            asset.IsHeatSafe = false;
            asset.IsFridgeSafe = false;
            asset.IsInsulated = false;
            asset.IsDisposable = false;
            asset.IsStorageBox = true;
            asset.BoxMaxUnits = maxUnits;

            AssetDatabase.CreateAsset(asset, path);
            created++;
        }

        private static void EnsureFolderPath(string fullPath)
        {
            string[] parts = fullPath.Split('/');
            if (parts.Length < 2) return;
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
#endif
