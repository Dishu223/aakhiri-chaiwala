#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Gameplay;
using ChaiThela.Systemic;

namespace ChaiThela.EditorTools
{
    /// <summary>
    /// 1-Click Unity Editor tool: Chai Thela -> Spawn Systemic Test Bench
    /// Automatically creates starter SubstanceData assets, wires DualModePourController + StallAuraStats,
    /// and spawns a complete interactive test bench (Jug, Katori, Chutney Dabba w/ Lid, Poha Dona, Jalebi Plate,
    /// Snap Shelf, Modular Gas Burner + Lighter, Parle-G Aura Jar, and a Comedy NPC).
    /// </summary>
    public static class SystemicTestBenchBuilder
    {
        private const string BenchName = "Systemic_TestBench";
        private const string SubstancesFolder = "Assets/_Game/Resources/Systemic/Substances";

        [MenuItem("Chai Thela/Spawn Systemic Test Bench")]
        public static void SpawnTestBench()
        {
            RemoveTestBench();

            // 1. Create / load real SubstanceData assets
            var subChai    = EnsureSubstance("Sub_MasalaChai", "masala_chai", "Masala Chai", "Chai", SubstanceState.Liquid, SubstanceTag.Drinkable | SubstanceTag.ServesHot, GamePalette.ChaiPerfect, 0.001f, 20, 82f);
            var subChutney = EnsureSubstance("Sub_MintChutney", "mint_chutney", "Mint Chutney", "Pudina Chutney", SubstanceState.Paste, SubstanceTag.Chutney | SubstanceTag.CursedTrigger, GamePalette.MintFresh, 0.0011f, 5, 18f);
            var subPoha    = EnsureSubstance("Sub_IndoriPoha", "indori_poha", "Indori Poha", "Poha", SubstanceState.BulkFood, SubstanceTag.ServesHot, GamePalette.DiwaliWarm, 0.0008f, 30, 72f);
            var subJalebi  = EnsureSubstance("Sub_Jalebi", "jalebi", "Crispy Jalebi", "Jalebi", SubstanceState.DiscretePiece, SubstanceTag.Topping | SubstanceTag.FriedSnack | SubstanceTag.ServesHot, GamePalette.Saffron, 0.045f, 15, 65f);
            AssetDatabase.SaveAssets();

            // 2. Ensure Player has DualModePourController & scene has StallAuraStats
            var interactor = Object.FindAnyObjectByType<PlayerInteractor>();
            if (interactor != null && interactor.GetComponent<DualModePourController>() == null)
                interactor.gameObject.AddComponent<DualModePourController>();

            if (Object.FindAnyObjectByType<StallAuraStats>() == null)
                new GameObject("StallAuraStats").AddComponent<StallAuraStats>();

            // 3. Position bench cleanly next to existing Thela (or origin)
            Vector3 anchorPos = new Vector3(0f, 0.16f, 4.0f);
            var existingThela = Object.FindAnyObjectByType<ThelaController>();
            if (existingThela != null)
                anchorPos = existingThela.transform.position + existingThela.transform.right * 3.0f;

            var root = new GameObject(BenchName);
            root.transform.position = anchorPos;

            // Load & Wobble Controller on the test cart
            var loadCtrl = root.AddComponent<ThelaLoadAndWobbleController>();
            loadCtrl.BaseChassisMaxWeightKg = 65f;

            var visualBody = new GameObject("ChassisVisual");
            visualBody.transform.SetParent(root.transform, false);
            loadCtrl.ChassisVisualRoot = visualBody.transform;

            // Open Deck Table (1.8m x 0.90m x 0.85m)
            var deckMesh = MakeBox("DeckTop", visualBody.transform, new Vector3(0f, 0.88f, 0f), new Vector3(1.85f, 0.06f, 0.88f), GamePalette.Steel);
            MakeBox("DeckBody", visualBody.transform, new Vector3(0f, 0.44f, 0f), new Vector3(1.75f, 0.82f, 0.80f), GamePalette.AgedTeak);

            var deckSurface = deckMesh.AddComponent<FreePlaceSurface>();
            deckSurface.SurfaceName = "Test Thela Open Deck";
            deckSurface.SurfaceHalfExtents = new Vector2(0.90f, 0.42f);
            deckSurface.SurfaceTopLocalY = 0.03f;

            // 4. Attachable Small Shelf on back edge with 3 SnapShelfSlots!
            var shelfGo = new GameObject("Shelf_SmallRiser");
            shelfGo.transform.SetParent(root.transform, false);
            shelfGo.transform.localPosition = new Vector3(0f, 1.16f, 0.30f);
            MakeBox("ShelfPlank", shelfGo.transform, new Vector3(0f, -0.02f, 0f), new Vector3(0.84f, 0.04f, 0.24f), GamePalette.SteelDark);
            MakeBox("LegL", shelfGo.transform, new Vector3(-0.38f, -0.14f, 0f), new Vector3(0.03f, 0.24f, 0.03f), GamePalette.SteelDark);
            MakeBox("LegR", shelfGo.transform, new Vector3(0.38f, -0.14f, 0f), new Vector3(0.03f, 0.24f, 0.03f), GamePalette.SteelDark);
            var shelfComp = shelfGo.AddComponent<AttachableShelf>();
            shelfComp.Slots = new SnapShelfSlot[3];
            for (int i = 0; i < 3; i++)
            {
                var slotGo = new GameObject($"SnapSlot_{i + 1}");
                slotGo.transform.SetParent(shelfGo.transform, false);
                slotGo.transform.localPosition = new Vector3(-0.26f + i * 0.26f, 0.01f, 0f);
                var col = slotGo.AddComponent<BoxCollider>();
                col.size = new Vector3(0.20f, 0.08f, 0.20f);
                col.isTrigger = true;
                var slot = slotGo.AddComponent<SnapShelfSlot>();
                slot.SlotLabel = $"Small Shelf Slot {i + 1}";
                slot.MaxAllowedSize = ItemSizeTier.Small;
                shelfComp.Slots[i] = slot;
            }

            // 5. Spawn Universal Containers on Deck!
            float deckY = 0.91f;

            // A) Generic Jug filled with Masala Chai (600ml)
            CreateVessel(root.transform, "Generic Jug (Chai)", new Vector3(-0.62f, deckY, -0.12f),
                new Vector3(0.13f, 0.22f, 0.13f), GamePalette.Steel, VesselArchetype.GenericJug,
                SubstanceState.Liquid, 1500f, subChai, 600f, 1.2f, ItemSizeTier.Small, false);

            // B) Empty Steel Katori (accepts Liquid | Paste | Dry — pour Chai OR Chutney here!)
            CreateVessel(root.transform, "Steel Katori", new Vector3(-0.38f, deckY, -0.16f),
                new Vector3(0.11f, 0.055f, 0.11f), GamePalette.Steel, VesselArchetype.SteelKatori,
                SubstanceState.Liquid | SubstanceState.Paste | SubstanceState.DryGranular, 220f, null, 0f, 0.15f, ItemSizeTier.Tiny, false);

            // C) Mint Chutney Dabba WITH Lid ([RMB] toggles lid!)
            CreateVessel(root.transform, "Chutney Dabba", new Vector3(-0.16f, deckY, -0.14f),
                new Vector3(0.14f, 0.11f, 0.14f), GamePalette.Brass, VesselArchetype.DabbaMedium,
                SubstanceState.Paste | SubstanceState.DryGranular | SubstanceState.Liquid, 400f, subChutney, 300f, 0.35f, ItemSizeTier.Small, true);

            // D) Paper Dona with Indori Poha (pour/add Jalebi on top!)
            CreateVessel(root.transform, "Paper Dona (Poha)", new Vector3(0.10f, deckY, -0.15f),
                new Vector3(0.14f, 0.06f, 0.14f), GamePalette.UiParchmentDark, VesselArchetype.PaperDona,
                SubstanceState.BulkFood | SubstanceState.DiscretePiece | SubstanceState.Paste, 300f, subPoha, 200f, 0.1f, ItemSizeTier.Tiny, false);

            // E) Jalebi Plate (5 Jalebis — Tap [E] onto Poha Dona to layer Poha+Jalebi!)
            CreateVessel(root.transform, "Jalebi Plate", new Vector3(0.36f, deckY, -0.15f),
                new Vector3(0.22f, 0.03f, 0.22f), GamePalette.Steel, VesselArchetype.SteelPlate,
                SubstanceState.DiscretePiece | SubstanceState.BulkFood, 8f, subJalebi, 5f, 0.25f, ItemSizeTier.Medium, false);

            // 6. Channi Strainer & Brass Lighter (for 2-Hand Synergy + Gas Ignition!)
            CreateSimpleTool(root.transform, "Channi Strainer", new Vector3(-0.55f, deckY + 0.02f, 0.12f), new Vector3(0.09f, 0.03f, 0.22f), GamePalette.SteelDark, 0.12f);
            CreateSimpleTool(root.transform, "Brass Lighter", new Vector3(0.72f, deckY + 0.02f, -0.20f), new Vector3(0.03f, 0.03f, 0.18f), GamePalette.Brass, 0.10f);

            // 7. Modular Gas Burner (Hiss -> Lighter Ignition -> Comic POOF!)
            var stoveGo = new GameObject("Modular_1Burner_Stove");
            stoveGo.transform.SetParent(root.transform, false);
            stoveGo.transform.localPosition = new Vector3(0.68f, deckY + 0.05f, 0.06f);
            MakeBox("StoveBody", stoveGo.transform, Vector3.zero, new Vector3(0.34f, 0.09f, 0.32f), GamePalette.SteelDark);
            var flame = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            flame.name = "BlueFlame";
            flame.transform.SetParent(stoveGo.transform, false);
            flame.transform.localPosition = new Vector3(0f, 0.07f, 0f);
            flame.transform.localScale = new Vector3(0.14f, 0.025f, 0.14f);
            Object.DestroyImmediate(flame.GetComponent<Collider>());
            flame.GetComponent<Renderer>().sharedMaterial = GamePalette.MakeToon("Mat_BlueFlame", GamePalette.FlameBlue, emission: GamePalette.FlameBlue * 1.4f);
            flame.SetActive(false);

            var burner = stoveGo.AddComponent<ModularGasBurner>();
            burner.BurnerName = "Test Gas Burner";
            burner.BlueFlameVisual = flame;
            burner.HasAutoIgnition = false;
            var stovePlace = stoveGo.AddComponent<PlaceableItem>();
            stovePlace.ItemId = "stove_1burner";
            stovePlace.EmptyWeightKg = 5.5f;
            stovePlace.SizeTier = ItemSizeTier.Medium;

            // 8. Parle-G Biscuit Jar (StallAuraContributor -> boosts Patience, Tips, Rep!)
            var jarGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            jarGo.name = "ParleG_AuraJar";
            jarGo.transform.SetParent(root.transform, false);
            jarGo.transform.localPosition = new Vector3(-0.78f, deckY + 0.12f, 0.10f);
            jarGo.transform.localScale = new Vector3(0.15f, 0.12f, 0.15f);
            jarGo.GetComponent<Renderer>().sharedMaterial = GamePalette.MakeToon("Mat_ParleGJar", GamePalette.Marigold);
            var aura = jarGo.AddComponent<StallAuraContributor>();
            aura.PropName = "Parle-G Biscuit Jar";
            aura.PatienceBonus = 0.15f;
            aura.TipBonus = 0.10f;
            var jarPlace = jarGo.AddComponent<PlaceableItem>();
            jarPlace.EmptyWeightKg = 0.6f;

            // 9. Comedy Test NPC right in front of the bench!
            var npcGo = new GameObject("Systemic_ComedyTestNPC");
            npcGo.transform.SetParent(root.transform, false);
            npcGo.transform.localPosition = new Vector3(0f, 0f, -1.35f);
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.transform.SetParent(npcGo.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.90f, 0f);
            body.transform.localScale = new Vector3(0.45f, 0.85f, 0.45f);
            body.GetComponent<Renderer>().sharedMaterial = GamePalette.MakeToon("Mat_TestNpc", GamePalette.SareeMagenta);

            var bubbleGo = new GameObject("SpeechBubbleText");
            bubbleGo.transform.SetParent(npcGo.transform, false);
            bubbleGo.transform.localPosition = new Vector3(0f, 2.10f, 0f);
            var tm = bubbleGo.AddComponent<TextMesh>();
            tm.text = "Serve me Chai in a Katori,\nRadioactive Chutney-Chai, or Poha+Jalebi!";
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.characterSize = 0.045f;
            tm.fontSize = 36;
            tm.color = GamePalette.UiParchment;

            var brain = npcGo.AddComponent<AdvancedNpcBrain>();
            brain.DisplayName = "Sharma Ji (Tester)";
            brain.Archetype = NpcArchetype.ChaiSnob;
            var testInteract = npcGo.AddComponent<SystemicTestNpcInteractable>();
            testInteract.FloatingBubbleText = tm;

            Selection.activeGameObject = root;
            SceneView.lastActiveSceneView?.FrameSelected();
            Debug.Log("[SystemicTestBench] Spawned cleanly! Press Play to test Dual-Mode Pouring, Katori Chai, Cursed Chutney-Chai, Poha+Jalebi, Lid Toggle, Snap Shelf, Gas Hiss + Lighter, and Comedy NPC ([RMB] cycles NPC archetype)!");
        }

