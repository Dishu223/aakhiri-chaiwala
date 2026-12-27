#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Sprint1;
using ChaiThela.Systemic;

namespace ChaiThela.EditorTools
{
    /// <summary>
    /// Spawns all 24+ Empty-by-Default Pro 3D assets with full systemic interactability:
    /// - Every container starts genuinely EMPTY (FillMesh hidden until filled!)
    /// - Hinged/Liftable LidPivot & DoorPivot animations on Dabbas, Ketli, Parle-G Jar, Mini-Fridge & Cooler
    /// - Dynamic DiscreteSlotAnchors on Parle-G Jar (6 biscuit slots), Cold-Drink Cooler (12 bottle slots),
    ///   and Thali/Dona/Katori for live 3D food spawning
    /// - Live ModularGasBurner + BurnerMountSlot on 1-Burner & 2-Burner stoves
    /// - Live LPGCylinderConnector on the LPG Cylinder
    /// - Typed ChanniStrainer & BrassWindproof LighterItem on tools
    /// </summary>
    public static class ProAssetShowcaseTool
    {
        private const string ProRoot = "Assets/_Game/Art/Models/ProAssets/";

        [MenuItem("Chai Thela/15. Spawn Empty Interactive Pro 3D Assets (Godown)")]
        public static void SpawnInGodown()
        {
            var godown = GameObject.Find("ChaiGodown_Storeroom");
            Transform parent;
            if (godown != null)
            {
                var old = godown.transform.Find("ProAssets_Display");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var holder = new GameObject("ProAssets_Display");
                holder.transform.SetParent(godown.transform, false);
                holder.transform.localPosition = new Vector3(0f, 0f, -3.4f);
                parent = holder.transform;
                BuildShowcaseTable(parent, "Table_ProAssets_Interactive", new Vector3(0f, 0f, 0f), 5.6f, 1.05f);
            }
            else
            {
                var old = GameObject.Find("AakhiriChai_ProAssets_Showroom");
                if (old != null) Object.DestroyImmediate(old);
                var root = new GameObject("AakhiriChai_ProAssets_Showroom");
                root.transform.position = new Vector3(-9.8f, 0.16f, 14.5f);
                parent = root.transform;
                BuildShowcaseTable(parent, "Table_Front_VesselsAndFood", new Vector3(0f, 0f, 0f), 5.6f, 1.05f);
                BuildShowcaseTable(parent, "Table_Back_StovesAndTools", new Vector3(0f, 0f, 1.55f), 5.6f, 1.05f);
            }

            SpawnAll24InteractiveAssets(parent, 0.90f);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = parent.gameObject;
            Debug.Log("[Pro 3D Assets] Spawned all 24+ Empty-by-Default Interactive Pro 3D Assets!");
        }

        [MenuItem("Chai Thela/16. Spawn Empty Interactive Pro 3D Assets (Front Showroom)")]
        public static void SpawnInFrontShowroom()
        {
            var old = GameObject.Find("AakhiriChai_ProAssets_Showroom");
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("AakhiriChai_ProAssets_Showroom");
            root.transform.position = new Vector3(-9.8f, 0.16f, 14.2f);
            BuildShowcaseTable(root.transform, "Table_Front_VesselsAndFood", new Vector3(0f, 0f, 0f), 5.6f, 1.05f);
            BuildShowcaseTable(root.transform, "Table_Back_StovesAndTools", new Vector3(0f, 0f, 1.55f), 5.6f, 1.05f);

            SpawnAll24InteractiveAssets(root.transform, 0.90f);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = root;
            Debug.Log("[Pro 3D Assets] Spawned Front Showroom with 24+ Empty-by-Default Interactive Pro 3D Assets!");
        }

        private static void BuildShowcaseTable(Transform parent, string name, Vector3 localPos, float w, float d)
        {
            var t = new GameObject(name);
            t.transform.SetParent(parent, false);
            t.transform.localPosition = localPos;
            var wood = GamePalette.MakeToon("Mat_ProTableWood", GamePalette.AgedTeak, 0.22f, 0.08f, 0.002f);
            var iron = GamePalette.MakeToon("Mat_ProTableIron", GamePalette.SteelDark, 0.24f, 0.30f, 0.002f);
            ProceduralMeshFactory.MakePrimitive("Top", PrimitiveType.Cube, wood, t.transform,
                new Vector3(0f, 0.88f, 0f), Vector3.zero, new Vector3(w, 0.04f, d), true);
            foreach (float lx in new[] { -w * 0.46f, w * 0.46f })
            foreach (float lz in new[] { -d * 0.42f, d * 0.42f })
                ProceduralMeshFactory.MakePrimitive("Leg", PrimitiveType.Cube, iron, t.transform,
                    new Vector3(lx, 0.43f, lz), Vector3.zero, new Vector3(0.06f, 0.86f, 0.06f), false);
        }

