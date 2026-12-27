using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.AI;
using Unity.AI.Navigation;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;
using ChaiThela.Gameplay;
using ChaiThela.World;
using ChaiThela.UI;

namespace ChaiThela.EditorTools
{
    public static class ChaiPrototypeBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/ChaiThelaPrototype.unity";

        [MenuItem("Chai Thela/3. Legacy (Archive)/Build Legacy Prototype Scene", false, 100)]
        public static void BuildPrototypeScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Ensure quality tier is highest for desktop
            string[] names = QualitySettings.names;
            if (names.Length > 0) QualitySettings.SetQualityLevel(names.Length - 1, true);

            // Core systems root
            var sys = new GameObject("_GameSystems");
            sys.AddComponent<EconomyDomain>();
            sys.AddComponent<ProceduralAudioBank>();
            sys.AddComponent<AimHighlighter>();
            sys.AddComponent<GameJuiceFX>();
            sys.AddComponent<Thela3DPreviewStudio>();
            var timeCycle = sys.AddComponent<TimeCycleController>();

            // Skybox & Lighting
            Shader skyShader = Shader.Find("ChaiDusk/SkyGradient");
            var skyMat = new Material(skyShader != null ? skyShader : Shader.Find("Skybox/Procedural")) { name = "Mat_ChaiDuskSky" };
            RenderSettings.skybox = skyMat;
            AssetDatabase.CreateAsset(skyMat, "Assets/_Game/Art/ChaiDuskSky.mat");

            var sunGo = new GameObject("Directional Light (Sun)");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.78f;
            timeCycle.SunLight = sun;
            timeCycle.SkyMaterial = skyMat;
            timeCycle.ApplyLighting();

