using UnityEngine;
using ChaiThela.Core;

namespace ChaiThela.World
{
    /// <summary>
    /// Generates a dense, vibrant, stylized cartoony Indian Chauraha (neighborhood crossroads)
    /// with asphalt roads, zebra crossings, painted curbs, colorful multi-story buildings, balconies,
    /// rooftop water tanks, shop awnings, signboards, warm streetlights, Peepal trees, and a parked auto-rickshaw.
    /// </summary>
    public static class IndianStreetGenerator
    {
        public static GameObject BuildChauraha(Transform parent)
        {
            var root = new GameObject("World_IndianChauraha");
            root.transform.SetParent(parent, false);

            var asphaltMat = GamePalette.MakeToon("Mat_Asphalt", GamePalette.RoadAsphalt, 0.04f, 0.02f, 0f);
            var lineMat = GamePalette.MakeToon("Mat_RoadLine", GamePalette.RoadLine, 0.05f, 0.02f, 0f);
            var sidewalkMat = GamePalette.MakeToon("Mat_Sidewalk", GamePalette.Sidewalk, 0.08f, 0.02f, 0f);
            var curbYMat = GamePalette.MakeToon("Mat_CurbYellow", GamePalette.CurbYellow, 0.12f, 0.03f, 0.002f);
            var curbDMat = GamePalette.MakeToon("Mat_CurbDark", GamePalette.CurbDark, 0.08f, 0.03f, 0.002f);
            var darkMetal = GamePalette.MakeToon("Mat_StreetMetal", GamePalette.OutlineInk, 0.15f, 0.2f, 0.002f);
            var bulbGlow = GamePalette.MakeToon("Mat_StreetBulb", GamePalette.WarmBulbGlow, 0.1f, 0.1f, 0f, GamePalette.WarmBulbGlow * 1.6f);

            // Base ground slab (110 x 110 m)
            ProceduralMeshFactory.MakePrimitive("Ground_Asphalt", PrimitiveType.Cube, asphaltMat, root.transform,
                new Vector3(0, -0.25f, 0), Vector3.zero, new Vector3(110f, 0.5f, 110f), true);

            // Raised concrete sidewalks in the 4 quadrants around the crossroad (roads are 14m wide!)
            float roadHalf = 7f;
            float blockSize = 44f;
            float blockCenter = roadHalf + blockSize * 0.5f;
            Vector2[] quads =
            {
                new Vector2(-blockCenter, blockCenter),
                new Vector2(blockCenter, blockCenter),
                new Vector2(-blockCenter, -blockCenter),
                new Vector2(blockCenter, -blockCenter)
            };

            for (int q = 0; q < quads.Length; q++)
            {
                var p = new Vector3(quads[q].x, 0.08f, quads[q].y);
                ProceduralMeshFactory.MakePrimitive($"Sidewalk_{q}", PrimitiveType.Cube, sidewalkMat, root.transform,
                    p, Vector3.zero, new Vector3(blockSize, 0.16f, blockSize), true);

                // Painted Indian alternating yellow-black curb along road edges
                float signX = Mathf.Sign(quads[q].x);
                float signZ = Mathf.Sign(quads[q].y);
                for (int i = 0; i < 14; i++)
                {
                    var mat = (i % 2 == 0) ? curbYMat : curbDMat;
                    ProceduralMeshFactory.MakePrimitive($"CurbX_{q}_{i}", PrimitiveType.Cube, mat, root.transform,
                        new Vector3(signX * (roadHalf + 1.5f + i * 2.2f), 0.10f, signZ * roadHalf), Vector3.zero, new Vector3(2.2f, 0.2f, 0.35f), true);
                    ProceduralMeshFactory.MakePrimitive($"CurbZ_{q}_{i}", PrimitiveType.Cube, mat, root.transform,
                        new Vector3(signX * roadHalf, 0.10f, signZ * (roadHalf + 1.5f + i * 2.2f)), Vector3.zero, new Vector3(0.35f, 0.2f, 2.2f), true);
                }
            }

            // Road dashed centerlines & zebra crossings
            for (int i = -46; i <= 46; i += 6)
            {
                if (Mathf.Abs(i) < 10) continue;
                ProceduralMeshFactory.MakePrimitive($"DashX_{i}", PrimitiveType.Cube, lineMat, root.transform,
                    new Vector3(i, 0.008f, 0), Vector3.zero, new Vector3(3.0f, 0.016f, 0.22f));
                ProceduralMeshFactory.MakePrimitive($"DashZ_{i}", PrimitiveType.Cube, lineMat, root.transform,
                    new Vector3(0, 0.008f, i), Vector3.zero, new Vector3(0.22f, 0.016f, 3.0f));
            }
            for (int z = -5; z <= 5; z += 2)
            {
                ProceduralMeshFactory.MakePrimitive($"ZebraE_{z}", PrimitiveType.Cube, lineMat, root.transform, new Vector3(9.5f, 0.008f, z), Vector3.zero, new Vector3(2.8f, 0.016f, 0.75f));
                ProceduralMeshFactory.MakePrimitive($"ZebraW_{z}", PrimitiveType.Cube, lineMat, root.transform, new Vector3(-9.5f, 0.008f, z), Vector3.zero, new Vector3(2.8f, 0.016f, 0.75f));
                ProceduralMeshFactory.MakePrimitive($"ZebraN_{z}", PrimitiveType.Cube, lineMat, root.transform, new Vector3(z, 0.008f, 9.5f), Vector3.zero, new Vector3(0.75f, 0.016f, 2.8f));
                ProceduralMeshFactory.MakePrimitive($"ZebraS_{z}", PrimitiveType.Cube, lineMat, root.transform, new Vector3(z, 0.008f, -9.5f), Vector3.zero, new Vector3(0.75f, 0.016f, 2.8f));
            }

            // Colorful stylized Indian multi-story buildings lining the crossroads!
            Color[] wallColors = { GamePalette.WallCream, GamePalette.WallOchre, GamePalette.WallTeal, GamePalette.WallTerracotta, GamePalette.WallMint, GamePalette.WallIndigo };
            string[] shopLabels = { "SHARMA KIRANA", "STATION ROAD", "BHARAT BAKERY", "GUPTA SWEETS", "NEW MEDICAL", "CHAI CORNER" };

            BuildRowBuildings(root.transform, new Vector3(-16, 0.16f, 20), 0f, wallColors, shopLabels, 0);
            BuildRowBuildings(root.transform, new Vector3(-28, 0.16f, 20), 0f, wallColors, shopLabels, 1);
            BuildRowBuildings(root.transform, new Vector3(16, 0.16f, 20), 0f, wallColors, shopLabels, 2);
            BuildRowBuildings(root.transform, new Vector3(28, 0.16f, 20), 0f, wallColors, shopLabels, 3);
            BuildRowBuildings(root.transform, new Vector3(-16, 0.16f, -20), 180f, wallColors, shopLabels, 4);
            BuildRowBuildings(root.transform, new Vector3(-28, 0.16f, -20), 180f, wallColors, shopLabels, 5);
            BuildRowBuildings(root.transform, new Vector3(18, 0.16f, -21), 180f, wallColors, shopLabels, 1);
            BuildRowBuildings(root.transform, new Vector3(30, 0.16f, -21), 180f, wallColors, shopLabels, 3);
            BuildRowBuildings(root.transform, new Vector3(-21, 0.16f, 34), 90f, wallColors, shopLabels, 2);
            BuildRowBuildings(root.transform, new Vector3(21, 0.16f, 34), -90f, wallColors, shopLabels, 0);
            BuildRowBuildings(root.transform, new Vector3(-21, 0.16f, -34), 90f, wallColors, shopLabels, 3);
            BuildRowBuildings(root.transform, new Vector3(21, 0.16f, -34), -90f, wallColors, shopLabels, 4);

            // Warm Indian streetlights at corners & sidewalks
            Vector3[] lampPositions =
            {
                new Vector3(-8.2f, 0.16f, 8.2f), new Vector3(8.2f, 0.16f, 8.2f),
                new Vector3(-8.2f, 0.16f, -8.2f), new Vector3(8.2f, 0.16f, -8.2f),
                new Vector3(-20f, 0.16f, 8.2f), new Vector3(20f, 0.16f, 8.2f),
                new Vector3(-20f, 0.16f, -8.2f), new Vector3(20f, 0.16f, -8.2f),
            };
            for (int i = 0; i < lampPositions.Length; i++)
                BuildStreetLamp(root.transform, lampPositions[i], darkMetal, bulbGlow, i < 4);

            // Shady Neem / Peepal trees
            BuildNeemTree(root.transform, new Vector3(-12.5f, 0.16f, 12.2f), 1.15f);
            BuildNeemTree(root.transform, new Vector3(13.5f, 0.16f, -12.5f), 1.0f);
            BuildNeemTree(root.transform, new Vector3(-13.0f, 0.16f, -12.8f), 0.92f);

            // Iconic parked yellow-green Auto-Rickshaw near the corner!
            BuildAutoRickshaw(root.transform, new Vector3(12.2f, 0.02f, 4.6f), -90f);
            BuildAutoRickshaw(root.transform, new Vector3(-14.5f, 0.02f, -4.6f), 90f);

            // Roadside painted bollards & bus stop canopy
            BuildBusStop(root.transform, new Vector3(13.2f, 0.16f, 11.2f));

            // Clean, upright Blender street props — BlenderAssetIntegrator preserves each FBX prefab's own baked import rotation!
            PlaceStreetProp(root.transform, "CrossroadsSignpost", "CrossroadsSign", new Vector3(-7.6f, 0.16f, 7.6f), 45f, 2.8f, true);
            PlaceStreetProp(root.transform, "StreetBench_NE", "Env_StreetBench_Desi", new Vector3(11.0f, 0.16f, 14.2f), 180f, 0.85f, true);
            PlaceStreetProp(root.transform, "StreetBench_SW", "Env_StreetBench_Desi", new Vector3(-12.2f, 0.16f, -15.2f), 0f, 0.85f, true);
            PlaceStreetProp(root.transform, "PostBox_SE", "Env_PostBox_Red", new Vector3(8.8f, 0.16f, -12.8f), -90f, 1.25f, true);
            PlaceStreetProp(root.transform, "PostBox_NW", "Env_PostBox_Red", new Vector3(-15.8f, 0.16f, 13.2f), 0f, 1.25f, true);
            PlaceStreetProp(root.transform, "Planter_NW_A", "Env_Planter_Marigold", new Vector3(-12.6f, 0.16f, 10.8f), 15f, 0.90f, true);
            PlaceStreetProp(root.transform, "Planter_NE_A", "Env_Planter_Marigold", new Vector3(9.6f, 0.16f, 11.2f), -20f, 0.90f, true);
            var chalkGo = PlaceStreetProp(root.transform, "ChalkboardMenu_Corner", "Prop_Chalkboard_ChaiMenu", new Vector3(-7.8f, 0.16f, 12.6f), 155f, 1.05f, true);
            if (chalkGo != null)
            {
                var sb = chalkGo.AddComponent<ChaiThela.Sprint1.CustomSignboardInteract>();
                sb.IsPriceBoard = true;
                sb.CustomTitle = "EK CUP AUR";
                sb.PromptLabel = "Chalkboard Menu";
            }
            PlaceStreetProp(root.transform, "Cycle_Parked_A", "Prop_Cycle_Desi", new Vector3(-14.2f, 0.16f, 14.2f), 72f, 1.05f, true);
            PlaceStreetProp(root.transform, "Scooter_Parked", "DeliveryScooter", new Vector3(-16.8f, 0.16f, 15.0f), 160f, 1.18f, true);
            PlaceStreetProp(root.transform, "DoodhCan_Corner", "Prop_DoodhCan_Milk", new Vector3(-11.9f, 0.16f, 11.8f), 30f, 0.62f, true);
            PlaceStreetProp(root.transform, "Dustbin_Corner_SE", "Dustbin", new Vector3(9.0f, 0.16f, -9.2f), 0f, 0.78f, true);
            PlaceStreetProp(root.transform, "Dustbin_Corner_NE", "Dustbin", new Vector3(9.2f, 0.16f, 9.8f), 0f, 0.78f, true);
            // Anchored cleanly between front-north streetlamps at (-8.2, 8.2) and (8.2, 8.2)
            PlaceStreetProp(root.transform, "StreetGarland_NW_NE", "Env_Overhead_FairLights_Span", new Vector3(0f, 3.65f, 8.2f), 0f, 16.4f, false, false);

            return root;
        }