        private static void SpawnAll24InteractiveAssets(Transform parent, float tableY)
        {
            var steel    = GamePalette.MakeToon("Pro_Steel",      GamePalette.Steel, 0.32f, 0.48f, 0.0020f);
            var steelDk  = GamePalette.MakeToon("Pro_SteelDk",    GamePalette.SteelDark, 0.26f, 0.38f, 0.0020f);
            var brass    = GamePalette.MakeToon("Pro_Brass",      GamePalette.Brass, 0.34f, 0.56f, 0.0020f);
            var wood     = GamePalette.MakeToon("Pro_Wood",       GamePalette.AgedTeak, 0.18f, 0.08f, 0.0020f);
            var ink      = GamePalette.MakeToon("Pro_Ink",        GamePalette.HairDark, 0.16f, 0.20f, 0.0020f);
            var clay     = GamePalette.MakeToon("Pro_Clay",       GamePalette.TerracottaCup, 0.20f, 0.08f, 0.0020f);
            var glass    = GamePalette.MakeLitTransparent("Pro_Glass", new Color(0.84f, 0.94f, 0.98f, 0.30f));
            var marigold = GamePalette.MakeToon("Pro_Marigold",   GamePalette.Marigold, 0.28f, 0.14f, 0.0020f);
            var saffron  = GamePalette.MakeToon("Pro_Saffron",    GamePalette.Saffron, 0.26f, 0.16f, 0.0020f);
            var vermil   = GamePalette.MakeToon("Pro_Vermilion",  GamePalette.Vermilion, 0.24f, 0.16f, 0.0020f);
            var cylRed   = GamePalette.MakeToon("Pro_CylRed",     GamePalette.CylinderRed, 0.26f, 0.28f, 0.0022f);
            var teal     = GamePalette.MakeToon("Pro_Teal",       GamePalette.RoyalTeal, 0.26f, 0.24f, 0.0020f);
            var cream    = GamePalette.MakeToon("Pro_Cream",      GamePalette.SugarCream, 0.18f, 0.08f, 0.0018f);
            var chaiLiq  = GamePalette.MakeToon("Pro_ChaiLiq",    GamePalette.ChaiBrew, 0.20f, 0.55f, 0f);
            var mint     = GamePalette.MakeToon("Pro_Mint",       GamePalette.MintFresh, 0.22f, 0.14f, 0.0018f);
            var samosaC  = GamePalette.MakeToon("Pro_Samosa",     new Color(0.85f, 0.55f, 0.25f), 0.22f, 0.12f, 0.0020f);
            var crimpC   = GamePalette.MakeToon("Pro_Crimp",      new Color(0.72f, 0.42f, 0.18f), 0.18f, 0.08f, 0.0018f);
            var pohaY    = GamePalette.MakeToon("Pro_Poha",       new Color(0.98f, 0.82f, 0.30f), 0.20f, 0.10f, 0.0018f);
            var marquee  = GamePalette.MakeToon("Pro_Marquee",    GamePalette.WarmBulbGlow, 0.30f, 0.10f, 0f, GamePalette.Marigold * 1.15f);

            var biscuitPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ProRoot + "Food_ParleG_Pack.obj");
            var bottlePrefab  = AssetDatabase.LoadAssetAtPath<GameObject>(ProRoot + "Food_SodaBottle.obj");

            // === ROW 1: EMPTY-BY-DEFAULT INTERACTIVE VESSELS & CONTAINERS ===
            var ketli = SpawnInteractive(parent, "Cont_KetliThermos.obj", "Pro_Ketli_Thermos", "pro_ketli", new Vector3(-2.35f, tableY, -0.18f),
                ProductCategory.CookwareAndKettle, ItemSizeTier.Small, 1.5f, new()
                { { "Ketli_Body", steel }, { "Ketli_BrassBand", brass }, { "Ketli_Lid", steel }, { "Ketli_Spout", steel }, { "Ketli_HandleMetal", brass }, { "Ketli_WoodGrip", wood } },
                addUniversalContainer: true);
            WireContainer(ketli, VesselArchetype.KetliThermos, SubstanceState.Liquid, 900f, 0.02f, 0.16f, Vector2.one,
                hasLid: true, lidPivotPos: new Vector3(0.051f, 0.196f, 0f), lidMotion: LidMotionType.HingedRotate,
                lidOpenEuler: new Vector3(0f, 0f, -100f), lidPartKeywords: new[] { "Ketli_Lid" });
            if (ketli != null) ketli.GetComponent<UniversalContainer>().IsInsulatedOrWarmingCase = true;

            var jar = SpawnInteractive(parent, "Prop_ParleGJar.obj", "Pro_ParleG_BiscuitJar", "pro_parleg_jar", new Vector3(-1.90f, tableY, -0.18f),
                ProductCategory.DabbaAndCup, ItemSizeTier.Small, 1.1f, new()
                { { "Jar_Clear", glass }, { "Lid_Yellow", marigold } },
                addUniversalContainer: true);
            WireContainer(jar, VesselArchetype.PlasticBiscuitJar, SubstanceState.DiscretePiece | SubstanceState.DryGranular, 6f, 0.02f, 0.17f, Vector2.one,
                hasLid: true, lidPivotPos: new Vector3(0f, 0.202f, 0f), lidMotion: LidMotionType.VerticalLiftAndTilt,
                lidOpenEuler: new Vector3(0f, 0f, 28f), lidPartKeywords: new[] { "Lid_Yellow" },
                lidOpenPos: new Vector3(0.04f, 0.295f, 0f));
            WireDiscreteStack(jar, 6, i => new Vector3(0f, 0.028f + i * 0.027f, 0f), i => i * 25.8f, biscuitPrefab);

