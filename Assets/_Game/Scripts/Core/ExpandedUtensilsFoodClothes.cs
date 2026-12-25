using UnityEngine;

namespace ChaiThela.Core
{
    /// <summary>
    /// Extended stylized Indian utensils (kettle, steel tumbler, kalchhi ladle, channi strainer,
    /// chimta tongs, okhli-musal mortar & pestle), street foods (bread pakoda, bun maska, poha bowl,
    /// chutney bottles), and modular character clothes (gamchha towel, apron, Nehru jacket, topi).
    /// Sized strictly from AssetScaleSpec.
    /// </summary>
    public static class ExpandedUtensilsFoodClothes
    {
        public static GameObject BuildKettle(Transform parent, Vector3 localPos)
        {
            var root = new GameObject("Prop_Kettle_Aluminum");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.AddComponent<BlenderAssetSlot>().AssetName = "Prop_Kettle_Aluminum";

            var alum = GamePalette.MakeToon("Mat_KettleAlum", GamePalette.Steel, 0.28f, 0.45f, 0.0028f);
            var wood = GamePalette.MakeToon("Mat_KettleWood", GamePalette.DarkWood, 0.14f, 0.06f, 0.002f);

            var profile = new[]
            {
                new Vector2(0.00f, 0.00f), new Vector2(0.088f, 0.00f), new Vector2(0.105f, 0.04f),
                new Vector2(0.102f, 0.11f), new Vector2(0.072f, 0.165f), new Vector2(0.056f, 0.185f),
                new Vector2(0.064f, 0.195f), new Vector2(0.048f, 0.195f), new Vector2(0.00f, 0.182f)
            };
            ProceduralMeshFactory.MakePart("Body", ProceduralMeshFactory.CreateLathe("Mesh_Kettle", profile, 24), alum, root.transform, Vector3.zero, Vector3.zero, Vector3.one);
            ProceduralMeshFactory.MakePrimitive("Spout", PrimitiveType.Cylinder, alum, root.transform, new Vector3(0, 0.125f, 0.108f), new Vector3(48, 0, 0), new Vector3(0.036f, 0.072f, 0.036f));
            ProceduralMeshFactory.MakePrimitive("LidKnob", PrimitiveType.Sphere, wood, root.transform, new Vector3(0, 0.212f, 0), Vector3.zero, Vector3.one * 0.034f);
            ProceduralMeshFactory.MakePrimitive("BailPostL", PrimitiveType.Cylinder, alum, root.transform, new Vector3(-0.085f, 0.165f, 0), Vector3.zero, new Vector3(0.015f, 0.065f, 0.015f));
            ProceduralMeshFactory.MakePrimitive("BailPostR", PrimitiveType.Cylinder, alum, root.transform, new Vector3(0.085f, 0.165f, 0), Vector3.zero, new Vector3(0.015f, 0.065f, 0.015f));
            ProceduralMeshFactory.MakePrimitive("BailGrip", PrimitiveType.Cylinder, wood, root.transform, new Vector3(0, 0.23f, 0), new Vector3(0, 0, 90), new Vector3(0.026f, 0.09f, 0.026f));
            return root;
        }

        public static GameObject BuildSteelTumbler(Transform parent, Vector3 localPos)
        {
            var root = new GameObject("Cup_SteelTumbler");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.AddComponent<BlenderAssetSlot>().AssetName = "Cup_SteelTumbler";

            var steel = GamePalette.MakeToon("Mat_TumblerSteel", GamePalette.Steel, 0.30f, 0.50f, 0.002f);
            var profile = new[]
            {
                new Vector2(0.00f, 0.00f), new Vector2(0.026f, 0.00f), new Vector2(0.036f, 0.096f),
                new Vector2(0.041f, 0.104f), new Vector2(0.038f, 0.106f), new Vector2(0.033f, 0.096f),
                new Vector2(0.024f, 0.01f), new Vector2(0.00f, 0.008f)
            };
            ProceduralMeshFactory.MakePart("TumblerMesh", ProceduralMeshFactory.CreateLathe("Mesh_Tumbler", profile, 22), steel, root.transform, Vector3.zero, Vector3.zero, Vector3.one);
            return root;
        }