        private static GameObject PlaceStreetProp(Transform parent, string name, string catalogKey, Vector3 pos, float yaw, float targetSize, bool addCollider, bool fitByHeight = true, Vector3 localEuler = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var visual = BlenderAssetIntegrator.TryAttachByKey(go, catalogKey, Vector3.zero, localEuler, targetSize, fitByHeight, disablePrimitiveRenderers: true);
            if (visual == null)
            {
                Object.DestroyImmediate(go);
                return null;
            }
            if (addCollider)
            {
                var col = go.AddComponent<BoxCollider>();
                float sx = targetSize * 0.65f;
                float sy = Mathf.Max(0.4f, targetSize);
                col.size = new Vector3(sx, sy, sx);
                col.center = new Vector3(0f, sy * 0.5f, 0f);
            }
            return go;
        }

        private static void BuildRowBuildings(Transform parent, Vector3 pos, float yaw, Color[] palette, string[] labels, int idx)
        {
            var b = new GameObject($"Building_{idx}_{labels[idx % labels.Length]}");
            b.transform.SetParent(parent, false);
            b.transform.position = pos;
            b.transform.rotation = Quaternion.Euler(0, yaw, 0);

            int floors = 2 + (idx % 2);
            float w = 9.2f + (idx % 2) * 1.4f;
            float d = 8.4f;
            float floorH = 3.25f;
            float totalH = floors * floorH;

            Color baseCol = palette[idx % palette.Length];
            Color trimCol = (idx % 2 == 0) ? GamePalette.WallCream : GamePalette.Marigold;
            Color awningCol = (idx % 3 == 0) ? GamePalette.Vermilion : (idx % 3 == 1 ? GamePalette.RoyalTeal : GamePalette.Saffron);

            var wallMat = GamePalette.MakeToon($"Mat_BWall_{idx}", baseCol, 0.15f, 0.03f, 0.004f);
            var trimMat = GamePalette.MakeToon($"Mat_BTrim_{idx}", trimCol, 0.12f, 0.04f, 0.003f);
            var shutterMat = GamePalette.MakeToon("Mat_Shutter", GamePalette.SteelDark, 0.12f, 0.18f, 0.002f);
            var winMat = GamePalette.MakeToon("Mat_Window", GamePalette.ShadowIndigo, 0.15f, 0.35f, 0.002f, GamePalette.WarmBulbGlow * 0.14f);
            var awningMat = GamePalette.MakeToon($"Mat_BAwning_{idx}", awningCol, 0.18f, 0.05f, 0.003f);
            var tankMat = GamePalette.MakeToon("Mat_WaterTank", GamePalette.OutlineInk, 0.1f, 0.15f, 0.003f);

            // Main block
            ProceduralMeshFactory.MakePrimitive("Body", PrimitiveType.Cube, wallMat, b.transform, new Vector3(0, totalH * 0.5f, 0), Vector3.zero, new Vector3(w, totalH, d), true);

            // Roof parapet rim
            ProceduralMeshFactory.MakePrimitive("Parapet", PrimitiveType.Cube, trimMat, b.transform, new Vector3(0, totalH + 0.35f, 0), Vector3.zero, new Vector3(w + 0.35f, 0.7f, d + 0.35f), true);

            // Ground-floor shutter & sloped shop awning
            ProceduralMeshFactory.MakePrimitive("Shutter", PrimitiveType.Cube, shutterMat, b.transform, new Vector3(0, 1.35f, -d * 0.5f - 0.06f), Vector3.zero, new Vector3(w * 0.56f, 2.5f, 0.14f));
            ProceduralMeshFactory.MakePrimitive("ShopAwning", PrimitiveType.Cube, awningMat, b.transform, new Vector3(0, 2.85f, -d * 0.5f - 0.85f), new Vector3(16, 0, 0), new Vector3(w * 0.72f, 0.14f, 1.75f));

            // Signboard panel above awning
            ProceduralMeshFactory.MakePrimitive("SignboardFrame", PrimitiveType.Cube, trimMat, b.transform, new Vector3(0, 3.45f, -d * 0.5f - 0.22f), Vector3.zero, new Vector3(w * 0.62f, 0.85f, 0.18f));
            ProceduralMeshFactory.MakePrimitive("SignboardFace", PrimitiveType.Cube, awningMat, b.transform, new Vector3(0, 3.45f, -d * 0.5f - 0.32f), Vector3.zero, new Vector3(w * 0.58f, 0.68f, 0.06f));

            // Upper floor ledges, windows & balconies
            for (int f = 1; f < floors; f++)
            {
                float fy = f * floorH;
                ProceduralMeshFactory.MakePrimitive($"Ledge_{f}", PrimitiveType.Cube, trimMat, b.transform, new Vector3(0, fy, -d * 0.5f - 0.25f), Vector3.zero, new Vector3(w + 0.2f, 0.22f, 0.55f));
                for (int wx = -1; wx <= 1; wx++)
                {
                    ProceduralMeshFactory.MakePrimitive($"Win_{f}_{wx}", PrimitiveType.Cube, winMat, b.transform, new Vector3(wx * 2.6f, fy + 1.45f, -d * 0.5f - 0.05f), Vector3.zero, new Vector3(1.3f, 1.45f, 0.12f));
                    ProceduralMeshFactory.MakePrimitive($"WinChajja_{f}_{wx}", PrimitiveType.Cube, trimMat, b.transform, new Vector3(wx * 2.6f, fy + 2.25f, -d * 0.5f - 0.35f), new Vector3(8, 0, 0), new Vector3(1.65f, 0.12f, 0.65f));
                }
            }

            // Iconic rooftop black Sintex-style water tank!
            ProceduralMeshFactory.MakePrimitive("WaterTank", PrimitiveType.Cylinder, tankMat, b.transform,
                new Vector3(w * 0.25f, totalH + 1.25f, d * 0.15f), Vector3.zero, new Vector3(1.45f, 0.85f, 1.45f));

            // Upgrade visual with real Blender CornerShop FBX & fit collider tightly to actual FBX bounds!
            string bKey = (idx % 2 == 0) ? "Building_CornerA" : "Building_CornerB";
            var bVis = BlenderAssetIntegrator.TryAttachByKey(b, bKey, Vector3.zero, new Vector3(0f, 180f, 0f), totalH, fitByHeight: true, disablePrimitiveRenderers: true);
            if (bVis != null)
            {
                var bodyCol = b.transform.Find("Body")?.GetComponent<BoxCollider>();
                if (bodyCol != null)
                {
                    var rs = bVis.GetComponentsInChildren<Renderer>(true);
                    if (rs.Length > 0)
                    {
                        Bounds wb = rs[0].bounds;
                        for (int ri = 1; ri < rs.Length; ri++) wb.Encapsulate(rs[ri].bounds);
                        Vector3 lc = bodyCol.transform.InverseTransformPoint(wb.center);
                        Vector3 ls = bodyCol.transform.lossyScale;
                        bodyCol.center = lc;
                        bodyCol.size = new Vector3(
                            ls.x != 0 ? wb.size.x / Mathf.Abs(ls.x) : wb.size.x,
                            ls.y != 0 ? wb.size.y / Mathf.Abs(ls.y) : wb.size.y,
                            ls.z != 0 ? wb.size.z / Mathf.Abs(ls.z) : wb.size.z) * 0.94f;
                    }
                }
            }
        }

