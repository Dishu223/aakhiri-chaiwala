#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Sprint1;
using ChaiThela.Systemic;

namespace ChaiThela.EditorTools
{
    /// <summary>
    /// 1-Click Gameplay Vertical Slice Setup:
    /// - Replaces legacy default main cart & stray showroom carts with our Pro 3D Tier 1 Wooden Crate Cart
    /// - Arranges starter chai-making equipment neatly on its Open Deck & Center Multi-Tier Shelf
    /// - Pre-builds Tiers 2, 3, and 4 Pro 3D Carts into CartFleetPool for instant [B] Workshop purchasing!
    /// - Places the well-arranged Nearby "Chai Godown & Asset Storeroom" right beside the starter corner!
    /// </summary>
    public static class GameplaySliceSceneTool
    {
        public static readonly Vector3 DefaultStallPos     = new Vector3(-9.8f, 0.16f, 10.2f);
        public static readonly Vector3 NearbyStoreroomPos  = new Vector3(-19.5f, 0.16f, 13.8f);

        [MenuItem("Chai Thela/Gameplay Slice/Upgrade Current Scene to Tier 1 Starter & Storeroom")]
        public static void UpgradeCurrentScene()
        {
            AssetDatabase.Refresh();
            Vector3 stallPos = DefaultStallPos;
            float stallYaw = 180f;

            // Locate existing legacy main cart to inherit its exact position/rotation before removing it
            var oldMain = GameObject.Find("ChaiThela_Main");
            if (oldMain != null)
            {
                stallPos = oldMain.transform.position;
                stallYaw = oldMain.transform.eulerAngles.y;
                Undo.DestroyObjectImmediate(oldMain);
            }

            // Clean up legacy/temp test clutter so the map feels like a real playable game!
            DestroyIfExists("AdvancedThela_Flagship");
            DestroyIfExists("AakhiriChai_4Cart_Showroom");
            DestroyIfExists("TestingStorageRoom_TEMP");
            DestroyIfExists("ChaiGodown_Storeroom");
            DestroyIfExists("AakhiriChai_CartFleetPool");

            var activeThela = BuildStarterFleetAndArrangeItems(stallPos, stallYaw);

            // Re-wire scene systems to the new Tier 1 Starter Cart
            var spawner = Object.FindAnyObjectByType<AmbientNpcSpawner>();
            if (spawner != null) spawner.Stall = activeThela;

            var cleaning = Object.FindAnyObjectByType<CleaningSystem>();
            if (cleaning != null) cleaning.StallCenter = activeThela.transform;

            var rider = Object.FindAnyObjectByType<DeliveryRider>();
            if (rider != null) rider.DropOffAnchor = activeThela.transform;

            // Build the well-arranged Nearby Storeroom right beside the starter corner!
            TestingStorageRoomBuilder.Build(null, NearbyStoreroomPos);

            // Reposition player cleanly behind the Tier 1 cart looking south across the crossroads
            var player = Object.FindAnyObjectByType<PlayerController>();
            if (player != null)
            {
                player.transform.position = stallPos + new Vector3(0f, 0.25f, 1.45f);
                player.transform.rotation = Quaternion.Euler(0f, stallYaw, 0f);
            }

            Selection.activeGameObject = activeThela.gameObject;
            Debug.Log("[Gameplay Slice] Upgraded scene! Legacy cart replaced with Tier 1 Wooden Crate Cart, starter supplies arranged, Cart Fleet Pool (T1-T4) ready in [B] Workshop, and Nearby Storeroom placed!");
        }