            var dSmall = SpawnInteractive(parent, "Cont_Dabba_Small.obj", "Pro_Dabba_Small", "pro_dabba_s", new Vector3(-1.48f, tableY, -0.18f),
                ProductCategory.DabbaAndCup, ItemSizeTier.Small, 0.6f, new()
                { { "Dabba_Steel", steel }, { "Dabba_Lid", steel }, { "Dabba_LidKnob", brass }, { "Dabba_LabelPlaque", brass }, { "FillMesh", chaiLiq } },
                addUniversalContainer: true);
            WireContainer(dSmall, VesselArchetype.SteelDabbaSmall, SubstanceState.DryGranular | SubstanceState.Paste | SubstanceState.Liquid, 350f, 0.012f, 0.078f, Vector2.one,
                hasLid: true, lidPivotPos: new Vector3(0f, 0.0855f, 0.056f), lidMotion: LidMotionType.HingedRotate,
                lidOpenEuler: new Vector3(95f, 0f, 0f), lidPartKeywords: new[] { "Dabba_Lid", "Dabba_LidKnob" });

            var dMed = SpawnInteractive(parent, "Cont_Dabba_Medium.obj", "Pro_Dabba_Medium", "pro_dabba_m", new Vector3(-1.08f, tableY, -0.18f),
                ProductCategory.DabbaAndCup, ItemSizeTier.Small, 0.9f, new()
                { { "Dabba_Steel", steel }, { "Dabba_Lid", steel }, { "Dabba_LidKnob", brass }, { "Dabba_LabelPlaque", brass }, { "FillMesh", cream } },
                addUniversalContainer: true);
            WireContainer(dMed, VesselArchetype.SteelDabbaMedium, SubstanceState.DryGranular | SubstanceState.Paste | SubstanceState.Liquid, 600f, 0.014f, 0.104f, Vector2.one,
                hasLid: true, lidPivotPos: new Vector3(0f, 0.1125f, 0.074f), lidMotion: LidMotionType.HingedRotate,
                lidOpenEuler: new Vector3(95f, 0f, 0f), lidPartKeywords: new[] { "Dabba_Lid", "Dabba_LidKnob" });

            var dLarge = SpawnInteractive(parent, "Cont_Dabba_Large.obj", "Pro_Dabba_Large", "pro_dabba_l", new Vector3(-0.62f, tableY, -0.18f),
                ProductCategory.DabbaAndCup, ItemSizeTier.Medium, 1.8f, new()
                { { "Dabba_Steel", steel }, { "Dabba_Lid", steel }, { "Dabba_LidKnob", brass }, { "Dabba_LabelPlaque", brass }, { "Dabba_Handles", brass }, { "FillMesh", pohaY } },
                addUniversalContainer: true);
            WireContainer(dLarge, VesselArchetype.SteelDabbaLarge, SubstanceState.DryGranular | SubstanceState.BulkFood | SubstanceState.Liquid | SubstanceState.Paste, 1400f, 0.016f, 0.148f, Vector2.one,
                hasLid: true, lidPivotPos: new Vector3(0f, 0.1575f, 0.101f), lidMotion: LidMotionType.HingedRotate,
                lidOpenEuler: new Vector3(95f, 0f, 0f), lidPartKeywords: new[] { "Dabba_Lid", "Dabba_LidKnob" });

            var kulhad = SpawnInteractive(parent, "Cont_ClayKulhad.obj", "Pro_Clay_Kulhad", "pro_kulhad", new Vector3(-0.18f, tableY, -0.18f),
                ProductCategory.DabbaAndCup, ItemSizeTier.Tiny, 0.25f, new() { { "Kulhad_Clay", clay }, { "FillMesh", chaiLiq } },
                addUniversalContainer: true);
            WireContainer(kulhad, VesselArchetype.ClayKulhad, SubstanceState.Liquid | SubstanceState.DryGranular, 180f, 0.018f, 0.082f, new Vector2(0.76f, 1.0f));

            var cutGlass = SpawnInteractive(parent, "Cont_CuttingGlass.obj", "Pro_Cutting_Glass", "pro_cutting_glass", new Vector3(0.14f, tableY, -0.18f),
                ProductCategory.DabbaAndCup, ItemSizeTier.Tiny, 0.22f, new() { { "Glass_Shell", glass }, { "FillMesh", chaiLiq } },
                addUniversalContainer: true);
            WireContainer(cutGlass, VesselArchetype.CuttingGlass, SubstanceState.Liquid, 150f, 0.022f, 0.084f, new Vector2(0.76f, 1.0f));

            var katori = SpawnInteractive(parent, "Cont_SteelKatori.obj", "Pro_Steel_Katori", "pro_katori", new Vector3(0.46f, tableY, -0.18f),
                ProductCategory.DabbaAndCup, ItemSizeTier.Tiny, 0.20f, new() { { "Katori_Steel", steel }, { "FillMesh", mint } },
                addUniversalContainer: true);
            WireContainer(katori, VesselArchetype.SteelKatori, SubstanceState.Paste | SubstanceState.Liquid | SubstanceState.DryGranular | SubstanceState.BulkFood, 140f, 0.010f, 0.042f, new Vector2(0.72f, 1.0f));