        public static GameObject BuildLadleAndStrainer(Transform parent, Vector3 localPos)
        {
            var root = new GameObject("Utensils_RackSet");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            var steel = GamePalette.MakeToon("Mat_UtensilSteel", GamePalette.Steel, 0.28f, 0.48f, 0.002f);
            var meshDark = GamePalette.MakeToon("Mat_StrainerMesh", GamePalette.SteelDark, 0.15f, 0.25f, 0.001f);

            // Kalchhi (pouring ladle)
            var ladle = new GameObject("Prop_Ladle_Chai");
            ladle.transform.SetParent(root.transform, false);
            ladle.AddComponent<BlenderAssetSlot>().AssetName = "Prop_Ladle_Chai";
            ProceduralMeshFactory.MakePrimitive("Handle", PrimitiveType.Cylinder, steel, ladle.transform, new Vector3(0, 0.16f, 0), new Vector3(0, 0, 8), new Vector3(0.014f, 0.16f, 0.014f));
            ProceduralMeshFactory.MakePrimitive("Scoop", PrimitiveType.Sphere, steel, ladle.transform, new Vector3(0.025f, 0.022f, 0), Vector3.zero, new Vector3(0.075f, 0.042f, 0.075f));

            // Channi (tea strainer)
            var channi = new GameObject("Prop_Strainer_Channi");
            channi.transform.SetParent(root.transform, false);
            channi.transform.localPosition = new Vector3(0.16f, 0, 0);
            channi.AddComponent<BlenderAssetSlot>().AssetName = "Prop_Strainer_Channi";
            ProceduralMeshFactory.MakePrimitive("Rim", PrimitiveType.Cylinder, steel, channi.transform, new Vector3(0, 0.032f, 0), Vector3.zero, new Vector3(0.095f, 0.014f, 0.095f));
            ProceduralMeshFactory.MakePrimitive("Basket", PrimitiveType.Sphere, meshDark, channi.transform, new Vector3(0, 0.024f, 0), Vector3.zero, new Vector3(0.082f, 0.042f, 0.082f));
            ProceduralMeshFactory.MakePrimitive("Handle", PrimitiveType.Cube, steel, channi.transform, new Vector3(0, 0.035f, -0.095f), Vector3.zero, new Vector3(0.018f, 0.008f, 0.12f));

            // Okhli-Musal (Mortar & Pestle for crushing adrak & elaichi!)
            var mortar = new GameObject("Prop_MortarPestle");
            mortar.transform.SetParent(root.transform, false);
            mortar.transform.localPosition = new Vector3(0.36f, 0, 0);
            mortar.AddComponent<BlenderAssetSlot>().AssetName = "Prop_MortarPestle";
            var brass = GamePalette.MakeToon("Mat_MortarBrass", GamePalette.Brass, 0.25f, 0.45f, 0.002f);
            ProceduralMeshFactory.MakePrimitive("Base", PrimitiveType.Cylinder, brass, mortar.transform, new Vector3(0, 0.055f, 0), Vector3.zero, new Vector3(0.105f, 0.055f, 0.105f));
            ProceduralMeshFactory.MakePrimitive("Pestle", PrimitiveType.Cylinder, brass, mortar.transform, new Vector3(0.015f, 0.115f, 0), new Vector3(0, 0, -28), new Vector3(0.024f, 0.075f, 0.024f));

            return root;
        }

