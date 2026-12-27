using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ChaiThela.Core;

namespace ChaiThela.EditorTools
{
    /// <summary>
    /// One-click Studio Scale Showcase scene placing every asset side-by-side with a 1.72m vendor
    /// mannequin so proportions and consistent metric scale are unmistakably verifiable.
    /// Archived under Legacy tools for reference.
    /// </summary>
    public static class AssetShowcaseBuilder
    {
        public const string ShowcaseScenePath = "Assets/_Game/Scenes/AssetScaleShowcase.unity";

        [MenuItem("Chai Thela/3. Legacy (Archive)/Build Asset Scale Showcase Scene", false, 101)]
        public static void BuildShowcase()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var floorMat = GamePalette.MakeToon("Mat_ShowcaseFloor", GamePalette.WallCream, 0.08f, 0.04f, 0f);
            var gridMat = GamePalette.MakeToon("Mat_ShowcaseGrid", GamePalette.UiBrass, 0.1f, 0.05f, 0f);
            ProceduralMeshFactory.MakePrimitive("StudioFloor", PrimitiveType.Cube, floorMat, null, new Vector3(0, -0.05f, 0), Vector3.zero, new Vector3(22, 0.1f, 14), true);

            // 1-meter reference bars across back wall
            for (int x = -8; x <= 8; x++)
                ProceduralMeshFactory.MakePrimitive($"MeterTick_{x}", PrimitiveType.Cube, gridMat, null, new Vector3(x, 0.005f, -4.5f), Vector3.zero, new Vector3(0.03f, 0.01f, 9f));

            var sunGo = new GameObject("StudioKeyLight");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.45f;
            sun.color = GamePalette.Hex("#FFF0D4");
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(42, -32, 0);

            var root = new GameObject("AssetShowcase");

            // Row 1: Thela Big + Chatai + Furniture
            ExpandedThelaAssets.BuildBigThela(root.transform, new Vector3(-2.6f, 0, 1.5f));
            ExpandedThelaAssets.BuildChataiMat(root.transform, new Vector3(2.2f, 0, 1.5f));
            ExpandedFurnitureLights.BuildFoldingChair(root.transform, new Vector3(4.2f, 0, 1.4f));
            ExpandedFurnitureLights.BuildCharpaiBench(root.transform, new Vector3(5.6f, 0, 1.4f));

            // Row 2: Characters & Modular Vendor Clothes (1.72m exact height reference!)
            var vendor = ProceduralMeshFactory.BuildStylizedNpc("Char_Vendor", root.transform, GamePalette.SkinWarmA, GamePalette.KurtaCream, GamePalette.TrousersSlate, GamePalette.HairDark, 0);
            vendor.transform.localPosition = new Vector3(-4.5f, 0, -1.6f);
            ExpandedUtensilsFoodClothes.AttachVendorClothes(vendor);

            var commuter = ProceduralMeshFactory.BuildStylizedNpc("NPC_Commuter", root.transform, GamePalette.SkinWarmB, GamePalette.ShirtSky, GamePalette.TrousersSlate, GamePalette.HairDark, 0);
            commuter.transform.localPosition = new Vector3(-3.3f, 0, -1.6f);
            var aunty = ProceduralMeshFactory.BuildStylizedNpc("NPC_Aunty", root.transform, GamePalette.SkinWarmC, GamePalette.SareeMagenta, GamePalette.SareeMagenta, GamePalette.HairDark, 1);
            aunty.transform.localPosition = new Vector3(-2.1f, 0, -1.6f);
            var student = ProceduralMeshFactory.BuildStylizedNpc("NPC_Student", root.transform, GamePalette.SkinWarmA, GamePalette.HoodieMustard, GamePalette.TrousersSlate, GamePalette.HairDark, 2);
            student.transform.localPosition = new Vector3(-0.9f, 0, -1.6f);

            // Row 3: Elevated Display Table holding all small props (cups, kettle, utensils, street food, lamps, smartphone!)
            var plinth = ProceduralMeshFactory.MakePrimitive("PropPlinth", PrimitiveType.Cube, GamePalette.MakeToon("Mat_Plinth", GamePalette.AgedTeak),
                root.transform, new Vector3(3.2f, 0.42f, -1.6f), Vector3.zero, new Vector3(4.8f, 0.84f, 1.2f), true);
            var topY = 0.84f;

            ExpandedUtensilsFoodClothes.BuildKettle(root.transform, new Vector3(1.2f, topY, -1.6f));
            ExpandedUtensilsFoodClothes.BuildSteelTumbler(root.transform, new Vector3(1.55f, topY, -1.6f));
            ProceduralMeshFactory.MakePart("Cup_Kulhad", ProceduralMeshFactory.CreateKulhadMesh(), GamePalette.MakeToon("Mat_SKul", GamePalette.TerracottaCup), root.transform, new Vector3(1.75f, topY, -1.6f), Vector3.zero, Vector3.one);
            ProceduralMeshFactory.MakePart("Cup_CuttingGlass", ProceduralMeshFactory.CreateCuttingGlassMesh(), GamePalette.MakeToon("Mat_SCut", GamePalette.GlassTint), root.transform, new Vector3(1.92f, topY, -1.6f), Vector3.zero, Vector3.one);
            ExpandedUtensilsFoodClothes.BuildLadleAndStrainer(root.transform, new Vector3(2.25f, topY, -1.6f));
            ExpandedUtensilsFoodClothes.BuildStreetFoodSpread(root.transform, new Vector3(3.0f, topY, -1.6f));
            ExpandedFurnitureLights.BuildHurricaneLamp(root.transform, new Vector3(4.25f, topY, -1.6f));
            ExpandedFurnitureLights.BuildClayDiya(root.transform, new Vector3(4.55f, topY, -1.6f));
            ExpandedFurnitureLights.BuildSmartphone(root.transform, new Vector3(4.85f, topY, -1.6f));

            var camGo = new GameObject("ShowcaseCamera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0.4f, 3.2f, -7.8f);
            camGo.transform.LookAt(new Vector3(0.4f, 1.0f, 0.0f));
            camGo.AddComponent<Camera>().fieldOfView = 48f;

            EditorSceneManager.SaveScene(scene, ShowcaseScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[AssetShowcaseBuilder] Saved {ShowcaseScenePath}");
        }
    }
}