        [MenuItem("Chai Thela/Remove Systemic Test Bench")]
        public static void RemoveTestBench()
        {
            var old = GameObject.Find(BenchName);
            if (old != null) Object.DestroyImmediate(old);
        }

        private static SubstanceData EnsureSubstance(string assetName, string id, string display, string hinglish, SubstanceState state, SubstanceTag tags, Color color, float kgPerUnit, int price, float idealTemp)
        {
            if (!Directory.Exists(SubstancesFolder))
                Directory.CreateDirectory(SubstancesFolder);

            string path = $"{SubstancesFolder}/{assetName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<SubstanceData>(path);
            if (existing != null) return existing;

            var asset = ScriptableObject.CreateInstance<SubstanceData>();
            asset.Id = id;
            asset.DisplayName = display;
            asset.HinglishName = hinglish;
            asset.State = state;
            asset.Tags = tags;
            asset.VisualColor = color;
            asset.WeightPerUnitKg = kgPerUnit;
            asset.BasePriceINR = price;
            asset.IdealServeTempC = idealTemp;
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static GameObject MakeBox(string name, Transform parent, Vector3 localPos, Vector3 size, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = GamePalette.MakeToon($"Mat_{name}", color);
            return go;
        }

        private static void CreateVessel(Transform parent, string name, Vector3 localPos, Vector3 size, Color shellColor, VesselArchetype arch, SubstanceState accepted, float cap, SubstanceData initialSub, float initialAmt, float emptyKg, ItemSizeTier sizeTier, bool hasLid)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var shell = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shell.name = "VisualShell";
            shell.transform.SetParent(go.transform, false);
            shell.transform.localPosition = new Vector3(0f, size.y * 0.5f, 0f);
            shell.transform.localScale = new Vector3(size.x, size.y * 0.5f, size.z);
            shell.GetComponent<Renderer>().sharedMaterial = GamePalette.MakeToon($"Mat_{name}", shellColor);

            var fill = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            fill.name = "FillMesh";
            fill.transform.SetParent(go.transform, false);
            fill.transform.localScale = new Vector3(size.x * 0.86f, 0.01f, size.z * 0.86f);
            Object.DestroyImmediate(fill.GetComponent<Collider>());
            fill.GetComponent<Renderer>().sharedMaterial = GamePalette.MakeToon($"Mat_{name}_Fill", initialSub != null ? initialSub.VisualColor : Color.white);

            Transform lidPivot = null;
            if (hasLid)
            {
                var pivotGo = new GameObject("LidPivot");
                pivotGo.transform.SetParent(go.transform, false);
                pivotGo.transform.localPosition = new Vector3(0f, size.y, size.z * 0.45f);
                var lidMesh = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                lidMesh.name = "LidCap";
                lidMesh.transform.SetParent(pivotGo.transform, false);
                lidMesh.transform.localPosition = new Vector3(0f, 0.008f, -size.z * 0.45f);
                lidMesh.transform.localScale = new Vector3(size.x * 1.04f, 0.008f, size.z * 1.04f);
                Object.DestroyImmediate(lidMesh.GetComponent<Collider>());
                lidMesh.GetComponent<Renderer>().sharedMaterial = GamePalette.MakeToon($"Mat_{name}_Lid", GamePalette.SteelDark);
                lidPivot = pivotGo.transform;
            }

            var uc = go.AddComponent<UniversalContainer>();
            uc.DisplayName = name;
            uc.Archetype = arch;
            uc.HasLid = hasLid;
            uc.IsLidOpen = !hasLid;
            uc.LidPivot = lidPivot;
            uc.Compartments.Add(new ContainerCompartment
            {
                SlotLabel = "Main",
                AcceptedStates = accepted,
                MaxCapacity = cap,
                CurrentSubstance = initialSub,
                CurrentAmount = initialAmt,
                FillMeshTransform = fill.transform,
                FillRenderer = fill.GetComponent<Renderer>(),
                FillMinLocalY = size.y * 0.15f,
                FillMaxLocalY = size.y * 0.92f
            });

            var p = go.AddComponent<PlaceableItem>();
            p.ItemId = name.ToLowerInvariant().Replace(" ", "_");
            p.EmptyWeightKg = emptyKg;
            p.SizeTier = sizeTier;
            p.VisualRoot = shell.transform;
        }

        private static void CreateSimpleTool(Transform parent, string name, Vector3 localPos, Vector3 size, Color color, float kg)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = GamePalette.MakeToon($"Mat_{name}", color);

            var g = go.AddComponent<GrabbableItem>();
            g.DisplayName = name;
            var p = go.AddComponent<PlaceableItem>();
            p.ItemId = name.ToLowerInvariant().Replace(" ", "_");
            p.EmptyWeightKg = kg;
            p.SizeTier = ItemSizeTier.Tiny;
        }
    }
}
#endif