            var dona = SpawnInteractive(parent, "Cont_PaperDona.obj", "Pro_Paper_Dona", "pro_dona", new Vector3(0.82f, tableY, -0.18f),
                ProductCategory.DabbaAndCup, ItemSizeTier.Tiny, 0.12f, new() { { "Dona_Leaf", cream }, { "FillMesh", pohaY } },
                addUniversalContainer: true);
            WireContainer(dona, VesselArchetype.PaperDona, SubstanceState.BulkFood | SubstanceState.DiscretePiece | SubstanceState.Paste | SubstanceState.DryGranular, 220f, 0.009f, 0.048f, new Vector2(0.78f, 1.0f));
            AddSnapSlot(dona, "Dona_FoodSlot", "Paper Dona", new Vector3(0f, 0.012f, 0f), SlotAcceptanceMode.PlateFoodBay, ItemSizeTier.Tiny);

            var thali = SpawnInteractive(parent, "Cont_CompartmentPlate.obj", "Pro_Thali_Plate", "pro_thali", new Vector3(1.30f, tableY, -0.18f),
                ProductCategory.General, ItemSizeTier.Small, 0.45f, new()
                { { "Plate_Steel", steel }, { "FillMesh_Main", pohaY }, { "FillMesh_Chutney1", mint }, { "FillMesh_Chutney2", vermil } },
                addUniversalContainer: true);
            WireThaliCompartments(thali);
            WireThaliSnapSlots(thali);

            // Empty Paper Bowl (from split Maggi bowl!)
            var bowl = SpawnInteractive(parent, "Cont_PaperBowl.obj", "Pro_Paper_Bowl", "pro_paper_bowl", new Vector3(2.32f, tableY, 0.22f),
                ProductCategory.DabbaAndCup, ItemSizeTier.Small, 0.14f, new() { { "Bowl_Paper", cream }, { "FillMesh", marigold } },
                addUniversalContainer: true);
            WireContainer(bowl, VesselArchetype.PaperDona, SubstanceState.BulkFood | SubstanceState.Liquid | SubstanceState.DiscretePiece, 260f, 0.016f, 0.048f, new Vector2(0.78f, 1.0f));

            // === STREET FOOD PIECES (Grabbable discrete items to plate/stock!) ===
            SpawnInteractive(parent, "Food_Samosa_Fried.obj", "Pro_Food_Samosa", "pro_samosa", new Vector3(1.75f, tableY, -0.18f),
                ProductCategory.General, ItemSizeTier.Tiny, 0.12f, new() { { "Samosa_Crust", samosaC }, { "Samosa_Crimp", crimpC } });
            SpawnInteractive(parent, "Food_BreadPakoda.obj", "Pro_Food_BreadPakoda", "pro_pakoda", new Vector3(2.05f, tableY, -0.18f),
                ProductCategory.General, ItemSizeTier.Tiny, 0.14f, new() { { "Pakoda_Besan", marigold }, { "Pakoda_MasalaSeam", samosaC } });
            SpawnInteractive(parent, "Food_Jalebi_Spiral.obj", "Pro_Food_Jalebi", "pro_jalebi", new Vector3(2.38f, tableY, -0.18f),
                ProductCategory.General, ItemSizeTier.Tiny, 0.10f, new() { { "Jalebi_Syrup", saffron }, { "Jalebi_Pistachio", mint } });
            SpawnInteractive(parent, "Food_Poha_Mound.obj", "Pro_Food_Poha", "pro_poha", new Vector3(1.88f, tableY, 0.22f),
                ProductCategory.General, ItemSizeTier.Tiny, 0.18f, new()
                { { "Poha_Base", pohaY }, { "Poha_Peanuts", wood }, { "Poha_Coriander", mint }, { "Poha_SevTopping", saffron }, { "Poha_Lemon", marigold } });
            SpawnInteractive(parent, "Food_VadaPav.obj", "Pro_Food_VadaPav", "pro_vadapav", new Vector3(1.42f, tableY, 0.22f),
                ProductCategory.General, ItemSizeTier.Tiny, 0.16f, new()
                { { "Pav_BunBottom", cream }, { "Pav_BunTop", samosaC }, { "Vada_Patty", marigold }, { "Vada_GarlicChutney", vermil }, { "Vada_GreenChili", mint } });
            SpawnInteractive(parent, "Food_BunMaska.obj", "Pro_Food_BunMaska", "pro_bunmaska", new Vector3(1.12f, tableY, 0.22f),
                ProductCategory.General, ItemSizeTier.Tiny, 0.14f, new()
                { { "Bun_Bottom", cream }, { "Bun_GoldenTop", samosaC }, { "Maska_Butter", pohaY } });
            SpawnInteractive(parent, "Food_Kachori.obj", "Pro_Food_Kachori", "pro_kachori", new Vector3(0.82f, tableY, 0.22f),
                ProductCategory.General, ItemSizeTier.Tiny, 0.12f, new()
                { { "Kachori_Crust", samosaC }, { "Kachori_Pinch", crimpC } });

