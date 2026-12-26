using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Systemic;

namespace ChaiThela.Sprint1
{
    /// <summary>
    /// Nearby "Chai Godown & Asset Storeroom" placed right beside the player's sidewalk corner.
    /// Arranges all extra game assets cleanly into 4 organized zones (Cookware & Stoves,
    /// Display Cases & Dabbe, Counter Gadgets, and Street Furniture & Heavy Gear).
    /// Every tabletop item is pre-wired as a GrabbableItem + Systemic PlaceableItem so you can
    /// walk in, grab any item, and snap/place it onto your starter or upgraded carts!
    /// </summary>
    public static class TestingStorageRoomBuilder
    {
        public static GameObject Build(Transform parent, Vector3 origin)
        {
            var room = new GameObject("ChaiGodown_Storeroom");
            if (parent != null) room.transform.SetParent(parent, false);
            room.transform.position = origin;

            var floorMat = GamePalette.MakeToon("Mat_GodownFloor", new Color(0.28f, 0.25f, 0.23f), 0.12f, 0.05f, 0f);
            var wallMat  = GamePalette.MakeToon("Mat_GodownWall", new Color(0.84f, 0.77f, 0.67f), 0.12f, 0.04f, 0f);
            var roofMat  = GamePalette.MakeToon("Mat_GodownRoof", GamePalette.DarkWood, 0.10f, 0.04f, 0f);
            var tableMat = GamePalette.MakeToon("Mat_GodownTable", GamePalette.AgedTeak, 0.15f, 0.08f, 0.002f);
            var signMat  = GamePalette.MakeToon("Mat_GodownSign", GamePalette.UiEspresso, 0.14f, 0.08f, 0.002f);
            var brassMat = GamePalette.MakeToon("Mat_GodownBrass", GamePalette.Brass, 0.28f, 0.35f, 0.002f);

            // Clean open-front storeroom pavilion (faces -Z toward the street & starter cart!)
            ProceduralMeshFactory.MakePrimitive("Floor",     PrimitiveType.Cube, floorMat, room.transform, new Vector3(0f, 0.05f, 0f),    Vector3.zero, new Vector3(11.6f, 0.10f, 8.6f), true);
            ProceduralMeshFactory.MakePrimitive("BackWall",  PrimitiveType.Cube, wallMat,  room.transform, new Vector3(0f, 1.95f, 4.2f),  Vector3.zero, new Vector3(11.6f, 3.8f, 0.2f), true);
            ProceduralMeshFactory.MakePrimitive("LeftWall",  PrimitiveType.Cube, wallMat,  room.transform, new Vector3(-5.7f, 1.95f, 0f), Vector3.zero, new Vector3(0.2f, 3.8f, 8.6f), true);
            ProceduralMeshFactory.MakePrimitive("RightWall", PrimitiveType.Cube, wallMat,  room.transform, new Vector3(5.7f, 1.95f, 0f),  Vector3.zero, new Vector3(0.2f, 3.8f, 8.6f), true);
            ProceduralMeshFactory.MakePrimitive("Roof",      PrimitiveType.Cube, roofMat,  room.transform, new Vector3(0f, 3.90f, 0f),    Vector3.zero, new Vector3(12.0f, 0.16f, 9.0f), true);

            // Front wooden signboard beam ("CHAI GODOWN · STOREROOM")
            ProceduralMeshFactory.MakePrimitive("SignBoard", PrimitiveType.Cube, signMat,  room.transform, new Vector3(0f, 3.35f, -4.35f), Vector3.zero, new Vector3(5.2f, 0.62f, 0.12f), false);
            ProceduralMeshFactory.MakePrimitive("SignTrim",  PrimitiveType.Cube, brassMat, room.transform, new Vector3(0f, 3.35f, -4.40f), Vector3.zero, new Vector3(5.35f, 0.68f, 0.04f), false);

            // Warm interior ceiling lights (2 balanced pools)
            CreateRoomLight(room.transform, new Vector3(-2.6f, 3.45f, 0.4f));
            CreateRoomLight(room.transform, new Vector3( 2.6f, 3.45f, 0.4f));

            // 3 neatly arranged display tables (Back-Left, Back-Right, Center-Left) + Floor Bay (Front-Right)
            ProceduralMeshFactory.MakePrimitive("Table_ZoneA_Cookware", PrimitiveType.Cube, tableMat, room.transform, new Vector3(-2.55f, 0.45f, 2.75f), Vector3.zero, new Vector3(4.8f, 0.90f, 1.15f), true);
            ProceduralMeshFactory.MakePrimitive("Table_ZoneB_Cases",    PrimitiveType.Cube, tableMat, room.transform, new Vector3( 2.55f, 0.45f, 2.75f), Vector3.zero, new Vector3(4.8f, 0.90f, 1.15f), true);
            ProceduralMeshFactory.MakePrimitive("Table_ZoneC_Gadgets",  PrimitiveType.Cube, tableMat, room.transform, new Vector3(-2.55f, 0.45f, 0.15f), Vector3.zero, new Vector3(4.8f, 0.90f, 1.15f), true);

            // ZONE A: Cookware & Stoves Table (CookwareAndKettle)
            string[] zoneA =
            {
                "GasStove_1Burner", "GasStove_2Burner", "GasStove_4Burner",
                "Patila", "Prop_Ketli_Thermos_V2", "Utensil_Tiffin_3Tier", "Utensil_Tiffin_4Tier"
            };
            PopulateTableRow(room.transform, zoneA, -4.65f, -0.45f, 0.90f, 2.75f, ProductCategory.CookwareAndKettle, ItemSizeTier.Medium, 2.6f);

            // ZONE B: Display Cases, Jugs & Dabbe Table (DisplayCase / JugAndBottle / DabbaAndCup)
            string[] zoneB =
            {
                "EmptyDisplayCase_Small", "EmptyDisplayCase_Large",
                "MilkJug", "WaterJug",
                "Utensil_Dabba_Small", "Utensil_Dabba_Medium", "Utensil_Dabba_Large"
            };
            for (int i = 0; i < zoneB.Length; i++)
            {
                float x = Mathf.Lerp(0.55f, 4.65f, zoneB.Length <= 1 ? 0.5f : (float)i / (zoneB.Length - 1));
                string key = zoneB[i];
                bool isCase = key.Contains("DisplayCase");
                bool isJug = key.Contains("Jug");
                var cat = isCase ? ProductCategory.DisplayCase
                        : isJug  ? ProductCategory.JugAndBottle
                        : ProductCategory.DabbaAndCup;
                var size = isCase ? ItemSizeTier.Large : ItemSizeTier.Small;
                float kg = isCase ? 5.5f : isJug ? 2.4f : 1.0f;
                float visScale = isCase ? 0.36f : 0.22f;
                SpawnStoreroomProp(room.transform, key, new Vector3(x, 0.90f, 2.75f), visScale, true, cat, size, kg);
            }

            // ZONE C: Counter Gadgets, Plates & Spare Utensils Table
            string[] zoneC =
            {
                "Prop_BrassBell_Counter", "CashNoteJar", "UPI_Soundbox", "ServingTray",
                "MortarPestle", "Utensil_Plate_Small", "Utensil_Plate_Large", "Prop_Bulb_Warm_ON"
            };
            PopulateTableRow(room.transform, zoneC, -4.65f, -0.45f, 0.90f, 0.15f, ProductCategory.DabbaAndCup, ItemSizeTier.Small, 0.9f);

            // ZONE D: Floor Bay — Extra Seating (claimable SeatSpots!), Street Props & Heavy Equipment
            string[] floorKeys =
            {
                "PlasticStool", "FoldingChair", "WoodenTable",
                "Dishwasher_Small", "WaterPurifier", "Prop_DoodhCan_Milk",
                "Env_Planter_Marigold", "Prop_UsedGlass_Crate"
            };
            for (int i = 0; i < floorKeys.Length; i++)
            {
                int colIdx = i % 4;
                int rowIdx = i / 4;
                float x = Mathf.Lerp(0.65f, 4.55f, colIdx / 3f);
                float z = rowIdx == 0 ? 0.55f : -1.55f;
                string key = floorKeys[i];
                float sz = key.Contains("Stool") ? 0.43f : key.Contains("Chair") ? 0.84f : 0.68f;
                bool grabbable = key == "PlasticStool" || key == "FoldingChair" || key == "WoodenTable" || key == "Prop_DoodhCan_Milk";
                var prop = SpawnStoreroomProp(room.transform, key, new Vector3(x, 0.10f, z), sz, grabbable,
                    ProductCategory.General, ItemSizeTier.Large, 4.5f, floorFurniture: grabbable);
                if (prop != null && (key == "PlasticStool" || key == "FoldingChair"))
                {
                    var seat = prop.AddComponent<SeatSpot>();
                    seat.SeatHeight = key == "FoldingChair" ? 0.46f : 0.42f;
                }
            }

            return room;
        }

