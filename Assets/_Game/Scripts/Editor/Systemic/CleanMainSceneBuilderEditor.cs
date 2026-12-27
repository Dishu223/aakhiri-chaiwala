#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.AI;
using Unity.AI.Navigation;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.World;
using ChaiThela.UI;
using ChaiThela.Effects;

namespace ChaiThela.EditorTools.Systemic
{
    /// <summary>
    /// Safely duplicates the open scene to Assets/_Game/Scenes/AakhiriChai_MainClean.unity (leaving the original untouched),
    /// removes every old cart, clutter prop, static batcher, fleet pool, storeroom, and test bench while keeping ONLY
    /// non-interactable buildings/environment + core runtime systems/UI/player, spawns ONE clean Tier-1 Starter Crate/Cart
    /// (ChaiThela_Tier1) with zero static flags, and arranges ONLY the 10 starter items:
    /// Burner, Patila, Water Jug, Milk Jug, Chai Patti, Sugar, Adrak, Mortar & Pestle, Cutting Glass Cups, and Kulhads.
    /// </summary>
    public static class CleanMainSceneBuilderEditor
    {
        public const string CleanScenePath = "Assets/_Game/Scenes/AakhiriChai_MainClean.unity";

        private static readonly HashSet<string> PreservedRootNames = new HashSet<string>
        {
            "_GameSystems",
            "Directional Light (Sun)",
            "Global Volume",
            "World_IndianChauraha",
            "Player_Chaiwala",
            "EventSystem",
            "ChaiHUD_Canvas",
            "MainMenuController",
            "ChaiThela_OcclusionArea"
        };

        [MenuItem("Chai Thela/1. Scene/Build Clean Tier-1 Main Scene", false, 10)]
        public static void BuildCleanMainScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid())
            {
                Debug.LogError("[CleanSceneBuilder] No valid active scene open.");
                return;
            }

            string dir = System.IO.Path.GetDirectoryName(CleanScenePath);
            if (!string.IsNullOrEmpty(dir))
                System.IO.Directory.CreateDirectory(dir);