            // === TYPED TOOLS ===
            var channi = SpawnInteractive(parent, "Tool_ChanniStrainer.obj", "Pro_Channi_Strainer", "pro_channi", new Vector3(-1.40f, tableY, 0.22f),
                ProductCategory.General, ItemSizeTier.Tiny, 0.15f, new() { { "Strainer_Mesh", steelDk }, { "Strainer_Rim", steel } },
                customGrabbable: typeof(ChanniStrainer));
            _ = channi;

            var lighter = SpawnInteractive(parent, "Tool_BrassLighter.obj", "Pro_Brass_Lighter", "pro_lighter", new Vector3(-0.92f, tableY, 0.22f),
                ProductCategory.General, ItemSizeTier.Tiny, 0.12f, new() { { "Lighter_Steel", steel }, { "Lighter_Brass", brass }, { "Lighter_Grip", ink } },
                customGrabbable: typeof(LighterItem));
            if (lighter != null) lighter.GetComponent<LighterItem>().Style = LighterStyle.BrassWindproof;

            SpawnInteractive(parent, "Tool_JhaaraLadle.obj", "Pro_Jhaara_Skimmer", "pro_jhaara", new Vector3(-0.42f, tableY, 0.22f),
                ProductCategory.General, ItemSizeTier.Small, 0.25f, new() { { "Jhaara_Steel", steel }, { "Jhaara_Grip", wood } });

            // === LIVE STOVES, LPG CYLINDER & EMPTY APPLIANCES ===
            float backZ = parent.Find("Table_Back_StovesAndTools") != null ? 1.55f : 0.22f;

            var stove1 = SpawnInteractive(parent, "Stove_1Burner.obj", "Pro_Stove_1Burner", "pro_stove_1", new Vector3(-2.10f, tableY, backZ),
                ProductCategory.CookwareAndKettle, ItemSizeTier.Medium, 3.8f, new()
                { { "Stove_Steel", steel }, { "Stove_Feet", ink }, { "Burner_Brass", brass }, { "Grate_Iron", ink }, { "Knob_Red", vermil }, { "Knob_Dial", cream } });
            WireStoveBurners(stove1, new[] { 0f }, 0.1128f);

            var stove2 = SpawnInteractive(parent, "Stove_2Burner.obj", "Pro_Stove_2Burner", "pro_stove_2", new Vector3(-1.15f, tableY, backZ),
                ProductCategory.CookwareAndKettle, ItemSizeTier.Large, 6.2f, new()
                { { "Stove_Steel", steel }, { "Stove_Feet", ink }, { "Burner_Brass", brass }, { "Grate_Iron", ink }, { "Knob_Red", vermil }, { "Knob_Dial", cream } });
            WireStoveBurners(stove2, new[] { -0.16f, 0.16f }, 0.1128f);

            var fridge = SpawnInteractive(parent, "App_MiniFridge.obj", "Pro_MiniFridge_Retro", "pro_minifridge", new Vector3(0.05f, tableY, backZ),
                ProductCategory.DisplayCase, ItemSizeTier.Large, 14.0f, new()
                { { "Fridge_Teal", teal }, { "Fridge_Shelf", steel }, { "Fridge_Door", teal }, { "Door_Handle", steel }, { "Door_Badge", brass }, { "Fridge_Feet", ink } },
                addUniversalContainer: true);
            WireContainer(fridge, VesselArchetype.MiniFridge, SubstanceState.Liquid | SubstanceState.DiscretePiece | SubstanceState.Paste, 12f, 0.08f, 0.30f, Vector2.one,
                hasLid: true, lidPivotPos: new Vector3(0.215f, 0.295f, -0.215f), lidMotion: LidMotionType.HingedRotate,
                lidOpenEuler: new Vector3(0f, -105f, 0f), lidPartKeywords: new[] { "Fridge_Door", "Door_Handle", "Door_Badge" });
            if (fridge != null) fridge.GetComponent<UniversalContainer>().IsInsideRefrigerator = true;
            WireMiniFridgeSnapSlots(fridge);

            var lpg = SpawnInteractive(parent, "Prop_LPGCylinder.obj", "Pro_LPG_Cylinder", "pro_lpg", new Vector3(-3.30f, 0f, 0.2f),
                ProductCategory.General, ItemSizeTier.Large, 14.2f, new() { { "Cylinder_Red", cylRed }, { "Valve_Brass", brass } });
            if (lpg != null) lpg.AddComponent<LPGCylinderConnector>();

            var cooler = SpawnInteractive(parent, "App_ColdDrinkCooler.obj", "Pro_ColdDrink_Cooler", "pro_cooler", new Vector3(3.35f, 0f, 0.2f),
                ProductCategory.General, ItemSizeTier.ExtraLarge, 38.0f, new()
                { { "Cooler_Body", steelDk }, { "Cooler_Marquee", marquee }, { "Cooler_Shelves", steel }, { "Cooler_TrimRed", vermil }, { "Door_Glass", glass }, { "Cooler_Chrome", steel } },
                addUniversalContainer: true);
            WireContainer(cooler, VesselArchetype.ColdDrinkCooler, SubstanceState.DiscretePiece | SubstanceState.Liquid, 12f, 0.28f, 0.66f, Vector2.one,
                hasLid: true, lidPivotPos: new Vector3(0.24f, 0.46f, -0.245f), lidMotion: LidMotionType.HingedRotate,
                lidOpenEuler: new Vector3(0f, -105f, 0f), lidPartKeywords: new[] { "Cooler_TrimRed", "Door_Glass", "Cooler_Chrome" });
            if (cooler != null) cooler.GetComponent<UniversalContainer>().IsInsideRefrigerator = true;
            WireCoolerSnapSlots(cooler);
            WireCoolerBottleSlots(cooler, bottlePrefab);