        private static void BuildStreetLamp(Transform parent, Vector3 pos, Material metal, Material bulb, bool addPointLight)
        {
            var g = new GameObject("StreetLamp");
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            ProceduralMeshFactory.MakePrimitive("Pole", PrimitiveType.Cylinder, metal, g.transform, new Vector3(0, 2.7f, 0), Vector3.zero, new Vector3(0.14f, 2.7f, 0.14f), true);
            ProceduralMeshFactory.MakePrimitive("Arm", PrimitiveType.Cube, metal, g.transform, new Vector3(0, 5.25f, -0.55f), new Vector3(12, 0, 0), new Vector3(0.10f, 0.10f, 1.25f));
            ProceduralMeshFactory.MakePrimitive("LampHead", PrimitiveType.Sphere, bulb, g.transform, new Vector3(0, 5.05f, -1.05f), Vector3.zero, new Vector3(0.32f, 0.22f, 0.32f));
            BlenderAssetIntegrator.TryAttachByKey(g, "StreetLamp", Vector3.zero, Vector3.zero, 5.4f, fitByHeight: true, disablePrimitiveRenderers: true);
            if (addPointLight)
            {
                var lgo = new GameObject("LampLight");
                lgo.transform.SetParent(g.transform, false);
                lgo.transform.localPosition = new Vector3(0, 4.7f, -1.05f);
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = GamePalette.WarmBulbGlow;
                l.range = 13f;
                l.intensity = 1.6f;
            }
        }