        public static GameObject BuildStreetFoodSpread(Transform parent, Vector3 localPos)
        {
            var root = new GameObject("Food_IndianSpread");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            var leafPlate = GamePalette.MakeToon("Mat_LeafPlate", GamePalette.ElaichiGreen, 0.18f, 0.04f, 0.002f);
            var golden = GamePalette.MakeToon("Mat_FriedGold", GamePalette.Saffron, 0.22f, 0.1f, 0.002f);
            var bunMat = GamePalette.MakeToon("Mat_Bun", GamePalette.WallOchre, 0.2f, 0.06f, 0.002f);
            var butterMat = GamePalette.MakeToon("Mat_Butter", GamePalette.ChaiMilk, 0.15f, 0.15f, 0f);
            var pohaMat = GamePalette.MakeToon("Mat_PohaYellow", GamePalette.Marigold, 0.2f, 0.05f, 0.001f);

            // Bread Pakoda plate
            var bp = new GameObject("Prop_BreadPakoda");
            bp.transform.SetParent(root.transform, false);
            bp.AddComponent<BlenderAssetSlot>().AssetName = "Prop_BreadPakoda";
            ProceduralMeshFactory.MakePrimitive("Plate", PrimitiveType.Cylinder, leafPlate, bp.transform, new Vector3(0, 0.008f, 0), Vector3.zero, new Vector3(0.18f, 0.008f, 0.18f));
            ProceduralMeshFactory.MakePrimitive("Slice", PrimitiveType.Cube, golden, bp.transform, new Vector3(0, 0.032f, 0), new Vector3(0, 22, 0), new Vector3(0.10f, 0.035f, 0.10f));

            // Bun Maska
            var bm = new GameObject("Prop_BunMaska");
            bm.transform.SetParent(root.transform, false);
            bm.transform.localPosition = new Vector3(0.24f, 0, 0);
            bm.AddComponent<BlenderAssetSlot>().AssetName = "Prop_BunMaska";
            ProceduralMeshFactory.MakePrimitive("Bun", PrimitiveType.Sphere, bunMat, bm.transform, new Vector3(0, 0.032f, 0), Vector3.zero, new Vector3(0.12f, 0.065f, 0.12f));
            ProceduralMeshFactory.MakePrimitive("Butter", PrimitiveType.Cube, butterMat, bm.transform, new Vector3(0, 0.034f, 0), Vector3.zero, new Vector3(0.124f, 0.012f, 0.124f));

            // Poha bowl
            var poha = new GameObject("Prop_PohaBowl");
            poha.transform.SetParent(root.transform, false);
            poha.transform.localPosition = new Vector3(0.48f, 0, 0);
            poha.AddComponent<BlenderAssetSlot>().AssetName = "Prop_PohaBowl";
            ProceduralMeshFactory.MakePrimitive("Bowl", PrimitiveType.Cylinder, GamePalette.MakeToon("Mat_Bowl", GamePalette.Steel), poha.transform, new Vector3(0, 0.028f, 0), Vector3.zero, new Vector3(0.16f, 0.028f, 0.16f));
            ProceduralMeshFactory.MakePrimitive("PohaMound", PrimitiveType.Sphere, pohaMat, poha.transform, new Vector3(0, 0.048f, 0), Vector3.zero, new Vector3(0.14f, 0.035f, 0.14f));

            // Green & Tamarind Chutney Squeeze Bottles
            var gBot = new GameObject("Prop_ChutneyBottle_Green");
            gBot.transform.SetParent(root.transform, false);
            gBot.transform.localPosition = new Vector3(0.72f, 0, 0);
            gBot.AddComponent<BlenderAssetSlot>().AssetName = "Prop_ChutneyBottle_Green";
            ProceduralMeshFactory.MakePrimitive("Body", PrimitiveType.Cylinder, GamePalette.MakeToon("Mat_GreenChut", GamePalette.MintFresh), gBot.transform, new Vector3(0, 0.085f, 0), Vector3.zero, new Vector3(0.068f, 0.085f, 0.068f));
            ProceduralMeshFactory.MakePrimitive("Nozzle", PrimitiveType.Cylinder, GamePalette.MakeToon("Mat_CapG", GamePalette.UiParchment), gBot.transform, new Vector3(0, 0.185f, 0), Vector3.zero, new Vector3(0.022f, 0.022f, 0.022f));

            var tBot = new GameObject("Prop_ChutneyBottle_Tamarind");
            tBot.transform.SetParent(root.transform, false);
            tBot.transform.localPosition = new Vector3(0.84f, 0, 0);
            tBot.AddComponent<BlenderAssetSlot>().AssetName = "Prop_ChutneyBottle_Tamarind";
            ProceduralMeshFactory.MakePrimitive("Body", PrimitiveType.Cylinder, GamePalette.MakeToon("Mat_TamChut", GamePalette.AgedTeak), tBot.transform, new Vector3(0, 0.085f, 0), Vector3.zero, new Vector3(0.068f, 0.085f, 0.068f));
            ProceduralMeshFactory.MakePrimitive("Nozzle", PrimitiveType.Cylinder, GamePalette.MakeToon("Mat_CapT", GamePalette.Vermilion), tBot.transform, new Vector3(0, 0.185f, 0), Vector3.zero, new Vector3(0.022f, 0.022f, 0.022f));

            return root;
        }