            SpawnInteractive(parent, "Cosm_Garland_MarigoldNimbu.obj", "Pro_Garland_MarigoldNimbu", "pro_garland", new Vector3(0.0f, 1.95f, -0.45f),
                ProductCategory.General, ItemSizeTier.Medium, 0.6f, new()
                { { "Garland_String", wood }, { "Flower_Marigold", marigold }, { "Flower_Saffron", saffron }, { "Mango_Leaves", mint }, { "Nimbu_Lemon", marigold }, { "Mirchi_Chilies", mint } },
                makeGrabbable: false);
        }

        private static GameObject SpawnInteractive(Transform parent, string objFile, string name, string itemId, Vector3 localPos,
            ProductCategory category, ItemSizeTier sizeTier, float weightKg, Dictionary<string, Material> mats,
            bool makeGrabbable = true, bool addUniversalContainer = false, System.Type customGrabbable = null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ProRoot + objFile);
            if (prefab == null)
            {
                Debug.LogWarning($"[Pro 3D Assets] Missing {ProRoot + objFile}");
                return null;
            }
            var go = Object.Instantiate(prefab);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;

            var rends = go.GetComponentsInChildren<Renderer>(true);
            var bounds = new Bounds(go.transform.position, Vector3.zero);
            bool hasBounds = false;
            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                if (!hasBounds) { bounds = r.bounds; hasBounds = true; }
                else bounds.Encapsulate(r.bounds);