        private static void BuildNeemTree(Transform parent, Vector3 pos, float scale)
        {
            var t = new GameObject("NeemTree");
            t.transform.SetParent(parent, false);
            t.transform.position = pos;
            t.transform.localScale = Vector3.one * scale;

            var bark = GamePalette.MakeToon("Mat_Bark", GamePalette.BarkBrown, 0.1f, 0.03f, 0.004f);
            var leafA = GamePalette.MakeToon("Mat_LeafA", GamePalette.FoliageGreen, 0.28f, 0.04f, 0.005f);
            var leafB = GamePalette.MakeToon("Mat_LeafB", GamePalette.FoliageLight, 0.28f, 0.04f, 0.005f);

            // Concrete tree platform ring (classic Indian footpath bench ring!)
            ProceduralMeshFactory.MakePrimitive("TreeRing", PrimitiveType.Cylinder, GamePalette.MakeToon("Mat_Ring", GamePalette.WallOchre), t.transform, new Vector3(0, 0.22f, 0), Vector3.zero, new Vector3(2.2f, 0.22f, 2.2f), true);
            ProceduralMeshFactory.MakePrimitive("Trunk", PrimitiveType.Cylinder, bark, t.transform, new Vector3(0, 1.85f, 0), new Vector3(2, 0, -3), new Vector3(0.46f, 1.85f, 0.46f), true);
            ProceduralMeshFactory.MakePrimitive("Canopy1", PrimitiveType.Sphere, leafA, t.transform, new Vector3(0, 4.35f, 0), Vector3.zero, new Vector3(3.4f, 2.2f, 3.3f));
            ProceduralMeshFactory.MakePrimitive("Canopy2", PrimitiveType.Sphere, leafB, t.transform, new Vector3(1.1f, 4.75f, 0.6f), Vector3.zero, new Vector3(2.2f, 1.7f, 2.1f));
            ProceduralMeshFactory.MakePrimitive("Canopy3", PrimitiveType.Sphere, leafA, t.transform, new Vector3(-1.0f, 4.2f, -0.7f), Vector3.zero, new Vector3(2.1f, 1.55f, 2.2f));
            BlenderAssetIntegrator.TryAttachByKey(t, "NeemTree", Vector3.zero, Vector3.zero, 5.8f, fitByHeight: true, disablePrimitiveRenderers: true);
        }