        public static GameObject AttachVendorClothes(GameObject npcRoot)
        {
            var clothRoot = new GameObject("ModularVendorClothes");
            clothRoot.transform.SetParent(npcRoot.transform, false);

            // Striped Apron
            var apron = new GameObject("Cloth_Apron");
            apron.transform.SetParent(clothRoot.transform, false);
            apron.AddComponent<BlenderAssetSlot>().AssetName = "Cloth_Apron";
            ProceduralMeshFactory.MakePrimitive("ApronFront", PrimitiveType.Cube, GamePalette.MakeToon("Mat_Apron", GamePalette.RoyalTeal),
                apron.transform, new Vector3(0, 0.88f, 0.155f), Vector3.zero, new Vector3(0.32f, 0.48f, 0.03f));
            ProceduralMeshFactory.MakePrimitive("ApronPocket", PrimitiveType.Cube, GamePalette.MakeToon("Mat_ApronPocket", GamePalette.Marigold),
                apron.transform, new Vector3(0, 0.78f, 0.172f), Vector3.zero, new Vector3(0.18f, 0.11f, 0.018f));

            // Iconic Checkered Gamchha (shoulder towel!)
            var gamchha = new GameObject("Cloth_Gamchha");
            gamchha.transform.SetParent(clothRoot.transform, false);
            gamchha.AddComponent<BlenderAssetSlot>().AssetName = "Cloth_Gamchha";
            ProceduralMeshFactory.MakePrimitive("DrapeF", PrimitiveType.Cube, GamePalette.MakeToon("Mat_Gamchha", GamePalette.Vermilion),
                gamchha.transform, new Vector3(-0.14f, 1.15f, 0.13f), new Vector3(6, 0, -10), new Vector3(0.12f, 0.36f, 0.04f));
            ProceduralMeshFactory.MakePrimitive("DrapeTop", PrimitiveType.Cube, GamePalette.MakeToon("Mat_GamchhaTrim", GamePalette.UiParchment),
                gamchha.transform, new Vector3(-0.15f, 1.32f, 0.0f), Vector3.zero, new Vector3(0.13f, 0.05f, 0.25f));

            // Classic Nehru Topi / Cap
            var topi = new GameObject("Cloth_Topi");
            topi.transform.SetParent(clothRoot.transform, false);
            topi.AddComponent<BlenderAssetSlot>().AssetName = "Cloth_Topi";
            ProceduralMeshFactory.MakePrimitive("CapBody", PrimitiveType.Cube, GamePalette.MakeToon("Mat_Topi", GamePalette.KurtaCream),
                topi.transform, new Vector3(0, 1.65f, 0), new Vector3(0, 0, 2), new Vector3(0.16f, 0.10f, 0.28f));

            return clothRoot;
        }
    }
}
