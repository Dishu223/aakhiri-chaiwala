#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Gameplay;
using ChaiThela.Systemic;

namespace ChaiThela.EditorTools
{
    /// <summary>
    /// 1-Click Pro 3D Cart Fleet Spawner:
    /// Spawns all 4 distinct Indian Thela types side-by-side (or individually!) with working
    /// Frame Bays, Workshop Orbit Mode ([B]), Atomic Save ([F5]/[F9]), and magnetic shelf-slot snapping!
    /// </summary>
    public static class SystemicCartFleetTool
    {
        private const string FleetRoot   = "Assets/_Game/Art/Models/ThelaFleet/";
        private const string ModularRoot = "Assets/_Game/Art/Models/ModularThela/";

        [MenuItem("Chai Thela/Cart Fleet/Spawn ALL 4 Pro 3D Carts (Showroom Lineup)")]
        public static void SpawnAllFourShowroom()
        {
            AssetDatabase.Refresh();
            var existing = GameObject.Find("AakhiriChai_4Cart_Showroom");
            if (existing != null) Undo.DestroyObjectImmediate(existing);

            Vector3 origin = Vector3.zero;
            Vector3 right = Vector3.right;
            var player = Object.FindAnyObjectByType<PlayerController>();
            if (player != null)
            {
                origin = player.transform.position + player.transform.forward * 4.5f;
                origin.y = player.transform.position.y;
                right = player.transform.right;
            }

            var root = new GameObject("AakhiriChai_4Cart_Showroom");
            Undo.RegisterCreatedObjectUndo(root, "Spawn 4-Cart Showroom");
            if (Object.FindAnyObjectByType<SystemicSaveManager>() == null)
                root.AddComponent<SystemicSaveManager>();

            SpawnTier1Crate(root.transform,       origin - right * 4.2f);
            SpawnTier2Workhorse(root.transform,   origin - right * 1.2f);
            SpawnTier3Flagship(root.transform,    origin + right * 2.4f);
            SpawnTier4CycleExpress(root.transform,origin + right * 6.0f);

            Selection.activeGameObject = root;
            Debug.Log("[Cart Fleet] Spawned all 4 Pro 3D Carts! Walk up to ANY cart -> press [B] for Workshop Mode, or pick up cases/dabbe and watch them magnetically snap into empty shelf slots!");
        }

        [MenuItem("Chai Thela/Cart Fleet/Spawn Tier 1 - Wooden Crate Cart")]
        public static void MenuT1() { AssetDatabase.Refresh(); SpawnTier1Crate(null, GetSpawnPos()); }

        [MenuItem("Chai Thela/Cart Fleet/Spawn Tier 3 - Royal Brass Flagship (3 Bays)")]
        public static void MenuT3() { AssetDatabase.Refresh(); SpawnTier3Flagship(null, GetSpawnPos()); }

        [MenuItem("Chai Thela/Cart Fleet/Spawn Tier 4 - Cycle-Rickshaw Maggi Express")]
        public static void MenuT4() { AssetDatabase.Refresh(); SpawnTier4CycleExpress(null, GetSpawnPos()); }

        private static Vector3 GetSpawnPos()
        {
            var p = Object.FindAnyObjectByType<PlayerController>();
            if (p == null) return new Vector3(0f, 0f, 3.6f);
            Vector3 pos = p.transform.position + p.transform.forward * 3.8f;
            pos.y = p.transform.position.y;
            return pos;
        }