        private static void BuildAutoRickshaw(Transform parent, Vector3 pos, float yaw)
        {
            var auto = new GameObject("AutoRickshaw");
            auto.transform.SetParent(parent, false);
            auto.transform.position = pos;
            auto.transform.rotation = Quaternion.Euler(0, yaw, 0);

            var green = GamePalette.MakeToon("Mat_AutoGreen", GamePalette.MintFresh, 0.22f, 0.2f, 0.004f);
            var yellow = GamePalette.MakeToon("Mat_AutoYellow", GamePalette.Marigold, 0.25f, 0.16f, 0.004f);
            var dark = GamePalette.MakeToon("Mat_AutoDark", GamePalette.OutlineInk);
            var lamp = GamePalette.MakeToon("Mat_AutoLamp", GamePalette.WarmBulbGlow, 0.1f, 0.1f, 0f, GamePalette.WarmBulbGlow * 1.4f);

            ProceduralMeshFactory.MakePrimitive("LowerBody", PrimitiveType.Cube, green, auto.transform, new Vector3(0, 0.62f, 0), Vector3.zero, new Vector3(1.25f, 0.68f, 2.3f), true);
            ProceduralMeshFactory.MakePrimitive("Roof", PrimitiveType.Cube, yellow, auto.transform, new Vector3(0, 1.62f, -0.1f), Vector3.zero, new Vector3(1.28f, 0.18f, 2.0f));
            ProceduralMeshFactory.MakePrimitive("PostFL", PrimitiveType.Cylinder, dark, auto.transform, new Vector3(-0.56f, 1.25f, 0.85f), Vector3.zero, new Vector3(0.06f, 0.36f, 0.06f));
            ProceduralMeshFactory.MakePrimitive("PostFR", PrimitiveType.Cylinder, dark, auto.transform, new Vector3(0.56f, 1.25f, 0.85f), Vector3.zero, new Vector3(0.06f, 0.36f, 0.06f));
            ProceduralMeshFactory.MakePrimitive("PostBL", PrimitiveType.Cylinder, dark, auto.transform, new Vector3(-0.56f, 1.25f, -0.95f), Vector3.zero, new Vector3(0.06f, 0.36f, 0.06f));
            ProceduralMeshFactory.MakePrimitive("PostBR", PrimitiveType.Cylinder, dark, auto.transform, new Vector3(0.56f, 1.25f, -0.95f), Vector3.zero, new Vector3(0.06f, 0.36f, 0.06f));
            ProceduralMeshFactory.MakePrimitive("BackCover", PrimitiveType.Cube, yellow, auto.transform, new Vector3(0, 1.22f, -1.04f), Vector3.zero, new Vector3(1.24f, 0.62f, 0.12f));
            ProceduralMeshFactory.MakePrimitive("Headlight", PrimitiveType.Sphere, lamp, auto.transform, new Vector3(0, 0.68f, 1.18f), Vector3.zero, new Vector3(0.24f, 0.24f, 0.12f));
            ProceduralMeshFactory.MakePrimitive("WheelF", PrimitiveType.Cylinder, dark, auto.transform, new Vector3(0, 0.24f, 1.05f), new Vector3(0, 0, 90), new Vector3(0.46f, 0.1f, 0.46f));
            ProceduralMeshFactory.MakePrimitive("WheelBL", PrimitiveType.Cylinder, dark, auto.transform, new Vector3(-0.62f, 0.24f, -0.78f), new Vector3(0, 0, 90), new Vector3(0.46f, 0.1f, 0.46f));
            ProceduralMeshFactory.MakePrimitive("WheelBR", PrimitiveType.Cylinder, dark, auto.transform, new Vector3(0.62f, 0.24f, -0.78f), new Vector3(0, 0, 90), new Vector3(0.46f, 0.1f, 0.46f));
            BlenderAssetIntegrator.TryAttachByKey(auto, "AutoRickshaw", Vector3.zero, Vector3.zero, 1.85f, fitByHeight: true, disablePrimitiveRenderers: true);
        }

