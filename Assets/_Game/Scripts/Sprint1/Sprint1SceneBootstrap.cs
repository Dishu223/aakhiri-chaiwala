using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Systemic;
using ChaiThela.UI;

namespace ChaiThela.Sprint1
{
    /// <summary>
    /// Spawns and wires core playable systems, pure-chai starter tools on the active thela
    /// (Channi Strainer + Brass Windproof Lighter), and routes ALL non-chai extras
    /// (CashNoteJar, UPI Soundbox, Brass Bell, Ketli Thermos, Gamchha, Nimbu Mixer,
    /// Water Purifier, Dishwasher, Used Glass Crate) neatly into ChaiGodown_Storeroom
    /// so the Tier 1 starter cart stays crisp, uncluttered, and 100% focused on chai-making!
    /// </summary>
    public class Sprint1SceneBootstrap : MonoBehaviour
    {
        private float _chatterTimer = 5.5f;

        private void Start()
        {
            SubstanceCatalogBootstrap.EnsureCatalogLoaded();

            var thela = ThelaController.Instance;
            Vector3 basePos = thela != null ? thela.transform.position : new Vector3(-9.8f, 0.16f, 10.2f);
            var parent = thela != null ? thela.transform : null;

            // Ensure Player has DualModePourController for Hold-LMB precision pouring + 2-hand Channi straining!
            if (PlayerInteractor.Instance != null && PlayerInteractor.Instance.GetComponent<DualModePourController>() == null)
                PlayerInteractor.Instance.gameObject.AddComponent<DualModePourController>();

            // Core singleton UI / Domain managers
            if (ApexItemPromptUI.Instance == null)
                new GameObject("ApexItemPromptUI").AddComponent<ApexItemPromptUI>();
            if (DynamicPricingDomain.Instance == null)
                new GameObject("DynamicPricingDomain").AddComponent<DynamicPricingDomain>();
            if (ThermalHisabUI.Instance == null)
                new GameObject("ThermalHisabUI").AddComponent<ThermalHisabUI>();
            if (ChhotuStatusUI.Instance == null)
                new GameObject("ChhotuStatusUI").AddComponent<ChhotuStatusUI>();

            if (Object.FindAnyObjectByType<KachraGaadiController>() == null)
                new GameObject("KachraGaadiController").AddComponent<KachraGaadiController>();

            if (ChaiThela.Effects.StallVFXDirector.Instance == null)
                new GameObject("StallVFXDirector").AddComponent<ChaiThela.Effects.StallVFXDirector>();

            // Locate nearby ChaiGodown_Storeroom so all non-chai extras are stored neatly instead of cluttering the starter cart
            var godownGo = GameObject.Find("ChaiGodown_Storeroom");
            Transform storageParent = godownGo != null ? godownGo.transform : null;
            Vector3 fallbackStorageOrigin = basePos + new Vector3(-7.5f, 0f, 3.2f);

            var glassMat = GamePalette.MakeLitTransparent("Mat_JarGlass", new Color(0.84f, 0.94f, 0.98f, 0.28f));
            var brassMat = GamePalette.MakeToon("Mat_S1Brass", GamePalette.Brass, 0.32f, 0.45f, 0.002f);
            var steelMat = GamePalette.MakeToon("Mat_S1Steel", GamePalette.Steel, 0.30f, 0.42f, 0.002f);
            var tealMat  = GamePalette.MakeToon("Mat_S1Teal", GamePalette.RoyalTeal, 0.22f, 0.18f, 0.002f);
            var creamMat = GamePalette.MakeToon("Mat_S1Cream", GamePalette.UiParchment, 0.14f, 0.08f, 0f);

            // =========================================================================
            // PURE-CHAI STARTER TOOLS ON CART (ONLY Channi Strainer + Brass Lighter!)
            // =========================================================================
            var channi = new GameObject("Tool_ChanniStrainer");
            if (parent != null) channi.transform.SetParent(parent, false);
            channi.transform.localPosition = new Vector3(0.08f, 0.908f, 0.24f);
            ProceduralMeshFactory.MakePrimitive("Rim", PrimitiveType.Cylinder, brassMat, channi.transform,
                new Vector3(0f, 0.02f, 0f), Vector3.zero, new Vector3(0.10f, 0.014f, 0.10f));
            ProceduralMeshFactory.MakePrimitive("Handle", PrimitiveType.Cube, GamePalette.MakeToon("Mat_S1Wood", GamePalette.AgedTeak),
                channi.transform, new Vector3(0.10f, 0.02f, 0f), Vector3.zero, new Vector3(0.12f, 0.018f, 0.022f));
            channi.AddComponent<BoxCollider>().size = new Vector3(0.22f, 0.05f, 0.12f);
            channi.AddComponent<Rigidbody>().isKinematic = true;
            channi.AddComponent<ChanniStrainer>();
            BlenderAssetIntegrator.TryAttachByKey(channi, "Channi", Vector3.zero, Vector3.zero, 0.22f, false, true);

            var lighter = new GameObject("Tool_BrassLighter");
            if (parent != null) lighter.transform.SetParent(parent, false);
            lighter.transform.localPosition = new Vector3(-0.22f, 0.908f, 0.24f);
            ProceduralMeshFactory.MakePrimitive("Body", PrimitiveType.Cube, brassMat, lighter.transform,
                Vector3.zero, Vector3.zero, new Vector3(0.028f, 0.024f, 0.12f));
            lighter.AddComponent<BoxCollider>().size = new Vector3(0.05f, 0.04f, 0.14f);
            lighter.AddComponent<Rigidbody>().isKinematic = true;
            var li = lighter.AddComponent<LighterItem>();
            li.DisplayName = "Brass Lighter";
            li.Style = LighterStyle.BrassWindproof;
            BlenderAssetIntegrator.TryAttachByKey(lighter, "Lighter_Matchbox", Vector3.zero, Vector3.zero, 0.08f, false, true);

            // =========================================================================
            // NON-CHAI EXTRAS -> STORED NEATLY IN CHAI GODOWN STOREROOM
            // =========================================================================
            void PlaceInStorage(GameObject go, Vector3 godownLocalPos)
            {
                if (storageParent != null)
                {
                    go.transform.SetParent(storageParent, false);
                    go.transform.localPosition = godownLocalPos;
                }
                else
                {
                    go.transform.position = fallbackStorageOrigin + godownLocalPos;
                }
            }

            // 1. Cash Note Jar -> Zone C Table
            var jarGo = new GameObject("Prop_CashNoteJar");
            PlaceInStorage(jarGo, new Vector3(-3.80f, 0.90f, 0.15f));
            ProceduralMeshFactory.MakePrimitive("GlassBody", PrimitiveType.Cylinder, glassMat, jarGo.transform,
                new Vector3(0f, 0.09f, 0f), Vector3.zero, new Vector3(0.14f, 0.09f, 0.14f));
            ProceduralMeshFactory.MakePrimitive("BrassRim", PrimitiveType.Cylinder, brassMat, jarGo.transform,
                new Vector3(0f, 0.18f, 0f), Vector3.zero, new Vector3(0.12f, 0.015f, 0.12f));
            var noteRoot = new GameObject("NotesRoot").transform;
            noteRoot.SetParent(jarGo.transform, false);
            noteRoot.localPosition = new Vector3(0f, 0.02f, 0f);
            jarGo.AddComponent<BoxCollider>().size = new Vector3(0.16f, 0.20f, 0.16f);
            jarGo.GetComponent<BoxCollider>().center = new Vector3(0f, 0.10f, 0f);
            var jar = jarGo.AddComponent<CashNoteJar>();
            jar.NoteStackRoot = noteRoot;
            BlenderAssetIntegrator.TryAttachByKey(jarGo, "CashNoteJar", Vector3.zero, Vector3.zero, 0.22f, true, true);

            // 2. Mutable UPI QR Soundbox -> Zone C Table
            var qrGo = new GameObject("Prop_UPI_QRSoundbox");
            PlaceInStorage(qrGo, new Vector3(-3.10f, 0.90f, 0.15f));
            ProceduralMeshFactory.MakePrimitive("Body", PrimitiveType.Cube, tealMat, qrGo.transform,
                new Vector3(0f, 0.085f, 0f), Vector3.zero, new Vector3(0.11f, 0.16f, 0.06f));
            ProceduralMeshFactory.MakePrimitive("Face", PrimitiveType.Cube, creamMat, qrGo.transform,
                new Vector3(0f, 0.095f, 0.032f), Vector3.zero, new Vector3(0.085f, 0.10f, 0.008f));
            var ledObj = ProceduralMeshFactory.MakePrimitive("StatusLED", PrimitiveType.Sphere,
                GamePalette.MakeToon("Mat_QrLed", GamePalette.MintFresh, 0.2f, 0.2f, 0f, GamePalette.MintFresh * 1.4f),
                qrGo.transform, new Vector3(0.038f, 0.148f, 0.033f), Vector3.zero, new Vector3(0.016f, 0.016f, 0.016f));
            qrGo.AddComponent<BoxCollider>().size = new Vector3(0.13f, 0.18f, 0.09f);
            qrGo.GetComponent<BoxCollider>().center = new Vector3(0f, 0.09f, 0f);
            var qr = qrGo.AddComponent<UpiSoundbox>();
            qr.StatusLightRenderer = ledObj.GetComponent<Renderer>();
            if (BlenderAssetIntegrator.TryAttachByKey(qrGo, "UPI_Soundbox", Vector3.zero, new Vector3(0f, 180f, 0f), 0.17f, true, true) != null)
            {
                if (qr.StatusLightRenderer != null) qr.StatusLightRenderer.enabled = true;
            }

            // 3. Brass Stall Bell -> Zone C Table
            var bellGo = new GameObject("Prop_BrassBell");
            PlaceInStorage(bellGo, new Vector3(-4.50f, 0.90f, 0.15f));
            ProceduralMeshFactory.MakePrimitive("BellCup", PrimitiveType.Cylinder, brassMat, bellGo.transform,
                new Vector3(0f, 0.05f, 0f), Vector3.zero, new Vector3(0.085f, 0.05f, 0.085f));
            bellGo.AddComponent<BoxCollider>().size = new Vector3(0.14f, 0.14f, 0.14f);
            bellGo.AddComponent<BrassBellInteract>();
            BlenderAssetIntegrator.TryAttachByKey(bellGo, "Prop_BrassBell_Counter", Vector3.zero, Vector3.zero, 0.14f, true, true);

            // 4. Ketli Thermos -> Zone A Cookware Table
            var ketli = new GameObject("Ketli_Thermos");
            PlaceInStorage(ketli, new Vector3(-1.90f, 0.90f, 2.75f));
            ProceduralMeshFactory.MakePrimitive("Body", PrimitiveType.Cylinder, steelMat, ketli.transform,
                new Vector3(0f, 0.14f, 0f), Vector3.zero, new Vector3(0.15f, 0.14f, 0.15f));
            ProceduralMeshFactory.MakePrimitive("BrassBand", PrimitiveType.Cylinder, brassMat, ketli.transform,
                new Vector3(0f, 0.14f, 0f), Vector3.zero, new Vector3(0.156f, 0.022f, 0.156f));
            ketli.AddComponent<BoxCollider>().size = new Vector3(0.17f, 0.30f, 0.17f);
            ketli.GetComponent<BoxCollider>().center = new Vector3(0f, 0.15f, 0f);
            ketli.AddComponent<Rigidbody>().isKinematic = true;
            ketli.AddComponent<KetliThermos>();
            BlenderAssetIntegrator.TryAttachByKey(ketli, "Prop_Ketli_Thermos_V2", Vector3.zero, Vector3.zero, 0.28f, true, true);

            // 5. Gamchha Cloth -> Zone C Table
            var gamchha = new GameObject("Prop_GamchhaCloth");
            PlaceInStorage(gamchha, new Vector3(-1.45f, 0.90f, 0.15f));
            ProceduralMeshFactory.MakePrimitive("Cloth", PrimitiveType.Cube,
                GamePalette.MakeToon("Mat_S1Gamchha", GamePalette.Vermilion), gamchha.transform,
                Vector3.zero, Vector3.zero, new Vector3(0.22f, 0.024f, 0.16f));
            gamchha.AddComponent<BoxCollider>().size = new Vector3(0.24f, 0.04f, 0.18f);
            gamchha.AddComponent<Rigidbody>().isKinematic = true;
            gamchha.AddComponent<GamchhaCloth>();
            BlenderAssetIntegrator.TryAttachByKey(gamchha, "Gamchha", Vector3.zero, Vector3.zero, 0.24f, false, true);

            // 6. Nimbu Mixer -> Zone A Cookware Table
            var mixGo = new GameObject("Prop_NimbuMixer");
            PlaceInStorage(mixGo, new Vector3(-0.85f, 0.90f, 2.35f));
            ProceduralMeshFactory.MakePrimitive("Base", PrimitiveType.Cylinder, tealMat, mixGo.transform,
                new Vector3(0f, 0.07f, 0f), Vector3.zero, new Vector3(0.15f, 0.07f, 0.15f));
            ProceduralMeshFactory.MakePrimitive("Jar", PrimitiveType.Cylinder, glassMat, mixGo.transform,
                new Vector3(0f, 0.22f, 0f), Vector3.zero, new Vector3(0.13f, 0.10f, 0.13f));
            mixGo.AddComponent<BoxCollider>().size = new Vector3(0.18f, 0.36f, 0.18f);
            mixGo.GetComponent<BoxCollider>().center = new Vector3(0f, 0.18f, 0f);
            mixGo.AddComponent<NimbuMixer>();
            BlenderAssetIntegrator.TryAttachByKey(mixGo, "NimbuPaaniMixer", Vector3.zero, Vector3.zero, 0.36f, true, true);

            // 7. Water Purifier, Dishwasher & Used Glass Crate -> Zone D Floor Bay
            var purGo = new GameObject("Prop_WaterPurifier");
            PlaceInStorage(purGo, new Vector3(1.95f, 0.10f, -1.55f));
            ProceduralMeshFactory.MakePrimitive("Base", PrimitiveType.Cylinder, tealMat, purGo.transform,
                new Vector3(0f, 0.18f, 0f), Vector3.zero, new Vector3(0.32f, 0.18f, 0.32f));
            ProceduralMeshFactory.MakePrimitive("Tank", PrimitiveType.Cylinder, steelMat, purGo.transform,
                new Vector3(0f, 0.48f, 0f), Vector3.zero, new Vector3(0.30f, 0.24f, 0.30f));
            ProceduralMeshFactory.MakePrimitive("Tap", PrimitiveType.Cube, brassMat, purGo.transform,
                new Vector3(0f, 0.30f, 0.17f), Vector3.zero, new Vector3(0.04f, 0.04f, 0.08f));
            purGo.AddComponent<BoxCollider>().size = new Vector3(0.38f, 0.78f, 0.38f);
            purGo.GetComponent<BoxCollider>().center = new Vector3(0f, 0.39f, 0f);
            purGo.AddComponent<WaterPurifier>();
            BlenderAssetIntegrator.TryAttachByKey(purGo, "WaterPurifier", Vector3.zero, Vector3.zero, 0.78f, true, true);

            var dwGo = new GameObject("Equip_Dishwasher_Small");
            PlaceInStorage(dwGo, new Vector3(0.65f, 0.10f, -1.55f));
            ProceduralMeshFactory.MakePrimitive("Body", PrimitiveType.Cube, steelMat, dwGo.transform,
                new Vector3(0f, 0.38f, 0f), Vector3.zero, new Vector3(0.48f, 0.76f, 0.50f), keepCollider: true);
            ProceduralMeshFactory.MakePrimitive("Fascia", PrimitiveType.Cube, tealMat, dwGo.transform,
                new Vector3(0f, 0.66f, -0.256f), Vector3.zero, new Vector3(0.44f, 0.11f, 0.02f));
            var dw = dwGo.AddComponent<DishwasherUnit>();
            dw.SetSize(DishwasherSize.Small);
            BlenderAssetIntegrator.TryAttachByKey(dwGo, "Dishwasher_Small", Vector3.zero, Vector3.zero, 0.78f, true, true);

            var crateGo = new GameObject("Prop_UsedGlass_Crate");
            PlaceInStorage(crateGo, new Vector3(4.55f, 0.10f, -1.55f));
            crateGo.AddComponent<BoxCollider>().size = new Vector3(0.44f, 0.18f, 0.28f);
            crateGo.GetComponent<BoxCollider>().center = new Vector3(0f, 0.09f, 0f);
            crateGo.AddComponent<UsedGlassCrate>();
            BlenderAssetIntegrator.TryAttachByKey(crateGo, "Prop_UsedGlass_Crate", Vector3.zero, Vector3.zero, 0.16f, true, true);

            // 8. Stray Indie Dog Companion & Chhotu Helper beside stall
            var dogGo = new GameObject("StrayDog_Buddy");
            dogGo.transform.position = basePos + new Vector3(-2.15f, 0f, 1.35f);
            var dogMat = GamePalette.MakeToon("Mat_StrayDog", new Color(0.76f, 0.54f, 0.30f), 0.18f, 0.06f, 0.002f);
            ProceduralMeshFactory.MakePrimitive("Body", PrimitiveType.Capsule, dogMat, dogGo.transform,
                new Vector3(0f, 0.30f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.24f, 0.28f, 0.22f));
            var dogHead = ProceduralMeshFactory.MakePrimitive("Head", PrimitiveType.Sphere, dogMat, dogGo.transform,
                new Vector3(0f, 0.44f, 0.26f), Vector3.zero, new Vector3(0.22f, 0.20f, 0.24f));
            ProceduralMeshFactory.MakePrimitive("EarL", PrimitiveType.Cube, dogMat, dogHead.transform,
                new Vector3(-0.36f, 0.42f, -0.05f), new Vector3(0f, 0f, 22f), new Vector3(0.22f, 0.38f, 0.12f));
            ProceduralMeshFactory.MakePrimitive("EarR", PrimitiveType.Cube, dogMat, dogHead.transform,
                new Vector3(0.36f, 0.42f, -0.05f), new Vector3(0f, 0f, -22f), new Vector3(0.22f, 0.38f, 0.12f));
            var dogTail = ProceduralMeshFactory.MakePrimitive("Tail", PrimitiveType.Cylinder, dogMat, dogGo.transform,
                new Vector3(0f, 0.38f, -0.28f), new Vector3(-35f, 0f, 0f), new Vector3(0.05f, 0.14f, 0.05f));
            dogGo.AddComponent<BoxCollider>().size = new Vector3(0.45f, 0.60f, 0.72f);
            dogGo.GetComponent<BoxCollider>().center = new Vector3(0f, 0.30f, 0f);
            var dog = dogGo.AddComponent<StrayDogAI>();
            dog.HeadTransform = dogHead.transform;
            dog.TailTransform = dogTail.transform;
            var dogRest = new GameObject("DogRestAnchor").transform;
            dogRest.position = basePos + new Vector3(-2.15f, 0f, 1.35f);
            dog.ThelaRestSpot = dogRest;
            dog.RoamOrigin = dogRest;
            BlenderAssetIntegrator.TryAttachByKey(dogGo, "Char_IndieDog_Standing", Vector3.zero, Vector3.zero, 0.56f, true, true);

            var chhotuGo = new GameObject("Chhotu_Helper");
            chhotuGo.transform.position = basePos + new Vector3(-1.85f, 0f, 0.65f);
            var chVis = ProceduralMeshFactory.BuildStylizedNpc("ChhotuVisual", chhotuGo.transform,
                GamePalette.SkinWarmB, GamePalette.RoyalTeal, GamePalette.TrousersSlate, GamePalette.HairDark, 2);
            chVis.transform.localScale = Vector3.one * 0.84f;
            var cc = chhotuGo.AddComponent<CapsuleCollider>();
            cc.center = new Vector3(0f, 0.72f, 0f); cc.height = 1.44f; cc.radius = 0.28f;
            chhotuGo.AddComponent<ChhotuHelperAI>();
            BlenderAssetIntegrator.TryAttachByKey(chhotuGo, "Rigged_Chhotu_Helper", Vector3.zero, Vector3.zero, 1.44f, true, true);
            chhotuGo.AddComponent<HumanoidProceduralRig>();
        }

        private void Update()
        {
            _chatterTimer -= Time.deltaTime;
            if (_chatterTimer > 0f) return;
            _chatterTimer = Random.Range(9f, 16f);

            var spawner = AmbientNpcSpawner.Instance;
            if (spawner == null || spawner.ActiveCustomers.Count == 0) return;
            var cust = spawner.ActiveCustomers[Random.Range(0, spawner.ActiveCustomers.Count)];
            if (cust == null) return;

            bool isNight = World.TimeCycleController.Instance != null && World.TimeCycleController.Instance.IsNight;
            string cat = isNight ? "chowkidar_wisdom"
                : Random.value < 0.30f ? "male_to_male"
                : Random.value < 0.60f ? "female_to_female"
                : Random.value < 0.82f ? "male_to_female"
                : "gender_neutral";
            string line = DialogueDatabase.GetRandom(cat, "Ek cup aur dena bhaiya!");
            SpeechBubble.Show(cust.transform, line, 4.2f, 2.42f);
        }
    }
}