        public static GameObject SpawnTier1Crate(Transform parent, Vector3 pos)
        {
            var root = CreateCartBase("Thela_Tier1_WoodenCrate", parent, pos, 65f, ThelaChassisTier.WoodenCrate, out var load, out var ws, out var vis);

            var body = SpawnObj(FleetRoot + "Thela_T1_WoodenCrate.obj", "CrateChassis_3D", vis);
            PaintGroups(body, new Dictionary<string, Material>
            {
                { "Crate_Core",   GamePalette.MakeToon("T1Core", GamePalette.DarkWood) },
                { "Crate_Planks", GamePalette.MakeToon("T1Planks", GamePalette.AgedTeak) },
                { "Crate_Posts",  GamePalette.MakeToon("T1Posts", GamePalette.DarkWood) },
                { "Crate_Deck",   GamePalette.MakeToon("T1Deck", GamePalette.AgedTeak) },
                { "Axle_Iron",    GamePalette.MakeToon("T1Axle", GamePalette.SteelDark) },
                { "Handle_Wood",  GamePalette.MakeToon("T1Handle", GamePalette.AgedTeak) }
            }, ws.ChassisRenderers, "Crate_Planks", "Crate_Core");

            var canopy = SpawnObj(FleetRoot + "Thela_T1_BambooCanopy.obj", "BambooCanopy_3D", vis);
            PaintGroups(canopy, new Dictionary<string, Material>
            {
                { "Bamboo_Poles", GamePalette.MakeToon("T1Bamboo", GamePalette.RopeTan) },
                { "Tarp_Cloth",   GamePalette.MakeToon("T1Tarp", GamePalette.PlasticBlue) },
                { "Tarp_Flap",    GamePalette.MakeToon("T1TarpFlap", GamePalette.PlasticBlue) }
            }, ws.ClothRenderers, "Tarp_Cloth", "Tarp_Flap");

            AddDeck(vis, new Vector3(0f, 0.90f, 0f), new Vector3(1.52f, 0.04f, 0.84f), "Crate Open Deck");

            Vector3[] wOff = { new(-0.56f, 0.22f, -0.44f), new(0.56f, 0.22f, -0.44f), new(-0.56f, 0.22f, 0.44f), new(0.56f, 0.22f, 0.44f) };
            for (int i = 0; i < wOff.Length; i++)
            {
                var w = SpawnObj(FleetRoot + "Wheel_T1_WoodenSpoked.obj", $"WoodWheel_{i+1}", root.transform, wOff[i]);
                PaintGroups(w, new Dictionary<string, Material>
                {
                    { "Rim_Wood",    GamePalette.MakeToon("W1Rim", GamePalette.DarkWood) },
                    { "Hub_Iron",    GamePalette.MakeToon("W1Hub", GamePalette.SteelDark) },
                    { "Spokes_Wood", GamePalette.MakeToon("W1Spoke", GamePalette.AgedTeak) }
                });
                ws.WheelTransforms.Add(w.transform);
            }

            // 1 Center Frame Bay!
            var bay = BuildBay(vis, "t1_bay_center", "Center Frame Bay", new Vector3(0f, 0.90f, -0.20f), FrameBayMode.MultiTierSmallShelf);
            ws.FrameBays.Add(bay);
            ws.ApplyVisuals();
            load.RecalculateLoad();
            return root;
        }