        private static void BuildBusStop(Transform parent, Vector3 pos)
        {
            var g = new GameObject("BusStopShelter");
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            var metal = GamePalette.MakeToon("Mat_BusMetal", GamePalette.RoyalTeal, 0.18f, 0.2f, 0.003f);
            var roof = GamePalette.MakeToon("Mat_BusRoof", GamePalette.Saffron, 0.18f, 0.08f, 0.003f);
            var bench = GamePalette.MakeToon("Mat_BusBench", GamePalette.Steel, 0.15f, 0.25f, 0.002f);

            ProceduralMeshFactory.MakePrimitive("Roof", PrimitiveType.Cube, roof, g.transform, new Vector3(0, 2.55f, 0), new Vector3(5, 0, 0), new Vector3(3.8f, 0.14f, 1.7f));
            ProceduralMeshFactory.MakePrimitive("Back", PrimitiveType.Cube, metal, g.transform, new Vector3(0, 1.3f, 0.72f), Vector3.zero, new Vector3(3.6f, 2.4f, 0.12f), true);
            ProceduralMeshFactory.MakePrimitive("Bench", PrimitiveType.Cube, bench, g.transform, new Vector3(0, 0.48f, 0.25f), Vector3.zero, new Vector3(2.8f, 0.1f, 0.55f), true);
            ProceduralMeshFactory.MakePrimitive("PostL", PrimitiveType.Cylinder, metal, g.transform, new Vector3(-1.65f, 1.25f, -0.6f), Vector3.zero, new Vector3(0.12f, 1.25f, 0.12f));
            ProceduralMeshFactory.MakePrimitive("PostR", PrimitiveType.Cylinder, metal, g.transform, new Vector3(1.65f, 1.25f, -0.6f), Vector3.zero, new Vector3(0.12f, 1.25f, 0.12f));
            BlenderAssetIntegrator.TryAttachByKey(g, "BusStop", Vector3.zero, Vector3.zero, 2.75f, fitByHeight: true, disablePrimitiveRenderers: true);
        }
    }
}
