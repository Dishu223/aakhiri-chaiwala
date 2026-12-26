using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;

namespace ChaiThela.Sprint1
{
    /// <summary>
    /// Temporary interactive Testing Storage Room placed on the NE edge of the map.
    /// Showcases ALL exported Blender assets neatly spaced on lit tables & shelves so the player
    /// can walk in, inspect scale/orientation, interact, and grab items directly for testing!
    /// </summary>
    public static class TestingStorageRoomBuilder
    {
        public static GameObject Build(Transform parent, Vector3 origin)
        {
            var room = new GameObject("TestingStorageRoom_TEMP");
            if (parent != null) room.transform.SetParent(parent, false);
            room.transform.position = origin;

            var floorMat = GamePalette.MakeToon("Mat_TestFloor", new Color(0.28f, 0.26f, 0.25f), 0.12f, 0.05f, 0f);
            var wallMat = GamePalette.MakeToon("Mat_TestWall", new Color(0.86f, 0.80f, 0.72f), 0.12f, 0.04f, 0f);
            var tableMat = GamePalette.MakeToon("Mat_TestTable", GamePalette.AgedTeak, 0.15f, 0.08f, 0.002f);

            // Clean open-front pavilion floor + back/side walls + warm ceiling light
            ProceduralMeshFactory.MakePrimitive("Floor", PrimitiveType.Cube, floorMat, room.transform, new Vector3(0f, 0.05f, 0f), Vector3.zero, new Vector3(14f, 0.10f, 10f), true);
            ProceduralMeshFactory.MakePrimitive("BackWall", PrimitiveType.Cube, wallMat, room.transform, new Vector3(0f, 2.1f, -4.9f), Vector3.zero, new Vector3(14f, 4.2f, 0.2f), true);
            ProceduralMeshFactory.MakePrimitive("LeftWall", PrimitiveType.Cube, wallMat, room.transform, new Vector3(-6.9f, 2.1f, 0f), Vector3.zero, new Vector3(0.2f, 4.2f, 10f), true);
            ProceduralMeshFactory.MakePrimitive("RightWall", PrimitiveType.Cube, wallMat, room.transform, new Vector3(6.9f, 2.1f, 0f), Vector3.zero, new Vector3(0.2f, 4.2f, 10f), true);

            var lightGo = new GameObject("RoomLight");
            lightGo.transform.SetParent(room.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 3.6f, 0f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.94f, 0.82f);
            l.range = 18f;
            l.intensity = 1.6f;

            // Long display tables for interactive grab/inspect testing
            ProceduralMeshFactory.MakePrimitive("DisplayTable_Front", PrimitiveType.Cube, tableMat, room.transform, new Vector3(0f, 0.45f, -1.2f), Vector3.zero, new Vector3(11.5f, 0.90f, 1.1f), true);
            ProceduralMeshFactory.MakePrimitive("DisplayTable_Back", PrimitiveType.Cube, tableMat, room.transform, new Vector3(0f, 0.45f, -3.5f), Vector3.zero, new Vector3(11.5f, 0.90f, 1.1f), true);

            // Row 1 (front table, grabbable utensils & Sprint 2 props!)
            string[] frontKeys =
            {
                "Patila", "MilkJug", "WaterJug", "MortarPestle", "ServingTray", "TeaSpoon",
                "Cup_Kulhad", "Cup_CuttingGlass", "Cup_Paper",
                "Ing_ChaiPatti", "Ing_Sugar", "Ing_Gud", "Ing_KaliMirch", "Ing_Adrak", "Ing_Elaichi",
                "Prop_Ketli_Thermos_V2", "Prop_BrassBell_Counter", "Prop_UsedGlass_Crate", "CashNoteJar", "UPI_Soundbox"
            };
            float frontSpan = 10.6f;
            for (int i = 0; i < frontKeys.Length; i++)
            {
                float x = -frontSpan * 0.5f + (frontSpan / Mathf.Max(1, frontKeys.Length - 1)) * i;
                SpawnTestProp(room.transform, frontKeys[i], new Vector3(x, 0.90f, -1.2f), 0.22f, makeGrabbable: true);
            }

            // Row 2 (back table, ExpansionPack utensils & stoves!)
            string[] backKeys =
            {
                "Utensil_Plate_Small", "Utensil_Plate_Large", "Utensil_Tiffin_3Tier", "Utensil_Tiffin_4Tier",
                "Utensil_Dabba_Small", "Utensil_Dabba_Medium", "Utensil_Dabba_Large",
                "GasStove_1Burner", "GasStove_2Burner", "GasStove_4Burner", "GasStove_5Burner",
                "EmptyDisplayCase_Small", "EmptyDisplayCase_Large", "Prop_Bulb_Warm_ON", "Prop_Bulb_Warm_OFF"
            };
            for (int i = 0; i < backKeys.Length; i++)
            {
                float x = -frontSpan * 0.5f + (frontSpan / Mathf.Max(1, backKeys.Length - 1)) * i;
                float s = backKeys[i].Contains("Plate") ? 0.045f : backKeys[i].Contains("Bulb") ? 0.14f : 0.28f;
                SpawnTestProp(room.transform, backKeys[i], new Vector3(x, 0.90f, -3.5f), s, makeGrabbable: true);
            }

            // Floor showcase row (furniture, street props & cosmetics!)
            string[] floorKeys =
            {
                "FoldingChair", "PlasticStool", "WoodenTable", "Dustbin",
                "Env_StreetBench_Desi", "Env_PostBox_Red", "Env_Planter_Marigold",
                "Prop_DoodhCan_Milk", "Prop_Cycle_Desi", "Char_IndieDog_Standing",
                "Dishwasher_Small", "WaterPurifier"
            };
            for (int i = 0; i < floorKeys.Length; i++)
            {
                float x = -5.6f + (11.2f / Mathf.Max(1, floorKeys.Length - 1)) * i;
                SpawnTestProp(room.transform, floorKeys[i], new Vector3(x, 0.10f, 2.2f), 0.72f, makeGrabbable: false);
            }

            return room;
        }

        private static void SpawnTestProp(Transform parent, string catalogKey, Vector3 localPos, float size, bool makeGrabbable)
        {
            var go = new GameObject($"TestAsset_{catalogKey}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            bool center = catalogKey != "Patila";
            var vis = BlenderAssetIntegrator.TryAttachByKey(go, catalogKey, Vector3.zero, Vector3.zero, size, true, false, centerXZ: center);
            if (vis == null) { Object.DestroyImmediate(go); return; }

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(Mathf.Max(0.16f, size), Mathf.Max(0.16f, size), Mathf.Max(0.16f, size));
            col.center = new Vector3(0f, col.size.y * 0.5f, 0f);

            if (makeGrabbable)
            {
                var rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                var grab = go.AddComponent<GrabbableItem>();
                grab.DisplayName = catalogKey.Replace("_", " ");
                grab.Kind = ToolKind.Furniture;
                grab.PlaceableOnFloor = true;
                grab.HeldLocalPos = new Vector3(0.28f, -0.22f, 0.52f);
            }
        }
    }
}
