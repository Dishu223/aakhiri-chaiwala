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
    /// Pro 3D Sprint 2 Editor Tools:
    /// 1) Spawn Pro 3D Modular Thela (uses real multi-part OBJ meshes: 12-spoke wheels, slatted teakwood body,
    ///    scalloped awning + warm fairy lights, brass-framed samosa case, lathe-turned patila, milk jug & dabbe!)
    /// 2) Upgrade Existing Scene Thela (attaches Workshop Mode & 2 live Frame Bays directly onto your scene's Thela!)
    /// </summary>
    public static class SystemicSprint2TestTool
    {
        private const string ModelRoot = "Assets/_Game/Art/Models/ModularThela/";

        [MenuItem("Chai Thela/Sprint 2: Spawn Pro 3D Modular Thela")]
        public static void SpawnSprint2Demo()
        {
            AssetDatabase.Refresh();

            var existing = GameObject.Find("Sprint2_ModularThela_Demo");
            if (existing != null) Undo.DestroyObjectImmediate(existing);

            Vector3 spawnPos = new Vector3(0f, 0f, 3.2f);
            var player = Object.FindAnyObjectByType<PlayerController>();
            if (player != null)
            {
                spawnPos = player.transform.position + player.transform.forward * 3.6f;
                spawnPos.y = player.transform.position.y;
            }

            var root = new GameObject("Sprint2_ModularThela_Demo");
            Undo.RegisterCreatedObjectUndo(root, "Spawn Pro 3D Modular Thela");
            root.transform.position = spawnPos;

            if (Object.FindAnyObjectByType<SystemicSaveManager>() == null)
                root.AddComponent<SystemicSaveManager>();

            var loadCtrl = root.AddComponent<ThelaLoadAndWobbleController>();
            loadCtrl.BaseChassisMaxWeightKg = 65f;

            var workshop = root.AddComponent<ThelaWorkshopController>();
            workshop.LoadController = loadCtrl;

            var chassisRoot = new GameObject("ChassisVisualRoot");
            chassisRoot.transform.SetParent(root.transform, false);
            loadCtrl.ChassisVisualRoot = chassisRoot.transform;

            // 1. Pro 3D Slatted Teakwood & Steel Chassis
            var chassisObj = SpawnModel("ModularThela_Chassis.obj", "ThelaChassis_3D", chassisRoot.transform, Vector3.zero);
            ApplyGroupMaterials(chassisObj, new Dictionary<string, Material>
            {
                { "Cabinet_Core",  GamePalette.MakeToon("ThelaCore", GamePalette.DarkWood) },
                { "Wood_Slats",    GamePalette.MakeToon("ThelaSlats", GamePalette.AgedTeak) },
                { "Wood_Frame",    GamePalette.MakeToon("ThelaFrame", GamePalette.AgedTeak) },
                { "Brass_Trim",    GamePalette.MakeToon("ThelaBrass", GamePalette.Brass, 0.28f, 0.35f) },
                { "Counter_Steel", GamePalette.MakeToon("ThelaCounter", GamePalette.Steel, 0.25f, 0.35f) },
                { "Counter_Lip",   GamePalette.MakeToon("ThelaLip", GamePalette.Steel, 0.25f, 0.35f) },
                { "Axle_Iron",     GamePalette.MakeToon("ThelaAxle", GamePalette.SteelDark) },
                { "Handle_Steel",  GamePalette.MakeToon("ThelaHandle", GamePalette.Steel) },
                { "Handle_Grip",   GamePalette.MakeToon("ThelaGrip", GamePalette.HairDark) }
            }, workshop.ChassisRenderers, "Wood_Slats", "Wood_Frame", "Cabinet_Core");

            // Open Deck FreePlaceSurface collider aligned flush with steel counter top (y = 0.955)
            var deckGo = new GameObject("OpenDeckSurface");
            deckGo.transform.SetParent(chassisRoot.transform, false);
            deckGo.transform.localPosition = new Vector3(0f, 0.955f, 0f);
            var deckCol = deckGo.AddComponent<BoxCollider>();
            deckCol.size = new Vector3(2.08f, 0.04f, 0.94f);
            deckCol.center = new Vector3(0f, -0.02f, 0f);
            var freeSurface = deckGo.AddComponent<FreePlaceSurface>();
            freeSurface.SurfaceName = "Modular Thela Open Deck";
            freeSurface.SurfaceTopLocalY = 0f;

            // 2. Pro 3D Upper Frame + Scalloped Awning + Warm Fairy Bulbs
            var awningObj = SpawnModel("ModularThela_FrameAndAwning.obj", "ThelaAwning_3D", chassisRoot.transform, Vector3.zero);
            ApplyGroupMaterials(awningObj, new Dictionary<string, Material>
            {
                { "Posts_Steel",     GamePalette.MakeToon("PostsSteel", GamePalette.SteelDark) },
                { "Awning_Roof",     GamePalette.MakeToon("AwningRoof", GamePalette.Saffron) },
                { "Awning_Ridge",    GamePalette.MakeToon("AwningRidge", GamePalette.Brass) },
                { "Awning_Valance",  GamePalette.MakeToon("AwningValance", GamePalette.Marigold) },
                { "Signboard_Frame", GamePalette.MakeToon("SignFrame", GamePalette.Brass) }
            }, workshop.ClothRenderers, "Awning_Roof", "Awning_Valance");

            // Add 7 warm glowing fairy-light bulbs + 1 warm point light under the awning!
            var bulbMat = GamePalette.MakeToon("FairyBulb", GamePalette.WarmBulbGlow, 0.2f, 0.2f, 0.002f, GamePalette.WarmBulbGlow * 1.6f);
            for (int i = -3; i <= 3; i++)
            {
                var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bulb.name = $"FairyBulb_{i + 4}";
                bulb.transform.SetParent(chassisRoot.transform, false);
                bulb.transform.localPosition = new Vector3(i * 0.30f, 1.92f - Mathf.Abs(i) * 0.012f, 0.44f);
                bulb.transform.localScale = Vector3.one * 0.055f;
                Object.DestroyImmediate(bulb.GetComponent<Collider>());
                bulb.GetComponent<Renderer>().sharedMaterial = bulbMat;
            }
            var lightGo = new GameObject("ThelaWarmLamp");
            lightGo.transform.SetParent(chassisRoot.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.88f, 0.05f);
            var ptLight = lightGo.AddComponent<Light>();
            ptLight.type = LightType.Point;
            ptLight.color = GamePalette.WarmBulbGlow;
            ptLight.intensity = 2.6f;
            ptLight.range = 6.5f;

            // 3. 4 Pro 3D 12-Spoke Wheels (authentic radius & hub, zero steamroller bug!)
            Vector3[] wheelOffsets =
            {
                new Vector3(-0.82f, 0.255f, -0.47f),
                new Vector3( 0.82f, 0.255f, -0.47f),
                new Vector3(-0.82f, 0.255f,  0.47f),
                new Vector3( 0.82f, 0.255f,  0.47f)
            };
            for (int i = 0; i < wheelOffsets.Length; i++)
            {
                var wObj = SpawnModel("ModularThela_SpokedWheel.obj", $"SpokedWheel_{i + 1}", root.transform, wheelOffsets[i]);
                ApplyGroupMaterials(wObj, new Dictionary<string, Material>
                {
                    { "Tire_Rubber", GamePalette.MakeToon("WheelTire", GamePalette.HairDark) },
                    { "Rim_Steel",   GamePalette.MakeToon("WheelRim", GamePalette.Steel) },
                    { "Hub_Brass",   GamePalette.MakeToon("WheelHub", GamePalette.Brass, 0.25f, 0.35f) },
                    { "Spokes_Wood", GamePalette.MakeToon("WheelSpokes", GamePalette.AgedTeak) }
                });
                workshop.WheelTransforms.Add(wObj.transform);
            }

            // 4. Two Live Modular Frame Bays (using Pro 3D Shelf OBJs)
            var bayLeft  = BuildFrameBay(chassisRoot.transform, "bay_left",  "Left Frame Bay",  new Vector3(-0.50f, 0.96f, -0.23f), FrameBayMode.SingleBigShelf);
            var bayRight = BuildFrameBay(chassisRoot.transform, "bay_right", "Right Frame Bay", new Vector3( 0.50f, 0.96f, -0.23f), FrameBayMode.MultiTierSmallShelf);
            workshop.FrameBays.Add(bayLeft);
            workshop.FrameBays.Add(bayRight);

            // 5. Pro 3D Interactive Props (Glass Samosa Case, Milk Jug, Tea/Sugar Dabbe, Brass Chai Patila)
            var samosaCase = SpawnProp("Prop_GlassSamosaCase.obj", "Glass_Samosa_Case", "case_samosa", ItemSizeTier.Large, 6.5f,
                new Dictionary<string, Material>
                {
                    { "Base_Brass",  GamePalette.MakeToon("CaseBrass", GamePalette.Brass) },
                    { "Top_Brass",   GamePalette.MakeToon("CaseBrass", GamePalette.Brass) },
                    { "Frame_Brass", GamePalette.MakeToon("CaseBrass", GamePalette.Brass) },
                    { "Mid_Tray",    GamePalette.MakeToon("CaseTray", GamePalette.Steel) },
                    { "Glass_Shell", GamePalette.MakeLitTransparent("CaseGlass", new Color(0.84f, 0.95f, 1f, 0.34f)) }
                });
            bayLeft.FindSlotByLabel("Big Shelf Center")?.SnapItem(samosaCase);

            var milkJug = SpawnProp("Prop_SteelMilkJug.obj", "Steel_Milk_Jug", "jug_milk", ItemSizeTier.Small, 2.8f,
                new Dictionary<string, Material>
                {
                    { "Jug_Steel",  GamePalette.MakeToon("MilkJug", GamePalette.Steel, 0.25f, 0.4f) },
                    { "Jug_Handle", GamePalette.MakeToon("MilkHandle", GamePalette.SteelDark) }
                });
            var teaDabba = SpawnProp("Prop_SpiceDabba.obj", "Tea_Powder_Dabba", "dabba_tea", ItemSizeTier.Small, 1.4f,
                new Dictionary<string, Material>
                {
                    { "Dabba_Body", GamePalette.MakeToon("TeaDabba", GamePalette.RoyalTeal) },
                    { "Dabba_Knob", GamePalette.MakeToon("DabbaKnob", GamePalette.Brass) }
                });
            var sugarDabba = SpawnProp("Prop_SpiceDabba.obj", "Sugar_Dabba", "dabba_sugar", ItemSizeTier.Small, 1.6f,
                new Dictionary<string, Material>
                {
                    { "Dabba_Body", GamePalette.MakeToon("SugarDabba", GamePalette.SugarCream) },
                    { "Dabba_Knob", GamePalette.MakeToon("DabbaKnob", GamePalette.Brass) }
                });

            bayRight.FindSlotByLabel("Upper Left")?.SnapItem(milkJug);
            bayRight.FindSlotByLabel("Upper Right")?.SnapItem(teaDabba);
            bayRight.FindSlotByLabel("Lower Left")?.SnapItem(sugarDabba);

            var patila = SpawnProp("Prop_BrassPatila.obj", "Masala_Chai_Patila", "patila_chai", ItemSizeTier.Medium, 3.2f,
                new Dictionary<string, Material>
                {
                    { "Patila_Body",    GamePalette.MakeToon("BrassPatila", GamePalette.Brass, 0.3f, 0.45f) },
                    { "Patila_Handles", GamePalette.MakeToon("PatilaHandle", GamePalette.SteelDark) }
                });
            freeSurface.PlaceItem(patila, deckGo.transform.TransformPoint(new Vector3(-0.32f, 0.0f, 0.18f)), root.transform.rotation);

            workshop.ApplyVisuals();
            loadCtrl.RecalculateLoad();

            Selection.activeGameObject = root;
            Debug.Log("[Sprint 2 Pro 3D] Spawned Pro 3D Modular Thela! Press Play -> walk near cart -> press [B] for Chai Dusk Workshop Mode.");
        }

        [MenuItem("Chai Thela/Sprint 2: Upgrade Existing Scene Thela with Workshop & Frame Bays")]
        public static void UpgradeExistingSceneThela()
        {
            var thela = Object.FindAnyObjectByType<ThelaController>();
            if (thela == null)
            {
                EditorUtility.DisplayDialog("No Thela Found", "Could not find a ThelaController in the current scene. Try 'Spawn Pro 3D Modular Thela' instead!", "OK");
                return;
            }

            if (Object.FindAnyObjectByType<SystemicSaveManager>() == null)
                thela.gameObject.AddComponent<SystemicSaveManager>();

            var loadCtrl = thela.GetComponent<ThelaLoadAndWobbleController>() ?? Undo.AddComponent<ThelaLoadAndWobbleController>(thela.gameObject);
            var workshop = thela.GetComponent<ThelaWorkshopController>() ?? Undo.AddComponent<ThelaWorkshopController>(thela.gameObject);
            workshop.LoadController = loadCtrl;

            if (thela.GetComponentsInChildren<ThelaFrameBay>(true).Length == 0)
            {
                var bayL = BuildFrameBay(thela.transform, "bay_left",  "Left Frame Bay",  new Vector3(-0.50f, 0.98f, -0.25f), FrameBayMode.SingleBigShelf);
                var bayR = BuildFrameBay(thela.transform, "bay_right", "Right Frame Bay", new Vector3( 0.50f, 0.98f, -0.25f), FrameBayMode.MultiTierSmallShelf);
                workshop.FrameBays.Add(bayL);
                workshop.FrameBays.Add(bayR);
            }

            Selection.activeGameObject = thela.gameObject;
            Debug.Log($"[Sprint 2] Upgraded existing '{thela.name}' with Workshop Mode ([B]) & 2 Modular Frame Bays!");
        }

        private static ThelaFrameBay BuildFrameBay(Transform parent, string bayId, string displayName, Vector3 localPos, FrameBayMode defaultMode)
        {
            var bayGo = new GameObject($"FrameBay_{bayId}");
            bayGo.transform.SetParent(parent, false);
            bayGo.transform.localPosition = localPos;
            var bay = bayGo.AddComponent<ThelaFrameBay>();
            bay.BayId = bayId;
            bay.BayDisplayName = displayName;

            // Variant A: Pro 3D Single Big Shelf
            var bigGo = SpawnModel("ModularThela_BigShelf.obj", "SingleBigShelf", bayGo.transform, Vector3.zero);
            ApplyGroupMaterials(bigGo, new Dictionary<string, Material>
            {
                { "Shelf_Wood",    GamePalette.MakeToon("BigShelfWood", GamePalette.AgedTeak) },
                { "Shelf_Lip",     GamePalette.MakeToon("BigShelfLip", GamePalette.Brass) },
                { "Bracket_Steel", GamePalette.MakeToon("BigShelfBracket", GamePalette.SteelDark) }
            });
            var bigShelf = bigGo.AddComponent<AttachableShelf>();
            bigShelf.ShelfId = $"{bayId}_big";
            bigShelf.DisplayName = "Single Big Shelf";
            bigShelf.Slots = new[] { CreateSlot(bigGo.transform, "Big Shelf Center", new Vector3(0f, 0.28f, 0f), ItemSizeTier.Large) };

            // Variant B: Pro 3D Multi-Tier Small Shelf
            var multiGo = SpawnModel("ModularThela_MultiTierShelf.obj", "MultiTierSmallShelf", bayGo.transform, Vector3.zero);
            ApplyGroupMaterials(multiGo, new Dictionary<string, Material>
            {
                { "Tier_Steel", GamePalette.MakeToon("MultiTierSteel", GamePalette.Steel) },
                { "Rail_Brass", GamePalette.MakeToon("MultiTierRail", GamePalette.Brass) },
                { "Side_Steel", GamePalette.MakeToon("MultiTierSide", GamePalette.SteelDark) }
            });
            var multiShelf = multiGo.AddComponent<AttachableShelf>();
            multiShelf.ShelfId = $"{bayId}_multi";
            multiShelf.DisplayName = "Multi-Tier Small Shelf";
            multiShelf.Slots = new[]
            {
                CreateSlot(multiGo.transform, "Lower Left",  new Vector3(-0.22f, 0.215f, 0f), ItemSizeTier.Small),
                CreateSlot(multiGo.transform, "Lower Right", new Vector3( 0.22f, 0.215f, 0f), ItemSizeTier.Small),
                CreateSlot(multiGo.transform, "Upper Left",  new Vector3(-0.22f, 0.575f, 0f), ItemSizeTier.Small),
                CreateSlot(multiGo.transform, "Upper Right", new Vector3( 0.22f, 0.575f, 0f), ItemSizeTier.Small)
            };

            bay.SingleBigShelfRoot = bigShelf;
            bay.MultiTierSmallShelfRoot = multiShelf;
            bay.ForceSetMode(defaultMode);
            return bay;
        }

        private static SnapShelfSlot CreateSlot(Transform parent, string label, Vector3 localPos, ItemSizeTier maxSize)
        {
            var go = new GameObject($"Slot_{label}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var col = go.AddComponent<BoxCollider>();
            col.size = maxSize == ItemSizeTier.Large ? new Vector3(0.66f, 0.36f, 0.38f) : new Vector3(0.26f, 0.24f, 0.26f);
            col.center = new Vector3(0f, col.size.y * 0.5f, 0f);
            col.isTrigger = true;

            var slot = go.AddComponent<SnapShelfSlot>();
            slot.SlotLabel = label;
            slot.MaxAllowedSize = maxSize;
            return slot;
        }

        private static PlaceableItem SpawnProp(string objFile, string name, string itemId, ItemSizeTier size, float weightKg, Dictionary<string, Material> mats)
        {
            var go = SpawnModel(objFile, name, null, Vector3.zero);
            ApplyGroupMaterials(go, mats);

            // Add clean bounding collider for raycast grab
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
            place.EmptyWeightKg = weightKg;
            place.CaptureVisualBase();
            return place;
        }

        private static GameObject SpawnModel(string objFile, string instanceName, Transform parent, Vector3 localPos)
        {
            string assetPath = ModelRoot + objFile;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            GameObject go;
            if (prefab != null)
            {
                go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.name = instanceName;
            }
            else
            {
                go = new GameObject(instanceName);
                Debug.LogWarning($"[Sprint 2 Pro 3D] Model not found at {assetPath}. Ensure Models folder is unzipped and click Assets -> Refresh.");
            }
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            return go;
        }

        private static void ApplyGroupMaterials(GameObject root, Dictionary<string, Material> map, List<Renderer> collectList = null, params string[] collectKeys)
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
                        if (collectList != null && collectKeys != null)
                        {
                            for (int k = 0; k < collectKeys.Length; k++)
                                if (kv.Key == collectKeys[k]) collectList.Add(r);
                        }
                        break;
                    }
                }
            }
        }
    }
}
#endif