        public static GameObject SpawnTier2Workhorse(Transform parent, Vector3 pos)
        {
            var root = CreateCartBase("Thela_Tier2_SteelWorkhorse", parent, pos, 105f, ThelaChassisTier.SteelWorkhorse, out var load, out var ws, out var vis);

            var body = SpawnObj(ModularRoot + "ModularThela_Chassis.obj", "WorkhorseChassis_3D", vis);
            PaintGroups(body, new Dictionary<string, Material>
            {
                { "Cabinet_Core",  GamePalette.MakeToon("T2Core", GamePalette.DarkWood) },
                { "Wood_Slats",    GamePalette.MakeToon("T2Slats", GamePalette.AgedTeak) },
                { "Wood_Frame",    GamePalette.MakeToon("T2Frame", GamePalette.AgedTeak) },
                { "Brass_Trim",    GamePalette.MakeToon("T2Brass", GamePalette.Brass, 0.28f, 0.35f) },
                { "Counter_Steel", GamePalette.MakeToon("T2Steel", GamePalette.Steel, 0.25f, 0.35f) },
                { "Counter_Lip",   GamePalette.MakeToon("T2Lip", GamePalette.Steel) },
                { "Axle_Iron",     GamePalette.MakeToon("T2Axle", GamePalette.SteelDark) },
                { "Handle_Steel",  GamePalette.MakeToon("T2Handle", GamePalette.Steel) },
                { "Handle_Grip",   GamePalette.MakeToon("T2Grip", GamePalette.HairDark) }
            }, ws.ChassisRenderers, "Wood_Slats", "Wood_Frame");

            var canopy = SpawnObj(ModularRoot + "ModularThela_FrameAndAwning.obj", "WorkhorseAwning_3D", vis);
            PaintGroups(canopy, new Dictionary<string, Material>
            {
                { "Posts_Steel",     GamePalette.MakeToon("T2Post", GamePalette.SteelDark) },
                { "Awning_Roof",     GamePalette.MakeToon("T2Roof", GamePalette.Saffron) },
                { "Awning_Ridge",    GamePalette.MakeToon("T2Ridge", GamePalette.Brass) },
                { "Awning_Valance",  GamePalette.MakeToon("T2Val", GamePalette.Marigold) },
                { "Signboard_Frame", GamePalette.MakeToon("T2Sign", GamePalette.Brass) }
            }, ws.ClothRenderers, "Awning_Roof", "Awning_Valance");

            AddDeck(vis, new Vector3(0f, 0.955f, 0f), new Vector3(2.08f, 0.04f, 0.94f), "Workhorse Open Deck");

            Vector3[] wOff = { new(-0.82f, 0.255f, -0.47f), new(0.82f, 0.255f, -0.47f), new(-0.82f, 0.255f, 0.47f), new(0.82f, 0.255f, 0.47f) };
            for (int i = 0; i < wOff.Length; i++)
            {
                var w = SpawnObj(ModularRoot + "ModularThela_SpokedWheel.obj", $"SpokedWheel_{i+1}", root.transform, wOff[i]);
                PaintGroups(w, new Dictionary<string, Material>
                {
                    { "Tire_Rubber", GamePalette.MakeToon("W2Tire", GamePalette.HairDark) },
                    { "Rim_Steel",   GamePalette.MakeToon("W2Rim", GamePalette.Steel) },
                    { "Hub_Brass",   GamePalette.MakeToon("W2Hub", GamePalette.Brass) },
                    { "Spokes_Wood", GamePalette.MakeToon("W2Spoke", GamePalette.AgedTeak) }
                });
                ws.WheelTransforms.Add(w.transform);
            }

            var bL = BuildBay(vis, "t2_bay_l", "Left Frame Bay",  new Vector3(-0.50f, 0.96f, -0.23f), FrameBayMode.SingleBigShelf);
            var bR = BuildBay(vis, "t2_bay_r", "Right Frame Bay", new Vector3( 0.50f, 0.96f, -0.23f), FrameBayMode.MultiTierSmallShelf);
            ws.FrameBays.Add(bL); ws.FrameBays.Add(bR);

            // Populate with interactive glass case + dabbe so user can immediately test grabbing & magnetic snap-back!
            var samosaCase = SpawnProp(ModularRoot + "Prop_GlassSamosaCase.obj", "Glass_Samosa_Case", "case_samosa", ItemSizeTier.Large, 6.5f,
                new Dictionary<string, Material>
                {
                    { "Base_Brass",  GamePalette.MakeToon("CaseB", GamePalette.Brass) },
                    { "Top_Brass",   GamePalette.MakeToon("CaseB", GamePalette.Brass) },
                    { "Frame_Brass", GamePalette.MakeToon("CaseB", GamePalette.Brass) },
                    { "Mid_Tray",    GamePalette.MakeToon("CaseT", GamePalette.Steel) },
                    { "Glass_Shell", GamePalette.MakeLitTransparent("CaseG", new Color(0.84f, 0.95f, 1f, 0.34f)) }
                });
            bL.FindSlotByLabel("Big Shelf Center")?.SnapItem(samosaCase);

            var jug = SpawnProp(ModularRoot + "Prop_SteelMilkJug.obj", "Steel_Milk_Jug", "jug_milk", ItemSizeTier.Small, 2.8f,
                new Dictionary<string, Material> { { "Jug_Steel", GamePalette.MakeToon("JugS", GamePalette.Steel) }, { "Jug_Handle", GamePalette.MakeToon("JugH", GamePalette.SteelDark) } });
            var dabba = SpawnProp(ModularRoot + "Prop_SpiceDabba.obj", "Masala_Dabba", "dabba_tea", ItemSizeTier.Small, 1.4f,
                new Dictionary<string, Material> { { "Dabba_Body", GamePalette.MakeToon("DabT", GamePalette.RoyalTeal) }, { "Dabba_Knob", GamePalette.MakeToon("DabK", GamePalette.Brass) } });
            bR.FindSlotByLabel("Upper Left")?.SnapItem(jug);
            bR.FindSlotByLabel("Upper Right")?.SnapItem(dabba);

            ws.ApplyVisuals();
            load.RecalculateLoad();
            return root;
        }

