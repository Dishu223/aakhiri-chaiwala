#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Gameplay;
using ChaiThela.Systemic.Foundation;
using ChaiThela.Systemic.Plates;

namespace ChaiThela.EditorTools.Systemic
{
    /// <summary>
    /// Step 1 Editor Tools for Plain Plate (260mm):
    /// 1. `Chai Thela -> Step 1: Spawn Plain Plate Test Bench`
    ///    Spawns 2 Steel Plates (stackable), 1 Breakable Ceramic Plate, an unscaled 3-Slot Plate Shelf,
    ///    and an unscaled Mini Fridge Thermal Zone right in the active scene at unified real-world scale.
    /// 2. `Chai Thela -> Step 1: Auto-Wire Patila Lid Receivers In Scene`
    ///    Attaches PatilaLidReceiver to every ChaiPatila in the open scene so 260mm plates cover them.
    /// </summary>
    public static class PlainPlateSetupEditor
    {
        private const string PlainPlateProfilePath = "Assets/_Game/Data/AssetProfiles/Profile_PlainPlate.asset";

        [MenuItem("Chai Thela/Step 1: Spawn Plain Plate Test Bench")]
        public static void SpawnPlainPlateTestBench()
        {
            var profile = AssetDatabase.LoadAssetAtPath<AssetItemProfileSO>(PlainPlateProfilePath);

            var root = new GameObject("Step1_PlainPlate_TestBench");
            Undo.RegisterCreatedObjectUndo(root, "Spawn Step 1 Plain Plate Test Bench");

            Vector3 basePos = new Vector3(2.2f, 0.0f, 1.5f);
            root.transform.position = basePos;

            // Counter table (1.2m x 0.85m x 0.60m real-world)
            var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.name = "TestCounter_1200x850x600mm";
            table.transform.SetParent(root.transform, false);
            table.transform.localPosition = new Vector3(0f, 0.425f, 0f);
            table.transform.localScale = new Vector3(1.20f, 0.85f, 0.60f);
            var tableRend = table.GetComponent<Renderer>();
            if (tableRend != null)
                tableRend.sharedMaterial = GamePalette.MakeToon("Mat_TestCounter", new Color(0.55f, 0.39f, 0.25f, 1f), 0.25f, 0.35f, 0.002f);

            // Spawn 2 Steel Plain Plates (260mm) for stacking, carrying, shelf, dishwasher, and Patila lid tests
            var plateA = PlainPlateItem.SpawnPlainPlate(basePos + new Vector3(-0.35f, 0.87f, 0f), profile, breakableCeramic: false);
            plateA.name = "PlainPlate_Steel_A";
            plateA.transform.SetParent(root.transform, true);

            var plateB = PlainPlateItem.SpawnPlainPlate(basePos + new Vector3(0.0f, 0.87f, 0f), profile, breakableCeramic: false);
            plateB.name = "PlainPlate_Steel_B";
            plateB.transform.SetParent(root.transform, true);

            // Spawn 1 Breakable Ceramic Plate (260mm) for throw-shatter testing!
            var ceramicPlate = PlainPlateItem.SpawnPlainPlate(basePos + new Vector3(0.35f, 0.87f, 0f), profile, breakableCeramic: true);
            ceramicPlate.name = "PlainPlate_Ceramic_Breakable";
            ceramicPlate.transform.SetParent(root.transform, true);

            // Unscaled (1,1,1) Plate Shelf Zone with scaled visual mesh child
            var shelfRoot = new GameObject("PlateShelfZone_3Slots");
            shelfRoot.transform.SetParent(root.transform, false);
            shelfRoot.transform.localPosition = new Vector3(0f, 1.32f, -0.18f);
            var shelfCol = shelfRoot.AddComponent<BoxCollider>();
            shelfCol.size = new Vector3(1.00f, 0.06f, 0.36f);
            shelfRoot.AddComponent<ShelfPlateZone>();

            var shelfMesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shelfMesh.name = "ShelfVisual";
            Object.DestroyImmediate(shelfMesh.GetComponent<Collider>());
            shelfMesh.transform.SetParent(shelfRoot.transform, false);
            shelfMesh.transform.localScale = new Vector3(1.00f, 0.04f, 0.36f);

            // Unscaled (1,1,1) Mini Fridge Thermal Zone (550mm x 840mm x 550mm real-world!) with scaled visual child
            var fridgeRoot = new GameObject("MiniFridgeZone_550x840x550mm");
            fridgeRoot.transform.SetParent(root.transform, false);
            fridgeRoot.transform.localPosition = new Vector3(0.95f, 0.0f, 0f);
            var fridgeCol = fridgeRoot.AddComponent<BoxCollider>();
            fridgeCol.center = new Vector3(0f, 0.42f, 0f);
            fridgeCol.size = new Vector3(0.55f, 0.84f, 0.55f);
            fridgeRoot.AddComponent<FridgeThermalZone>();

            var fridgeMesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fridgeMesh.name = "FridgeVisual";
            Object.DestroyImmediate(fridgeMesh.GetComponent<Collider>());
            fridgeMesh.transform.SetParent(fridgeRoot.transform, false);
            fridgeMesh.transform.localPosition = new Vector3(0f, 0.42f, 0f);
            fridgeMesh.transform.localScale = new Vector3(0.55f, 0.84f, 0.55f);
            var fridgeRend = fridgeMesh.GetComponent<Renderer>();
            if (fridgeRend != null)
                fridgeRend.sharedMaterial = GamePalette.MakeToon("Mat_MiniFridge", new Color(0.86f, 0.90f, 0.94f, 1f), 0.25f, 0.45f, 0.002f);

            Selection.activeGameObject = root;
            Debug.Log("[Step 1 Plain Plate] Spawned Plain Plate Test Bench (2 Steel Plates, 1 Breakable Ceramic Plate, unscaled 3-Slot Shelf, unscaled Mini Fridge 550x840x550mm).");
        }

        [MenuItem("Chai Thela/Step 1: Auto-Wire Patila Lid Receivers In Scene")]
        public static void AutoWirePatilaLidReceivers()
        {
            var patilas = Object.FindObjectsByType<ChaiPatila>(FindObjectsSortMode.None);
            int added = 0;
            for (int i = 0; i < patilas.Length; i++)
            {
                var p = patilas[i];
                if (p == null) continue;
                if (p.GetComponent<PatilaLidReceiver>() == null)
                {
                    Undo.AddComponent<PatilaLidReceiver>(p.gameObject);
                    added++;
                }
            }
            Debug.Log($"[Step 1 Plain Plate] Auto-wired PatilaLidReceiver on {added} ChaiPatila object(s) (checked {patilas.Length}).");
        }
    }
}
#endif