                foreach (var kv in mats)
                {
                    if (r.gameObject.name.Contains(kv.Key))
                    {
                        r.sharedMaterial = kv.Value;
                        break;
                    }
                }
            }

            if (makeGrabbable)
            {
                var col = go.AddComponent<BoxCollider>();
                if (hasBounds)
                {
                    col.center = go.transform.InverseTransformPoint(bounds.center);
                    col.size = Vector3.Max(bounds.size, new Vector3(0.08f, 0.08f, 0.08f));
                }
                else
                {
                    col.size = new Vector3(0.18f, 0.18f, 0.18f);
                    col.center = new Vector3(0f, 0.09f, 0f);
                }

                var rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = true;

                GrabbableItem grab;
                if (addUniversalContainer)
                    grab = go.AddComponent<UniversalContainer>();
                else if (customGrabbable != null && typeof(GrabbableItem).IsAssignableFrom(customGrabbable))
                    grab = (GrabbableItem)go.AddComponent(customGrabbable);
                else
                    grab = go.AddComponent<GrabbableItem>();

                grab.DisplayName = name.Replace("Pro_", "").Replace("_", " ");
                grab.Kind = ToolKind.None;
                grab.PlaceableOnFloor = sizeTier >= ItemSizeTier.Large;
                grab.HeldLocalPos = sizeTier >= ItemSizeTier.Large ? new Vector3(0f, -0.32f, 0.80f) : new Vector3(0.28f, -0.22f, 0.50f);

                var place = go.AddComponent<PlaceableItem>();
                place.ItemId = itemId;
                place.Category = category;
                place.SizeTier = sizeTier;
                place.EmptyWeightKg = weightKg;
                place.FootprintMeters = new Vector2(col.size.x, col.size.z);
                place.CaptureVisualBase();
            }

            return go;
        }

        private static void WireContainer(GameObject go, VesselArchetype archetype, SubstanceState accepted, float capacity,
            float minY, float maxY, Vector2 scaleXZ, bool hasLid = false, Vector3 lidPivotPos = default,
            LidMotionType lidMotion = LidMotionType.HingedRotate, Vector3 lidOpenEuler = default,
            string[] lidPartKeywords = null, Vector3 lidOpenPos = default)
        {
            if (go == null) return;
            var uc = go.GetComponent<UniversalContainer>();
            if (uc == null) return;
            uc.Archetype = archetype;
            uc.HasLid = hasLid;
            uc.IsLidOpen = false;
            uc.AllowAutoOpenLid = false;
            uc.LidMotion = lidMotion;
            uc.LidOpenLocalEuler = lidOpenEuler;

            Transform fillTf = FindChildByKeyword(go.transform, "FillMesh");
            var comp = new ContainerCompartment
            {
                SlotLabel = "Main",
                AcceptedStates = accepted,
                MaxCapacity = capacity,
                FillMeshTransform = fillTf,
                FillRenderer = fillTf != null ? fillTf.GetComponent<Renderer>() : null,
                FillMinLocalY = minY,
                FillMaxLocalY = maxY,
                FillScaleXZRange = scaleXZ
            };
            uc.Compartments = new List<ContainerCompartment> { comp };

            // Start genuinely EMPTY (hide FillMesh!)
            if (fillTf != null) fillTf.gameObject.SetActive(false);

            // Wire hinged/liftable LidPivot
            if (hasLid && lidPartKeywords != null && lidPartKeywords.Length > 0)
            {
                var pivot = new GameObject("LidPivot").transform;
                pivot.SetParent(go.transform, false);
                pivot.localPosition = lidPivotPos;
                pivot.localRotation = Quaternion.identity;

                var children = go.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < children.Length; i++)
                {
                    var t = children[i];
                    if (t == go.transform || t == pivot) continue;
                    for (int k = 0; k < lidPartKeywords.Length; k++)
                    {
                        if (t.name.Contains(lidPartKeywords[k]))
                        {
                            t.SetParent(pivot, true);
                            break;
                        }
                    }
                }
                uc.LidPivot = pivot;
                uc.LidClosedLocalPos = lidPivotPos;
                uc.LidOpenLocalPos = lidOpenPos == default ? lidPivotPos + new Vector3(0.03f, 0.09f, 0f) : lidOpenPos;
            }
        }

        private static void WireThaliCompartments(GameObject thali)
        {
            if (thali == null) return;
            var uc = thali.GetComponent<UniversalContainer>();
            if (uc == null) return;
            uc.Archetype = VesselArchetype.CompartmentPlate;
            uc.Compartments = new List<ContainerCompartment>();

            void AddBay(string label, string meshKey, SubstanceState states, float cap)
            {
                var tf = FindChildByKeyword(thali.transform, meshKey);
                if (tf != null) tf.gameObject.SetActive(false); // Empty by default!
                uc.Compartments.Add(new ContainerCompartment
                {
                    SlotLabel = label,
                    AcceptedStates = states,
                    MaxCapacity = cap,
                    FillMeshTransform = tf,
                    FillRenderer = tf != null ? tf.GetComponent<Renderer>() : null,
                    FillMinLocalY = 0.013f,
                    FillMaxLocalY = 0.025f
                });
            }

            AddBay("Main Bay", "FillMesh_Main", SubstanceState.BulkFood | SubstanceState.DiscretePiece | SubstanceState.DryGranular, 240f);
            AddBay("Chutney 1", "FillMesh_Chutney1", SubstanceState.Paste | SubstanceState.Liquid, 60f);
            AddBay("Chutney 2", "FillMesh_Chutney2", SubstanceState.Paste | SubstanceState.Liquid, 60f);
        }

        private static void WireDiscreteStack(GameObject go, int count, System.Func<int, Vector3> posFn, System.Func<int, float> yawFn, GameObject fallbackPrefab)
        {
            if (go == null) return;
            var uc = go.GetComponent<UniversalContainer>();
            if (uc == null || uc.Primary == null) return;
            var anchors = new Transform[count];
            var root = new GameObject("DiscreteSlots").transform;
            root.SetParent(go.transform, false);
            for (int i = 0; i < count; i++)
            {
                var a = new GameObject($"Slot_{i}").transform;
                a.SetParent(root, false);
                a.localPosition = posFn(i);
                a.localEulerAngles = new Vector3(0f, yawFn(i), 0f);
                anchors[i] = a;
            }
            uc.Primary.DiscreteSlotAnchors = anchors;
            uc.Primary.FallbackPiecePrefab = fallbackPrefab;
        }

        private static void WireCoolerBottleSlots(GameObject cooler, GameObject bottlePrefab)
        {
            if (cooler == null) return;
            var uc = cooler.GetComponent<UniversalContainer>();
            if (uc == null || uc.Primary == null) return;
            float[] shelfYs = { 0.286f, 0.486f, 0.666f };
            float[] xs = { -0.15f, -0.05f, 0.05f, 0.15f };
            var anchors = new Transform[shelfYs.Length * xs.Length];
            var root = new GameObject("BottleSlots").transform;
            root.SetParent(cooler.transform, false);
            int idx = 0;
            for (int s = 0; s < shelfYs.Length; s++)
            for (int c = 0; c < xs.Length; c++)
            {
                var a = new GameObject($"BottleSlot_{idx}").transform;
                a.SetParent(root, false);
                a.localPosition = new Vector3(xs[c], shelfYs[s], -0.04f);
                anchors[idx++] = a;
            }
            uc.Primary.DiscreteSlotAnchors = anchors;
            uc.Primary.FallbackPiecePrefab = bottlePrefab;
        }

        private static void WireStoveBurners(GameObject stove, float[] burnerXs, float grateY)
        {
            if (stove == null) return;
            for (int i = 0; i < burnerXs.Length; i++)
            {
                var bGo = new GameObject($"Burner_{i + 1}");
                bGo.transform.SetParent(stove.transform, false);
                bGo.transform.localPosition = new Vector3(burnerXs[i], grateY, 0f);
                var col = bGo.AddComponent<BoxCollider>();
                col.size = new Vector3(0.22f, 0.06f, 0.22f);

                var flame = ProceduralMeshFactory.MakePrimitive("BlueFlame", PrimitiveType.Cylinder,
                    GamePalette.MakeToon("Mat_ProFlame", GamePalette.FlameBlue, 0.25f, 0.1f, 0f, GamePalette.FlameBlue * 1.25f),
                    bGo.transform, new Vector3(0f, -0.008f, 0f), Vector3.zero, new Vector3(0.11f, 0.008f, 0.11f));
                flame.SetActive(false);

                var burner = bGo.AddComponent<ModularGasBurner>();
                burner.BurnerName = burnerXs.Length == 1 ? "Gas Burner" : $"Gas Burner {(i == 0 ? "Left" : "Right")}";
                burner.BlueFlameVisual = flame;

                var slot = bGo.AddComponent<BurnerMountSlot>();
                slot.SlotLabel = burner.BurnerName;
                slot.LinkedBurner = burner;
                slot.MountPoint = bGo.transform;

                var snap = bGo.AddComponent<SnapShelfSlot>();
                snap.SlotLabel = burner.BurnerName;
                snap.AcceptanceMode = SlotAcceptanceMode.StoveBurnerGrate;
                snap.MaxAllowedSize = ItemSizeTier.Medium;
                snap.LinkedBurner = burner;
            }
        }


        private static SnapShelfSlot AddSnapSlot(GameObject host, string slotObjName, string label, Vector3 localPos,
            SlotAcceptanceMode mode, ItemSizeTier maxSize, ModularGasBurner burner = null, UniversalContainer appliance = null, bool chills = false)
        {
            if (host == null) return null;
            var sGo = new GameObject(slotObjName);
            sGo.transform.SetParent(host.transform, false);
            sGo.transform.localPosition = localPos;
            var col = sGo.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = mode == SlotAcceptanceMode.PlateFoodBay ? new Vector3(0.11f, 0.04f, 0.11f) : new Vector3(0.16f, 0.14f, 0.16f);
            var slot = sGo.AddComponent<SnapShelfSlot>();
            slot.SlotLabel = label;
            slot.AcceptanceMode = mode;
            slot.MaxAllowedSize = maxSize;
            slot.LinkedBurner = burner;
            slot.ParentAppliance = appliance;
            slot.SetsRefrigeratedState = chills;
            return slot;
        }

        private static void WireMiniFridgeSnapSlots(GameObject fridge)
        {
            if (fridge == null) return;
            var uc = fridge.GetComponent<UniversalContainer>();
            AddSnapSlot(fridge, "FridgeSlot_LowerL", "Fridge Lower Shelf (L)", new Vector3(-0.10f, 0.065f, 0f), SlotAcceptanceMode.ChillerInterior, ItemSizeTier.Small, appliance: uc, chills: true);
            AddSnapSlot(fridge, "FridgeSlot_LowerR", "Fridge Lower Shelf (R)", new Vector3( 0.10f, 0.065f, 0f), SlotAcceptanceMode.ChillerInterior, ItemSizeTier.Small, appliance: uc, chills: true);
            AddSnapSlot(fridge, "FridgeSlot_UpperL", "Fridge Upper Shelf (L)", new Vector3(-0.10f, 0.296f, 0f), SlotAcceptanceMode.ChillerInterior, ItemSizeTier.Small, appliance: uc, chills: true);
            AddSnapSlot(fridge, "FridgeSlot_UpperR", "Fridge Upper Shelf (R)", new Vector3( 0.10f, 0.296f, 0f), SlotAcceptanceMode.ChillerInterior, ItemSizeTier.Small, appliance: uc, chills: true);
        }

        private static void WireCoolerSnapSlots(GameObject cooler)
        {
            if (cooler == null) return;
            var uc = cooler.GetComponent<UniversalContainer>();
            float[] shelfYs = { 0.286f, 0.486f, 0.666f };
            float[] xs = { -0.15f, -0.05f, 0.05f, 0.15f };
            int idx = 1;
            for (int s = 0; s < shelfYs.Length; s++)
            for (int c = 0; c < xs.Length; c++)
            {
                AddSnapSlot(cooler, $"CoolerSnap_{idx}", $"Cooler Shelf {s + 1}-{c + 1}",
                    new Vector3(xs[c], shelfYs[s], -0.04f), SlotAcceptanceMode.ChillerInterior, ItemSizeTier.Small, appliance: uc, chills: true);
                idx++;
            }
        }

        private static void WireThaliSnapSlots(GameObject thali)
        {
            if (thali == null) return;
            AddSnapSlot(thali, "ThaliSlot_Main", "Thali Main Bay", new Vector3(0.046f, 0.018f, 0f), SlotAcceptanceMode.PlateFoodBay, ItemSizeTier.Small);
            AddSnapSlot(thali, "ThaliSlot_Chutney1", "Thali Chutney Bay 1", new Vector3(-0.088f, 0.018f, -0.050f), SlotAcceptanceMode.PlateFoodBay, ItemSizeTier.Tiny);
            AddSnapSlot(thali, "ThaliSlot_Chutney2", "Thali Chutney Bay 2", new Vector3(-0.088f, 0.018f, 0.050f), SlotAcceptanceMode.PlateFoodBay, ItemSizeTier.Tiny);
        }

        private static Transform FindChildByKeyword(Transform root, string keyword)
        {
            var all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
                if (all[i] != root && all[i].name.Contains(keyword))
                    return all[i];
            return null;
        }
    }
}
#endif