        public static GameObject SpawnTier3Flagship(Transform parent, Vector3 pos)
        {
            var root = CreateCartBase("Thela_Tier3_RoyalBrassFlagship", parent, pos, 155f, ThelaChassisTier.BrassFlagship, out var load, out var ws, out var vis);

            var body = SpawnObj(FleetRoot + "Thela_T3_BrassFlagship.obj", "FlagshipChassis_3D", vis);
            PaintGroups(body, new Dictionary<string, Material>
            {
                { "Cabinet_Body",  GamePalette.MakeToon("T3Body", GamePalette.DarkWood) },
                { "Cabinet_Door",  GamePalette.MakeToon("T3Door", GamePalette.AgedTeak) },
                { "Door_Handle",   GamePalette.MakeToon("T3Hdl", GamePalette.Brass, 0.3f, 0.45f) },
                { "Brass_Columns", GamePalette.MakeToon("T3Brass", GamePalette.Brass, 0.3f, 0.45f) },
                { "Counter_Steel", GamePalette.MakeToon("T3Steel", GamePalette.Steel, 0.25f, 0.4f) },
                { "Axle_Heavy",    GamePalette.MakeToon("T3Axle", GamePalette.SteelDark) },
                { "Handle_Brass",  GamePalette.MakeToon("T3HdlB", GamePalette.Brass) },
                { "Handle_Grip",   GamePalette.MakeToon("T3Grip", GamePalette.HairDark) }
            }, ws.ChassisRenderers, "Cabinet_Body");

            var canopy = SpawnObj(FleetRoot + "Thela_T3_RoyalCanopy.obj", "RoyalCanopy_3D", vis);
            PaintGroups(canopy, new Dictionary<string, Material>
            {
                { "Pillars_Brass",  GamePalette.MakeToon("T3Pil", GamePalette.Brass, 0.3f, 0.4f) },
                { "Canopy_Cloth",   GamePalette.MakeToon("T3Cloth", GamePalette.Vermilion) },
                { "Canopy_Crown",   GamePalette.MakeToon("T3Crown", GamePalette.Brass) },
                { "Canopy_Valance", GamePalette.MakeToon("T3Val", GamePalette.Marigold) },
                { "Signboard_Royal",GamePalette.MakeToon("T3Sign", GamePalette.UiEspresso) }
            }, ws.ClothRenderers, "Canopy_Cloth", "Canopy_Valance");

            AddDeck(vis, new Vector3(0f, 0.985f, 0f), new Vector3(2.70f, 0.04f, 1.06f), "Flagship Open Deck");

            Vector3[] wOff = { new(-1.05f, 0.28f, -0.55f), new(1.05f, 0.28f, -0.55f), new(-1.05f, 0.28f, 0.55f), new(1.05f, 0.28f, 0.55f) };
            for (int i = 0; i < wOff.Length; i++)
            {
                var w = SpawnObj(FleetRoot + "Wheel_T3_AutoPneumatic.obj", $"AutoWheel_{i+1}", root.transform, wOff[i]);
                PaintGroups(w, new Dictionary<string, Material>
                {
                    { "Tire_Chunky", GamePalette.MakeToon("W3Tire", GamePalette.HairDark) },
                    { "Rim_Dish",    GamePalette.MakeToon("W3Rim", GamePalette.Steel) },
                    { "Hub_Brass",   GamePalette.MakeToon("W3Hub", GamePalette.Brass) }
                });
                ws.WheelTransforms.Add(w.transform);
            }

            // 3 Full Frame Bays (Left, Center, Right)!
            ws.FrameBays.Add(BuildBay(vis, "t3_bay_l", "Left Frame Bay",   new Vector3(-0.88f, 0.985f, -0.28f), FrameBayMode.SingleBigShelf));
            ws.FrameBays.Add(BuildBay(vis, "t3_bay_c", "Center Frame Bay", new Vector3( 0.00f, 0.985f, -0.28f), FrameBayMode.MultiTierSmallShelf));
            ws.FrameBays.Add(BuildBay(vis, "t3_bay_r", "Right Frame Bay",  new Vector3( 0.88f, 0.985f, -0.28f), FrameBayMode.SingleBigShelf));

            load.InstalledWheels = WheelTier.HeavyAuto;
            ws.ApplyVisuals();
            load.RecalculateLoad();
            return root;
        }