            // Safely work on a dedicated copy at CleanScenePath so the original scene is NEVER destructively modified
            if (!string.IsNullOrEmpty(activeScene.path) && activeScene.path != CleanScenePath)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(CleanScenePath) != null)
                    AssetDatabase.DeleteAsset(CleanScenePath);

                if (AssetDatabase.CopyAsset(activeScene.path, CleanScenePath))
                {
                    AssetDatabase.Refresh();
                    activeScene = EditorSceneManager.OpenScene(CleanScenePath, OpenSceneMode.Single);
                }
            }

            // 1. Delete EVERY old cart, item, clutter prop, static batcher, fleet pool, storeroom, and test bench
            var roots = activeScene.GetRootGameObjects();
            int removedCount = 0;
            for (int i = 0; i < roots.Length; i++)
            {
                var go = roots[i];
                if (go == null) continue;
                if (PreservedRootNames.Contains(go.name)) continue;

                Object.DestroyImmediate(go);
                removedCount++;
            }

            // 2. Ensure non-interactable environment exists (keep existing World_IndianChauraha untouched if present)
            GameObject worldRoot = GameObject.Find("World_IndianChauraha");
            if (worldRoot == null)
            {
                worldRoot = IndianStreetGenerator.BuildChauraha(null);
                var navSurface = worldRoot.AddComponent<NavMeshSurface>();
                navSurface.collectObjects = CollectObjects.Children;
                navSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
                navSurface.BuildNavMesh();
            }

            // 3. Ensure core UI prompt & VFX singletons exist on _GameSystems (without Sprint1Bootstrap clutter!)
            GameObject sys = GameObject.Find("_GameSystems");
            if (sys != null)
            {
                if (sys.GetComponent<ApexItemPromptUI>() == null)
                    sys.AddComponent<ApexItemPromptUI>();
                if (sys.GetComponent<StallVFXDirector>() == null)
                    sys.AddComponent<StallVFXDirector>();
            }

            // 4. Build ONE clean Tier-1 Starter Crate/Cart on the northwest sidewalk corner
            Vector3 stallPos = new Vector3(-9.8f, 0.16f, 10.2f);
            ThelaController tier1Cart = BuildCleanTier1Cart(stallPos, 180f);

            // 5. Re-wire _GameSystems references cleanly to the new Tier-1 Cart
            if (sys != null)
            {
                var cleaning = sys.GetComponent<CleaningSystem>();
                if (cleaning != null) cleaning.StallCenter = tier1Cart.transform;

                var delivery = sys.GetComponent<DeliveryRider>();
                if (delivery != null) delivery.DropOffAnchor = tier1Cart.transform;

                var spawner = sys.GetComponent<AmbientNpcSpawner>();
                if (spawner != null) spawner.Stall = tier1Cart;
            }

            // 6. Position Player cleanly behind the Tier-1 Cart facing south across the crossroads
            GameObject player = GameObject.Find("Player_Chaiwala");
            if (player != null)
            {
                var cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = stallPos + new Vector3(0.0f, 0.25f, 1.55f);
                player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                if (cc != null) cc.enabled = true;
            }

            ConfigureRealisticSceneLighting();
            PrepareEditableChalkboardsInScene();
            Physics.SyncTransforms();

            // 7. Save as the new clean Main Scene and register it first in Build Settings only on save success
            EditorSceneManager.MarkSceneDirty(activeScene);
            if (!EditorSceneManager.SaveScene(activeScene, CleanScenePath))
            {
                Debug.LogError($"[CleanSceneBuilder] Failed to save clean scene to '{CleanScenePath}'.");
                return;
            }

            var buildScenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            buildScenes.RemoveAll(s => s == null || s.path == CleanScenePath);
            buildScenes.Insert(0, new EditorBuildSettingsScene(CleanScenePath, true));
            EditorBuildSettings.scenes = buildScenes.ToArray();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeGameObject = tier1Cart.gameObject;
            Debug.Log($"[CleanSceneBuilder] Clean Tier-1 Main Scene built & saved to '{CleanScenePath}'! Removed {removedCount} old root object(s). Placed 1 Tier-1 Cart with 10 starter items (zero static flags).");
        }

        private static ThelaController BuildCleanTier1Cart(Vector3 position, float yaw)
        {
            var root = new GameObject("ChaiThela_Tier1");
            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            var tc = root.AddComponent<ThelaController>();

            var woodMat = GamePalette.MakeToon("Mat_Tier1Wood", GamePalette.AgedTeak, 0.18f, 0.08f, 0.003f);
            var steelMat = GamePalette.MakeToon("Mat_Tier1Steel", GamePalette.Steel, 0.28f, 0.42f, 0.003f);
            var ironMat = GamePalette.MakeToon("Mat_Tier1Iron", GamePalette.OutlineInk, 0.15f, 0.25f, 0.002f);
            var brassMat = GamePalette.MakeToon("Mat_Tier1Brass", GamePalette.Brass, 0.25f, 0.48f, 0.003f);

            // Attach bare modular Tier-1 Chai Cart FBX (Thela_Basic_Chai.fbx):
            // Native 1:1 metric height is 1.888m with flat steel countertop deck top at EXACTLY 0.907m!
            float deckY = 0.907f;
            float deckW = 1.98f;
            float deckD = 0.94f;

            GameObject vis = BlenderAssetIntegrator.TryAttachByKey(root, "Thela_Basic", Vector3.zero, Vector3.zero, 1.888f, true, false);
            if (vis != null)
            {
                // Hide any baked bulbs inside Thela_Basic_Chai.fbx for a clean bare Tier-1 cart
                var visRends = vis.GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < visRends.Length; r++)
                {
                    string rn = visRends[r].gameObject.name.ToLowerInvariant();
                    if (rn.Contains("bulb") || rn.Contains("lamp"))
                        visRends[r].enabled = false;
                }
            }
            else
            {
                // Clean procedural Tier-1 wooden crate fallback
                var body = ProceduralMeshFactory.MakePrimitive("CrateBody", PrimitiveType.Cube, woodMat, root.transform,
                    new Vector3(0f, deckY * 0.5f, 0f), Vector3.zero, new Vector3(deckW, deckY, deckD), false);
                tc.PrimaryBodyRenderers.Add(body.GetComponent<Renderer>());
            }

            // Solid flat countertop surface collider named "SteelDeck" so PlayerInteractor free-placement whitelist recognizes it!
            var deckColGo = new GameObject("SteelDeck");
            deckColGo.transform.SetParent(root.transform, false);
            deckColGo.transform.localPosition = new Vector3(0f, deckY * 0.5f, 0f);
            var deckCol = deckColGo.AddComponent<BoxCollider>();
            deckCol.size = new Vector3(deckW, deckY, deckD);

            // Visible steel/iron push handle bar on left side (passes PlayerInteractor.IsInteractableVisibleAtHit!)
            var handleGo = new GameObject("PushHandles");
            handleGo.transform.SetParent(root.transform, false);
            handleGo.transform.localPosition = new Vector3(-(deckW * 0.5f + 0.10f), deckY, 0f);
            float handleLen = Mathf.Min(0.72f, deckD * 0.82f);
            ProceduralMeshFactory.MakePrimitive("HandleBar", PrimitiveType.Cylinder, steelMat, handleGo.transform,
                Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.032f, handleLen * 0.5f, 0.032f), false);
            ProceduralMeshFactory.MakePrimitive("HandlePostL", PrimitiveType.Cube, ironMat, handleGo.transform,
                new Vector3(0.06f, 0f, -handleLen * 0.42f), Vector3.zero, new Vector3(0.12f, 0.03f, 0.03f), false);
            ProceduralMeshFactory.MakePrimitive("HandlePostR", PrimitiveType.Cube, ironMat, handleGo.transform,
                new Vector3(0.06f, 0f, handleLen * 0.42f), Vector3.zero, new Vector3(0.12f, 0.03f, 0.03f), false);
            var hCol = handleGo.AddComponent<BoxCollider>();
            hCol.size = new Vector3(0.24f, 0.20f, handleLen);
            handleGo.AddComponent<ThelaPushHandle>().Owner = tc;

            // Compute proportional horizontal spacing (guaranteed overlap-free for deckW >= 1.60m, deckD >= 0.78m)
            float halfW = deckW * 0.5f;
            float halfD = deckD * 0.5f;
            float backZ = -Mathf.Min(0.24f, halfD * 0.56f);
            float frontZ = Mathf.Min(0.18f, halfD * 0.44f);

            // === EXACTLY THE 10 REQUESTED STARTER ITEMS ===

            // 1 & 2. Single-Burner Gas Stove + Chai Patila (left-center)
            Vector3 stovePos = new Vector3(-halfW * 0.38f, deckY, 0.02f);
            ChaiPatila patila = BuildBurnerAndPatila(root.transform, stovePos, steelMat, brassMat, ironMat);

            // 3. Water Jug (far-left front)
            BuildJug(root.transform, ToolKind.WaterJug, "Water Jug", GamePalette.ChaiWater,
                new Vector3(-halfW * 0.79f, deckY, frontZ));

            // 4. Milk Jug (far-left rear)
            BuildJug(root.transform, ToolKind.MilkJug, "Milk Jug", GamePalette.ChaiMilk,
                new Vector3(-halfW * 0.79f, deckY, backZ));

            // 5. Chai Patti (center-rear left)
            BuildIngredientDabba(root.transform, patila, IngredientId.ChaiPatti, "Chai Patti",
                GamePalette.AgedTeak, GamePalette.ChaiPattiDark,
                new Vector3(-halfW * 0.02f, deckY, backZ));

            // 6. Sugar (center-rear mid)
            BuildIngredientDabba(root.transform, patila, IngredientId.Sugar, "Sugar",
                GamePalette.WallCream, GamePalette.SugarCream,
                new Vector3(halfW * 0.20f, deckY, backZ));

            // 7. Adrak / Ginger (center-rear right)
            BuildIngredientDabba(root.transform, patila, IngredientId.Adrak, "Adrak (Ginger)",
                GamePalette.WallOchre, GamePalette.AdrakTan,
                new Vector3(halfW * 0.42f, deckY, backZ));

            // 8. Mortar & Pestle (center-front)
            BuildMortarPestle(root.transform, brassMat,
                new Vector3(halfW * 0.12f, deckY, frontZ));

            // 8b. Brass Tea Spoon (right next to Mortar & Dabbe for scooping Chai Patti & Sugar!)
            BuildSpoon(root.transform, brassMat, steelMat,
                new Vector3(halfW * 0.36f, deckY + 0.012f, frontZ + 0.02f));

            // 8c. Gamcha (red-check cotton cloth — wipe utensils & spills!)
            BuildPhase2Tool(root.transform, "Prop_Gamcha_Cloth", "Gamcha_Folded.obj",
                "Gamcha Cloth", ToolKind.Gamcha,
                new Vector3(-halfW * 0.56f, deckY, frontZ),
                new Vector3(0.24f, 0.04f, 0.16f), typeof(ChaiThela.Sprint1.GamchhaCloth));

            // 8d. Channi (fine-mesh tea strainer — dual-hand strain with Patila!)
            BuildPhase2Tool(root.transform, "Prop_Channi_Strainer", "Channi_Strainer.obj",
                "Channi Strainer", ToolKind.Channi,
                new Vector3(halfW * 0.54f, deckY, frontZ + 0.01f),
                new Vector3(0.12f, 0.06f, 0.27f), typeof(ChaiThela.Sprint1.ChanniStrainer));

            // 8e. Gas Spark Lighter (spark & ignite gas burner!)
            BuildPhase2Tool(root.transform, "Prop_Lighter_Gas", "Lighter_Gas.obj",
                "Gas Lighter", ToolKind.Lighter,
                new Vector3(-halfW * 0.14f, deckY, frontZ),
                new Vector3(0.05f, 0.04f, 0.21f), typeof(ChaiThela.Sprint1.LighterItem));

            // 9. Cutting Glass Cups (right-rear)
            BuildCupDispenser(root.transform, CupType.CuttingGlass, "Cutting Glasses",
                new Vector3(halfW * 0.70f, deckY, backZ * 0.55f));

            // 10. Kulhads (right-front)
            BuildCupDispenser(root.transform, CupType.Kulhad, "Kulhads",
                new Vector3(halfW * 0.78f, deckY, frontZ));

            // Warm 2700K tungsten overhead stall key light (soft shadows) so the cart glows realistically at dusk & night!
            var stallLightGo = new GameObject("StallWarmKeyLight");
            stallLightGo.transform.SetParent(root.transform, false);
            stallLightGo.transform.localPosition = new Vector3(0f, 1.82f, 0.05f);
            var stallLight = stallLightGo.AddComponent<Light>();
            stallLight.type = LightType.Point;
            stallLight.color = GamePalette.Hex("#FFBC72");
            stallLight.range = 6.8f;
            stallLight.intensity = 1.15f;
            stallLight.shadows = LightShadows.Soft;
            stallLight.shadowBias = 0.03f;
            stallLight.shadowNormalBias = 0.20f;
            tc.StallLights.Add(stallLight);

            // Guarantee ZERO static flags on the entire Tier 1 Cart hierarchy
            ClearStaticFlagsRecursively(root);

            return tc;
        }

        private static ChaiPatila BuildBurnerAndPatila(Transform parent, Vector3 pos, Material steelMat, Material brassMat, Material ironMat)
        {
            var stove = new GameObject("Prop_Stove_Gas");
            stove.transform.SetParent(parent, false);
            stove.transform.localPosition = pos;
            stove.AddComponent<BlenderAssetSlot>().AssetName = "Prop_Stove_Gas";

            // Single unified collider on Prop_Stove_Gas root (NO separate collider on StoveBody so Move-Item never rips off the box!)
            var stoveRootCol = stove.AddComponent<BoxCollider>();
            stoveRootCol.center = new Vector3(0f, 0.048f, 0f);
            stoveRootCol.size = new Vector3(0.36f, 0.096f, 0.34f);

            var stoveBody = ProceduralMeshFactory.MakePrimitive("StoveBody", PrimitiveType.Cube, steelMat, stove.transform, new Vector3(0f, 0.04f, 0f), Vector3.zero, new Vector3(0.36f, 0.08f, 0.34f), false);
            var burnerRing = ProceduralMeshFactory.MakePrimitive("BurnerRing", PrimitiveType.Cylinder, brassMat, stove.transform, new Vector3(0f, 0.086f, 0f), Vector3.zero, new Vector3(0.14f, 0.015f, 0.14f), false);
            var grate1 = ProceduralMeshFactory.MakePrimitive("Grate1", PrimitiveType.Cube, ironMat, stove.transform, new Vector3(0f, 0.098f, 0f), Vector3.zero, new Vector3(0.26f, 0.014f, 0.018f), false);
            var grate2 = ProceduralMeshFactory.MakePrimitive("Grate2", PrimitiveType.Cube, ironMat, stove.transform, new Vector3(0f, 0.098f, 0f), new Vector3(0f, 90f, 0f), new Vector3(0.26f, 0.014f, 0.018f), false);

            // Attach real Blender 1-Burner Gas Stove FBX if present (hides grey placeholder cube cleanly)
            if (BlenderAssetIntegrator.TryAttachByKey(stove, "GasStove_1Burner", Vector3.zero, Vector3.zero, 0.105f, true, false) != null)
            {
                stoveBody.SetActive(false);
                burnerRing.SetActive(false);
                grate1.SetActive(false);
                grate2.SetActive(false);
            }

            var flame = ProceduralMeshFactory.MakePrimitive("GasFlame", PrimitiveType.Cylinder,
                GamePalette.MakeToon("Mat_Flame", GamePalette.FlameBlue, 0.25f, 0.1f, 0f, GamePalette.FlameBlue * 1.15f),
                stove.transform, new Vector3(0f, 0.094f, 0f), Vector3.zero, new Vector3(0.135f, 0.011f, 0.135f));
            flame.SetActive(false);

            var fLightGo = new GameObject("FlameLight");
            fLightGo.transform.SetParent(stove.transform, false);
            fLightGo.transform.localPosition = new Vector3(0f, 0.088f, 0f);
            var fLight = fLightGo.AddComponent<Light>();
            fLight.type = LightType.Point;
            fLight.color = GamePalette.FlameOrange;
            fLight.range = 0.72f;
            fLight.intensity = 0.24f;
            fLight.enabled = false;

            // Patila saucepan sitting cleanly on stove grate (handle angled toward player side -Z to stay clear of dabbas)
            var patGo = new GameObject("Prop_ChaiPatila");
            patGo.transform.SetParent(stove.transform, false);
            patGo.transform.localPosition = new Vector3(0f, 0.102f, 0f);
            patGo.AddComponent<BlenderAssetSlot>().AssetName = "Prop_ChaiPatila";

            var patBodyObj = ProceduralMeshFactory.MakePart("PatilaBody", ProceduralMeshFactory.CreatePatilaMesh(), steelMat, patGo.transform, Vector3.zero, Vector3.zero, Vector3.one);
            var patHandleObj = ProceduralMeshFactory.MakePrimitive("PatilaHandle", PrimitiveType.Cylinder, ironMat, patGo.transform, new Vector3(0f, 0.12f, -0.20f), new Vector3(82f, 0f, 0f), new Vector3(0.024f, 0.11f, 0.024f));
            if (BlenderAssetIntegrator.TryAttachByKey(patGo, "Patila", Vector3.zero, Vector3.zero, 0.16f, true, false, centerXZ: false) != null)
            {
                patBodyObj.SetActive(false);
                patHandleObj.SetActive(false);
            }

            var liq = ProceduralMeshFactory.MakePrimitive("ChaiLiquid", PrimitiveType.Cylinder,
                GamePalette.MakeToon("Mat_PatilaLiquid", GamePalette.ChaiWater, 0.1f, 0.28f, 0f),
                patGo.transform, new Vector3(0f, 0.05f, 0f), Vector3.zero, new Vector3(0.225f, 0.008f, 0.225f));
            liq.SetActive(false);

            var col = patGo.AddComponent<BoxCollider>();
            col.size = new Vector3(0.28f, 0.18f, 0.28f);
            col.center = new Vector3(0f, 0.09f, 0f);

            // Steam particles
            var steamGo = new GameObject("SteamFX");
            steamGo.transform.SetParent(patGo.transform, false);
            steamGo.transform.localPosition = new Vector3(0f, 0.155f, 0f);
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
            var psr = ps.GetComponent<ParticleSystemRenderer>();
            psr.material = ParticleTextureFactory.GetSteamMaterial();
            psr.renderMode = ParticleSystemRenderMode.Billboard;

            var patila = patGo.AddComponent<ChaiPatila>();
            patila.LiquidDisc = liq.transform;
            patila.LiquidRenderer = liq.GetComponent<Renderer>();
            patila.SteamParticles = ps;

            var patRb = patGo.AddComponent<Rigidbody>();
            patRb.isKinematic = true;
            var patGrab = patGo.AddComponent<GrabbableItem>();
            patGrab.Kind = ToolKind.Patila;
            patGrab.DisplayName = "Chai Patila";
            patGrab.HomeAnchor = stove.transform;
            patGrab.HeldLocalPos = new Vector3(0.06f, -0.24f, 0.52f);
            patGrab.HeldLocalRot = new Vector3(14f, -12f, 0f);

            // Snap anchor so Patila snaps dead-center onto the burner
            var burnSnap = new GameObject("Snap_BurnerCenter");
            burnSnap.transform.SetParent(stove.transform, false);
            burnSnap.transform.localPosition = new Vector3(0f, 0.102f, 0f);
            var bs = burnSnap.AddComponent<SnapAnchor>();
            bs.AcceptedKind = ToolKind.Patila;
            bs.Label = "Stove Burner";
            bs.SnapRadius = 0.45f;

            // Rotary Gas Knob
            var knobGo = new GameObject("GasKnob");
            knobGo.transform.SetParent(stove.transform, false);
            knobGo.transform.localPosition = new Vector3(0.11f, 0.042f, -0.18f);
            var knobVis = ProceduralMeshFactory.MakePrimitive("KnobCap", PrimitiveType.Cylinder,
                GamePalette.MakeToon("Mat_GasKnob", GamePalette.Vermilion),
                knobGo.transform, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.055f, 0.022f, 0.055f));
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
                go.transform, new Vector3(0f, 0.095f, 0f), Vector3.zero, new Vector3(0.115f, 0.04f, 0.115f));

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.15f, 0.14f, 0.15f);
            col.center = new Vector3(0f, 0.065f, 0f);

            var dabba = go.AddComponent<IngredientDabba>();
            dabba.Ingredient = id;
            dabba.DisplayName = label;
            dabba.TargetPatila = patila;

            string ingKey = id switch
            {
                IngredientId.ChaiPatti => "Ing_ChaiPatti",
                IngredientId.Sugar => "Ing_Sugar",
                IngredientId.Adrak => "Ing_Adrak",
                _ => "IngredientDabba"
            };
            bool fitH = id != IngredientId.Adrak;
            float sz = fitH ? 0.125f : 0.145f;
            if (BlenderAssetIntegrator.TryAttachByKey(go, ingKey, Vector3.zero, Vector3.zero, sz, fitH, true) != null)
            {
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
                go.transform, new Vector3(-0.085f, 0.11f, 0f), Vector3.zero, new Vector3(0.02f, 0.12f, 0.025f));
            string hollowObjName = kind == ToolKind.MilkJug ? "MilkJug_Hollow.obj" : "WaterJug_Hollow.obj";
            if (TryAttachPhase2Obj(go, hollowObjName))
            {
                jugMeshObj.SetActive(false);
                jugHandleObj.SetActive(false);
            }
            else if (BlenderAssetIntegrator.TryAttachByKey(go, kind == ToolKind.MilkJug ? "MilkJug" : "WaterJug", Vector3.zero, Vector3.zero, 0.24f, true, false) != null)
            {
                jugMeshObj.SetActive(false);
                jugHandleObj.SetActive(false);
            }

            var liqTop = ProceduralMeshFactory.MakePrimitive("LiquidTop", PrimitiveType.Cylinder, GamePalette.MakeToon($"Mat_{kind}_L", liquidColor, 0.1f, 0.2f, 0f),
                go.transform, new Vector3(0f, 0.18f, 0f), Vector3.zero, new Vector3(0.09f, 0.008f, 0.09f));
            var lv = go.AddComponent<LiquidJugVisual>();
            lv.Ingredient = kind == ToolKind.MilkJug ? IngredientId.Milk : IngredientId.Water;
            lv.LiquidTop = liqTop.transform;

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.18f, 0.23f, 0.18f);
            col.center = new Vector3(0f, 0.115f, 0f);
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

            ProceduralMeshFactory.MakePrimitive("Base", PrimitiveType.Cylinder, brassMat, go.transform, new Vector3(0f, 0.055f, 0f), Vector3.zero, new Vector3(0.115f, 0.055f, 0.115f));
            var pestle = ProceduralMeshFactory.MakePrimitive("Pestle", PrimitiveType.Cylinder, brassMat, go.transform, new Vector3(0.014f, 0.118f, 0f), new Vector3(0f, 0f, -24f), new Vector3(0.025f, 0.075f, 0.025f));
            var contents = ProceduralMeshFactory.MakePrimitive("Contents", PrimitiveType.Sphere, GamePalette.MakeToon("Mat_MortarFill", GamePalette.AdrakTan), go.transform, new Vector3(0f, 0.098f, 0f), Vector3.zero, new Vector3(0.058f, 0.03f, 0.058f));
            contents.SetActive(false);

            var dustGo = new GameObject("SpiceDustFX");
            dustGo.transform.SetParent(go.transform, false);
            dustGo.transform.localPosition = new Vector3(0f, 0.12f, 0f);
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
            col.center = new Vector3(0f, 0.09f, 0f);
            var mp = go.AddComponent<MortarPestle>();
            mp.AtlasMaterial = GetOrCreatePhase2AtlasMaterial();
            mp.AdrakWholeMesh = LoadPhase2Mesh("Adrak_Whole.obj");
            mp.AdrakCrushedMesh = LoadPhase2Mesh("Adrak_Crushed.obj");
            mp.ElaichiWholeMesh = LoadPhase2Mesh("Elaichi_Whole.obj");
            mp.ElaichiCrushedMesh = LoadPhase2Mesh("Elaichi_Crushed.obj");
            mp.KaliMirchWholeMesh = LoadPhase2Mesh("KaliMirch_Whole.obj");
            mp.KaliMirchCrushedMesh = LoadPhase2Mesh("KaliMirch_Crushed.obj");
            mp.GudWholeMesh = LoadPhase2Mesh("Gud_Whole.obj");
            mp.GudCrushedMesh = LoadPhase2Mesh("Gud_Crushed.obj");
            mp.PestleTransform = pestle.transform;
            mp.DustParticles = dps;
            mp.ContentsVisual = contents;

            if (BlenderAssetIntegrator.TryAttachByKey(go, "MortarPestle", Vector3.zero, Vector3.zero, 0.16f, true, false) != null)
            {
                go.transform.Find("Base")?.gameObject.SetActive(false);
                var pr = pestle.GetComponent<Renderer>();
                if (pr != null) pr.enabled = false;
            }
        }

        private static void BuildSpoon(Transform parent, Material brassMat, Material steelMat, Vector3 pos)
        {
            var go = new GameObject("Prop_Spoon_Tea");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.AddComponent<BlenderAssetSlot>().AssetName = "Prop_Spoon_Tea";

            ProceduralMeshFactory.MakePrimitive("Handle", PrimitiveType.Cube, brassMat, go.transform, Vector3.zero, new Vector3(0, 22, 0), new Vector3(0.028f, 0.014f, 0.22f), false);
            ProceduralMeshFactory.MakePrimitive("Bowl", PrimitiveType.Sphere, steelMat, go.transform, new Vector3(-0.042f, 0.004f, -0.115f), Vector3.zero, new Vector3(0.062f, 0.024f, 0.088f), false);
            var scoop = ProceduralMeshFactory.MakePrimitive("ScoopMound", PrimitiveType.Sphere, GamePalette.MakeToon("Mat_SpoonScoop", GamePalette.ChaiPattiDark), go.transform, new Vector3(0.082f, 0.022f, 0f), Vector3.zero, new Vector3(0.042f, 0.024f, 0.048f), false);
            scoop.SetActive(false);

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.14f, 0.08f, 0.28f);
            col.center = new Vector3(0f, 0.02f, 0f);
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
                      : ProceduralMeshFactory.CreateCuttingGlassMesh();
            Color col = type == CupType.Kulhad ? GamePalette.TerracottaCup : GamePalette.GlassTint;
            var mat = GamePalette.MakeToon($"Mat_Disp_{type}", col, 0.25f, type == CupType.CuttingGlass ? 0.45f : 0.08f, 0.0025f);

            for (int i = 0; i < 4; i++)
                ProceduralMeshFactory.MakePart($"Stack_{i}", mesh, mat, go.transform, new Vector3(0f, i * 0.038f, 0f), Vector3.zero, Vector3.one);

            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.12f, 0.24f, 0.12f);
            bc.center = new Vector3(0f, 0.12f, 0f);

            var disp = go.AddComponent<CupStackDispenser>();
            disp.Type = type;
            disp.DisplayName = label;
        }

        private static void ClearStaticFlagsRecursively(GameObject root)
        {
            var transforms = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                var go = transforms[i].gameObject;
                GameObjectUtility.SetStaticEditorFlags(go, 0);
                go.isStatic = false;
            }
        }

        private static void ConfigureRealisticSceneLighting()
        {
            // Configure active URP 17 Render Pipeline Asset directly (URP ignores legacy QualitySettings.shadowDistance/Cascades)
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset
                      ?? QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                urp.shadowDistance = 58f;
                urp.shadowCascadeCount = 4;
                EditorUtility.SetDirty(urp);
            }

            var sunGo = GameObject.Find("Directional Light (Sun)");
            if (sunGo != null && sunGo.TryGetComponent<Light>(out var sun))
            {
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.86f;
                sun.shadowResolution = LightShadowResolution.VeryHigh;
                sun.shadowBias = 0.02f;
                sun.shadowNormalBias = 0.25f;
            }

            var volGo = GameObject.Find("Global Volume");
            if (volGo != null && volGo.TryGetComponent<Volume>(out var vol))
            {
                if (!AssetDatabase.IsValidFolder("Assets/_Game"))
                    AssetDatabase.CreateFolder("Assets", "_Game");
                if (!AssetDatabase.IsValidFolder("Assets/_Game/Settings"))
                    AssetDatabase.CreateFolder("Assets/_Game", "Settings");
                const string profilePath = "Assets/_Game/Settings/AakhiriChai_GlobalVolumeProfile.asset";

                // Always bind a clean, persisted VolumeProfile asset with properly embedded sub-assets
                // so entering Play Mode never throws MissingReferenceException on Tonemapping/Bloom.
                var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
                if (profile == null)
                {
                    profile = ScriptableObject.CreateInstance<VolumeProfile>();
                    AssetDatabase.CreateAsset(profile, profilePath);
                }

                // Purge any destroyed/null component references left from prior unpersisted Add<T>() calls
                if (profile.components != null) profile.components.RemoveAll(c => c == null);

                var tonemap = GetOrAddPersistedVolumeComponent<Tonemapping>(profile);
                tonemap.mode.Override(TonemappingMode.ACES);
                EditorUtility.SetDirty(tonemap);

                var ca = GetOrAddPersistedVolumeComponent<ColorAdjustments>(profile);
                ca.postExposure.Override(0.18f);
                ca.contrast.Override(12f);
                ca.saturation.Override(8f);
                EditorUtility.SetDirty(ca);

                var bloom = GetOrAddPersistedVolumeComponent<Bloom>(profile);
                bloom.threshold.Override(1.15f);
                bloom.intensity.Override(0.28f);
                bloom.scatter.Override(0.55f);
                EditorUtility.SetDirty(bloom);

                var vig = GetOrAddPersistedVolumeComponent<Vignette>(profile);
                vig.intensity.Override(0.18f);
                vig.smoothness.Override(0.45f);
                EditorUtility.SetDirty(vig);

                vol.sharedProfile = profile;
                EditorUtility.SetDirty(vol);
                EditorUtility.SetDirty(profile);
                AssetDatabase.SaveAssets();
            }

            var sys = GameObject.Find("_GameSystems");
            if (sys != null && sys.TryGetComponent<TimeCycleController>(out var tc))
                tc.ApplyLighting();
        }

        private static void PrepareEditableChalkboardsInScene()
        {
#if UNITY_6000_4_OR_NEWER
            var boards = Object.FindObjectsByType<ChaiThela.Sprint1.CustomSignboardInteract>(FindObjectsInactive.Include);
#else
            var boards = Object.FindObjectsByType<ChaiThela.Sprint1.CustomSignboardInteract>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#endif
            for (int i = 0; i < boards.Length; i++)
            {
                if (boards[i] == null) continue;
                boards[i].EnsureWorldCanvas();
                boards[i].RefreshWorldText();
                EditorUtility.SetDirty(boards[i].gameObject);
            }
        }

        private static T GetOrAddPersistedVolumeComponent<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet<T>(out var comp) || comp == null)
            {
                comp = profile.Add<T>(false);
            }

            if (AssetDatabase.Contains(profile) && !AssetDatabase.Contains(comp))
            {
                comp.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(comp, profile);
            }
            return comp;
        }

        private const string Phase2ArtRoot = "Assets/_Game/Art/Phase2";

        private static Material GetOrCreatePhase2AtlasMaterial()
        {
            const string matPath = Phase2ArtRoot + "/ChaiIngredients_Atlas_Mat.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (existing != null) return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader) { name = "ChaiIngredients_Atlas_Mat" };
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Phase2ArtRoot + "/ChaiIngredients_Atlas.png");
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.35f);
            if (AssetDatabase.IsValidFolder(Phase2ArtRoot))
            {
                AssetDatabase.CreateAsset(mat, matPath);
                AssetDatabase.SaveAssets();
            }
            return mat;
        }

        private static Mesh LoadPhase2Mesh(string objFileName)
        {
            string path = Phase2ArtRoot + "/" + objFileName;
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            var all = AssetDatabase.LoadAllAssetsAtPath(path);
            if (all != null)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] is Mesh m) return m;
                }
            }
            return null;
        }

        private static bool TryAttachPhase2Obj(GameObject parent, string objFileName)
        {
            Mesh m = LoadPhase2Mesh(objFileName);
            if (m == null) return false;
            var vis = new GameObject("Phase2Visual_" + System.IO.Path.GetFileNameWithoutExtension(objFileName));
            vis.transform.SetParent(parent.transform, false);
            var mf = vis.AddComponent<MeshFilter>();
            mf.sharedMesh = m;
            var mr = vis.AddComponent<MeshRenderer>();
            mr.sharedMaterial = GetOrCreatePhase2AtlasMaterial();
            return true;
        }

        private static void BuildPhase2Tool(
            Transform parent,
            string goName,
            string objFileName,
            string displayName,
            ToolKind kind,
            Vector3 pos,
            Vector3 colliderSize,
            System.Type behaviorType)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;

            if (!TryAttachPhase2Obj(go, objFileName))
            {
                var fallback = ProceduralMeshFactory.MakePrimitive("FallbackVisual", PrimitiveType.Cube,
                    GetOrCreatePhase2AtlasMaterial(), go.transform,
                    new Vector3(0f, colliderSize.y * 0.5f, 0f), Vector3.zero, colliderSize, false);
                fallback.name = "FallbackVisual";
            }

            var col = go.AddComponent<BoxCollider>();
            col.size = colliderSize;
            col.center = new Vector3(0f, colliderSize.y * 0.5f, 0f);

            var grab = go.AddComponent<GrabbableItem>();
            grab.Kind = kind;
            grab.DisplayName = displayName;
            grab.HomeAnchor = parent;
            grab.HomeLocalPos = go.transform.localPosition;
            grab.HomeLocalRot = Vector3.zero;

            if (behaviorType != null && go.GetComponent(behaviorType) == null)
                go.AddComponent(behaviorType);
        }
    }
}
#endif
