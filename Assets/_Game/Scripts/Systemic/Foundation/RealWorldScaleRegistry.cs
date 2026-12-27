using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.Systemic.Foundation
{
    /// <summary>
    /// Single source of truth for real-world metric dimensions (millimeters -> Unity meters, 1u = 1m)
    /// across ALL Aakhiri Chai assets so every cup, plate, patila, jug, stove, and fridge respects
    /// realistic relative proportions.
    /// </summary>
    public static class RealWorldScaleRegistry
    {
        public struct ScaleSpec
        {
            public Vector3 SizeMm;        // Width (X), Height (Y), Depth (Z) in millimeters
            public float RimDiameterMm;   // Circular rim diameter in mm (0 if non-circular)
            public float CapacityMl;      // Volumetric capacity in ml (0 for non-liquid carriers)
            public int StorageUnits;      // Integer cost inside buyable Inventory Boxes (0 = non-storable)
        }

        private static readonly Dictionary<AssetKind, ScaleSpec> Specs = new Dictionary<AssetKind, ScaleSpec>
        {
            // Category A: Plates, Thalis & Trays
            { AssetKind.PlainPlate,       new ScaleSpec { SizeMm = new Vector3(260, 22, 260),   RimDiameterMm = 260, CapacityMl = 0,    StorageUnits = 2 } },
            { AssetKind.CompartmentThali, new ScaleSpec { SizeMm = new Vector3(320, 28, 320),   RimDiameterMm = 320, CapacityMl = 0,    StorageUnits = 3 } },
            { AssetKind.ServingTray,      new ScaleSpec { SizeMm = new Vector3(420, 26, 300),   RimDiameterMm = 300, CapacityMl = 0,    StorageUnits = 5 } },
            { AssetKind.Saucer,           new ScaleSpec { SizeMm = new Vector3(140, 18, 140),   RimDiameterMm = 140, CapacityMl = 50,   StorageUnits = 1 } },

            // Category B: Drinking Vessels & Bowls
            { AssetKind.CuttingGlass,     new ScaleSpec { SizeMm = new Vector3(62, 90, 62),     RimDiameterMm = 62,  CapacityMl = 100,  StorageUnits = 1 } },
            { AssetKind.ClayKulhad,       new ScaleSpec { SizeMm = new Vector3(74, 88, 74),     RimDiameterMm = 74,  CapacityMl = 150,  StorageUnits = 1 } },
            { AssetKind.PaperCup,         new ScaleSpec { SizeMm = new Vector3(70, 86, 70),     RimDiameterMm = 70,  CapacityMl = 150,  StorageUnits = 1 } },
            { AssetKind.SteelTumbler,     new ScaleSpec { SizeMm = new Vector3(76, 102, 76),    RimDiameterMm = 76,  CapacityMl = 200,  StorageUnits = 1 } },
            { AssetKind.SteelKatori,      new ScaleSpec { SizeMm = new Vector3(98, 46, 98),     RimDiameterMm = 98,  CapacityMl = 150,  StorageUnits = 2 } },
            { AssetKind.PaperDona,        new ScaleSpec { SizeMm = new Vector3(115, 50, 115),   RimDiameterMm = 115, CapacityMl = 180,  StorageUnits = 1 } },
            { AssetKind.GenericBowl,      new ScaleSpec { SizeMm = new Vector3(155, 68, 155),   RimDiameterMm = 155, CapacityMl = 300,  StorageUnits = 2 } },

            // Category C: Cooking & Pouring Vessels
            { AssetKind.PatilaSmall,      new ScaleSpec { SizeMm = new Vector3(200, 120, 200),  RimDiameterMm = 200, CapacityMl = 600,  StorageUnits = 5 } },
            { AssetKind.PatilaLarge,      new ScaleSpec { SizeMm = new Vector3(250, 148, 250),  RimDiameterMm = 250, CapacityMl = 1200, StorageUnits = 6 } },
            { AssetKind.KetliThermos,     new ScaleSpec { SizeMm = new Vector3(155, 225, 155),  RimDiameterMm = 95,  CapacityMl = 900,  StorageUnits = 4 } },
            { AssetKind.MilkJug,          new ScaleSpec { SizeMm = new Vector3(135, 215, 135),  RimDiameterMm = 110, CapacityMl = 1000, StorageUnits = 4 } },
            { AssetKind.WaterJug,         new ScaleSpec { SizeMm = new Vector3(135, 215, 135),  RimDiameterMm = 110, CapacityMl = 1000, StorageUnits = 4 } },
            { AssetKind.TawaPan,          new ScaleSpec { SizeMm = new Vector3(260, 25, 260),   RimDiameterMm = 260, CapacityMl = 40,   StorageUnits = 5 } },
            { AssetKind.Tiffin3Tier,      new ScaleSpec { SizeMm = new Vector3(130, 195, 130),  RimDiameterMm = 130, CapacityMl = 750,  StorageUnits = 4 } },
            { AssetKind.Tiffin4Tier,      new ScaleSpec { SizeMm = new Vector3(130, 245, 130),  RimDiameterMm = 130, CapacityMl = 1000, StorageUnits = 5 } },

            // Category D: Dry Storage & Prep Tools
            { AssetKind.DabbaSmall,       new ScaleSpec { SizeMm = new Vector3(95, 105, 95),    RimDiameterMm = 95,  CapacityMl = 300,  StorageUnits = 2 } },
            { AssetKind.DabbaMedium,      new ScaleSpec { SizeMm = new Vector3(125, 135, 125),  RimDiameterMm = 125, CapacityMl = 600,  StorageUnits = 3 } },
            { AssetKind.DabbaLarge,       new ScaleSpec { SizeMm = new Vector3(160, 175, 160),  RimDiameterMm = 160, CapacityMl = 1200, StorageUnits = 4 } },
            { AssetKind.BiscuitJar,       new ScaleSpec { SizeMm = new Vector3(155, 220, 155),  RimDiameterMm = 120, CapacityMl = 1500, StorageUnits = 4 } },
            { AssetKind.ChanniStrainer,   new ScaleSpec { SizeMm = new Vector3(105, 45, 225),   RimDiameterMm = 105, CapacityMl = 0,    StorageUnits = 1 } },
            { AssetKind.MortarPestle,     new ScaleSpec { SizeMm = new Vector3(120, 115, 120),  RimDiameterMm = 110, CapacityMl = 200,  StorageUnits = 3 } },
            { AssetKind.ChutneyBottle,    new ScaleSpec { SizeMm = new Vector3(68, 190, 68),    RimDiameterMm = 45,  CapacityMl = 350,  StorageUnits = 2 } },

            // Category E & F: Stoves, Appliances & Cold Storage
            { AssetKind.GasStove1Burner,  new ScaleSpec { SizeMm = new Vector3(360, 145, 420),  RimDiameterMm = 0,   CapacityMl = 0,    StorageUnits = 10 } },
            { AssetKind.GasStove2Burner,  new ScaleSpec { SizeMm = new Vector3(640, 145, 420),  RimDiameterMm = 0,   CapacityMl = 0,    StorageUnits = 0 } },
            { AssetKind.GasStove4Burner,  new ScaleSpec { SizeMm = new Vector3(1180, 145, 480), RimDiameterMm = 0,   CapacityMl = 0,    StorageUnits = 0 } },
            { AssetKind.LpgCylinder,      new ScaleSpec { SizeMm = new Vector3(320, 620, 320),  RimDiameterMm = 0,   CapacityMl = 0,    StorageUnits = 0 } },
            { AssetKind.GasLighter,       new ScaleSpec { SizeMm = new Vector3(28, 22, 210),    RimDiameterMm = 0,   CapacityMl = 0,    StorageUnits = 1 } },
            { AssetKind.MiniFridge,       new ScaleSpec { SizeMm = new Vector3(550, 840, 550),  RimDiameterMm = 0,   CapacityMl = 0,    StorageUnits = 0 } },
            { AssetKind.ColdDrinkCooler,  new ScaleSpec { SizeMm = new Vector3(600, 960, 560),  RimDiameterMm = 0,   CapacityMl = 0,    StorageUnits = 0 } },
            { AssetKind.WaterPurifier,    new ScaleSpec { SizeMm = new Vector3(320, 440, 240),  RimDiameterMm = 0,   CapacityMl = 8000, StorageUnits = 0 } },
            { AssetKind.DishwasherUnit,   new ScaleSpec { SizeMm = new Vector3(480, 460, 480),  RimDiameterMm = 0,   CapacityMl = 0,    StorageUnits = 0 } },

            // Category G & H: Furniture, Utilities & Inventory Boxes
            { AssetKind.PlasticStool,     new ScaleSpec { SizeMm = new Vector3(360, 420, 360),  RimDiameterMm = 0,   CapacityMl = 0,    StorageUnits = 0 } },
            { AssetKind.FoldingChair,     new ScaleSpec { SizeMm = new Vector3(440, 820, 460),  RimDiameterMm = 0,   CapacityMl = 0,    StorageUnits = 0 } },
            { AssetKind.GamchhaCloth,     new ScaleSpec { SizeMm = new Vector3(280, 15, 220),   RimDiameterMm = 0,   CapacityMl = 0,    StorageUnits = 1 } },
            { AssetKind.StorageBoxSmall,  new ScaleSpec { SizeMm = new Vector3(420, 280, 320),  RimDiameterMm = 0,   CapacityMl = 0,    StorageUnits = 0 } },
            { AssetKind.StorageBoxMedium, new ScaleSpec { SizeMm = new Vector3(600, 360, 420),  RimDiameterMm = 0,   CapacityMl = 0,    StorageUnits = 0 } },
            { AssetKind.StorageBoxLarge,  new ScaleSpec { SizeMm = new Vector3(880, 520, 560),  RimDiameterMm = 0,   CapacityMl = 0,    StorageUnits = 0 } },
        };

        public static ScaleSpec GetSpec(AssetKind kind)
        {
            return Specs.TryGetValue(kind, out var spec)
                ? spec
                : new ScaleSpec { SizeMm = new Vector3(150, 100, 150), RimDiameterMm = 150, CapacityMl = 0, StorageUnits = 2 };
        }

        public static Vector3 MmToMeters(Vector3 mm) => mm * 0.001f;

        /// <summary>
        /// Rotation-invariant, idempotent real-world metric normalizer (1 Unity unit = 1m).
        /// Computes combined mesh bounds in <paramref name="target"/>'s local space (not world AABB),
        /// accounts for parent lossyScale, and sets <c>target.localScale</c> so the asset matches
        /// <paramref name="targetMeters"/> cleanly even if rotated or called multiple times.
        /// </summary>
        public static bool NormalizeToRealWorldMeters(Transform target, Vector3 targetMeters, bool nonUniform = false)
        {
            if (target == null) return false;
            if (targetMeters.x <= 0.001f || targetMeters.y <= 0.001f || targetMeters.z <= 0.001f) return false;

            // Guard against degenerate zero localScale before building worldToLocalMatrix
            Vector3 originalScale = target.localScale;
            if (Mathf.Abs(originalScale.x) < 1e-5f || Mathf.Abs(originalScale.y) < 1e-5f || Mathf.Abs(originalScale.z) < 1e-5f)
                target.localScale = Vector3.one;

            if (!TryComputeLocalMeshBounds(target, out Bounds localBounds))
            {
                target.localScale = originalScale;
                return false;
            }

            Vector3 parentScale = target.parent != null ? target.parent.lossyScale : Vector3.one;
            Vector3 absParentScale = new Vector3(
                Mathf.Max(1e-4f, Mathf.Abs(parentScale.x)),
                Mathf.Max(1e-4f, Mathf.Abs(parentScale.y)),
                Mathf.Max(1e-4f, Mathf.Abs(parentScale.z)));

            Vector3 unscaledWorldSize = Vector3.Scale(localBounds.size, absParentScale);
            if (unscaledWorldSize.x < 0.0005f || unscaledWorldSize.y < 0.0005f || unscaledWorldSize.z < 0.0005f)
            {
                target.localScale = originalScale;
                return false;
            }

            if (nonUniform)
            {
                target.localScale = new Vector3(
                    targetMeters.x / unscaledWorldSize.x,
                    targetMeters.y / unscaledWorldSize.y,
                    targetMeters.z / unscaledWorldSize.z);
            }
            else
            {
                float curMax = Mathf.Max(unscaledWorldSize.x, Mathf.Max(unscaledWorldSize.y, unscaledWorldSize.z));
                float tgtMax = Mathf.Max(targetMeters.x, Mathf.Max(targetMeters.y, targetMeters.z));
                float uniformScale = tgtMax / curMax;
                target.localScale = new Vector3(uniformScale, uniformScale, uniformScale);
            }

            return true;
        }

        private static bool TryComputeLocalMeshBounds(Transform root, out Bounds combinedLocal)
        {
            combinedLocal = new Bounds(Vector3.zero, Vector3.zero);
            bool any = false;
            Matrix4x4 rootWorldToLocal = root.worldToLocalMatrix;

            var meshFilters = root.GetComponentsInChildren<MeshFilter>(includeInactive: false);
            for (int i = 0; i < meshFilters.Length; i++)
            {
                var mf = meshFilters[i];
                if (mf == null || mf.sharedMesh == null) continue;
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr != null && !mr.enabled) continue;

                Matrix4x4 toRootLocal = rootWorldToLocal * mf.transform.localToWorldMatrix;
                EncapsulateTransformedBounds(ref combinedLocal, ref any, mf.sharedMesh.bounds, toRootLocal);
            }

            var skinned = root.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: false);
            for (int i = 0; i < skinned.Length; i++)
            {
                var smr = skinned[i];
                if (smr == null || !smr.enabled || smr.sharedMesh == null) continue;

                Matrix4x4 toRootLocal = rootWorldToLocal * smr.transform.localToWorldMatrix;
                EncapsulateTransformedBounds(ref combinedLocal, ref any, smr.sharedMesh.bounds, toRootLocal);
            }

            return any;
        }

        private static void EncapsulateTransformedBounds(ref Bounds combined, ref bool hasAny, Bounds meshBounds, Matrix4x4 matrix)
        {
            Vector3 c = meshBounds.center;
            Vector3 e = meshBounds.extents;

            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 localCorner = new Vector3(c.x + sx * e.x, c.y + sy * e.y, c.z + sz * e.z);
                        Vector3 pt = matrix.MultiplyPoint3x4(localCorner);
                        if (!hasAny)
                        {
                            combined = new Bounds(pt, Vector3.zero);
                            hasAny = true;
                        }
                        else
                        {
                            combined.Encapsulate(pt);
                        }
                    }
                }
            }
        }
    }
}