        public static GameObject SpawnTier4CycleExpress(Transform parent, Vector3 pos)
        {
            var root = CreateCartBase("Thela_Tier4_CycleMaggiExpress", parent, pos, 125f, ThelaChassisTier.SteelWorkhorse, out var load, out var ws, out var vis);

            var body = SpawnObj(FleetRoot + "Thela_T4_CycleCart.obj", "CycleCart_3D", vis);
            PaintGroups(body, new Dictionary<string, Material>
            {
                { "Cargo_Teal",    GamePalette.MakeToon("T4Teal", GamePalette.RoyalTeal) },
                { "Cargo_Trim",    GamePalette.MakeToon("T4Trim", GamePalette.Marigold) },
                { "Counter_Steel", GamePalette.MakeToon("T4Steel", GamePalette.Steel, 0.25f, 0.35f) },
                { "Axle_Iron",     GamePalette.MakeToon("T4Axle", GamePalette.SteelDark) },
                { "Bike_Frame",    GamePalette.MakeToon("T4Bike", GamePalette.Vermilion) },
                { "Bike_Saddle",   GamePalette.MakeToon("T4Sad", GamePalette.HairDark) },
                { "Handle_Chrome", GamePalette.MakeToon("T4Chr", GamePalette.Steel, 0.3f, 0.45f) }
            }, ws.ChassisRenderers, "Cargo_Teal");

            var canopy = SpawnObj(FleetRoot + "Thela_T4_TinRoof.obj", "TinRoof_3D", vis);
            PaintGroups(canopy, new Dictionary<string, Material>
            {
                { "Posts_Steel", GamePalette.MakeToon("T4Post", GamePalette.SteelDark) },
                { "Tin_Roof",    GamePalette.MakeToon("T4Tin", GamePalette.Steel) },
                { "Sign_Maggi",  GamePalette.MakeToon("T4Sign", GamePalette.Marigold) }
            }, ws.ClothRenderers, "Sign_Maggi");

            AddDeck(vis, new Vector3(0.35f, 0.95f, 0f), new Vector3(1.82f, 0.04f, 0.94f), "Cycle Cart Open Deck");

            // 3 Cycle Wheels (2 Rear + 1 Front!)
            Vector3[] wOff = { new(0.35f, 0.26f, -0.52f), new(0.35f, 0.26f, 0.52f), new(-1.36f, 0.26f, 0.0f) };
            for (int i = 0; i < wOff.Length; i++)
            {
                var w = SpawnObj(ModularRoot + "ModularThela_SpokedWheel.obj", $"CycleWheel_{i+1}", root.transform, wOff[i]);
                PaintGroups(w, new Dictionary<string, Material>
                {
                    { "Tire_Rubber", GamePalette.MakeToon("W4Tire", GamePalette.HairDark) },
                    { "Rim_Steel",   GamePalette.MakeToon("W4Rim", GamePalette.Steel) },
                    { "Hub_Brass",   GamePalette.MakeToon("W4Hub", GamePalette.Brass) },
                    { "Spokes_Wood", GamePalette.MakeToon("W4Spoke", GamePalette.Steel) }
                });
                ws.WheelTransforms.Add(w.transform);
            }

            ws.FrameBays.Add(BuildBay(vis, "t4_bay_l", "Rear Left Bay",  new Vector3(-0.08f, 0.95f, -0.25f), FrameBayMode.MultiTierSmallShelf));
            ws.FrameBays.Add(BuildBay(vis, "t4_bay_r", "Rear Right Bay", new Vector3( 0.78f, 0.95f, -0.25f), FrameBayMode.SingleBigShelf));

            load.InstalledWheels = WheelTier.RubberCycle;
            ws.ApplyVisuals();
            load.RecalculateLoad();
            return root;
        }