        [MenuItem("Chai Thela/Gameplay Slice/Add ₹1,000 Test Cash (Play Mode)")]
        public static void AddTestCashMenu()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[Gameplay Slice] Enter Play Mode first to add ₹1,000 test cash.");
                return;
            }
            EconomyDomain.Instance?.AddTestCash(1000);
        }

        /// <summary>
        /// Builds the 4-Tier Cart Fleet Pool (T1 active at stallPos, T2/T4/T3 pooled & ready to buy in [B] Workshop)
        /// and arranges all starter chai-making supplies neatly on Tier 1's deck and Multi-Tier Shelf!
        /// </summary>
        public static ThelaController BuildStarterFleetAndArrangeItems(Vector3 stallPos, float stallYaw)
        {
            var poolRoot = new GameObject("AakhiriChai_CartFleetPool");
            Undo.RegisterCreatedObjectUndo(poolRoot, "Create Cart Fleet Pool");

            if (Object.FindAnyObjectByType<SystemicSaveManager>() == null)
                poolRoot.AddComponent<SystemicSaveManager>();

            var mgr = poolRoot.AddComponent<ThelaFleetProgressionManager>();
            mgr.ActiveCartId = FleetCartId.Tier1_WoodenCrate;

            Quaternion stallRot = Quaternion.Euler(0f, stallYaw, 0f);

            // Spawn all 4 Pro 3D Carts at stallPos, equip each with ThelaController + PushHandle + Storage
            var t1 = SystemicCartFleetTool.SpawnTier1Crate(poolRoot.transform, stallPos);
            t1.transform.rotation = stallRot;
            var tc1 = AttachGameplayThelaSystems(t1, new Vector3(-0.92f, 0.88f, 0f));

            var t2 = SystemicCartFleetTool.SpawnTier2Workhorse(poolRoot.transform, stallPos);
            t2.transform.rotation = stallRot;
            // Clear sample showroom props from T2 so player sets it up fresh when bought!
            ClearShowroomSampleProps(t2);
            AttachGameplayThelaSystems(t2, new Vector3(-1.12f, 0.92f, 0f));

            var t4 = SystemicCartFleetTool.SpawnTier4CycleExpress(poolRoot.transform, stallPos);
            t4.transform.rotation = stallRot;
            AttachGameplayThelaSystems(t4, new Vector3(-1.25f, 0.95f, 0f));

            var t3 = SystemicCartFleetTool.SpawnTier3Flagship(poolRoot.transform, stallPos);
            t3.transform.rotation = stallRot;
            AttachGameplayThelaSystems(t3, new Vector3(-1.42f, 0.95f, 0f));

            // Arrange all starter chai-making supplies neatly on Tier 1!
            ArrangeStarterEquipmentOnTier1(t1);

            // Register all 4 carts in progression order
            mgr.Fleet.Add(new ThelaFleetProgressionManager.FleetEntry
            {
                Id = FleetCartId.Tier1_WoodenCrate, DisplayName = "Tier 1 · Wooden Crate Cart",
                PriceINR = 0, BayCount = 1, BaseMaxKg = 65f, CartRoot = t1, IsOwned = true
            });
            mgr.Fleet.Add(new ThelaFleetProgressionManager.FleetEntry
            {
                Id = FleetCartId.Tier2_Workhorse, DisplayName = "Tier 2 · Steel Workhorse",
                PriceINR = 500, BayCount = 2, BaseMaxKg = 105f, CartRoot = t2, IsOwned = false
            });
            mgr.Fleet.Add(new ThelaFleetProgressionManager.FleetEntry
            {
                Id = FleetCartId.Tier4_CycleExpress, DisplayName = "Tier 4 · Cycle-Rickshaw Express",
                PriceINR = 1200, BayCount = 2, BaseMaxKg = 125f, CartRoot = t4, IsOwned = false
            });
            mgr.Fleet.Add(new ThelaFleetProgressionManager.FleetEntry
            {
                Id = FleetCartId.Tier3_BrassFlagship, DisplayName = "Tier 3 · Royal Brass Flagship",
                PriceINR = 2500, BayCount = 3, BaseMaxKg = 155f, CartRoot = t3, IsOwned = false
            });

            // Only Tier 1 is active at game start!
            t1.SetActive(true);
            t2.SetActive(false);
            t4.SetActive(false);
            t3.SetActive(false);

            var load1 = t1.GetComponent<ThelaLoadAndWobbleController>();
            if (load1 != null) load1.RecalculateLoad();

            return tc1;
        }

        private static ThelaController AttachGameplayThelaSystems(GameObject cartRoot, Vector3 handleLocalPos)
        {
            var tc = cartRoot.GetComponent<ThelaController>() ?? cartRoot.AddComponent<ThelaController>();
            var ws = cartRoot.GetComponent<ThelaWorkshopController>();
            if (ws != null)
            {
                tc.Wheels.Clear();
                tc.Wheels.AddRange(ws.WheelTransforms);
            }

            // Warm overhead stall lamp so evening/dusk brewing glows warmly!
            var lampGo = new GameObject("StallOverheadLight");
            lampGo.transform.SetParent(cartRoot.transform, false);
            lampGo.transform.localPosition = new Vector3(0f, 1.88f, 0.05f);
            var lamp = lampGo.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = GamePalette.WarmBulbGlow;
            lamp.range = 6.2f;
            lamp.intensity = 1.05f;
            tc.StallLights.Add(lamp);

            // Interactive Push Handle collider
            var handleGo = new GameObject("PushHandleTrigger");
            handleGo.transform.SetParent(cartRoot.transform, false);
            handleGo.transform.localPosition = handleLocalPos;
            var hCol = handleGo.AddComponent<BoxCollider>();
            hCol.size = new Vector3(0.35f, 0.28f, 0.65f);
            handleGo.AddComponent<ThelaPushHandle>().Owner = tc;

            // Underside Reserve Storage trigger
            var storageGo = new GameObject("UndersideStorageTrigger");
            storageGo.transform.SetParent(cartRoot.transform, false);
            storageGo.transform.localPosition = new Vector3(0.15f, 0.48f, -0.40f);
            var sCol = storageGo.AddComponent<BoxCollider>();
            sCol.size = new Vector3(0.85f, 0.45f, 0.24f);
            storageGo.AddComponent<ThelaStorageCompartment>();

            return tc;
        }

        private static void ClearShowroomSampleProps(GameObject cartRoot)
        {
            var sampleProps = cartRoot.GetComponentsInChildren<PlaceableItem>(true);
            for (int i = sampleProps.Length - 1; i >= 0; i--)
            {
                if (sampleProps[i] == null) continue;
                if (sampleProps[i].CurrentShelfSlot != null) sampleProps[i].CurrentShelfSlot.ClearSlot();
                Object.DestroyImmediate(sampleProps[i].gameObject);
            }
        }

        private static void ArrangeStarterEquipmentOnTier1(GameObject t1)
        {
            var steelMat = GamePalette.MakeToon("Mat_T1Steel", GamePalette.Steel, 0.28f, 0.42f, 0.003f);
            var brassMat = GamePalette.MakeToon("Mat_T1Brass", GamePalette.Brass, 0.25f, 0.48f, 0.003f);
            var ironMat  = GamePalette.MakeToon("Mat_T1Iron",  GamePalette.OutlineInk, 0.15f, 0.25f, 0.002f);
            var woodMat  = GamePalette.MakeToon("Mat_T1Wood",  GamePalette.AgedTeak, 0.18f, 0.08f, 0.003f);

            const float deckY = 0.902f;

            // 1. LPG Cylinder tucked neatly under the deck
            var cyl = ProceduralMeshFactory.MakePart("Prop_GasCylinder", ProceduralMeshFactory.CreateGasCylinderMesh(),
                GamePalette.MakeToon("Mat_T1Cyl", GamePalette.CylinderRed, 0.24f, 0.28f, 0.003f),
                t1.transform, new Vector3(-0.42f, 0.12f, 0.0f), Vector3.zero, Vector3.one * 0.72f, false);
            BlenderAssetIntegrator.TryAttachByKey(cyl, "GasCylinder", Vector3.zero, Vector3.zero, 0.58f, true, true);
            if (cyl.GetComponent<BoxCollider>() == null)
            {
                var cc = cyl.AddComponent<BoxCollider>();
                cc.size = new Vector3(0.32f, 0.58f, 0.32f); cc.center = new Vector3(0f, 0.29f, 0f);
            }
            cyl.AddComponent<LPGCylinderConnector>();

            // 2. 1-Burner Gas Stove + Patila on Left Open Deck
            var patila = BuildStarterStoveAndPatila(t1.transform, new Vector3(-0.46f, deckY, 0.14f), steelMat, brassMat, ironMat);

            // 3. Brass Mortar & Pestle, Cloth Runner + Spoon, and Serving Tray in Center Open Deck
            BuildStarterMortar(t1.transform, brassMat, new Vector3(-0.04f, deckY, 0.18f));

            ProceduralMeshFactory.MakePrimitive("Cloth_CounterRunner", PrimitiveType.Cube,
                GamePalette.MakeToon("Mat_T1Cloth", GamePalette.RoyalTeal, 0.16f, 0.04f, 0.002f),
                t1.transform, new Vector3(0.16f, deckY + 0.005f, 0.20f), Vector3.zero, new Vector3(0.24f, 0.010f, 0.22f));
            BuildStarterSpoon(t1.transform, brassMat, steelMat, new Vector3(0.16f, deckY + 0.022f, 0.20f));

            // Pure-chai starter cart: Serving Tray relocated to ChaiGodown_Storeroom!

            // 4. Three Cup Stack Dispensers neatly lined up on Right Deck edge
            BuildStarterCupStack(t1.transform, CupType.Kulhad,       "Kulhad Stack",    new Vector3(0.58f, deckY, -0.08f));
            BuildStarterCupStack(t1.transform, CupType.CuttingGlass, "Cutting Glasses", new Vector3(0.58f, deckY, -0.24f));
            // Pure-chai starter cart: Paper Cups relocated to ChaiGodown_Storeroom (Cutting Glass + Kulhad kept!)

            // 5. Find Tier 1's Center Frame Bay (Multi-Tier Small Shelf, 6 slots!) and snap Jugs + Dabbe cleanly into it!
            var bay = t1.GetComponentInChildren<ThelaFrameBay>(true);

            var milkJug  = BuildStarterJug(t1.transform, ToolKind.MilkJug,  "Milk Jug",  GamePalette.ChaiMilk,  new Vector3(-0.58f, deckY, -0.22f));
            var waterJug = BuildStarterJug(t1.transform, ToolKind.WaterJug, "Water Jug", GamePalette.ChaiWater, new Vector3(-0.42f, deckY, -0.22f));

            var dPatti   = BuildStarterDabba(t1.transform, patila, IngredientId.ChaiPatti, "Chai Patti",     GamePalette.AgedTeak,  GamePalette.ChaiPattiDark, new Vector3(-0.22f, deckY, -0.24f));
            var dSugar   = BuildStarterDabba(t1.transform, patila, IngredientId.Sugar,     "Sugar",          GamePalette.WallCream, GamePalette.SugarCream,    new Vector3(-0.06f, deckY, -0.24f));
            var dAdrak   = BuildStarterDabba(t1.transform, patila, IngredientId.Adrak,     "Adrak (Ginger)", GamePalette.WallOchre, GamePalette.AdrakTan,      new Vector3( 0.10f, deckY, -0.24f));
            var dElaichi = BuildStarterDabba(t1.transform, patila, IngredientId.Elaichi,   "Elaichi",        GamePalette.MintFresh, GamePalette.ElaichiGreen,  new Vector3( 0.26f, deckY, -0.24f));
            // Gud & Kali Mirch right beside the shelf on deck so all 6 recipes are playable from Minute 1!
            BuildStarterDabba(t1.transform, patila, IngredientId.Gud,       "Gud (Jaggery)", GamePalette.Saffron,   GamePalette.AgedTeak,    new Vector3(-0.62f, deckY, -0.20f));
            BuildStarterDabba(t1.transform, patila, IngredientId.KaliMirch, "Kali Mirch",    GamePalette.SteelDark, GamePalette.PepperDark,  new Vector3(-0.62f, deckY, -0.02f));

            if (bay != null)
            {
                bay.FindSlotByLabel("Lower Left")?.SnapItem(milkJug);
                bay.FindSlotByLabel("Lower Center")?.SnapItem(waterJug);
                bay.FindSlotByLabel("Lower Right")?.SnapItem(dPatti);
                bay.FindSlotByLabel("Upper Left")?.SnapItem(dSugar);
                bay.FindSlotByLabel("Upper Center")?.SnapItem(dAdrak);
                bay.FindSlotByLabel("Upper Right")?.SnapItem(dElaichi);
            }
        }

        private static ChaiPatila BuildStarterStoveAndPatila(Transform parent, Vector3 localPos, Material steelMat, Material brassMat, Material ironMat)
        {
            var stove = new GameObject("Prop_Stove_Gas");
            stove.transform.SetParent(parent, false);
            stove.transform.localPosition = localPos;

            ProceduralMeshFactory.MakePrimitive("StoveBody", PrimitiveType.Cube, steelMat, stove.transform, new Vector3(0, 0.04f, 0), Vector3.zero, new Vector3(0.34f, 0.08f, 0.32f), true);
            ProceduralMeshFactory.MakePrimitive("BurnerRing", PrimitiveType.Cylinder, brassMat, stove.transform, new Vector3(0, 0.086f, 0), Vector3.zero, new Vector3(0.14f, 0.015f, 0.14f));
            ProceduralMeshFactory.MakePrimitive("Grate1", PrimitiveType.Cube, ironMat, stove.transform, new Vector3(0, 0.098f, 0), Vector3.zero, new Vector3(0.25f, 0.014f, 0.018f));
            ProceduralMeshFactory.MakePrimitive("Grate2", PrimitiveType.Cube, ironMat, stove.transform, new Vector3(0, 0.098f, 0), new Vector3(0, 90, 0), new Vector3(0.25f, 0.014f, 0.018f));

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

            // Patila
            var patGo = new GameObject("Prop_ChaiPatila");
            patGo.transform.SetParent(stove.transform, false);
            patGo.transform.localPosition = new Vector3(0, 0.102f, 0);
            var patBody = ProceduralMeshFactory.MakePart("PatilaBody", ProceduralMeshFactory.CreatePatilaMesh(), steelMat, patGo.transform, Vector3.zero, Vector3.zero, Vector3.one);
            var patHdl  = ProceduralMeshFactory.MakePrimitive("PatilaHandle", PrimitiveType.Cylinder, ironMat, patGo.transform, new Vector3(0.20f, 0.12f, 0), new Vector3(0, 0, 82), new Vector3(0.024f, 0.11f, 0.024f));
            if (BlenderAssetIntegrator.TryAttachByKey(patGo, "Patila", Vector3.zero, Vector3.zero, 0.16f, true, false, centerXZ: false) != null)
            {
                patBody.SetActive(false);
                patHdl.SetActive(false);
            }

            var liq = ProceduralMeshFactory.MakePrimitive("ChaiLiquid", PrimitiveType.Cylinder,
                GamePalette.MakeToon("Mat_PatilaLiquid", GamePalette.ChaiWater, 0.1f, 0.28f, 0f),
                patGo.transform, new Vector3(0, 0.05f, 0), Vector3.zero, new Vector3(0.225f, 0.008f, 0.225f));
            liq.SetActive(false);

            var pCol = patGo.AddComponent<BoxCollider>();
            pCol.size = new Vector3(0.28f, 0.18f, 0.28f);
            pCol.center = new Vector3(0, 0.09f, 0);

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
            var em = ps.emission; em.rateOverTime = 8f; em.enabled = false;
            var psr = ps.GetComponent<ParticleSystemRenderer>();
            psr.material = ParticleTextureFactory.GetSteamMaterial();

            var patila = patGo.AddComponent<ChaiPatila>();
            patila.LiquidDisc = liq.transform;
            patila.LiquidRenderer = liq.GetComponent<Renderer>();
            patila.SteamParticles = ps;

            patGo.AddComponent<Rigidbody>().isKinematic = true;
            var patGrab = patGo.AddComponent<GrabbableItem>();
            patGrab.Kind = ToolKind.Patila;
            patGrab.DisplayName = "Chai Patila";
            patGrab.HomeAnchor = stove.transform;
            patGrab.HeldLocalPos = new Vector3(0.06f, -0.24f, 0.52f);
            patGrab.HeldLocalRot = new Vector3(14f, -12f, 0f);
            SystemicItemBridge.EnsurePlaceable(patGo, "patila_chai", ProductCategory.CookwareAndKettle, ItemSizeTier.Medium, 1.4f, new Vector2(0.24f, 0.24f));

            var burnSnap = new GameObject("Snap_BurnerCenter");
            burnSnap.transform.SetParent(stove.transform, false);
            burnSnap.transform.localPosition = new Vector3(0, 0.102f, 0);
            var bs = burnSnap.AddComponent<SnapAnchor>();
            bs.AcceptedKind = ToolKind.Patila;
            bs.Label = "Stove Burner";
            bs.SnapRadius = 0.45f;

            // Rotary Gas Knob
            var knobGo = new GameObject("GasKnob");
            knobGo.transform.SetParent(stove.transform, false);
            knobGo.transform.localPosition = new Vector3(0.10f, 0.042f, -0.17f);
            var knobVis = ProceduralMeshFactory.MakePrimitive("KnobCap", PrimitiveType.Cylinder,
                GamePalette.MakeToon("Mat_GasKnob", GamePalette.Vermilion),
                knobGo.transform, Vector3.zero, new Vector3(90, 0, 0), new Vector3(0.055f, 0.022f, 0.055f));
            var kCol = knobGo.AddComponent<BoxCollider>();
            kCol.size = new Vector3(0.10f, 0.10f, 0.08f);
            var knob = knobGo.AddComponent<GasKnob>();
            knob.Patila = patila;
            knob.KnobMesh = knobVis.transform;
            knob.FlameVisual = flame;
            knob.FlameLight = fLight;
            patila.LinkedGasKnob = knob;

            var modBurner = stove.AddComponent<ModularGasBurner>();
            modBurner.BurnerName = "Starter Gas Burner";
            modBurner.BlueFlameVisual = flame;
            var mountGo = new GameObject("BurnerGrateMount");
            mountGo.transform.SetParent(stove.transform, false);
            mountGo.transform.localPosition = new Vector3(0f, 0.102f, 0f);
            var mountCol = mountGo.AddComponent<BoxCollider>();
            mountCol.size = new Vector3(0.24f, 0.06f, 0.24f);
            var mountSlot = mountGo.AddComponent<BurnerMountSlot>();
            mountSlot.SlotLabel = "Starter Gas Burner";
            mountSlot.LinkedBurner = modBurner;
            mountSlot.MountPoint = mountGo.transform;
            mountSlot.LegacyPatila = patila;
            SystemicItemBridge.EnsurePlaceable(stove, "gas_stove_1burner", ProductCategory.CookwareAndKettle, ItemSizeTier.Medium, 3.8f, new Vector2(0.34f, 0.32f), true, "1-Burner Gas Stove");
            return patila;
        }

        private static PlaceableItem BuildStarterDabba(Transform parent, ChaiPatila patila, IngredientId id, string label, Color tinCol, Color fillCol, Vector3 localPos)
        {
            var go = new GameObject($"Dabba_{id}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            ProceduralMeshFactory.MakePart("Tin", ProceduralMeshFactory.CreateDabbaMesh(0.068f, 0.105f),
                GamePalette.MakeToon($"Mat_Tin_{id}", tinCol, 0.22f, 0.25f, 0.0028f), go.transform, Vector3.zero, Vector3.zero, Vector3.one);
            ProceduralMeshFactory.MakePrimitive("FillMound", PrimitiveType.Sphere,
                GamePalette.MakeToon($"Mat_Fill_{id}", fillCol, 0.15f, 0.05f, 0.001f), go.transform, new Vector3(0, 0.095f, 0), Vector3.zero, new Vector3(0.115f, 0.04f, 0.115f));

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
            if (BlenderAssetIntegrator.TryAttachByKey(go, ingKey, Vector3.zero, Vector3.zero, fitH ? 0.125f : 0.145f, fitH, true) != null)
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

            return SystemicItemBridge.EnsurePlaceable(go, $"dabba_{id.ToString().ToLowerInvariant()}",
                ProductCategory.DabbaAndCup, ItemSizeTier.Small, 0.85f, new Vector2(0.15f, 0.15f), true, label);
        }

        private static PlaceableItem BuildStarterJug(Transform parent, ToolKind kind, string label, Color liquidColor, Vector3 localPos)
        {
            var go = new GameObject($"Prop_{kind}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var jugMeshObj = ProceduralMeshFactory.MakePart("JugMesh", ProceduralMeshFactory.CreateMilkJugMesh(),
                GamePalette.MakeToon($"Mat_{kind}", kind == ToolKind.MilkJug ? GamePalette.Steel : GamePalette.PlasticBlue, 0.26f, 0.35f, 0.0028f),
                go.transform, Vector3.zero, Vector3.zero, Vector3.one);
            var jugHdl = ProceduralMeshFactory.MakePrimitive("Handle", PrimitiveType.Cube, GamePalette.MakeToon($"Mat_{kind}_H", GamePalette.OutlineInk),
                go.transform, new Vector3(-0.085f, 0.11f, 0), Vector3.zero, new Vector3(0.02f, 0.12f, 0.025f));
            if (BlenderAssetIntegrator.TryAttachByKey(go, kind == ToolKind.MilkJug ? "MilkJug" : "WaterJug", Vector3.zero, Vector3.zero, 0.24f, true, false) != null)
            {
                jugMeshObj.SetActive(false);
                jugHdl.SetActive(false);
            }
            var liqTop = ProceduralMeshFactory.MakePrimitive("LiquidTop", PrimitiveType.Cylinder, GamePalette.MakeToon($"Mat_{kind}_L", liquidColor, 0.1f, 0.2f, 0f),
                go.transform, new Vector3(0, 0.18f, 0), Vector3.zero, new Vector3(0.09f, 0.008f, 0.09f));
            var lv = go.AddComponent<LiquidJugVisual>();
            lv.Ingredient = kind == ToolKind.MilkJug ? IngredientId.Milk : IngredientId.Water;
            lv.LiquidTop = liqTop.transform;

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.18f, 0.23f, 0.18f);
            col.center = new Vector3(0, 0.115f, 0);
            go.AddComponent<Rigidbody>().isKinematic = true;

            var grab = go.AddComponent<GrabbableItem>();
            grab.Kind = kind;
            grab.DisplayName = label;
            grab.HomeAnchor = parent;
            grab.HeldLocalPos = new Vector3(0.30f, -0.25f, 0.48f);
            grab.HeldLocalRot = new Vector3(8f, 18f, 0f);

            return SystemicItemBridge.EnsurePlaceable(go, kind == ToolKind.MilkJug ? "milk_jug" : "water_jug",
                ProductCategory.JugAndBottle, ItemSizeTier.Small, 2.4f, new Vector2(0.18f, 0.18f));
        }

        private static void BuildStarterMortar(Transform parent, Material brassMat, Vector3 localPos)
        {
            var go = new GameObject("Prop_MortarPestle");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            ProceduralMeshFactory.MakePrimitive("Base", PrimitiveType.Cylinder, brassMat, go.transform, new Vector3(0, 0.055f, 0), Vector3.zero, new Vector3(0.115f, 0.055f, 0.115f));
            var pestle = ProceduralMeshFactory.MakePrimitive("Pestle", PrimitiveType.Cylinder, brassMat, go.transform, new Vector3(0.014f, 0.118f, 0), new Vector3(0, 0, -24), new Vector3(0.025f, 0.075f, 0.025f));
            var contents = ProceduralMeshFactory.MakePrimitive("Contents", PrimitiveType.Sphere, GamePalette.MakeToon("Mat_MortarFill", GamePalette.AdrakTan), go.transform, new Vector3(0, 0.098f, 0), Vector3.zero, new Vector3(0.058f, 0.03f, 0.058f));
            contents.SetActive(false);

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.15f, 0.18f, 0.15f);
            col.center = new Vector3(0, 0.09f, 0);
            var mp = go.AddComponent<MortarPestle>();
            mp.PestleTransform = pestle.transform;
            mp.ContentsVisual = contents;

            if (BlenderAssetIntegrator.TryAttachByKey(go, "MortarPestle", Vector3.zero, Vector3.zero, 0.16f, true, false) != null)
            {
                go.transform.Find("Base")?.gameObject.SetActive(false);
                pestle.GetComponent<Renderer>().enabled = false;
            }
            SystemicItemBridge.EnsurePlaceable(go, "mortar_pestle", ProductCategory.DabbaAndCup, ItemSizeTier.Small, 1.8f, new Vector2(0.15f, 0.15f), true, "Mortar & Pestle");
        }

        private static void BuildStarterSpoon(Transform parent, Material brassMat, Material steelMat, Vector3 localPos)
        {
            var go = new GameObject("Prop_TeaSpoon");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            ProceduralMeshFactory.MakePrimitive("Handle", PrimitiveType.Cube, brassMat, go.transform, new Vector3(0, 0.01f, -0.05f), Vector3.zero, new Vector3(0.016f, 0.008f, 0.14f));
            ProceduralMeshFactory.MakePrimitive("Bowl", PrimitiveType.Sphere, steelMat, go.transform, new Vector3(0, 0.01f, 0.035f), Vector3.zero, new Vector3(0.038f, 0.014f, 0.055f));
            var scoop = ProceduralMeshFactory.MakePrimitive("ScoopVisual", PrimitiveType.Sphere, GamePalette.MakeToon("Mat_Scoop", GamePalette.ChaiPattiDark), go.transform, new Vector3(0, 0.022f, 0.035f), Vector3.zero, new Vector3(0.032f, 0.020f, 0.042f));
            scoop.SetActive(false);

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.09f, 0.06f, 0.22f);
            col.center = new Vector3(0, 0.025f, 0);
            go.AddComponent<Rigidbody>().isKinematic = true;

            var g = go.AddComponent<GrabbableItem>();
            g.Kind = ToolKind.Spoon;
            g.DisplayName = "Tea Spoon";
            g.ScoopVisual = scoop;
            g.HomeAnchor = parent;
            g.HeldLocalPos = new Vector3(0.24f, -0.20f, 0.44f);
            g.HeldLocalRot = new Vector3(12f, -18f, 0f);
            BlenderAssetIntegrator.TryAttachByKey(go, "TeaSpoon", Vector3.zero, Vector3.zero, 0.19f, false, false);
            SystemicItemBridge.EnsurePlaceable(go, "tea_spoon", ProductCategory.General, ItemSizeTier.Tiny, 0.15f, new Vector2(0.08f, 0.18f));
        }

        private static void BuildStarterTray(Transform parent, Material brassMat, Material woodMat, Vector3 localPos)
        {
            var go = new GameObject("Prop_ServingTray");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            ProceduralMeshFactory.MakePrimitive("TrayDeck", PrimitiveType.Cube, woodMat, go.transform, new Vector3(0, 0.014f, 0), Vector3.zero, new Vector3(0.36f, 0.024f, 0.26f));
            ProceduralMeshFactory.MakePrimitive("RimF", PrimitiveType.Cube, brassMat, go.transform, new Vector3(0, 0.024f, 0.125f), Vector3.zero, new Vector3(0.37f, 0.024f, 0.016f));
            ProceduralMeshFactory.MakePrimitive("RimB", PrimitiveType.Cube, brassMat, go.transform, new Vector3(0, 0.024f, -0.125f), Vector3.zero, new Vector3(0.37f, 0.024f, 0.016f));

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.38f, 0.06f, 0.28f);
            col.center = new Vector3(0, 0.03f, 0);
            go.AddComponent<Rigidbody>().isKinematic = true;

            var tray = go.AddComponent<ServingTray>();
            tray.Kind = ToolKind.Tray;
            tray.DisplayName = "Serving Tray";
            tray.HomeAnchor = parent;
            tray.HeldLocalPos = new Vector3(0.0f, -0.26f, 0.56f);
            tray.HeldLocalRot = new Vector3(8f, 0f, 0f);
            BlenderAssetIntegrator.TryAttachByKey(go, "ServingTray", Vector3.zero, Vector3.zero, 0.36f, false, true);
            SystemicItemBridge.EnsurePlaceable(go, "serving_tray", ProductCategory.General, ItemSizeTier.Medium, 0.7f, new Vector2(0.36f, 0.26f));
        }

        private static void BuildStarterCupStack(Transform parent, CupType type, string label, Vector3 localPos)
        {
            var go = new GameObject($"CupDispenser_{type}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.12f, 0.22f, 0.12f);
            col.center = new Vector3(0, 0.11f, 0);
            var disp = go.AddComponent<CupStackDispenser>();
            disp.Type = type;
            disp.DisplayName = label;
            SystemicItemBridge.EnsurePlaceable(go, $"cupstack_{type.ToString().ToLowerInvariant()}",
                ProductCategory.DabbaAndCup, ItemSizeTier.Small, 0.6f, new Vector2(0.14f, 0.14f), true, label);
        }

        private static void DestroyIfExists(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) Undo.DestroyObjectImmediate(go);
        }
    }
}
#endif