        private static void CreateRoomLight(Transform parent, Vector3 localPos)
        {
            var go = new GameObject("GodownLight");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.93f, 0.80f);
            l.range = 14f;
            l.intensity = 1.45f;
        }

        private static void PopulateTableRow(Transform parent, string[] keys, float xMin, float xMax, float y, float z,
            ProductCategory category, ItemSizeTier sizeTier, float weightKg)
        {
            for (int i = 0; i < keys.Length; i++)
            {
                float x = Mathf.Lerp(xMin, xMax, keys.Length <= 1 ? 0.5f : (float)i / (keys.Length - 1));
                float sz = keys[i].Contains("Plate") ? 0.06f
                         : keys[i].Contains("Bulb") ? 0.14f
                         : keys[i].Contains("Stove") ? 0.30f : 0.22f;
                SpawnStoreroomProp(parent, keys[i], new Vector3(x, y, z), sz, true, category, sizeTier, weightKg);
            }
        }

        private static GameObject SpawnStoreroomProp(Transform parent, string catalogKey, Vector3 localPos, float size,
            bool makeGrabbable, ProductCategory category, ItemSizeTier sizeTier, float weightKg, bool floorFurniture = false)
        {
            var go = new GameObject($"Storeroom_{catalogKey}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            bool center = catalogKey != "Patila";
            var vis = BlenderAssetIntegrator.TryAttachByKey(go, catalogKey, Vector3.zero, Vector3.zero, size, true, false, centerXZ: center);
            if (vis == null) { Object.DestroyImmediate(go); return null; }

            var col = go.AddComponent<BoxCollider>();
            float box = Mathf.Max(0.16f, size);
            col.size = new Vector3(box, box, box);
            col.center = new Vector3(0f, box * 0.5f, 0f);

            if (makeGrabbable)
            {
                var rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                var grab = go.AddComponent<GrabbableItem>();
                grab.DisplayName = catalogKey.Replace("_", " ");
                grab.Kind = floorFurniture ? ToolKind.Furniture
                          : catalogKey == "MilkJug" ? ToolKind.MilkJug
                          : catalogKey == "WaterJug" ? ToolKind.WaterJug
                          : ToolKind.None;
                grab.PlaceableOnFloor = floorFurniture;
                grab.HeldLocalPos = floorFurniture ? new Vector3(0.0f, -0.35f, 0.90f) : new Vector3(0.28f, -0.22f, 0.52f);

                if (!floorFurniture)
                {
                    var place = go.AddComponent<PlaceableItem>();
                    place.ItemId = $"store_{catalogKey.ToLowerInvariant()}";
                    place.Category = category;
                    place.SizeTier = sizeTier;
                    place.EmptyWeightKg = weightKg;
                    place.FootprintMeters = new Vector2(box, box);
                    place.CaptureVisualBase();
                }
            }
            return go;
        }
    }
}