        private static GameObject CreateCartBase(string name, Transform parent, Vector3 pos, float maxKg, ThelaChassisTier tier,
            out ThelaLoadAndWobbleController load, out ThelaWorkshopController ws, out Transform visRoot)
        {
            var root = new GameObject(name);
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.position = pos;

            load = root.AddComponent<ThelaLoadAndWobbleController>();
            load.BaseChassisMaxWeightKg = maxKg;

            ws = root.AddComponent<ThelaWorkshopController>();
            ws.LoadController = load;
            ws.ChassisTier = tier;

            var vis = new GameObject("ChassisVisualRoot");
            vis.transform.SetParent(root.transform, false);
            load.ChassisVisualRoot = vis.transform;
            visRoot = vis.transform;
            return root;
        }

        private static void AddDeck(Transform parent, Vector3 localPos, Vector3 size, string label)
        {
            var go = new GameObject("OpenDeckSurface");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var col = go.AddComponent<BoxCollider>();
            col.size = size;
            col.center = new Vector3(0f, -size.y * 0.5f, 0f);
            var fs = go.AddComponent<FreePlaceSurface>();
            fs.SurfaceName = label;
            fs.SurfaceTopLocalY = 0f;
        }

        private static ThelaFrameBay BuildBay(Transform parent, string bayId, string displayName, Vector3 localPos, FrameBayMode mode)
        {
            var bayGo = new GameObject($"FrameBay_{bayId}");
            bayGo.transform.SetParent(parent, false);
            bayGo.transform.localPosition = localPos;
            var bay = bayGo.AddComponent<ThelaFrameBay>();
            bay.BayId = bayId;
            bay.BayDisplayName = displayName;

            var bigGo = SpawnObj(ModularRoot + "ModularThela_BigShelf.obj", "SingleBigShelf", bayGo.transform);
            PaintGroups(bigGo, new Dictionary<string, Material>
            {
                { "Shelf_Wood",    GamePalette.MakeToon("BSWood", GamePalette.AgedTeak) },
                { "Shelf_Lip",     GamePalette.MakeToon("BSLip", GamePalette.Brass) },
                { "Bracket_Steel", GamePalette.MakeToon("BSBrk", GamePalette.SteelDark) }
            });
            var bigShelf = bigGo.AddComponent<AttachableShelf>();
            bigShelf.ShelfId = $"{bayId}_big";
            bigShelf.DisplayName = "Single Big Shelf";
            // Dual-layout Single Big Shelf: EITHER 1 Exclusive DisplayCase OR up to 3 Jugs/Kettles/Dabbe side-by-side!
            bigShelf.Slots = new[]
            {
                CreateSlot(bigGo.transform, "Big Shelf Center", new Vector3( 0.00f, 0.28f, 0f), ItemSizeTier.Large,  exclusiveCase: true),
                CreateSlot(bigGo.transform, "Big Left",         new Vector3(-0.28f, 0.28f, 0f), ItemSizeTier.Medium, exclusiveCase: false),
                CreateSlot(bigGo.transform, "Big Mid",          new Vector3( 0.00f, 0.28f, 0f), ItemSizeTier.Medium, exclusiveCase: false),
                CreateSlot(bigGo.transform, "Big Right",        new Vector3( 0.28f, 0.28f, 0f), ItemSizeTier.Medium, exclusiveCase: false)
            };

            var multiGo = SpawnObj(ModularRoot + "ModularThela_MultiTierShelf.obj", "MultiTierSmallShelf", bayGo.transform);
            PaintGroups(multiGo, new Dictionary<string, Material>
            {
                { "Tier_Steel", GamePalette.MakeToon("MTSteel", GamePalette.Steel) },
                { "Rail_Brass", GamePalette.MakeToon("MTRail", GamePalette.Brass) },
                { "Side_Steel", GamePalette.MakeToon("MTSide", GamePalette.SteelDark) }
            });
            var multiShelf = multiGo.AddComponent<AttachableShelf>();
            multiShelf.ShelfId = $"{bayId}_multi";
            multiShelf.DisplayName = "Multi-Tier Small Shelf";
            // 6 neatly arranged slots (3 Lower + 3 Upper) for Jugs & Dabbe (rejects DisplayCases!)
            multiShelf.Slots = new[]
            {
                CreateSlot(multiGo.transform, "Lower Left",   new Vector3(-0.27f, 0.235f, 0f), ItemSizeTier.Small, exclusiveCase: false),
                CreateSlot(multiGo.transform, "Lower Center", new Vector3( 0.00f, 0.235f, 0f), ItemSizeTier.Small, exclusiveCase: false),
                CreateSlot(multiGo.transform, "Lower Right",  new Vector3( 0.27f, 0.235f, 0f), ItemSizeTier.Small, exclusiveCase: false),
                CreateSlot(multiGo.transform, "Upper Left",   new Vector3(-0.27f, 0.595f, 0f), ItemSizeTier.Small, exclusiveCase: false),
                CreateSlot(multiGo.transform, "Upper Center", new Vector3( 0.00f, 0.595f, 0f), ItemSizeTier.Small, exclusiveCase: false),
                CreateSlot(multiGo.transform, "Upper Right",  new Vector3( 0.27f, 0.595f, 0f), ItemSizeTier.Small, exclusiveCase: false)
            };

            bay.SingleBigShelfRoot = bigShelf;
            bay.MultiTierSmallShelfRoot = multiShelf;
            bay.ForceSetMode(mode);
            return bay;
        }