            // URP Global Volume (subtle ACES + warm Bloom + soft Vignette)
            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, "Assets/_Game/Art/ChaiDuskVolumeProfile.asset");

            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.25f);
            bloom.intensity.Override(0.26f);
            bloom.scatter.Override(0.45f);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.22f);
            vig.smoothness.Override(0.45f);
            vol.sharedProfile = profile;

            // Procedural Indian Chauraha World
            var worldRoot = IndianStreetGenerator.BuildChauraha(null);

            // Bake NavMeshSurface so NPCs & customers roam cleanly!
            var navSurface = worldRoot.AddComponent<NavMeshSurface>();
            navSurface.collectObjects = CollectObjects.Children;
            navSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            navSurface.BuildNavMesh();

            // Build the detailed stylized Starter Chai Thela on the northwest sidewalk corner!
            Vector3 stallPos = new Vector3(-9.8f, 0.16f, 10.2f);
            var thela = BuildThela(stallPos, 180f); // faces south toward the busy road crossroads!

            // Build the brand-new ULTRA-DETAILED Flagship Multi-Shelf Advanced Thela straight across the crossroads!
            ChaiThela.Advanced.AdvancedThelaBuilder.BuildAdvancedThela(new Vector3(-9.8f, 0.16f, -9.8f), 0f);

            // Build temporary Testing Storage Room pavilion stocked with ALL Blender assets (open east lot, clear of buildings!)
            ChaiThela.Sprint1.TestingStorageRoomBuilder.Build(null, new Vector3(44f, 0.16f, 0f));

            // Build Cleaning System & FX
            var cleaning = sys.AddComponent<CleaningSystem>();
            cleaning.StallCenter = thela.transform;
            cleaning.WaterSprayFx = BuildWaterSprayFx(sys.transform);

            // Build movable stools, table, broom, water pipe, dustbin around the stall!
            BuildStarterFurnitureAndTools(thela.transform, stallPos);

            // Build Delivery Rider
            var delivery = sys.AddComponent<DeliveryRider>();
            delivery.DropOffAnchor = thela.transform;

            // Build NPC Spawner (ambient walkers + immediate chai customers!)
            var spawner = sys.AddComponent<AmbientNpcSpawner>();
            spawner.Stall = thela;

            // Build First-Person Player behind the cooking deck looking south across the busy crossroads!
            var player = BuildPlayer(stallPos + new Vector3(0.0f, 0.25f, 1.55f), 180f);

            // Build handcrafted "Chai Dusk" UI Canvas + Main Menu + Sprint 1 Interactive Bootstrap
            BuildUI();
            var menuGo = new GameObject("MainMenuController");
            menuGo.AddComponent<MainMenuUI>().ShowOnStart = true;
            var s1Go = new GameObject("Sprint1Bootstrap");
            s1Go.AddComponent<ChaiThela.Sprint1.Sprint1SceneBootstrap>();

            // Save & register scene
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ChaiPrototypeBuilder] Built and saved {ScenePath} cleanly!");
        }

        private static ThelaController BuildThela(Vector3 position, float yaw)
        {
            var root = new GameObject("ChaiThela_Main");
            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0, yaw, 0);
            root.AddComponent<BlenderAssetSlot>().AssetName = "Thela_Base";
            var tc = root.AddComponent<ThelaController>();

            var woodMat = GamePalette.MakeToon("Mat_ThelaWood", GamePalette.AgedTeak, 0.18f, 0.08f, 0.004f);
            var accentMat = GamePalette.MakeToon("Mat_ThelaAccent", GamePalette.Vermilion, 0.22f, 0.12f, 0.004f);
            var darkWood = GamePalette.MakeToon("Mat_ThelaDarkWood", GamePalette.DarkWood, 0.12f, 0.06f, 0.003f);
            var steelMat = GamePalette.MakeToon("Mat_ThelaSteel", GamePalette.Steel, 0.28f, 0.42f, 0.003f);
            var ironMat = GamePalette.MakeToon("Mat_ThelaIron", GamePalette.OutlineInk, 0.15f, 0.25f, 0.002f);
            var brassMat = GamePalette.MakeToon("Mat_ThelaBrass", GamePalette.Brass, 0.25f, 0.48f, 0.003f);

            tc.PrimaryBodyRenderers.Add(
                ProceduralMeshFactory.MakePrimitive("CabinetBody", PrimitiveType.Cube, woodMat, root.transform, new Vector3(0, 0.64f, 0), Vector3.zero, new Vector3(1.92f, 0.56f, 0.88f), true).GetComponent<Renderer>());
            tc.TrimAccentRenderers.Add(
                ProceduralMeshFactory.MakePrimitive("FrontPanel", PrimitiveType.Cube, accentMat, root.transform, new Vector3(0, 0.64f, 0.448f), Vector3.zero, new Vector3(1.78f, 0.42f, 0.03f)).GetComponent<Renderer>());
            tc.TrimAccentRenderers.Add(
                ProceduralMeshFactory.MakePrimitive("LowerTrim", PrimitiveType.Cube, accentMat, root.transform, new Vector3(0, 0.34f, 0), Vector3.zero, new Vector3(1.98f, 0.06f, 0.94f)).GetComponent<Renderer>());

            // Stainless steel countertop deck (top face flush with Thela_Basic_Chai.fbx native deck at 0.907m!)
            ProceduralMeshFactory.MakePrimitive("SteelDeck", PrimitiveType.Cube, steelMat, root.transform, new Vector3(0, 0.877f, 0), Vector3.zero, new Vector3(2.02f, 0.06f, 0.98f), true);
            ProceduralMeshFactory.MakePrimitive("LowerShelf", PrimitiveType.Cube, darkWood, root.transform, new Vector3(0, 0.26f, 0), Vector3.zero, new Vector3(1.86f, 0.04f, 0.82f), true);

            // 4 spoked wheels + axles
            var wFL = ProceduralMeshFactory.BuildSpokedWheel("Wheel_FL", root.transform, new Vector3(-0.78f, 0.25f, 0.50f), 0.25f, ironMat, woodMat, brassMat);
            var wFR = ProceduralMeshFactory.BuildSpokedWheel("Wheel_FR", root.transform, new Vector3(0.78f, 0.25f, 0.50f), 0.25f, ironMat, woodMat, brassMat);
            var wBL = ProceduralMeshFactory.BuildSpokedWheel("Wheel_BL", root.transform, new Vector3(-0.78f, 0.25f, -0.50f), 0.25f, ironMat, woodMat, brassMat);
            var wBR = ProceduralMeshFactory.BuildSpokedWheel("Wheel_BR", root.transform, new Vector3(0.78f, 0.25f, -0.50f), 0.25f, ironMat, woodMat, brassMat);
            tc.Wheels.AddRange(new[] { wFL.transform, wFR.transform, wBL.transform, wBR.transform });

            // Push handles (interactable to push the entire cart!)
            var handleGroup = new GameObject("PushHandles");
            handleGroup.transform.SetParent(root.transform, false);
            handleGroup.transform.localPosition = new Vector3(-1.12f, 0.92f, 0);
            ProceduralMeshFactory.MakePrimitive("BarL", PrimitiveType.Cylinder, ironMat, handleGroup.transform, new Vector3(0, 0, -0.28f), new Vector3(0, 0, 90), new Vector3(0.045f, 0.26f, 0.045f));
            ProceduralMeshFactory.MakePrimitive("BarR", PrimitiveType.Cylinder, ironMat, handleGroup.transform, new Vector3(0, 0, 0.28f), new Vector3(0, 0, 90), new Vector3(0.045f, 0.26f, 0.045f));
            ProceduralMeshFactory.MakePrimitive("GripBar", PrimitiveType.Cylinder, accentMat, handleGroup.transform, new Vector3(-0.22f, 0, 0), new Vector3(90, 0, 0), new Vector3(0.055f, 0.32f, 0.055f));
            var hCol = handleGroup.AddComponent<BoxCollider>();
            hCol.size = new Vector3(0.45f, 0.24f, 0.78f);
            handleGroup.AddComponent<ThelaPushHandle>().Owner = tc;

            // Iconic red Indian LPG Cylinder on lower shelf
            var cyl = ProceduralMeshFactory.MakePart("Prop_GasCylinder", ProceduralMeshFactory.CreateGasCylinderMesh(),
                GamePalette.MakeToon("Mat_Cylinder", GamePalette.CylinderRed, 0.24f, 0.28f, 0.003f),
                root.transform, new Vector3(-0.56f, 0.02f, -0.05f), Vector3.zero, Vector3.one * 0.78f, false);
            cyl.AddComponent<BlenderAssetSlot>().AssetName = "Prop_GasCylinder";
            ProceduralMeshFactory.MakePrimitive("Valve", PrimitiveType.Cylinder, brassMat, cyl.transform, new Vector3(0, 0.59f, 0), Vector3.zero, new Vector3(0.055f, 0.04f, 0.055f));
            BlenderAssetIntegrator.TryAttachByKey(cyl, "GasCylinder", Vector3.zero, Vector3.zero, 0.62f, true, true);

            // 4 corner steel frame poles (needed by canopy cosmetics)
            Vector3[] poles = { new(-0.94f, 1.56f, -0.44f), new(0.94f, 1.56f, -0.44f), new(-0.94f, 1.56f, 0.44f), new(0.94f, 1.56f, 0.44f) };
            for (int i = 0; i < 4; i++)
                ProceduralMeshFactory.MakePrimitive($"FramePole_{i}", PrimitiveType.Cylinder, ironMat, root.transform, poles[i], Vector3.zero, new Vector3(0.042f, 0.62f, 0.042f));

            // === MODULAR COSMETICS (snap-fit Blender FBXs, toggle live with [C]!) ===
            tc.SlotAwning = BuildModularCosmeticSlot(root.transform, "Cosmetic_Awning_Striped", "Cosm_Awning_Striped_Classic");
            tc.SlotWarmBulbs = BuildCosmeticWarmBulbs(root.transform, tc);
            tc.SlotDiwaliJhalar = BuildCosmeticDiwaliJhalar(root.transform, tc, brassMat);
            tc.SlotMarigoldGarland = BuildModularCosmeticSlot(root.transform, "Cosmetic_Garland_Marigold", "Cosm_Garland_MarigoldToran");
            tc.SlotSignboard = BuildModularCosmeticSlot(root.transform, "Cosmetic_Signboard", "Cosm_Signboard_VintageBrass");
            tc.SlotGlassShowcase = BuildCosmeticGlassShowcase(root.transform, brassMat);
            tc.SlotBellAndRadio = BuildCosmeticBellAndRadio(root.transform, brassMat);

            // Detailed Underside Storage Compartment (opens Minecraft-style Storage UI with [E] / [I]!)
            var storageBay = new GameObject("Thela_UndersideStorage");
            storageBay.transform.SetParent(root.transform, false);
            storageBay.transform.localPosition = new Vector3(0.26f, 0.50f, -0.44f);
            ProceduralMeshFactory.MakePrimitive("DoorL", PrimitiveType.Cube, darkWood, storageBay.transform, new Vector3(-0.24f, 0, 0), Vector3.zero, new Vector3(0.44f, 0.42f, 0.04f));
            ProceduralMeshFactory.MakePrimitive("DoorR", PrimitiveType.Cube, darkWood, storageBay.transform, new Vector3(0.24f, 0, 0), Vector3.zero, new Vector3(0.44f, 0.42f, 0.04f));
            ProceduralMeshFactory.MakePrimitive("HandleL", PrimitiveType.Cylinder, brassMat, storageBay.transform, new Vector3(-0.08f, 0.02f, -0.035f), new Vector3(0, 0, 0), new Vector3(0.022f, 0.055f, 0.022f));
            ProceduralMeshFactory.MakePrimitive("HandleR", PrimitiveType.Cylinder, brassMat, storageBay.transform, new Vector3(0.08f, 0.02f, -0.035f), new Vector3(0, 0, 0), new Vector3(0.022f, 0.055f, 0.022f));
            ProceduralMeshFactory.MakePrimitive("CashGallaDrawer", PrimitiveType.Cube, accentMat, storageBay.transform, new Vector3(0.0f, 0.28f, -0.02f), Vector3.zero, new Vector3(0.92f, 0.12f, 0.05f));
            ProceduralMeshFactory.MakePrimitive("SpareCrate", PrimitiveType.Cube, GamePalette.MakeToon("Mat_SpareCrate", GamePalette.WallOchre), root.transform, new Vector3(0.32f, 0.38f, 0.02f), Vector3.zero, new Vector3(0.42f, 0.22f, 0.34f));
            var stCol = storageBay.AddComponent<BoxCollider>();
            stCol.size = new Vector3(0.98f, 0.52f, 0.24f);
            storageBay.AddComponent<ThelaStorageCompartment>();

            // Physical Brass Light Switch on right front corner pole ([E] Lights ON/OFF!)
            var swGo = new GameObject("Thela_LightSwitch");
            swGo.transform.SetParent(root.transform, false);
            swGo.transform.localPosition = new Vector3(0.805f, 1.32f, -0.415f);
            ProceduralMeshFactory.MakePrimitive("Plate", PrimitiveType.Cube, brassMat, swGo.transform, Vector3.zero, Vector3.zero, new Vector3(0.085f, 0.12f, 0.03f));
            var lever = ProceduralMeshFactory.MakePrimitive("Lever", PrimitiveType.Cube, ironMat, swGo.transform, new Vector3(0, 0, -0.032f), new Vector3(-28, 0, 0), new Vector3(0.022f, 0.06f, 0.022f));
            var swCol = swGo.AddComponent<BoxCollider>();
            swCol.size = new Vector3(0.14f, 0.16f, 0.12f);
            var swComp = swGo.AddComponent<ThelaLightSwitch>();
            swComp.Owner = tc;
            swComp.Lever = lever.transform;

            // === COOKING STATION (Stove + Knob + Patila + Mortar + Tray + 6 Dabbe + Jugs + Spoon + Cups!) ===
            var patila = BuildCookingStation(root.transform, steelMat, brassMat, ironMat);

            // Brass Okhli-Musal (Mortar & Pestle) for crushing Adrak & Elaichi!
            BuildMortarPestle(root.transform, brassMat, new Vector3(0.06f, 0.908f, 0.12f));

            // Multi-Cup Serving Tray sitting cleanly on open deck space!
            BuildServingTray(root.transform, brassMat, woodMat, new Vector3(0.42f, 0.916f, 0.16f));

            // Cup Dispensers on right side of deck
            BuildCupDispenser(root.transform, CupType.Kulhad, "Kulhad Stack", new Vector3(0.68f, 0.908f, -0.18f));
            BuildCupDispenser(root.transform, CupType.CuttingGlass, "Cutting Glasses", new Vector3(0.84f, 0.908f, -0.18f));
            BuildCupDispenser(root.transform, CupType.Paper, "Paper Cups", new Vector3(0.76f, 0.908f, 0.06f));

            // 6 Ingredient Dabbe along rear/middle deck (including Gud / Jaggery for non-sugar tea!)
            BuildIngredientDabba(root.transform, patila, IngredientId.ChaiPatti, "Chai Patti", GamePalette.AgedTeak, GamePalette.ChaiPattiDark, new Vector3(-0.26f, 0.908f, -0.26f));
            BuildIngredientDabba(root.transform, patila, IngredientId.Sugar, "Sugar", GamePalette.WallCream, GamePalette.SugarCream, new Vector3(-0.10f, 0.908f, -0.26f));
            BuildIngredientDabba(root.transform, patila, IngredientId.Gud, "Gud (Jaggery)", GamePalette.Saffron, GamePalette.AgedTeak, new Vector3(0.06f, 0.908f, -0.26f));
            BuildIngredientDabba(root.transform, patila, IngredientId.Adrak, "Adrak (Ginger)", GamePalette.WallOchre, GamePalette.AdrakTan, new Vector3(0.22f, 0.908f, -0.26f));
            BuildIngredientDabba(root.transform, patila, IngredientId.Elaichi, "Elaichi", GamePalette.MintFresh, GamePalette.ElaichiGreen, new Vector3(0.38f, 0.908f, -0.26f));
            BuildIngredientDabba(root.transform, patila, IngredientId.KaliMirch, "Kali Mirch", GamePalette.SteelDark, GamePalette.PepperDark, new Vector3(0.54f, 0.908f, -0.26f));

            // Milk Jug & Water Jug
            BuildJug(root.transform, ToolKind.MilkJug, "Milk Jug", GamePalette.ChaiMilk, new Vector3(-0.80f, 0.908f, -0.18f));
            BuildJug(root.transform, ToolKind.WaterJug, "Water Jug", GamePalette.ChaiWater, new Vector3(-0.80f, 0.908f, 0.14f));

            // Contrasting woven Tea-Cloth Runner under the spoon so the spoon pops cleanly!
            ProceduralMeshFactory.MakePrimitive("Cloth_CounterRunner", PrimitiveType.Cube,
                GamePalette.MakeToon("Mat_CounterCloth", GamePalette.RoyalTeal, 0.16f, 0.04f, 0.002f),
                root.transform, new Vector3(-0.16f, 0.913f, 0.16f), Vector3.zero, new Vector3(0.32f, 0.012f, 0.28f));

            // Clearly visible brass-handled Tea Spoon sitting atop the contrasting cloth runner!
            BuildSpoon(root.transform, brassMat, steelMat, new Vector3(-0.16f, 0.934f, 0.16f));

            // Upgrade THELA chassis visual to our latest bare modular Blender FBX (Thela_Basic_Chai.fbx)!
            // Native 1:1 metric height is 1.888m with countertop deck top at EXACTLY 0.907m!
            var thelaVis = BlenderAssetIntegrator.TryAttachByKey(root, "Thela_Basic", Vector3.zero, Vector3.zero, 1.888f, true, false);
            if (thelaVis != null)
            {
                // Hide any baked lower bulbs inside Thela_Basic_Chai.fbx so our new ON/OFF Edison wire bulbs replace them cleanly!
                var visRends = thelaVis.GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < visRends.Length; r++)
                {
                    string rn = visRends[r].gameObject.name.ToLowerInvariant();
                    if (rn.Contains("bulb") || rn.Contains("lamp"))
                        visRends[r].enabled = false;
                }
                string[] hideParts = { "CabinetBody", "FrontPanel", "LowerTrim", "SteelDeck", "LowerShelf", "Wheel_FL", "Wheel_FR", "Wheel_BL", "Wheel_BR", "FramePole_0", "FramePole_1", "FramePole_2", "FramePole_3", "Cosmetic_Awning_Striped", "Cosmetic_Signboard" };
                for (int i = 0; i < hideParts.Length; i++)
                {
                    var t = root.transform.Find(hideParts[i]);
                    if (t != null)
                    {
                        // Keep BoxCollider active on SteelDeck/CabinetBody so items still rest on the counter!
                        var rs = t.GetComponentsInChildren<Renderer>(true);
                        for (int r = 0; r < rs.Length; r++) rs[r].enabled = false;
                    }
                }
            }

            return tc;
        }

        private static ChaiPatila BuildCookingStation(Transform parent, Material steelMat, Material brassMat, Material ironMat)
        {
            // Classic Indian 1-burner steel gas stove
            var stove = new GameObject("Prop_Stove_Gas");
            stove.transform.SetParent(parent, false);
            stove.transform.localPosition = new Vector3(-0.46f, 0.908f, 0.08f);
            stove.AddComponent<BlenderAssetSlot>().AssetName = "Prop_Stove_Gas";

            ProceduralMeshFactory.MakePrimitive("StoveBody", PrimitiveType.Cube, steelMat, stove.transform, new Vector3(0, 0.04f, 0), Vector3.zero, new Vector3(0.36f, 0.08f, 0.34f), true);
            ProceduralMeshFactory.MakePrimitive("BurnerRing", PrimitiveType.Cylinder, brassMat, stove.transform, new Vector3(0, 0.086f, 0), Vector3.zero, new Vector3(0.14f, 0.015f, 0.14f));
            ProceduralMeshFactory.MakePrimitive("Grate1", PrimitiveType.Cube, ironMat, stove.transform, new Vector3(0, 0.098f, 0), Vector3.zero, new Vector3(0.26f, 0.014f, 0.018f));
            ProceduralMeshFactory.MakePrimitive("Grate2", PrimitiveType.Cube, ironMat, stove.transform, new Vector3(0, 0.098f, 0), new Vector3(0, 90, 0), new Vector3(0.26f, 0.014f, 0.018f));

            // Tight low blue burner flame ring (NO giant glowing column!)
            var flame = ProceduralMeshFactory.MakePrimitive("GasFlame", PrimitiveType.Cylinder,
                GamePalette.MakeToon("Mat_Flame", GamePalette.FlameBlue, 0.25f, 0.1f, 0f, GamePalette.FlameBlue * 1.15f),
                stove.transform, new Vector3(0, 0.094f, 0), Vector3.zero, new Vector3(0.135f, 0.011f, 0.135f));
            flame.SetActive(false);

            var fLightGo = new GameObject("FlameLight");
            fLightGo.transform.SetParent(stove.transform, false);
            fLightGo.transform.localPosition = new Vector3(0, 0.088f, 0);
            var fLight = fLightGo.AddComponent<Light>();
            fLight.type = LightType.Point;
            fLight.color = GamePalette.FlameOrange;
            fLight.range = 0.72f;
            fLight.intensity = 0.24f;
            fLight.enabled = false;

            // Patila saucepan sitting cleanly on stove grate
            var patGo = new GameObject("Prop_ChaiPatila");
            patGo.transform.SetParent(stove.transform, false);
            patGo.transform.localPosition = new Vector3(0, 0.102f, 0);
            patGo.AddComponent<BlenderAssetSlot>().AssetName = "Prop_ChaiPatila";

            var patMesh = ProceduralMeshFactory.CreatePatilaMesh();
            var patBodyObj = ProceduralMeshFactory.MakePart("PatilaBody", patMesh, steelMat, patGo.transform, Vector3.zero, Vector3.zero, Vector3.one);
            var patHandleObj = ProceduralMeshFactory.MakePrimitive("PatilaHandle", PrimitiveType.Cylinder, ironMat, patGo.transform, new Vector3(0.20f, 0.12f, 0), new Vector3(0, 0, 82), new Vector3(0.024f, 0.11f, 0.024f));
            if (BlenderAssetIntegrator.TryAttachByKey(patGo, "Patila", Vector3.zero, Vector3.zero, 0.16f, true, false, centerXZ: false) != null)
            {
                patBodyObj.SetActive(false);
                patHandleObj.SetActive(false);
            }

            var liq = ProceduralMeshFactory.MakePrimitive("ChaiLiquid", PrimitiveType.Cylinder,
                GamePalette.MakeToon("Mat_PatilaLiquid", GamePalette.ChaiWater, 0.1f, 0.28f, 0f),
                patGo.transform, new Vector3(0, 0.05f, 0), Vector3.zero, new Vector3(0.225f, 0.008f, 0.225f));
            liq.SetActive(false);

            var pCol = patGo.AddComponent<CylinderColliderStub>();
            var col = patGo.AddComponent<BoxCollider>();
            col.size = new Vector3(0.28f, 0.18f, 0.28f);
            col.center = new Vector3(0, 0.09f, 0);
            Object.DestroyImmediate(pCol);

            // Subtle silky steam particles using radial Gaussian puff texture (ZERO squares!)
            var steamGo = new GameObject("SteamFX");
            steamGo.transform.SetParent(patGo.transform, false);
            steamGo.transform.localPosition = new Vector3(0, 0.155f, 0);
            var ps = steamGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.22f, 0.36f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.24f);
            main.startColor = new Color(1f, 0.96f, 0.90f, 0.28f);
            main.maxParticles = 28;
            main.gravityModifier = -0.06f;
            var em = ps.emission;
            em.rateOverTime = 8f;
            em.enabled = false;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.08f;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.45f), new Keyframe(0.5f, 1.0f), new Keyframe(1f, 1.35f)));
            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.65f, 0.25f), new GradientAlphaKey(0f, 1f) });
            colLife.color = grad;
            var psr = ps.GetComponent<ParticleSystemRenderer>();
            psr.material = ParticleTextureFactory.GetSteamMaterial();
            psr.renderMode = ParticleSystemRenderMode.Billboard;

            var patila = patGo.AddComponent<ChaiPatila>();
            patila.LiquidDisc = liq.transform;
            patila.LiquidRenderer = liq.GetComponent<Renderer>();
            patila.SteamParticles = ps;

            // Make ChaiPatila pickable ([R] or [E] when brewed/empty!) to pour directly onto cups & trays!
            var patRb = patGo.AddComponent<Rigidbody>();
            patRb.isKinematic = true;
            var patGrab = patGo.AddComponent<GrabbableItem>();
            patGrab.Kind = ToolKind.Patila;
            patGrab.DisplayName = "Chai Patila";
            patGrab.HomeAnchor = stove.transform;
            patGrab.HeldLocalPos = new Vector3(0.06f, -0.24f, 0.52f);
            patGrab.HeldLocalRot = new Vector3(14f, -12f, 0f);

            // Magnetic burner snap anchor so Patila snaps dead-center atop the stove grates!
            var burnSnap = new GameObject("Snap_BurnerCenter");
            burnSnap.transform.SetParent(stove.transform, false);
            burnSnap.transform.localPosition = new Vector3(0, 0.102f, 0);
            var bs = burnSnap.AddComponent<SnapAnchor>();
            bs.AcceptedKind = ToolKind.Patila;
            bs.Label = "Stove Burner";
            bs.SnapRadius = 0.45f;

            // Rotary Gas Knob on front of stove with painted white dial line!
            var knobGo = new GameObject("GasKnob");
            knobGo.transform.SetParent(stove.transform, false);
            knobGo.transform.localPosition = new Vector3(0.11f, 0.042f, -0.18f);
            var knobVis = ProceduralMeshFactory.MakePrimitive("KnobCap", PrimitiveType.Cylinder,
                GamePalette.MakeToon("Mat_GasKnob", GamePalette.Vermilion),
                knobGo.transform, Vector3.zero, new Vector3(90, 0, 0), new Vector3(0.055f, 0.022f, 0.055f));
            ProceduralMeshFactory.MakePrimitive("DialLine", PrimitiveType.Cube,
                GamePalette.MakeToon("Mat_DialLine", GamePalette.UiParchment),
                knobVis.transform, new Vector3(0f, 1.05f, 0.24f), Vector3.zero, new Vector3(0.16f, 0.22f, 0.55f));
            var kCol = knobGo.AddComponent<BoxCollider>();
            kCol.size = new Vector3(0.10f, 0.10f, 0.08f);
            var knob = knobGo.AddComponent<GasKnob>();
            knob.Patila = patila;
            knob.KnobMesh = knobVis.transform;
            knob.FlameVisual = flame;
            knob.FlameLight = fLight;
            patila.LinkedGasKnob = knob;

            return patila;
        }

        private class CylinderColliderStub : MonoBehaviour { }

        private static void BuildIngredientDabba(Transform parent, ChaiPatila patila, IngredientId id, string label, Color tinCol, Color fillCol, Vector3 pos)
        {
            var go = new GameObject($"Dabba_{id}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.AddComponent<BlenderAssetSlot>().AssetName = $"Dabba_{id}";

            ProceduralMeshFactory.MakePart("Tin", ProceduralMeshFactory.CreateDabbaMesh(0.068f, 0.105f),
                GamePalette.MakeToon($"Mat_Tin_{id}", tinCol, 0.22f, 0.25f, 0.0028f),
                go.transform, Vector3.zero, Vector3.zero, Vector3.one);
            ProceduralMeshFactory.MakePrimitive("FillMound", PrimitiveType.Sphere,
                GamePalette.MakeToon($"Mat_Fill_{id}", fillCol, 0.15f, 0.05f, 0.001f),
                go.transform, new Vector3(0, 0.095f, 0), Vector3.zero, new Vector3(0.115f, 0.04f, 0.115f));

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.15f, 0.14f, 0.15f);
            col.center = new Vector3(0, 0.065f, 0);

            var dabba = go.AddComponent<IngredientDabba>();
            dabba.Ingredient = id;
            dabba.DisplayName = label;
            dabba.TargetPatila = patila;

            string ingKey = id switch
            {
                IngredientId.ChaiPatti => "Ing_ChaiPatti",
                IngredientId.Sugar => "Ing_Sugar",
                IngredientId.Gud => "Ing_Gud",
                IngredientId.KaliMirch => "Ing_KaliMirch",
                IngredientId.Adrak => "Ing_Adrak",
                IngredientId.Elaichi => "Ing_Elaichi",
                _ => "IngredientDabba"
            };
            bool fitH = id != IngredientId.Adrak && id != IngredientId.Elaichi;
            float sz = fitH ? 0.125f : 0.145f;
            if (BlenderAssetIntegrator.TryAttachByKey(go, ingKey, Vector3.zero, Vector3.zero, sz, fitH, true) != null)
            {
                // Keep FillMound visible & sized cleanly inside our 100% EMPTY hollow steel Blender dabba!
                var mound = go.transform.Find("FillMound");
                if (mound != null && !dabba.NeedsMortar)
                {
                    var mr = mound.GetComponent<Renderer>();
                    if (mr != null) mr.enabled = true;
                    mound.localPosition = new Vector3(0f, 0.082f, 0f);
                    mound.localScale = new Vector3(0.095f, 0.032f, 0.095f);
                }
            }
        }

        private static void BuildJug(Transform parent, ToolKind kind, string label, Color liquidColor, Vector3 pos)
        {
            var go = new GameObject($"Prop_{kind}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.AddComponent<BlenderAssetSlot>().AssetName = kind == ToolKind.MilkJug ? "Prop_MilkJug" : "Prop_WaterJug";

            var jugMeshObj = ProceduralMeshFactory.MakePart("JugMesh", ProceduralMeshFactory.CreateMilkJugMesh(),
                GamePalette.MakeToon($"Mat_{kind}", kind == ToolKind.MilkJug ? GamePalette.Steel : GamePalette.PlasticBlue, 0.26f, 0.35f, 0.0028f),
                go.transform, Vector3.zero, Vector3.zero, Vector3.one);
            var jugHandleObj = ProceduralMeshFactory.MakePrimitive("Handle", PrimitiveType.Cube, GamePalette.MakeToon($"Mat_{kind}_H", GamePalette.OutlineInk),
                go.transform, new Vector3(-0.085f, 0.11f, 0), Vector3.zero, new Vector3(0.02f, 0.12f, 0.025f));
            if (BlenderAssetIntegrator.TryAttachByKey(go, kind == ToolKind.MilkJug ? "MilkJug" : "WaterJug", Vector3.zero, Vector3.zero, 0.24f, true, false) != null)
            {
                jugMeshObj.SetActive(false);
                jugHandleObj.SetActive(false);
            }
            var liqTop = ProceduralMeshFactory.MakePrimitive("LiquidTop", PrimitiveType.Cylinder, GamePalette.MakeToon($"Mat_{kind}_L", liquidColor, 0.1f, 0.2f, 0f),
                go.transform, new Vector3(0, 0.18f, 0), Vector3.zero, new Vector3(0.09f, 0.008f, 0.09f));
            var lv = go.AddComponent<LiquidJugVisual>();
            lv.Ingredient = kind == ToolKind.MilkJug ? IngredientId.Milk : IngredientId.Water;
            lv.LiquidTop = liqTop.transform;

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.18f, 0.23f, 0.18f);
            col.center = new Vector3(0, 0.115f, 0);
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;

            var grab = go.AddComponent<GrabbableItem>();
            grab.Kind = kind;
            grab.DisplayName = label;
            grab.HomeAnchor = parent;
            grab.HeldLocalPos = new Vector3(0.30f, -0.25f, 0.48f);
            grab.HeldLocalRot = new Vector3(8f, 18f, 0f);
        }

        private static void BuildMortarPestle(Transform parent, Material brassMat, Vector3 pos)
        {
            var go = new GameObject("Prop_MortarPestle");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.AddComponent<BlenderAssetSlot>().AssetName = "Prop_MortarPestle";

            ProceduralMeshFactory.MakePrimitive("Base", PrimitiveType.Cylinder, brassMat, go.transform, new Vector3(0, 0.055f, 0), Vector3.zero, new Vector3(0.115f, 0.055f, 0.115f));
            var pestle = ProceduralMeshFactory.MakePrimitive("Pestle", PrimitiveType.Cylinder, brassMat, go.transform, new Vector3(0.014f, 0.118f, 0), new Vector3(0, 0, -24), new Vector3(0.025f, 0.075f, 0.025f));
            var contents = ProceduralMeshFactory.MakePrimitive("Contents", PrimitiveType.Sphere, GamePalette.MakeToon("Mat_MortarFill", GamePalette.AdrakTan), go.transform, new Vector3(0, 0.098f, 0), Vector3.zero, new Vector3(0.058f, 0.03f, 0.058f));
            contents.SetActive(false);

            var dustGo = new GameObject("SpiceDustFX");
            dustGo.transform.SetParent(go.transform, false);
            dustGo.transform.localPosition = new Vector3(0, 0.12f, 0);
            var dps = dustGo.AddComponent<ParticleSystem>();
            var dm = dps.main;
            dm.loop = false;
            dm.playOnAwake = false;
            dm.startLifetime = 0.45f;
            dm.startSpeed = 0.65f;
            dm.startSize = 0.06f;
            var dem = dps.emission;
            dem.enabled = true;
            dem.SetBursts(new[] { new ParticleSystem.Burst(0f, 8) });
            dps.GetComponent<ParticleSystemRenderer>().material = ParticleTextureFactory.GetSpiceDustMaterial();

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.15f, 0.18f, 0.15f);
            col.center = new Vector3(0, 0.09f, 0);
            var mp = go.AddComponent<MortarPestle>();
            mp.PestleTransform = pestle.transform;
            mp.DustParticles = dps;
            mp.ContentsVisual = contents;
            BlenderAssetIntegrator.TryAttachByKey(go, "MortarPestle", Vector3.zero, Vector3.zero, 0.16f, true, false);
            go.transform.Find("Base")?.gameObject.SetActive(false);
            pestle.GetComponent<Renderer>().enabled = false;
        }

        private static void BuildServingTray(Transform parent, Material brassMat, Material steelMat, Vector3 pos)
        {
            var go = new GameObject("Prop_ServingTray");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.AddComponent<BlenderAssetSlot>().AssetName = "Prop_ServingTray";

            ProceduralMeshFactory.MakePrimitive("TrayDeck", PrimitiveType.Cube, steelMat, go.transform, new Vector3(0, 0.014f, 0), Vector3.zero, new Vector3(0.38f, 0.028f, 0.28f));
            ProceduralMeshFactory.MakePrimitive("RimF", PrimitiveType.Cube, brassMat, go.transform, new Vector3(0, 0.026f, 0.135f), Vector3.zero, new Vector3(0.39f, 0.028f, 0.018f));
            ProceduralMeshFactory.MakePrimitive("RimB", PrimitiveType.Cube, brassMat, go.transform, new Vector3(0, 0.026f, -0.135f), Vector3.zero, new Vector3(0.39f, 0.028f, 0.018f));
            ProceduralMeshFactory.MakePrimitive("RimL", PrimitiveType.Cube, brassMat, go.transform, new Vector3(-0.185f, 0.026f, 0), Vector3.zero, new Vector3(0.018f, 0.028f, 0.28f));
            ProceduralMeshFactory.MakePrimitive("RimR", PrimitiveType.Cube, brassMat, go.transform, new Vector3(0.185f, 0.026f, 0), Vector3.zero, new Vector3(0.018f, 0.028f, 0.28f));

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.40f, 0.06f, 0.30f);
            col.center = new Vector3(0, 0.03f, 0);
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            var tray = go.AddComponent<ServingTray>();
            tray.DisplayName = "Serving Tray";
            tray.HeldLocalPos = new Vector3(0.0f, -0.26f, 0.54f);
            tray.HeldLocalRot = new Vector3(12f, 0f, 0f);
            BlenderAssetIntegrator.TryAttachByKey(go, "ServingTray", Vector3.zero, Vector3.zero, 0.42f, false, true);
        }

        private static void BuildSpoon(Transform parent, Material brassMat, Material steelMat, Vector3 pos)
        {
            var go = new GameObject("Prop_Spoon_Tea");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.AddComponent<BlenderAssetSlot>().AssetName = "Prop_Spoon_Tea";

            ProceduralMeshFactory.MakePrimitive("Handle", PrimitiveType.Cube, brassMat, go.transform, Vector3.zero, new Vector3(0, 22, 0), new Vector3(0.028f, 0.014f, 0.22f));
            ProceduralMeshFactory.MakePrimitive("Bowl", PrimitiveType.Sphere, steelMat, go.transform, new Vector3(-0.042f, 0.004f, -0.115f), Vector3.zero, new Vector3(0.062f, 0.024f, 0.088f));
            var scoop = ProceduralMeshFactory.MakePrimitive("ScoopMound", PrimitiveType.Sphere, GamePalette.MakeToon("Mat_SpoonScoop", GamePalette.ChaiPattiDark), go.transform, new Vector3(0.082f, 0.022f, 0f), Vector3.zero, new Vector3(0.042f, 0.024f, 0.048f));
            scoop.SetActive(false);

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.14f, 0.08f, 0.28f);
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;

            var grab = go.AddComponent<GrabbableItem>();
            grab.Kind = ToolKind.Spoon;
            grab.DisplayName = "Tea Spoon";
            grab.ScoopVisual = scoop;
            grab.HomeAnchor = parent;
            grab.HeldLocalPos = new Vector3(0.28f, -0.22f, 0.46f);
            grab.HeldLocalRot = new Vector3(14f, 166f, 0f);
            if (BlenderAssetIntegrator.TryAttachByKey(go, "TeaSpoon", Vector3.zero, Vector3.zero, 0.24f, false, false) != null)
            {
                go.transform.Find("Handle")?.gameObject.SetActive(false);
                go.transform.Find("Bowl")?.gameObject.SetActive(false);
            }
        }

        private static void BuildCupDispenser(Transform parent, CupType type, string label, Vector3 pos)
        {
            var go = new GameObject($"Dispenser_{type}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            Mesh mesh = type == CupType.Kulhad ? ProceduralMeshFactory.CreateKulhadMesh()
                      : type == CupType.CuttingGlass ? ProceduralMeshFactory.CreateCuttingGlassMesh()
                      : ProceduralMeshFactory.CreatePaperCupMesh();
            Color col = type == CupType.Kulhad ? GamePalette.TerracottaCup
                      : type == CupType.CuttingGlass ? GamePalette.GlassTint
                      : GamePalette.UiParchment;
            var mat = GamePalette.MakeToon($"Mat_Disp_{type}", col, 0.25f, type == CupType.CuttingGlass ? 0.45f : 0.08f, 0.0025f);

            for (int i = 0; i < 4; i++)
                ProceduralMeshFactory.MakePart($"Stack_{i}", mesh, mat, go.transform, new Vector3(0, i * 0.038f, 0), Vector3.zero, Vector3.one);

            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.12f, 0.24f, 0.12f);
            bc.center = new Vector3(0, 0.12f, 0);

            var disp = go.AddComponent<CupStackDispenser>();
            disp.Type = type;
            disp.DisplayName = label;
        }

        private static GameObject BuildModularCosmeticSlot(Transform parent, string objName, string catalogKey)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            BlenderAssetIntegrator.TryAttachByKey(go, catalogKey, Vector3.zero, Vector3.zero, 0f, true, false, centerXZ: false);
            return go;
        }

        private static GameObject BuildCosmeticAwning(Transform parent, Material accentMat)
        {
            var go = new GameObject("Cosmetic_Awning_Striped");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0, 2.22f, 0.02f);
            go.AddComponent<BlenderAssetSlot>().AssetName = "Cosmetic_Awning_Striped";
            // Dedicated awning material with outline off so thin cloth never z-fights black!
            var canopyMat = GamePalette.MakeToon("Mat_AwningCanopy", GamePalette.Vermilion, 0.22f, 0.06f, 0.0f);
            ProceduralMeshFactory.MakePart("Canopy", ProceduralMeshFactory.CreateScallopedAwningMesh(), canopyMat, go.transform, Vector3.zero, Vector3.zero, Vector3.one);
            return go;
        }

        private static GameObject BuildCosmeticWarmBulbs(Transform parent, ThelaController tc)
        {
            var go = new GameObject("Cosmetic_Lights_WarmBulbs");
            go.transform.SetParent(parent, false);
            go.AddComponent<BlenderAssetSlot>().AssetName = "Cosmetic_Lights_WarmBulbs";
            var glowMat = GamePalette.MakeToon("Mat_WarmBulb", GamePalette.WarmBulbGlow, 0.2f, 0.1f, 0f, GamePalette.WarmBulbGlow * 2.2f);
            // Continuous curved black electrical wire strung cleanly under front awning edge!
            var wireGo = new GameObject("BulbWire");
            wireGo.transform.SetParent(go.transform, false);
            var lr = wireGo.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.positionCount = 17;
            lr.startWidth = 0.014f;
            lr.endWidth = 0.014f;
            lr.material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = new Color(0.08f, 0.08f, 0.09f) };
            for (int w = 0; w < 17; w++)
            {
                float u = (w / 16f) * 2f - 1f;
                float wx = u * 0.84f;
                float sag = (1f - u * u) * 0.065f;
                lr.SetPosition(w, new Vector3(wx, 1.82f - sag, 0.50f));
            }

            // Hang our 9 Edison ON/OFF bulbs directly FROM the wire (socket at top, glowing glass hanging DOWN!)
            for (int i = -4; i <= 4; i++)
            {
                float u = i / 4f;
                float bx = u * 0.80f;
                float sag = (1f - u * u) * 0.065f;
                var bulb = new GameObject($"BulbF_{i}");
                bulb.transform.SetParent(go.transform, false);
                bulb.transform.localPosition = new Vector3(bx, 1.82f - sag - 0.11f, 0.50f);

                var onVis = new GameObject("BulbON");
                onVis.transform.SetParent(bulb.transform, false);
                if (BlenderAssetIntegrator.TryAttachByKey(onVis, "Prop_Bulb_Warm_ON", Vector3.zero, Vector3.zero, 0.11f, true, false) == null)
                    ProceduralMeshFactory.MakePrimitive("SphereON", PrimitiveType.Sphere, glowMat, onVis.transform, Vector3.zero, Vector3.zero, Vector3.one * 0.065f);
                onVis.transform.localEulerAngles = new Vector3(180f, 0f, 0f);
                onVis.transform.localPosition = new Vector3(0f, 0.11f, 0f);

                var offVis = new GameObject("BulbOFF");
                offVis.transform.SetParent(bulb.transform, false);
                if (BlenderAssetIntegrator.TryAttachByKey(offVis, "Prop_Bulb_Warm_OFF", Vector3.zero, Vector3.zero, 0.11f, true, false) == null)
                    ProceduralMeshFactory.MakePrimitive("SphereOFF", PrimitiveType.Sphere, GamePalette.MakeToon("Mat_BulbOff", new Color(0.72f, 0.75f, 0.78f), 0.08f, 0.15f, 0f), offVis.transform, Vector3.zero, Vector3.zero, Vector3.one * 0.065f);
                offVis.transform.localEulerAngles = new Vector3(180f, 0f, 0f);
                offVis.transform.localPosition = new Vector3(0f, 0.11f, 0f);
                offVis.SetActive(false);

                // Individual warm bulb point lights (NO single blown-out center light!)
                if (i % 2 == 0)
                {
                    var lg = new GameObject($"BulbLight_{i}");
                    lg.transform.SetParent(onVis.transform, false);
                    lg.transform.localPosition = new Vector3(0f, 0.06f, 0f);
                    var light = lg.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.color = GamePalette.WarmBulbGlow;
                    light.range = 2.4f;
                    light.intensity = 0.42f;
                    tc.StallLights.Add(light);
                }
            }
            return go;
        }

        private static GameObject BuildCosmeticDiwaliJhalar(Transform parent, ThelaController tc, Material brassMat)
        {
            var go = new GameObject("Cosmetic_Lights_DiwaliJhalar");
            go.transform.SetParent(parent, false);
            go.AddComponent<BlenderAssetSlot>().AssetName = "Cosmetic_Lights_DiwaliJhalar";
            Color[] colors = { GamePalette.DiwaliWarm, GamePalette.DiwaliCoral, GamePalette.DiwaliMint };

            for (int x = -6; x <= 6; x++)
            {
                int drop = 3 + Mathf.Abs(x % 3);
                for (int y = 0; y < drop; y++)
                {
                    Color c = colors[(Mathf.Abs(x) + y) % colors.Length];
                    var mat = GamePalette.MakeToon($"Mat_Jhalar_{c}", c, 0.2f, 0.1f, 0f, c * 2.6f);
                    ProceduralMeshFactory.MakePrimitive($"LED_{x}_{y}", PrimitiveType.Sphere, mat, go.transform, new Vector3(x * 0.15f, 2.05f - y * 0.11f, 0.60f), Vector3.zero, Vector3.one * 0.045f);
                }
            }
            // Two brass lanterns at front corners
            var lanMesh = ProceduralMeshFactory.CreateLanternMesh();
            ProceduralMeshFactory.MakePart("Lantern_L", lanMesh, brassMat, go.transform, new Vector3(-0.92f, 1.72f, 0.56f), Vector3.zero, Vector3.one);
            ProceduralMeshFactory.MakePart("Lantern_R", lanMesh, brassMat, go.transform, new Vector3(0.92f, 1.72f, 0.56f), Vector3.zero, Vector3.one);

            var lg = new GameObject("DiwaliGlowLight");
            lg.transform.SetParent(go.transform, false);
            lg.transform.localPosition = new Vector3(0, 1.8f, 0.72f);
            var light = lg.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = GamePalette.DiwaliWarm;
            light.range = 6.5f;
            light.intensity = 1.35f;
            tc.StallLights.Add(light);
            return go;
        }

        private static GameObject BuildCosmeticMarigoldGarland(Transform parent)
        {
            var go = new GameObject("Cosmetic_Garland_Marigold");
            go.transform.SetParent(parent, false);
            go.AddComponent<BlenderAssetSlot>().AssetName = "Cosmetic_Garland_Marigold";
            var orange = GamePalette.MakeToon("Mat_MarigoldOrange", GamePalette.Saffron, 0.2f, 0.05f, 0.002f);
            var yellow = GamePalette.MakeToon("Mat_MarigoldYellow", GamePalette.Marigold, 0.2f, 0.05f, 0.002f);
            for (int i = -7; i <= 7; i++)
            {
                float x = i * 0.125f;
                float sag = -Mathf.Cos(x * 1.4f) * 0.08f;
                ProceduralMeshFactory.MakePrimitive($"Flower_{i}", PrimitiveType.Sphere, (Mathf.Abs(i) % 2 == 0) ? orange : yellow,
                    go.transform, new Vector3(x, 2.04f + sag, 0.50f), Vector3.zero, new Vector3(0.085f, 0.085f, 0.085f));
            }
            // Classic hanging Nimbu-Mirchi charm on corner pole!
            ProceduralMeshFactory.MakePrimitive("Nimbu", PrimitiveType.Sphere, yellow, go.transform, new Vector3(0.95f, 1.72f, 0.48f), Vector3.zero, new Vector3(0.05f, 0.05f, 0.05f));
            var chiliMat = GamePalette.MakeToon("Mat_Mirchi", GamePalette.MintFresh);
            for (int c = 0; c < 3; c++)
                ProceduralMeshFactory.MakePrimitive($"Mirchi_{c}", PrimitiveType.Capsule, chiliMat, go.transform, new Vector3(0.95f, 1.65f - c * 0.05f, 0.48f), new Vector3(0, 0, c * 15 - 15), new Vector3(0.018f, 0.045f, 0.018f));
            return go;
        }

        private static GameObject BuildCosmeticSignboard(Transform parent, Material brassMat, Material accentMat)
        {
            var go = new GameObject("Cosmetic_Signboard");
            go.transform.SetParent(parent, false);
            go.AddComponent<BlenderAssetSlot>().AssetName = "Cosmetic_Signboard";
            ProceduralMeshFactory.MakePrimitive("Frame", PrimitiveType.Cube, brassMat, go.transform, new Vector3(0, 2.48f, 0.46f), Vector3.zero, new Vector3(1.58f, 0.40f, 0.08f));
            ProceduralMeshFactory.MakePrimitive("Board", PrimitiveType.Cube, accentMat, go.transform, new Vector3(0, 2.48f, 0.495f), Vector3.zero, new Vector3(1.48f, 0.32f, 0.03f));
            return go;
        }

        private static GameObject BuildCosmeticGlassShowcase(Transform parent, Material brassMat)
        {
            var go = new GameObject("Cosmetic_GlassShowcase");
            go.transform.SetParent(parent, false);
            go.AddComponent<BlenderAssetSlot>().AssetName = "Cosmetic_GlassShowcase";
            var glassMat = GamePalette.MakeLitTransparent("Mat_ShowcaseGlass", new Color(0.75f, 0.90f, 0.92f, 0.35f));
            ProceduralMeshFactory.MakePrimitive("CaseGlass", PrimitiveType.Cube, glassMat, go.transform, new Vector3(0.32f, 1.15f, 0.25f), Vector3.zero, new Vector3(0.56f, 0.36f, 0.36f));
            ProceduralMeshFactory.MakePrimitive("BrassBase", PrimitiveType.Cube, brassMat, go.transform, new Vector3(0.32f, 0.99f, 0.25f), Vector3.zero, new Vector3(0.58f, 0.03f, 0.38f));
            var samosaMesh = ProceduralMeshFactory.CreateSamosaMesh();
            var samosaMat = GamePalette.MakeToon("Mat_Samosa", GamePalette.Saffron, 0.22f, 0.08f, 0.002f);
            for (int i = 0; i < 4; i++)
                ProceduralMeshFactory.MakePart($"Samosa_{i}", samosaMesh, samosaMat, go.transform, new Vector3(0.18f + (i % 2) * 0.14f, 1.01f, 0.20f + (i / 2) * 0.12f), new Vector3(0, i * 40f, 0), Vector3.one * 1.15f);
            return go;
        }

        private static GameObject BuildCosmeticBellAndRadio(Transform parent, Material brassMat)
        {
            var go = new GameObject("Cosmetic_BrassBell_Radio");
            go.transform.SetParent(parent, false);
            go.AddComponent<BlenderAssetSlot>().AssetName = "Cosmetic_BrassBell_Radio";
            ProceduralMeshFactory.MakePrimitive("Radio", PrimitiveType.Cube, GamePalette.MakeToon("Mat_Radio", GamePalette.RoyalTeal), go.transform, new Vector3(-0.78f, 1.08f, 0.34f), new Vector3(0, 22, 0), new Vector3(0.24f, 0.16f, 0.10f));
            ProceduralMeshFactory.MakePrimitive("Bell", PrimitiveType.Cylinder, brassMat, go.transform, new Vector3(-0.92f, 1.88f, 0.48f), Vector3.zero, new Vector3(0.11f, 0.09f, 0.11f));
            return go;
        }

        private static void BuildStarterFurnitureAndTools(Transform thela, Vector3 stallPos)
        {
            // 2 movable iconic Indian red plastic stools + 1 folding chair (all claimable SeatSpots!)
            BuildPlasticStool("Furn_PlasticStool_1", stallPos + new Vector3(-2.05f, 0f, -1.75f));
            BuildPlasticStool("Furn_PlasticStool_2", stallPos + new Vector3(2.05f, 0f, -1.75f));
            var starterChair = ExpandedFurnitureLights.BuildFoldingChair(null, stallPos + new Vector3(-0.95f, 0f, -2.0f));
            starterChair.AddComponent<BoxCollider>().size = new Vector3(0.46f, 0.84f, 0.46f);
            starterChair.GetComponent<BoxCollider>().center = new Vector3(0, 0.42f, 0);
            starterChair.AddComponent<Rigidbody>().isKinematic = true;
            var cg = starterChair.AddComponent<GrabbableItem>();
            cg.Kind = ToolKind.Furniture; cg.DisplayName = "Folding Chair"; cg.PlaceableOnFloor = true;
            starterChair.AddComponent<SeatSpot>().SeatHeight = 0.46f;
            BlenderAssetIntegrator.TryAttachByKey(starterChair, "FoldingChair", Vector3.zero, Vector3.zero, 0.84f, true, true);
            // 1 movable tea table beside the stools
            BuildTeaTable("Furn_TeaTable_1", stallPos + new Vector3(-2.45f, 0f, -1.05f));

            // Authentic Phool Jhaadu (broom) leaning against right edge of thela + magnetic SnapAnchor!
            var broomSnapGo = new GameObject("Snap_BroomSide");
            broomSnapGo.transform.SetParent(thela, false);
            broomSnapGo.transform.localPosition = new Vector3(1.12f, 0.45f, 0.1f);
            broomSnapGo.transform.localEulerAngles = new Vector3(0, 0, -14);
            var brSnap = broomSnapGo.AddComponent<SnapAnchor>();
            brSnap.AcceptedKind = ToolKind.Broom;
            brSnap.Label = "Thela Side Hook";
            brSnap.SnapRadius = 0.72f;

            var broom = new GameObject("Tool_Jhaadu_Broom");
            broom.transform.SetParent(thela, false);
            broom.transform.localPosition = new Vector3(1.12f, 0.45f, 0.1f);
            broom.transform.localEulerAngles = new Vector3(0, 0, -14);
            broom.AddComponent<BlenderAssetSlot>().AssetName = "Tool_Jhaadu_Broom";
            ProceduralMeshFactory.MakePrimitive("Handle", PrimitiveType.Cylinder, GamePalette.MakeToon("Mat_BroomWrap", GamePalette.Vermilion), broom.transform, new Vector3(0, 0.25f, 0), Vector3.zero, new Vector3(0.05f, 0.26f, 0.05f));
            ProceduralMeshFactory.MakePrimitive("Bristles", PrimitiveType.Cylinder, GamePalette.MakeToon("Mat_Bristles", GamePalette.RopeTan), broom.transform, new Vector3(0, -0.18f, 0), Vector3.zero, new Vector3(0.18f, 0.28f, 0.08f));
            broom.AddComponent<BoxCollider>().size = new Vector3(0.24f, 0.92f, 0.16f);
            broom.AddComponent<Rigidbody>().isKinematic = true;
            var bg = broom.AddComponent<GrabbableItem>();
            bg.Kind = ToolKind.Broom;
            bg.DisplayName = "Phool Jhaadu (Broom)";
            bg.HomeAnchor = thela;
            bg.HeldLocalPos = new Vector3(0.38f, -0.28f, 0.56f);
            bg.HeldLocalRot = new Vector3(32, -12, 188);
            BlenderAssetIntegrator.TryAttachByKey(broom, "Broom", new Vector3(0f, -0.44f, 0f), Vector3.zero, 0.92f, true, true);

            // Coiled Water Pipe + Brass Spray Nozzle + magnetic SnapAnchor!
            var pipeSnapGo = new GameObject("Snap_WaterPipe");
            pipeSnapGo.transform.SetParent(thela, false);
            pipeSnapGo.transform.localPosition = new Vector3(1.14f, 0.18f, -0.35f);
            var pSnap = pipeSnapGo.AddComponent<SnapAnchor>();
            pSnap.AcceptedKind = ToolKind.WaterPipe;
            pSnap.Label = "Thela Pipe Hook";
            pSnap.SnapRadius = 0.65f;

            var pipe = new GameObject("Tool_WaterPipe");
            pipe.transform.SetParent(thela, false);
            pipe.transform.localPosition = new Vector3(1.14f, 0.18f, -0.35f);
            pipe.AddComponent<BlenderAssetSlot>().AssetName = "Tool_WaterPipe";
            ProceduralMeshFactory.MakePrimitive("HoseCoil", PrimitiveType.Cylinder, GamePalette.MakeToon("Mat_Hose", GamePalette.HoseGreen), pipe.transform, Vector3.zero, Vector3.zero, new Vector3(0.32f, 0.08f, 0.32f));
            ProceduralMeshFactory.MakePrimitive("Nozzle", PrimitiveType.Cylinder, GamePalette.MakeToon("Mat_Nozzle", GamePalette.Brass), pipe.transform, new Vector3(0.16f, 0.08f, 0.08f), new Vector3(90, 0, 0), new Vector3(0.045f, 0.09f, 0.045f));
            pipe.AddComponent<BoxCollider>().size = new Vector3(0.36f, 0.22f, 0.36f);
            pipe.AddComponent<Rigidbody>().isKinematic = true;
            var pg = pipe.AddComponent<GrabbableItem>();
            pg.Kind = ToolKind.WaterPipe;
            pg.DisplayName = "Water Pipe";
            pg.HomeAnchor = thela;
            pg.HeldLocalPos = new Vector3(0.34f, -0.24f, 0.48f);
            pg.HeldLocalRot = new Vector3(10, 0, 0);
            BlenderAssetIntegrator.TryAttachByKey(pipe, "WaterPipe", new Vector3(0f, -0.10f, 0f), Vector3.zero, 0.36f, false, true);

            // Street Dustbin (interactive!) — unscaled root so VisualModel stays full height & grounded!
            var bin = new GameObject("Prop_Dustbin");
            bin.transform.position = stallPos + new Vector3(1.85f, 0f, -0.3f);
            bin.AddComponent<BlenderAssetSlot>().AssetName = "Prop_Dustbin";
            ProceduralMeshFactory.MakePrimitive("FallbackBin", PrimitiveType.Cylinder,
                GamePalette.MakeToon("Mat_Bin", GamePalette.PlasticBlue),
                bin.transform, new Vector3(0f, 0.36f, 0f), Vector3.zero, new Vector3(0.42f, 0.36f, 0.42f));
            var binCol = bin.AddComponent<BoxCollider>();
            binCol.size = new Vector3(0.56f, 0.72f, 0.56f);
            binCol.center = new Vector3(0f, 0.36f, 0f);
            bin.AddComponent<DustbinInteract>();
            BlenderAssetIntegrator.TryAttachByKey(bin, "Dustbin", Vector3.zero, Vector3.zero, 0.72f, true, true);
        }

        private static void BuildPlasticStool(string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            go.AddComponent<BlenderAssetSlot>().AssetName = "Furn_PlasticStool";
            var redMat = GamePalette.MakeToon("Mat_StoolRed", GamePalette.Vermilion, 0.22f, 0.25f, 0.003f);
            ProceduralMeshFactory.MakePart("Seat", ProceduralMeshFactory.CreateStoolTopMesh(), redMat, go.transform, new Vector3(0, 0.38f, 0), Vector3.zero, Vector3.one);
            Vector3[] legs = { new(-0.11f, 0.19f, -0.11f), new(0.11f, 0.19f, -0.11f), new(-0.11f, 0.19f, 0.11f), new(0.11f, 0.19f, 0.11f) };
            for (int i = 0; i < 4; i++)
                ProceduralMeshFactory.MakePrimitive($"Leg_{i}", PrimitiveType.Cube, redMat, go.transform, legs[i], Vector3.zero, new Vector3(0.045f, 0.38f, 0.045f));

            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.35f, 0.43f, 0.35f);
            bc.center = new Vector3(0, 0.215f, 0);
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            var grab = go.AddComponent<GrabbableItem>();
            grab.Kind = ToolKind.Furniture;
            grab.DisplayName = "Plastic Stool";
            grab.PlaceableOnFloor = true;
            grab.HeldLocalPos = new Vector3(0.0f, -0.35f, 0.92f);
            go.AddComponent<SeatSpot>().SeatHeight = 0.42f;
            BlenderAssetIntegrator.TryAttachByKey(go, "PlasticStool", Vector3.zero, Vector3.zero, 0.43f, true, true);
        }

        private static void BuildTeaTable(string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            go.AddComponent<BlenderAssetSlot>().AssetName = "Furn_TeaTable";
            var topMat = GamePalette.MakeToon("Mat_TableTop", GamePalette.Steel, 0.25f, 0.35f, 0.003f);
            var legMat = GamePalette.MakeToon("Mat_TableLeg", GamePalette.OutlineInk);
            ProceduralMeshFactory.MakePrimitive("Top", PrimitiveType.Cube, topMat, go.transform, new Vector3(0, 0.56f, 0), Vector3.zero, new Vector3(0.76f, 0.045f, 0.76f), true);
            Vector3[] legs = { new(-0.32f, 0.28f, -0.32f), new(0.32f, 0.28f, -0.32f), new(-0.32f, 0.28f, 0.32f), new(0.32f, 0.28f, 0.32f) };
            for (int i = 0; i < 4; i++)
                ProceduralMeshFactory.MakePrimitive($"Leg_{i}", PrimitiveType.Cylinder, legMat, go.transform, legs[i], Vector3.zero, new Vector3(0.04f, 0.28f, 0.04f));

            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.76f, 0.58f, 0.76f);
            bc.center = new Vector3(0, 0.29f, 0);
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            var grab = go.AddComponent<GrabbableItem>();
            grab.Kind = ToolKind.Furniture;
            grab.DisplayName = "Tea Table";
            grab.PlaceableOnFloor = true;
            grab.HeldLocalPos = new Vector3(0.0f, -0.38f, 1.15f);
            BlenderAssetIntegrator.TryAttachByKey(go, "WoodenTable", Vector3.zero, Vector3.zero, 0.58f, true, true);
        }

        private static ParticleSystem BuildWaterSprayFx(Transform parent)
        {
            var go = new GameObject("WaterSprayFX");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.startLifetime = 0.55f;
            main.startSpeed = 7.5f;
            main.startSize = 0.08f;
            main.gravityModifier = 0.9f;
            main.startColor = new Color(0.68f, 0.92f, 1.0f, 0.75f);
            var em = ps.emission;
            em.rateOverTime = 65f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 8f;
            sh.radius = 0.04f;
            ps.GetComponent<ParticleSystemRenderer>().material = ParticleTextureFactory.GetWaterDropMaterial();
            ps.Stop();
            return ps;
        }

        private static PlayerController BuildPlayer(Vector3 pos, float yaw)
        {
            var go = new GameObject("Player_Chaiwala");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);

            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.72f;
            cc.radius = 0.34f;
            cc.center = new Vector3(0, 0.86f, 0);

            var pc = go.AddComponent<PlayerController>();

            var camPivot = new GameObject("CameraPivot");
            camPivot.transform.SetParent(go.transform, false);
            camPivot.transform.localPosition = new Vector3(0, 1.62f, 0);
            pc.CameraPivot = camPivot.transform;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(camPivot.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.08f;
            cam.fieldOfView = 68f;
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            camGo.AddComponent<AudioListener>();

            var hold = new GameObject("HoldPoint");
            hold.transform.SetParent(camPivot.transform, false);

            var inter = go.AddComponent<PlayerInteractor>();
            inter.RayOrigin = camGo.transform;
            inter.HoldPoint = hold.transform;

            var tp = go.AddComponent<ThirdPersonCameraToggle>();
            tp.CameraPivot = camPivot.transform;
            tp.MainCam = cam;

            return pc;
        }

        private static void BuildUI()
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            var canvasGo = new GameObject("ChaiHUD_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1520, 855);

            var ui = canvasGo.AddComponent<PrototypeUIController>();

            // ==================== TOP-LEFT LEDGER CARD ====================
            var ledger = UIThemeFactory.CreatePanel("LedgerPill", canvasGo.transform,
                new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.93f),
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -24), new Vector2(368, 114), true, 16);
            UIThemeFactory.AddBrassBorder(ledger, GamePalette.UiBrass, 2f, 16);

            // Row 1: Coin Icon + Crisp Tabular ₹ Cash
            UIThemeFactory.CreateIcon("CoinIcon", ledger, UIThemeFactory.GetCoinIconSprite(), GamePalette.Marigold,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -12), new Vector2(28, 28));
            ui.CashText = UIThemeFactory.CreateFixedText("Cash", ledger, "₹ 450", 30, GamePalette.Marigold,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(52, -9), new Vector2(-68, 36),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            // Row 2: Clock Icon + Day / Time / Phase
            UIThemeFactory.CreateIcon("ClockIcon", ledger, UIThemeFactory.GetClockIconSprite(), GamePalette.UiParchmentDark,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -48), new Vector2(16, 16));
            ui.ClockText = UIThemeFactory.CreateFixedText("Clock", ledger, "Day 1  ·  04:30 PM  ·  Golden Dusk", 13, GamePalette.UiParchment,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(40, -45), new Vector2(-54, 22),
                TextAnchor.MiddleLeft, FontStyle.Normal);

            // Subtle hairline rule
            var rule = new GameObject("LedgerRule", typeof(RectTransform), typeof(Image));
            rule.transform.SetParent(ledger, false);
            var rlRt = rule.GetComponent<RectTransform>();
            rlRt.anchorMin = new Vector2(0, 1); rlRt.anchorMax = new Vector2(1, 1); rlRt.pivot = new Vector2(0.5f, 1);
            rlRt.offsetMin = new Vector2(16, -73); rlRt.offsetMax = new Vector2(-16, -72);
            var rlImg = rule.GetComponent<Image>();
            rlImg.sprite = UIThemeFactory.GetWhiteSprite();
            rlImg.color = new Color(GamePalette.UiBrass.r, GamePalette.UiBrass.g, GamePalette.UiBrass.b, 0.30f);
            rlImg.raycastTarget = false;

            // Row 3: Cleanliness & Appeal mini progress bars
            UIThemeFactory.CreateIcon("BroomIcon", ledger, UIThemeFactory.GetBroomIconSprite(), GamePalette.MintFresh,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0.5f), new Vector2(16, 20), new Vector2(16, 16));
            var cleanTrack = new GameObject("CleanTrack", typeof(RectTransform), typeof(Image));
            cleanTrack.transform.SetParent(ledger, false);
            var ctRt = cleanTrack.GetComponent<RectTransform>();
            ctRt.anchorMin = ctRt.anchorMax = new Vector2(0, 0); ctRt.pivot = new Vector2(0, 0.5f);
            ctRt.anchoredPosition = new Vector2(36, 20); ctRt.sizeDelta = new Vector2(82, 8);
            var ctImg = cleanTrack.GetComponent<Image>();
            ctImg.sprite = UIThemeFactory.GetTrackSprite(); ctImg.type = Image.Type.Sliced;
            ctImg.color = new Color(0.08f, 0.06f, 0.05f, 0.72f); ctImg.raycastTarget = false;

            var cleanFillGo = new GameObject("CleanFill", typeof(RectTransform), typeof(Image));
            cleanFillGo.transform.SetParent(cleanTrack.transform, false);
            var cfRt = cleanFillGo.GetComponent<RectTransform>();
            cfRt.anchorMin = Vector2.zero; cfRt.anchorMax = new Vector2(0.92f, 1f);
            cfRt.offsetMin = Vector2.zero; cfRt.offsetMax = Vector2.zero;
            ui.CleanBarFill = cleanFillGo.GetComponent<Image>();
            ui.CleanBarFill.sprite = UIThemeFactory.GetRoundedCardSprite(4); ui.CleanBarFill.type = Image.Type.Sliced;
            ui.CleanBarFill.color = GamePalette.MintFresh; ui.CleanBarFill.raycastTarget = false;

            ui.CleanText = UIThemeFactory.CreateFixedText("Clean", ledger, "92%", 12, GamePalette.MintFresh,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0.5f), new Vector2(124, 20), new Vector2(46, 20),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            UIThemeFactory.CreateIcon("AppealIcon", ledger, UIThemeFactory.GetSparkleIconSprite(), GamePalette.Marigold,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0.5f), new Vector2(184, 20), new Vector2(16, 16));
            var appealTrack = new GameObject("AppealTrack", typeof(RectTransform), typeof(Image));
            appealTrack.transform.SetParent(ledger, false);
            var atRt = appealTrack.GetComponent<RectTransform>();
            atRt.anchorMin = atRt.anchorMax = new Vector2(0, 0); atRt.pivot = new Vector2(0, 0.5f);
            atRt.anchoredPosition = new Vector2(204, 20); atRt.sizeDelta = new Vector2(88, 8);
            var atImg = appealTrack.GetComponent<Image>();
            atImg.sprite = UIThemeFactory.GetTrackSprite(); atImg.type = Image.Type.Sliced;
            atImg.color = new Color(0.08f, 0.06f, 0.05f, 0.72f); atImg.raycastTarget = false;

            var appealFillGo = new GameObject("AppealFill", typeof(RectTransform), typeof(Image));
            appealFillGo.transform.SetParent(appealTrack.transform, false);
            var afRt = appealFillGo.GetComponent<RectTransform>();
            afRt.anchorMin = Vector2.zero; afRt.anchorMax = new Vector2(0.55f, 1f);
            afRt.offsetMin = Vector2.zero; afRt.offsetMax = Vector2.zero;
            ui.AppealBarFill = appealFillGo.GetComponent<Image>();
            ui.AppealBarFill.sprite = UIThemeFactory.GetRoundedCardSprite(4); ui.AppealBarFill.type = Image.Type.Sliced;
            ui.AppealBarFill.color = GamePalette.Marigold; ui.AppealBarFill.raycastTarget = false;

            ui.AppealText = UIThemeFactory.CreateFixedText("Appeal", ledger, "55%", 12, GamePalette.Marigold,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0.5f), new Vector2(298, 20), new Vector2(52, 20),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            // ==================== TOP-RIGHT ORDER TICKETS ====================
            var ordersRoot = new GameObject("OrdersContainer", typeof(RectTransform));
            ordersRoot.transform.SetParent(canvasGo.transform, false);
            var ort = ordersRoot.GetComponent<RectTransform>();
            ort.anchorMin = new Vector2(1, 1); ort.anchorMax = new Vector2(1, 1); ort.pivot = new Vector2(1, 1);
            ort.anchoredPosition = new Vector2(-28, -24);
            ort.sizeDelta = new Vector2(290, 320);
            ui.OrdersContainer = ort;

            // ==================== DUAL-TONE BRASS CENTER RETICLE ====================
            var ret = new GameObject("Reticle", typeof(RectTransform), typeof(Image));
            ret.transform.SetParent(canvasGo.transform, false);
            var rrt = ret.GetComponent<RectTransform>();
            rrt.anchoredPosition = Vector2.zero; rrt.sizeDelta = new Vector2(22, 22);
            var rimg = ret.GetComponent<Image>();
            rimg.sprite = UIThemeFactory.GetRingReticleSprite();
            rimg.color = GamePalette.UiParchment;
            rimg.raycastTarget = false;

            // ==================== CONTEXTUAL INTERACTION PROMPT ====================
            var prompt = UIThemeFactory.CreatePanel("PromptCard", canvasGo.transform,
                new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.92f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0, -52), new Vector2(344, 68), true, 14);
            UIThemeFactory.AddBrassBorder(prompt, GamePalette.UiBrass, 1.8f, 14);
            UIThemeFactory.CreateKeycapBadge("PromptKey", prompt, "E", GamePalette.Marigold, GamePalette.UiEspresso,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(32, 32), 14);
            ui.PromptTitleText = UIThemeFactory.CreateFixedText("PromptTitle", prompt, "", 15, GamePalette.UiParchment,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(56, -10), new Vector2(-68, 24),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            ui.PromptTitleText.verticalOverflow = VerticalWrapMode.Truncate;
            ui.PromptActionText = UIThemeFactory.CreateFixedText("PromptAction", prompt, "", 13, GamePalette.Marigold,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(56, 10), new Vector2(-68, 22),
                TextAnchor.MiddleLeft, FontStyle.Normal);
            ui.PromptCard = prompt.gameObject;

            // ==================== CUSTOMER AIM ORDER FOCUS PANEL ====================
            var custPanel = UIThemeFactory.CreatePanel("CustomerFocusCard", canvasGo.transform,
                new Color(GamePalette.UiParchment.r, GamePalette.UiParchment.g, GamePalette.UiParchment.b, 0.97f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(165, 22), new Vector2(288, 128), true, 14);
            UIThemeFactory.AddBrassBorder(custPanel, GamePalette.UiBrass, 2.2f, 14);
            ui.CustomerFocusNameText = UIThemeFactory.CreateFixedText("CFName", custPanel, "Customer", 17, GamePalette.UiEspresso,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(14, -10), new Vector2(-84, 24),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            var cfPrice = UIThemeFactory.CreatePanel("CFPricePill", custPanel, GamePalette.UiEspresso,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -10), new Vector2(54, 24), false, 8);
            ui.CustomerFocusPriceText = UIThemeFactory.CreateText("CFPrice", cfPrice, "₹20", 13, GamePalette.Marigold, TextAnchor.MiddleCenter, FontStyle.Bold);
            ui.CustomerFocusQuoteText = UIThemeFactory.CreateFixedText("CFQuote", custPanel, "\"Ek cutting kadak!\"", 12, GamePalette.UiMutedText,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -39), new Vector2(-28, 38),
                TextAnchor.UpperLeft, FontStyle.Italic);
            ui.CustomerFocusSpecsText = UIThemeFactory.CreateFixedText("CFSpecs", custPanel, "Kulhad · Adrak · Elaichi", 14, GamePalette.UiVermilion,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(-28, 28),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            ui.CustomerFocusPanel = custPanel.gameObject;

            // ==================== BOTTOM-LEFT DUAL HANDS PILL ====================
            var heldPill = UIThemeFactory.CreatePanel("HeldPill", canvasGo.transform,
                new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.91f),
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(28, 24), new Vector2(418, 48), true, 14);
            UIThemeFactory.AddBrassBorder(heldPill, new Color(GamePalette.UiBrass.r, GamePalette.UiBrass.g, GamePalette.UiBrass.b, 0.7f), 1.5f, 14);
            UIThemeFactory.CreateIcon("HeldIcon", heldPill, UIThemeFactory.GetCupIconSprite(), GamePalette.Marigold,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(22, 22));
            ui.HeldItemText = UIThemeFactory.CreateFixedText("HeldText", heldPill, "[R] Empty   |   L: Empty", 14, GamePalette.UiParchment,
                new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(44, 0), new Vector2(-56, 30),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            // ==================== BOTTOM-RIGHT KEYCAP BAR ====================
            var keysPill = UIThemeFactory.CreatePanel("KeyBar", canvasGo.transform,
                new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.88f),
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-28, 24), new Vector2(674, 48), true, 14);
            UIThemeFactory.AddBrassBorder(keysPill, new Color(GamePalette.UiBrass.r, GamePalette.UiBrass.g, GamePalette.UiBrass.b, 0.55f), 1.3f, 14);

            (string key, string label, float xOffset)[] barKeys =
            {
                ("E", "Interact", 14f),
                ("LMB", "Pour/Use", 118f),
                ("R", "Hand/Tool", 246f),
                ("Q", "Place", 364f),
                ("Tab", "Phone", 456f),
                ("H", "Help", 574f)
            };
            for (int i = 0; i < barKeys.Length; i++)
            {
                float kw = barKeys[i].key.Length > 1 ? 42f : 26f;
                UIThemeFactory.CreateKeycapBadge($"K_{barKeys[i].key}", keysPill, barKeys[i].key, GamePalette.UiParchment, GamePalette.UiEspresso,
                    new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(barKeys[i].xOffset, 0), new Vector2(kw, 26), 11);
                UIThemeFactory.CreateFixedText($"L_{barKeys[i].key}", keysPill, barKeys[i].label, 12, GamePalette.UiParchmentDark,
                    new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(barKeys[i].xOffset + kw + 7f, 0), new Vector2(72, 24),
                    TextAnchor.MiddleLeft, FontStyle.Bold);
            }

            // ==================== TOP-CENTER TOAST FEED ====================
            var toast = UIThemeFactory.CreatePanel("ToastPanel", canvasGo.transform,
                new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.95f),
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(490, 48), true, 13);
            UIThemeFactory.AddBrassBorder(toast, new Color(GamePalette.UiBrass.r, GamePalette.UiBrass.g, GamePalette.UiBrass.b, 0.80f), 1.5f, 13);
            var accentGo = new GameObject("AccentStripe", typeof(RectTransform), typeof(Image));
            accentGo.transform.SetParent(toast, false);
            var acRt = accentGo.GetComponent<RectTransform>();
            acRt.anchorMin = new Vector2(0f, 0f); acRt.anchorMax = new Vector2(0f, 1f); acRt.pivot = new Vector2(0f, 0.5f);
            acRt.offsetMin = new Vector2(0f, 7f); acRt.offsetMax = new Vector2(6f, -7f);
            ui.ToastAccentBar = accentGo.GetComponent<Image>();
            ui.ToastAccentBar.sprite = UIThemeFactory.GetWhiteSprite();
            ui.ToastAccentBar.color = GamePalette.UiBrass;
            ui.ToastAccentBar.raycastTarget = false;

            ui.ToastText = UIThemeFactory.CreateText("ToastText", toast, "", 14, GamePalette.UiParchment, TextAnchor.MiddleCenter, FontStyle.Bold);
            ui.ToastText.rectTransform.offsetMin = new Vector2(18, 4);
            ui.ToastText.rectTransform.offsetMax = new Vector2(-14, -4);
            ui.ToastPanel = toast;

            // Genshin-Style Timing Needle Cooking Bar
            BuildTimingNeedleUI(canvasGo.transform);

            // GTA-Style Corner Smartphone
            BuildPhoneUI(canvasGo.transform, ui);

            // Modular Cosmetics Try-On Drawer ([C])
            BuildCosmeticsDrawer(canvasGo.transform, ui);

            // ==================== CONTROLS HELP OVERLAY ([H]) ====================
            var help = UIThemeFactory.CreatePanel("ControlsHelp", canvasGo.transform,
                new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.96f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(616, 464), true, 18);
            UIThemeFactory.AddBrassBorder(help, GamePalette.UiBrass, 2.4f, 18);

            // Header bar + close icon
            UIThemeFactory.CreateIcon("HelpCup", help, UIThemeFactory.GetCupIconSprite(), GamePalette.Marigold,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -18), new Vector2(30, 30));
            UIThemeFactory.CreateFixedText("HelpTitle", help, "EK CUP AUR", 21, GamePalette.Marigold,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(66, -14), new Vector2(280, 28),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UIThemeFactory.CreateFixedText("HelpSub", help, "Chai Stall Controls & Quick Reference", 12, GamePalette.UiParchmentDark,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(66, -40), new Vector2(340, 18),
                TextAnchor.MiddleLeft, FontStyle.Normal);

            var closeHelpBtn = UIThemeFactory.CreatePanel("Btn_CloseHelp", help, GamePalette.UiEspressoSoft,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -20), new Vector2(34, 34), false, 10);
            UIThemeFactory.AddBrassBorder(closeHelpBtn, new Color(GamePalette.UiBrass.r, GamePalette.UiBrass.g, GamePalette.UiBrass.b, 0.55f), 1.2f, 10);
            var chBtn = closeHelpBtn.gameObject.AddComponent<Button>();
            chBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            chBtn.targetGraphic = closeHelpBtn.GetComponent<Image>();
            UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(chBtn.onClick, ui.ToggleControls);
            UIThemeFactory.CreateIcon("X", closeHelpBtn, UIThemeFactory.GetCloseIconSprite(), GamePalette.UiParchment,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(15, 15));

            UIThemeFactory.CreateDivider("HelpDivider", help, GamePalette.UiBrass, new Vector2(0, 162), 564f, true);

            // Clean two-column aligned controls list
            (string keys, string desc)[] rows =
            {
                ("WASD / LShift", "Walk around the Chauraha  ·  Hold Left Shift to sprint"),
                ("E", "Interact ONLY button (grab, scoop, crush, pour, serve, sit)"),
                ("R / Hold R", "Tap R: pick full cup stack · Hold R: pick exact # of cups"),
                ("1 / 2 / Scroll", "Switch Right & Left hand (1 filled cup per hand)"),
                ("Q  ·  Z / X", "Place item at real hologram preview · Rotate in-place!"),
                ("Left Click", "Broom swing attack / Water pipe spray / Stop timing bar"),
                ("G", "Toss held item with physics"),
                ("I / Tab / C", "Deck Stock · Phone & Delivery · 3D Decor Studio"),
                ("M / V / F1", "Push Thela · 1st/3rd Cam · Test (1-5B Stove & Cases)")
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float ry = 132f - i * 34f;
                if (i % 2 == 0)
                {
                    var stripe = UIThemeFactory.CreatePanel($"RowBg_{i}", help,
                        new Color(GamePalette.UiParchment.r, GamePalette.UiParchment.g, GamePalette.UiParchment.b, 0.06f),
                        new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                        new Vector2(0, ry), new Vector2(564, 30), false, 8);
                    stripe.GetComponent<Image>().raycastTarget = false;
                }
                UIThemeFactory.CreateKeycapBadge($"Key_{i}", help, rows[i].keys, GamePalette.UiParchment, GamePalette.UiEspresso,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f),
                    new Vector2(-270, ry), new Vector2(138, 25), 11);
                UIThemeFactory.CreateFixedText($"Desc_{i}", help, rows[i].desc, 13, GamePalette.UiParchment,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f),
                    new Vector2(-114, ry), new Vector2(390, 26), TextAnchor.MiddleLeft, FontStyle.Normal);
            }

            UIThemeFactory.CreateFixedText("HelpFooter", help, "Press  [H]  or  [Esc]  to return to the stall", 12, GamePalette.UiMutedText,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(400, 22),
                TextAnchor.MiddleCenter, FontStyle.Bold);

            ui.ControlsOverlay = help.gameObject;
        }

        private static void BuildTimingNeedleUI(Transform parent)
        {
            var root = UIThemeFactory.CreatePanel("TimingNeedlePanel", parent,
                new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.96f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 128), new Vector2(516, 124), true, 16);
            UIThemeFactory.AddBrassBorder(root, GamePalette.UiBrass, 2.4f, 16);
            var rootGroup = root.gameObject.AddComponent<CanvasGroup>();

            // Header row with subtle steam icon & [SPACE] badge
            UIThemeFactory.CreateIcon("SteamL", root, UIThemeFactory.GetSteamIconSprite(), GamePalette.Marigold,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(-176, -24), new Vector2(20, 20));
            var hdr = UIThemeFactory.CreateFixedText("Header", root, "STOP IN GOLD FOR KADAK CHAI!", 13, GamePalette.Marigold,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(-18, -24), new Vector2(290, 24),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UIThemeFactory.CreateKeycapBadge("SpaceKey", root, "SPACE", GamePalette.UiParchment, GamePalette.UiEspresso,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(158, -24), new Vector2(64, 24), 10);

            // Recessed Track Groove
            var trackGo = new GameObject("Track", typeof(RectTransform), typeof(Image));
            trackGo.transform.SetParent(root, false);
            var track = trackGo.GetComponent<RectTransform>();
            track.anchorMin = new Vector2(0.5f, 0f); track.anchorMax = new Vector2(0.5f, 0f); track.pivot = new Vector2(0.5f, 0f);
            track.anchoredPosition = new Vector2(0, 26); track.sizeDelta = new Vector2(448, 32);
            var trackImg = trackGo.GetComponent<Image>();
            trackImg.sprite = UIThemeFactory.GetTrackSprite(); trackImg.type = Image.Type.Sliced;
            trackImg.color = GamePalette.UiSlate; trackImg.raycastTarget = false;
            UIThemeFactory.AddBrassBorder(track, new Color(GamePalette.UiBrass.r, GamePalette.UiBrass.g, GamePalette.UiBrass.b, 0.45f), 1.4f, 10);

            // Good Zone (Mint Sage)
            var good = UIThemeFactory.CreatePanel("GoodZone", track, GamePalette.UiSage,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, false, 6);
            good.GetComponent<Image>().raycastTarget = false;

            // Perfect Zone (Marigold Gold) + breathing shimmer highlight
            var perf = UIThemeFactory.CreatePanel("PerfectZone", track, GamePalette.Marigold,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, false, 6);
            perf.GetComponent<Image>().raycastTarget = false;
            var perfGlowGo = new GameObject("PerfectGlow", typeof(RectTransform), typeof(Image));
            perfGlowGo.transform.SetParent(perf, false);
            var pgRt = perfGlowGo.GetComponent<RectTransform>();
            pgRt.anchorMin = Vector2.zero; pgRt.anchorMax = Vector2.one;
            pgRt.offsetMin = Vector2.zero; pgRt.offsetMax = Vector2.zero;
            var perfGlow = perfGlowGo.GetComponent<Image>();
            perfGlow.sprite = UIThemeFactory.GetPillSprite(); perfGlow.type = Image.Type.Sliced;
            perfGlow.color = new Color(1f, 0.96f, 0.72f, 0.35f); perfGlow.raycastTarget = false;

            // Crisp Ruler Tick Marks across track (11 evenly spaced ticks)
            var ticksRoot = new GameObject("TickMarks", typeof(RectTransform));
            ticksRoot.transform.SetParent(track, false);
            var ticksRt = ticksRoot.GetComponent<RectTransform>();
            ticksRt.anchorMin = Vector2.zero; ticksRt.anchorMax = Vector2.one;
            ticksRt.offsetMin = Vector2.zero; ticksRt.offsetMax = Vector2.zero;
            for (int i = 0; i <= 10; i++)
            {
                float frac = i / 10f;
                bool major = (i % 5 == 0) || (i == 2) || (i == 8);
                var tk = new GameObject($"Tick_{i}", typeof(RectTransform), typeof(Image));
                tk.transform.SetParent(ticksRoot.transform, false);
                var trt = tk.GetComponent<RectTransform>();
                trt.anchorMin = new Vector2(frac, major ? 0.06f : 0.24f);
                trt.anchorMax = new Vector2(frac, major ? 0.94f : 0.76f);
                trt.pivot = new Vector2(0.5f, 0.5f);
                trt.sizeDelta = new Vector2(major ? 2.5f : 1.5f, 0f);
                trt.anchoredPosition = Vector2.zero;
                var tImg = tk.GetComponent<Image>();
                tImg.sprite = UIThemeFactory.GetWhiteSprite();
                tImg.color = major
                    ? new Color(GamePalette.UiBrass.r, GamePalette.UiBrass.g, GamePalette.UiBrass.b, 0.72f)
                    : new Color(GamePalette.UiParchment.r, GamePalette.UiParchment.g, GamePalette.UiParchment.b, 0.32f);
                tImg.raycastTarget = false;
            }

            // Flash overlay on stop feedback
            var flashGo = new GameObject("TrackFlash", typeof(RectTransform), typeof(Image));
            flashGo.transform.SetParent(track, false);
            var flRt = flashGo.GetComponent<RectTransform>();
            flRt.anchorMin = Vector2.zero; flRt.anchorMax = Vector2.one;
            flRt.offsetMin = Vector2.zero; flRt.offsetMax = Vector2.zero;
            var flashImg = flashGo.GetComponent<Image>();
            flashImg.sprite = UIThemeFactory.GetPillSprite(); flashImg.type = Image.Type.Sliced;
            flashImg.color = new Color(1f, 0.9f, 0.4f, 0f); flashImg.raycastTarget = false;

            // Bold Bevelled Brass Left & Right End Caps
            var capL = UIThemeFactory.CreatePanel("BrassCapLeft", track, GamePalette.UiBrass,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(2f, 0f), new Vector2(10f, 44f), true, 4);
            capL.GetComponent<Image>().raycastTarget = false;
            var capR = UIThemeFactory.CreatePanel("BrassCapRight", track, GamePalette.UiBrass,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-2f, 0f), new Vector2(10f, 44f), true, 4);
            capR.GetComponent<Image>().raycastTarget = false;

            // Crisp Ivory Needle Blade + Downward Brass Pointer Triangle
            var needle = UIThemeFactory.CreatePanel("Needle", track, GamePalette.UiParchment,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(7f, 12f), true, 4);
            UIThemeFactory.AddBrassBorder(needle, GamePalette.UiEspresso, 1.2f, 4);
            needle.GetComponent<Image>().raycastTarget = false;
            UIThemeFactory.CreateIcon("PointerCap", needle, UIThemeFactory.GetPointerDownSprite(), GamePalette.Marigold,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.15f), new Vector2(0f, 4f), new Vector2(22f, 18f));

            // Floating Juicy Feedback Badge (KADAK! / GOOD! / BURNT!)
            var badge = UIThemeFactory.CreatePanel("ResultBadge", root, GamePalette.Marigold,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(204f, 40f), true, 12);
            UIThemeFactory.AddBrassBorder(badge, GamePalette.UiParchment, 2f, 12);
            var badgeIcon = UIThemeFactory.CreateIcon("StarIcon", badge, UIThemeFactory.GetSparkleIconSprite(), GamePalette.UiEspresso,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(20, 20));
            var badgeTxt = UIThemeFactory.CreateText("BadgeText", badge, "KADAK!", 18, GamePalette.UiEspresso, TextAnchor.MiddleCenter, FontStyle.Bold);
            badge.gameObject.SetActive(false);

            var tui = root.gameObject.AddComponent<TimingNeedleUI>();
            tui.RootPanel = root.gameObject;
            tui.RootGroup = rootGroup;
            tui.TrackRect = track;
            tui.GoodZoneRect = good;
            tui.PerfectZoneRect = perf;
            tui.PerfectGlowImage = perfGlow;
            tui.TrackFlashOverlay = flashImg;
            tui.NeedleRect = needle;
            tui.HeaderText = hdr;
            tui.ResultBadge = badge.gameObject;
            tui.ResultBadgeBg = badge.GetComponent<Image>();
            tui.ResultBadgeText = badgeTxt;
            tui.ResultBadgeIcon = badgeIcon;
        }

        private static void BuildPhoneUI(Transform parent, PrototypeUIController ui)
        {
            // Outer rounded espresso-teak smartphone body w/ brass frame
            var phone = UIThemeFactory.CreatePanel("Phone_GTAStyle", parent,
                new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.98f),
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-32, 78), new Vector2(328, 596), true, 26);
            UIThemeFactory.AddBrassBorder(phone, GamePalette.UiBrass, 2.8f, 26);
            phone.gameObject.AddComponent<CanvasGroup>();

            // Hardware Speaker Notch & Front Camera Lens in top bezel
            var notch = UIThemeFactory.CreatePanel("SpeakerNotch", phone, new Color(0.08f, 0.06f, 0.05f, 1f),
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(-6, -16), new Vector2(72, 9), false, 5);
            notch.GetComponent<Image>().raycastTarget = false;
            UIThemeFactory.CreateIcon("CamDot", phone, UIThemeFactory.GetCircleSprite(), new Color(0.18f, 0.24f, 0.30f, 1f),
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(44, -16), new Vector2(8, 8));

            // Symmetrical inner parchment screen (300 x 544)
            var screen = UIThemeFactory.CreatePanel("Screen", phone, GamePalette.UiParchment,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(300, 544), false, 18);
            UIThemeFactory.AddBrassBorder(screen, new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.25f), 1.2f, 18);

            // Charming CHAI OS Status Bar (CHAI OS · 5G  |  Signal · 88% · Battery)
            UIThemeFactory.CreateFixedText("StatusOS", screen, "CHAI OS  ·  5G", 10, GamePalette.UiMutedText,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -7), new Vector2(110, 18),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            ui.PhoneStatusClockText = UIThemeFactory.CreateFixedText("StatusClock", screen, "04:30 PM", 10, GamePalette.UiEspressoSoft,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(10, -7), new Vector2(68, 18),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UIThemeFactory.CreateIcon("SignalIcon", screen, UIThemeFactory.GetSignalIconSprite(), GamePalette.UiEspressoSoft,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-62, -10), new Vector2(15, 11));
            UIThemeFactory.CreateFixedText("BatteryPct", screen, "88%", 10, GamePalette.UiMutedText,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-34, -7), new Vector2(28, 18),
                TextAnchor.MiddleRight, FontStyle.Bold);
            UIThemeFactory.CreateIcon("BatteryIcon", screen, UIThemeFactory.GetBatteryIconSprite(), GamePalette.UiSage,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -10), new Vector2(19, 11));

            // App Header + Close × Button
            UIThemeFactory.CreateFixedText("PhoneHeader", screen, "CHAI SMARTPHONE", 13, GamePalette.UiEspresso,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-8, -32), new Vector2(200, 22),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            var closePhone = UIThemeFactory.CreatePanel("Btn_ClosePhone", screen, GamePalette.UiParchmentDark,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -30), new Vector2(24, 24), false, 8);
            var cpBtn = closePhone.gameObject.AddComponent<Button>();
            cpBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            cpBtn.targetGraphic = closePhone.GetComponent<Image>();
            UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(cpBtn.onClick, ui.TogglePhone);
            UIThemeFactory.CreateIcon("X", closePhone, UIThemeFactory.GetCloseIconSprite(), GamePalette.UiEspresso,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(11, 11));

            // Top App Tab Bar (clean 3-pill switch, strictly inside 300px screen!)
            var b0 = UIThemeFactory.CreateStyledButton("TabBtn_Ghadi", screen, "Ghadi", GamePalette.UiEspresso, GamePalette.UiParchment, new Vector2(-94, 188), new Vector2(88, 34), 12);
            var b1 = UIThemeFactory.CreateStyledButton("TabBtn_Kirana", screen, "Kirana", GamePalette.UiParchmentDark, GamePalette.UiEspressoSoft, new Vector2(0, 188), new Vector2(88, 34), 12);
            var b2 = UIThemeFactory.CreateStyledButton("TabBtn_Hisab", screen, "Hisab", GamePalette.UiParchmentDark, GamePalette.UiEspressoSoft, new Vector2(94, 188), new Vector2(88, 34), 12);
            UnityEditor.Events.UnityEventTools.AddIntPersistentListener(b0.onClick, ui.ShowPhoneTab, 0);
            UnityEditor.Events.UnityEventTools.AddIntPersistentListener(b1.onClick, ui.ShowPhoneTab, 1);
            UnityEditor.Events.UnityEventTools.AddIntPersistentListener(b2.onClick, ui.ShowPhoneTab, 2);

            ui.PhoneTabButtonBgs = new[] { b0.GetComponent<Image>(), b1.GetComponent<Image>(), b2.GetComponent<Image>() };
            ui.PhoneTabButtonLabels = new[] { b0.GetComponentInChildren<Text>(), b1.GetComponentInChildren<Text>(), b2.GetComponentInChildren<Text>() };

            UIThemeFactory.CreateDivider("TabDivider", screen, GamePalette.UiBrass, new Vector2(0, 162), 274f, false);

            // Properly sized tab viewport (exact 280 x 404 — ZERO 100x100 stretch overflow bug!)
            RectTransform MakeTabContainer(string tabName)
            {
                var go = new GameObject(tabName, typeof(RectTransform));
                go.transform.SetParent(screen, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(10, 22);
                rt.offsetMax = new Vector2(-10, -118);
                return rt;
            }

            // TAB 0: GHADI + SLEEP + TIME JUMP
            var tGhadi = MakeTabContainer("Tab_Ghadi");
            var clockCard = UIThemeFactory.CreatePanel("ClockCard", tGhadi,
                new Color(1f, 0.97f, 0.90f, 0.92f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 108), new Vector2(262, 134), false, 14);
            UIThemeFactory.AddBrassBorder(clockCard, new Color(GamePalette.UiBrass.r, GamePalette.UiBrass.g, GamePalette.UiBrass.b, 0.72f), 1.5f, 14);
            UIThemeFactory.CreateIcon("GhadiIcon", clockCard, UIThemeFactory.GetClockIconSprite(), GamePalette.UiBrass,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(28, 28));
            ui.PhoneClockText = UIThemeFactory.CreateFixedText("ClockBig", clockCard, "04:30 PM\n<size=14>Day 1 · Dusk</size>", 26, GamePalette.UiEspresso,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -16), new Vector2(240, 74),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            ui.PhoneClockText.supportRichText = true;

            var bSleep = UIThemeFactory.CreateStyledButton("Btn_Sleep", tGhadi, "Sleep Till Dawn (6 AM)", GamePalette.UiEspresso, GamePalette.Marigold, new Vector2(0, -4), new Vector2(262, 46), 13);
            var bGold = UIThemeFactory.CreateStyledButton("Btn_Gold", tGhadi, "Jump to Golden Dusk", GamePalette.Saffron, GamePalette.UiEspresso, new Vector2(0, -60), new Vector2(262, 42), 13);
            var bNight = UIThemeFactory.CreateStyledButton("Btn_Night", tGhadi, "Jump to Night (Lights!)", GamePalette.WallIndigo, GamePalette.UiParchment, new Vector2(0, -112), new Vector2(262, 42), 13);
            UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(bSleep.onClick, ui.SleepNow);
            UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(bGold.onClick, ui.SetGoldenHour);
            UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(bNight.onClick, ui.SetNight);

            UIThemeFactory.CreateFixedText("GhadiTip", tGhadi, "Daily stall rent settles each dawn", 11, GamePalette.UiMutedText,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(250, 20),
                TextAnchor.MiddleCenter, FontStyle.Normal);

            // TAB 1: KIRANAKART DELIVERY (w/ live stock counts!)
            var tKirana = MakeTabContainer("Tab_Kirana");
            UIThemeFactory.CreateFixedText("KiranaHdr", tKirana, "KIRANAKART  ·  INSTANT SCOOTER", 10, GamePalette.UiMutedText,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(260, 16),
                TextAnchor.MiddleCenter, FontStyle.Bold);

            (IngredientId id, string label, int cost)[] stockItems =
            {
                (IngredientId.Milk, "Milk 1L  ·  ₹66", 66),
                (IngredientId.ChaiPatti, "Chai Patti  ·  ₹140", 140),
                (IngredientId.Sugar, "Sugar 1kg  ·  ₹45", 45),
                (IngredientId.Adrak, "Adrak  ·  ₹60", 60),
                (IngredientId.Elaichi, "Elaichi  ·  ₹160", 160),
                (IngredientId.KaliMirch, "Kali Mirch  ·  ₹70", 70)
            };
            ui.KiranaIngredientStockTexts = new Text[stockItems.Length];
            for (int i = 0; i < stockItems.Length; i++)
            {
                int idx = (int)stockItems[i].id;
                var btn = UIThemeFactory.CreateStyledButton($"Order_{stockItems[i].id}", tKirana, stockItems[i].label,
                    GamePalette.UiParchmentDark, GamePalette.UiEspresso, new Vector2(0, 148 - i * 40), new Vector2(266, 34), 12);
                var lbl = btn.GetComponentInChildren<Text>();
                if (lbl != null)
                {
                    lbl.alignment = TextAnchor.MiddleLeft;
                    lbl.rectTransform.offsetMin = new Vector2(14, 2);
                    lbl.rectTransform.offsetMax = new Vector2(-58, -2);
                }
                var stockTxt = UIThemeFactory.CreateFixedText("Stock", btn.transform, "×10", 11, GamePalette.UiMutedText,
                    new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(44, 22),
                    TextAnchor.MiddleRight, FontStyle.Bold);
                ui.KiranaIngredientStockTexts[i] = stockTxt;
                UnityEditor.Events.UnityEventTools.AddIntPersistentListener(btn.onClick, ui.OrderIngredient, idx);
            }

            UIThemeFactory.CreateDivider("CupDiv", tKirana, GamePalette.UiBrass, new Vector2(0, -82), 258f, false);
            UIThemeFactory.CreateFixedText("CupHdr", tKirana, "CUPS & KULHADS", 10, GamePalette.UiMutedText,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -98), new Vector2(240, 16),
                TextAnchor.MiddleCenter, FontStyle.Bold);

            var btnKul = UIThemeFactory.CreateStyledButton("Order_Kulhad", tKirana, "12 Kulhads  ·  ₹100", GamePalette.TerracottaCup, GamePalette.UiParchment, new Vector2(0, -130), new Vector2(266, 36), 12);
            var kulLbl = btnKul.GetComponentInChildren<Text>();
            if (kulLbl != null) { kulLbl.alignment = TextAnchor.MiddleLeft; kulLbl.rectTransform.offsetMin = new Vector2(14, 2); kulLbl.rectTransform.offsetMax = new Vector2(-58, -2); }
            ui.KiranaKulhadStockText = UIThemeFactory.CreateFixedText("Stock", btnKul.transform, "×8", 11, GamePalette.UiParchment,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(44, 22),
                TextAnchor.MiddleRight, FontStyle.Bold);
            UnityEditor.Events.UnityEventTools.AddIntPersistentListener(btnKul.onClick, ui.OrderCups, (int)CupType.Kulhad);

            var btnPap = UIThemeFactory.CreateStyledButton("Order_Paper", tKirana, "20 Paper Cups  ·  ₹40", GamePalette.RoyalTeal, GamePalette.UiParchment, new Vector2(0, -174), new Vector2(266, 36), 12);
            var papLbl = btnPap.GetComponentInChildren<Text>();
            if (papLbl != null) { papLbl.alignment = TextAnchor.MiddleLeft; papLbl.rectTransform.offsetMin = new Vector2(14, 2); papLbl.rectTransform.offsetMax = new Vector2(-58, -2); }
            ui.KiranaPaperStockText = UIThemeFactory.CreateFixedText("Stock", btnPap.transform, "×18", 11, GamePalette.UiParchment,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(44, 22),
                TextAnchor.MiddleRight, FontStyle.Bold);
            UnityEditor.Events.UnityEventTools.AddIntPersistentListener(btnPap.onClick, ui.OrderCups, (int)CupType.Paper);

            // TAB 2: HISAB LEDGER
            var tHisab = MakeTabContainer("Tab_Hisab");
            var hisabCard = UIThemeFactory.CreatePanel("HisabCard", tHisab,
                new Color(1f, 0.97f, 0.90f, 0.94f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 6), new Vector2(266, 370), false, 14);
            UIThemeFactory.AddBrassBorder(hisabCard, new Color(GamePalette.UiBrass.r, GamePalette.UiBrass.g, GamePalette.UiBrass.b, 0.78f), 1.6f, 14);
            UIThemeFactory.CreateFixedText("HisabHdr", hisabCard, "DAILY HISAB LEDGER", 12, GamePalette.UiVermilion,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(236, 22),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UIThemeFactory.CreateDivider("HisabDiv", hisabCard, GamePalette.UiBrass, new Vector2(0, 144), 232f, true);

            ui.PhoneHisabText = UIThemeFactory.CreateText("HisabBody", hisabCard, "", 14, GamePalette.UiEspresso, TextAnchor.UpperLeft);
            ui.PhoneHisabText.supportRichText = true;
            ui.PhoneHisabText.lineSpacing = 1.24f;
            ui.PhoneHisabText.rectTransform.offsetMin = new Vector2(18, 16);
            ui.PhoneHisabText.rectTransform.offsetMax = new Vector2(-18, -56);

            // Bottom Home Indicator Pill
            var homeBar = UIThemeFactory.CreatePanel("HomeIndicator", screen,
                new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.30f),
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(96, 5), false, 3);
            homeBar.GetComponent<Image>().raycastTarget = false;

            ui.PhonePanel = phone.gameObject;
            ui.TabGhadi = tGhadi.gameObject;
            ui.TabKirana = tKirana.gameObject;
            ui.TabHisab = tHisab.gameObject;
        }

        private static void BuildCosmeticsDrawer(Transform parent, PrototypeUIController ui)
        {
            var panel = UIThemeFactory.CreatePanel("CosmeticsDrawer", parent,
                new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.96f),
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(28, 0), new Vector2(320, 710), true, 18);
            UIThemeFactory.AddBrassBorder(panel, GamePalette.UiBrass, 2.4f, 18);
            panel.gameObject.AddComponent<CanvasGroup>();

            // Header bar w/ Sparkle Icon & Close ×
            UIThemeFactory.CreateIcon("DecorIcon", panel, UIThemeFactory.GetSparkleIconSprite(), GamePalette.Marigold,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -18), new Vector2(22, 22));
            UIThemeFactory.CreateFixedText("Hdr", panel, "THELA DECOR", 16, GamePalette.Marigold,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(46, -15), new Vector2(160, 26),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UIThemeFactory.CreateKeycapBadge("CKey", panel, "C", GamePalette.UiParchment, GamePalette.UiEspresso,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-54, -17), new Vector2(24, 24), 11);

            var closeDec = UIThemeFactory.CreatePanel("Btn_CloseDecor", panel, GamePalette.UiEspressoSoft,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-18, -16), new Vector2(28, 28), false, 8);
            var cdBtn = closeDec.gameObject.AddComponent<Button>();
            cdBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            cdBtn.targetGraphic = closeDec.GetComponent<Image>();
            UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(cdBtn.onClick, ui.ToggleCosmetics);
            UIThemeFactory.CreateIcon("X", closeDec, UIThemeFactory.GetCloseIconSprite(), GamePalette.UiParchment,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12, 12));

            // Live Appeal Score Strip
            var appealCard = UIThemeFactory.CreatePanel("AppealCard", panel,
                new Color(GamePalette.UiEspressoSoft.r, GamePalette.UiEspressoSoft.g, GamePalette.UiEspressoSoft.b, 0.85f),
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -54), new Vector2(288, 36), false, 10);
            UIThemeFactory.CreateFixedText("ApLbl", appealCard, "STALL APPEAL", 10, GamePalette.UiParchmentDark,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(88, 20),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            var apTrack = new GameObject("ApTrack", typeof(RectTransform), typeof(Image));
            apTrack.transform.SetParent(appealCard, false);
            var atRt = apTrack.GetComponent<RectTransform>();
            atRt.anchorMin = atRt.anchorMax = new Vector2(0, 0.5f); atRt.pivot = new Vector2(0, 0.5f);
            atRt.anchoredPosition = new Vector2(102, 0); atRt.sizeDelta = new Vector2(126, 8);
            var atImg = apTrack.GetComponent<Image>();
            atImg.sprite = UIThemeFactory.GetTrackSprite(); atImg.type = Image.Type.Sliced;
            atImg.color = new Color(0.08f, 0.06f, 0.05f, 0.72f); atImg.raycastTarget = false;
            var apFillGo = new GameObject("ApFill", typeof(RectTransform), typeof(Image));
            apFillGo.transform.SetParent(apTrack.transform, false);
            var afRt = apFillGo.GetComponent<RectTransform>();
            afRt.anchorMin = Vector2.zero; afRt.anchorMax = new Vector2(0.55f, 1f);
            afRt.offsetMin = Vector2.zero; afRt.offsetMax = Vector2.zero;
            ui.CosmeticsAppealBarFill = apFillGo.GetComponent<Image>();
            ui.CosmeticsAppealBarFill.sprite = UIThemeFactory.GetRoundedCardSprite(4); ui.CosmeticsAppealBarFill.type = Image.Type.Sliced;
            ui.CosmeticsAppealBarFill.color = GamePalette.Marigold; ui.CosmeticsAppealBarFill.raycastTarget = false;
            ui.CosmeticsAppealText = UIThemeFactory.CreateFixedText("ApVal", appealCard, "55%", 13, GamePalette.Marigold,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(46, 22),
                TextAnchor.MiddleRight, FontStyle.Bold);

            // 7 Live Equipped Cosmetic Toggle Rows
            string[] toggles =
            {
                "Striped Awning", "Warm Bulb String", "Diwali Jhalar Lights",
                "Marigold + Nimbu", "Overhead Signboard", "Glass Samosa Case", "Bell & Vintage Radio"
            };
            ui.CosmeticRowBgs = new Image[toggles.Length];
            ui.CosmeticRowBorders = new Image[toggles.Length];
            ui.CosmeticCheckIcons = new Image[toggles.Length];
            ui.CosmeticStatusPills = new Text[toggles.Length];
            ui.CosmeticStatusPillBgs = new Image[toggles.Length];
            ui.CosmeticRowLabels = new Text[toggles.Length];

            for (int i = 0; i < toggles.Length; i++)
            {
                int slotIdx = i;
                var rowRt = UIThemeFactory.CreatePanel($"Tog_{i}", panel, GamePalette.UiParchment,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0, 224 - i * 40), new Vector2(288, 35), false, 10);
                var rowBg = rowRt.GetComponent<Image>();
                var rowBorder = UIThemeFactory.AddBrassBorder(rowRt, GamePalette.UiBrass, 1.5f, 10);

                var btn = rowRt.gameObject.AddComponent<Button>();
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                btn.targetGraphic = rowBg;
                var cb = btn.colors;
                cb.highlightedColor = new Color(1.06f, 1.03f, 0.96f, 1f);
                cb.pressedColor = new Color(0.88f, 0.82f, 0.74f, 1f);
                btn.colors = cb;
                UnityEditor.Events.UnityEventTools.AddIntPersistentListener(btn.onClick, ui.ToggleCosmeticSlot, slotIdx);

                // Left check socket
                var sock = UIThemeFactory.CreatePanel("CheckSock", rowRt, new Color(0.14f, 0.10f, 0.08f, 0.18f),
                    new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(20, 20), false, 6);
                sock.GetComponent<Image>().raycastTarget = false;
                var chk = UIThemeFactory.CreateIcon("Chk", sock, UIThemeFactory.GetCheckIconSprite(), GamePalette.UiSage,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14, 14));

                var lbl = UIThemeFactory.CreateFixedText("Lbl", rowRt, toggles[i], 13, GamePalette.UiEspresso,
                    new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(38, 0), new Vector2(-100, 26),
                    TextAnchor.MiddleLeft, FontStyle.Bold);

                var pillRt = UIThemeFactory.CreatePanel("StatusPill", rowRt, GamePalette.UiSage,
                    new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(44, 22), false, 8);
                pillRt.GetComponent<Image>().raycastTarget = false;
                var pillTxt = UIThemeFactory.CreateText("St", pillRt, "ON", 10, GamePalette.UiParchment, TextAnchor.MiddleCenter, FontStyle.Bold);

                ui.CosmeticRowBgs[i] = rowBg;
                ui.CosmeticRowBorders[i] = rowBorder;
                ui.CosmeticCheckIcons[i] = chk;
                ui.CosmeticRowLabels[i] = lbl;
                ui.CosmeticStatusPillBgs[i] = pillRt.GetComponent<Image>();
                ui.CosmeticStatusPills[i] = pillTxt;
            }

            UIThemeFactory.CreateDivider("PaintDiv", panel, GamePalette.UiBrass, new Vector2(0, -56), 282f, true);

            UIThemeFactory.CreateFixedText("PHdr", panel, "PAINT & CLOTH SCHEME", 11, GamePalette.UiParchmentDark,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, -76), new Vector2(260, 20), TextAnchor.MiddleCenter, FontStyle.Bold);

            (string label, Color col, int idx)[] paints =
            {
                ("Red-Teak", GamePalette.Vermilion, 0),
                ("Teal-Brass", GamePalette.RoyalTeal, 1),
                ("Marigold", GamePalette.Saffron, 2),
                ("Monsoon", GamePalette.WallIndigo, 3)
            };
            ui.PaintSelectionRings = new Image[paints.Length];
            ui.PaintCheckBadges = new GameObject[paints.Length];

            for (int i = 0; i < paints.Length; i++)
            {
                int pidx = paints[i].idx;
                Vector2 pos = new Vector2((i % 2 == 0 ? -75 : 75), -114 - (i / 2) * 44);
                var b = UIThemeFactory.CreateStyledButton($"Paint_{i}", panel, paints[i].label, paints[i].col, GamePalette.UiParchment, pos, new Vector2(138, 36), 12);
                var ring = UIThemeFactory.AddBrassBorder(b.GetComponent<RectTransform>(), GamePalette.Marigold, 2.5f, 12);
                var badge = UIThemeFactory.CreatePanel("SelBadge", b.transform, GamePalette.Marigold,
                    new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-4, -4), new Vector2(16, 16), false, 8);
                badge.GetComponent<Image>().raycastTarget = false;
                UIThemeFactory.CreateIcon("Chk", badge, UIThemeFactory.GetCheckIconSprite(), GamePalette.UiEspresso,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 10));
                badge.gameObject.SetActive(i == 0);

                ui.PaintSelectionRings[i] = ring;
                ui.PaintCheckBadges[i] = badge.gameObject;
                UnityEditor.Events.UnityEventTools.AddIntPersistentListener(b.onClick, ui.ApplyPaint, pidx);
            }

            // Counter Cloth color swatches (contrasting cloth under spoon!)
            UIThemeFactory.CreateFixedText("CHdr", panel, "COUNTER CLOTH & FURNITURE", 11, GamePalette.UiParchmentDark,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, -192), new Vector2(280, 20), TextAnchor.MiddleCenter, FontStyle.Bold);

            (string cl, Color cc, int ci)[] cloths = { ("Red", GamePalette.Vermilion, 0), ("Teal", GamePalette.RoyalTeal, 1), ("Gold", GamePalette.Marigold, 2), ("Mint", GamePalette.MintFresh, 3) };
            for (int i = 0; i < cloths.Length; i++)
            {
                int cidx = cloths[i].ci;
                var cbBtn = UIThemeFactory.CreateStyledButton($"Cloth_{i}", panel, cloths[i].cl, cloths[i].cc, GamePalette.UiEspresso,
                    new Vector2(-108 + i * 72, -224), new Vector2(64, 30), 11);
                UnityEditor.Events.UnityEventTools.AddIntPersistentListener(cbBtn.onClick, ui.ApplyClothColor, cidx);
            }

            // Buy extra seating furniture + Master Light Switch
            var buyStool = UIThemeFactory.CreateStyledButton("BuyStool", panel, "+ Stool (₹250)", GamePalette.UiParchment, GamePalette.UiEspresso, new Vector2(-74, -268), new Vector2(140, 34), 12);
            var buyChair = UIThemeFactory.CreateStyledButton("BuyChair", panel, "+ Chair (₹550)", GamePalette.UiParchment, GamePalette.UiEspresso, new Vector2(74, -268), new Vector2(140, 34), 12);
            UnityEditor.Events.UnityEventTools.AddIntPersistentListener(buyStool.onClick, ui.BuyFurniturePiece, 0);
            UnityEditor.Events.UnityEventTools.AddIntPersistentListener(buyChair.onClick, ui.BuyFurniturePiece, 1);

            var lightBtn = UIThemeFactory.CreateStyledButton("ToggleLightsBtn", panel, "Master Lights ON / OFF", GamePalette.Marigold, GamePalette.UiEspresso, new Vector2(0, -312), new Vector2(288, 34), 12);
            UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(lightBtn.onClick, ui.ToggleMasterLights);

            ui.CosmeticsPanel = panel.gameObject;
        }
    }
}