        private static SnapShelfSlot CreateSlot(Transform parent, string label, Vector3 localPos, ItemSizeTier maxSize, bool exclusiveCase = false)
        {
            var go = new GameObject($"Slot_{label}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var slot = go.AddComponent<SnapShelfSlot>();
            slot.SlotLabel = label;
            slot.MaxAllowedSize = maxSize;
            slot.ExclusiveForDisplayCase = exclusiveCase;
            slot.AllowDisplayCase = exclusiveCase;
            return slot;
        }

        private static PlaceableItem SpawnProp(string assetPath, string name, string itemId, ItemSizeTier size, float weightKg, Dictionary<string, Material> mats)
        {
            var go = SpawnObj(assetPath, name, null);
            PaintGroups(go, mats);
            var bounds = new Bounds(go.transform.position, Vector3.zero);
            var rends = go.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < rends.Length; i++) bounds.Encapsulate(rends[i].bounds);
            var col = go.AddComponent<BoxCollider>();
            col.center = go.transform.InverseTransformPoint(bounds.center);
            col.size = bounds.size;

            var grab = go.AddComponent<GrabbableItem>();
            grab.DisplayName = name.Replace("_", " ");
            var place = go.AddComponent<PlaceableItem>();
            place.ItemId = itemId;
            place.SizeTier = size;
            place.Category = size == ItemSizeTier.Large ? ProductCategory.DisplayCase
                           : itemId.Contains("jug") ? ProductCategory.JugAndBottle
                           : itemId.Contains("patila") ? ProductCategory.CookwareAndKettle
                           : ProductCategory.DabbaAndCup;
            place.EmptyWeightKg = weightKg;
            place.CaptureVisualBase();
            return place;
        }

        private static GameObject SpawnObj(string assetPath, string name, Transform parent, Vector3? localPos = null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            GameObject go = prefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(prefab) : new GameObject(name);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos ?? Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            return go;
        }

        private static void PaintGroups(GameObject root, Dictionary<string, Material> map, List<Renderer> collect = null, params string[] keys)
        {
            if (root == null) return;
            var rends = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                foreach (var kv in map)
                {
                    if (r.gameObject.name.Contains(kv.Key))
                    {
                        r.sharedMaterial = kv.Value;
                        if (collect != null && keys != null)
                        {
                            for (int k = 0; k < keys.Length; k++)
                                if (kv.Key == keys[k]) collect.Add(r);
                        }
                        break;
                    }
                }
            }
        }
    }
}
#endif
