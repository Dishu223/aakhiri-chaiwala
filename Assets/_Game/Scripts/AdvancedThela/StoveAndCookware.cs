using System;
using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Gameplay;
using ChaiThela.Audio;

namespace ChaiThela.Advanced
{
    public enum BuyableStoveTier
    {
        OneBurner = 1,
        TwoBurner = 2,
        ThreeBurner = 3,
        FourBurner = 4,
        FiveBurner = 5
    }

    public enum CookwareType
    {
        Patila,
        Kadhai,
        PressureCooker,
        TawaPan
    }

    public static class StoveTierCatalog
    {
        public static int GetPriceINR(BuyableStoveTier tier)
        {
            switch (tier)
            {
                case BuyableStoveTier.OneBurner:   return 1200;
                case BuyableStoveTier.TwoBurner:   return 2400;
                case BuyableStoveTier.ThreeBurner: return 3600;
                case BuyableStoveTier.FourBurner:  return 4800;
                case BuyableStoveTier.FiveBurner:  return 6200;
                default:                           return 1200;
            }
        }

        public static string GetDisplayName(BuyableStoveTier tier)
        {
            int count = (int)tier;
            return count == 1 ? "1-Burner Gas Stove" : $"{count}-Burner Commercial Stove";
        }

        public static int GetBurnerCount(BuyableStoveTier tier)
        {
            return Mathf.Clamp((int)tier, 1, 5);
        }

        public static float GetCooktopWidth(BuyableStoveTier tier)
        {
            int n = GetBurnerCount(tier);
            switch (n)
            {
                case 1:  return 0.36f;
                case 2:  return 0.64f;
                case 3:  return 0.92f;
                case 4:  return 1.20f;
                default: return 1.46f;
            }
        }
    }

    [System.Serializable]
    public class BurnerSlot
    {
        public int Index;
        public BurnerSlotInteractable Interactable;
        public Transform CookwareAnchor;
        public Transform KnobPivot;
        public Quaternion KnobBaseRot;
        public GameObject FlameRoot;
        public Vector3 FlameBaseScale;
        public Light FlameLight;
        public GameObject PlacedCookware;
        public bool HasPlacedCookware;
        public CookwareType PlacedType;
        public ParticleSystem SteamFx;
        public bool IsOn;
        public float PhaseOffset;
    }


    /// <summary>
    /// Builds detailed stylized Indian street cookware props with bottoms seated cleanly at local Y = 0.
    /// </summary>
    public static class CookwareVisualFactory
    {
        public static GameObject BuildCookware(CookwareType type, Transform parent, Vector3 localPos)
        {
            return BuildCookware(type, parent, localPos, out _);
        }

        public static GameObject BuildCookware(CookwareType type, Transform parent, Vector3 localPos, out ParticleSystem steamFx)
        {
            steamFx = null;
            switch (type)
            {
                case CookwareType.Patila:
                    return BuildPatila(parent, localPos, out steamFx);
                case CookwareType.Kadhai:
                    return BuildKadhai(parent, localPos, out steamFx);
                case CookwareType.PressureCooker:
                    return BuildPressureCooker(parent, localPos, out steamFx);
                case CookwareType.TawaPan:
                    return BuildTawaPan(parent, localPos, out steamFx);
                default:
                    return BuildPatila(parent, localPos, out steamFx);
            }
        }

        private static GameObject BuildPatila(Transform parent, Vector3 localPos, out ParticleSystem steamFx)
        {
            var root = new GameObject("Cookware_Patila");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            var steelMat = GamePalette.MakeToon("Mat_PatilaSteel", GamePalette.Steel, 0.30f, 0.42f, 0.0028f);
            var brassMat = GamePalette.MakeToon("Mat_PatilaBrass", GamePalette.Brass, 0.32f, 0.44f, 0.0022f);
            var chaiMat = GamePalette.MakeToon("Mat_PatilaChai", GamePalette.ChaiPerfect, 0.14f, 0.30f, 0f);

            // Lathe-turned classic chai patila slightly scaled for snug fit on multi-burner grate
            var mesh = ProceduralMeshFactory.CreatePatilaMesh();
            ProceduralMeshFactory.MakePart("Body", mesh, steelMat, root.transform, Vector3.zero, Vector3.zero, new Vector3(0.88f, 0.90f, 0.88f));

            // Brass bottom heat-band accent
            ProceduralMeshFactory.MakePrimitive("RimBand", PrimitiveType.Cylinder, brassMat, root.transform,
                new Vector3(0f, 0.130f, 0f), Vector3.zero, new Vector3(0.244f, 0.006f, 0.244f));

            // Simmering chai liquid surface inside
            ProceduralMeshFactory.MakePrimitive("ChaiLiquid", PrimitiveType.Cylinder, chaiMat, root.transform,
                new Vector3(0f, 0.098f, 0f), Vector3.zero, new Vector3(0.205f, 0.008f, 0.205f));

            // Tiny steel ladle handle leaning out of the patila!
            var ladle = new GameObject("RestingLadle").transform;
            ladle.SetParent(root.transform, false);
            ladle.localPosition = new Vector3(0.055f, 0.105f, 0.02f);
            ladle.localEulerAngles = new Vector3(-28f, 35f, -18f);
            ProceduralMeshFactory.MakePrimitive("Handle", PrimitiveType.Cylinder, steelMat, ladle,
                new Vector3(0f, 0.095f, 0f), Vector3.zero, new Vector3(0.010f, 0.10f, 0.010f));
            ProceduralMeshFactory.MakePrimitive("TipHook", PrimitiveType.Cube, brassMat, ladle,
                new Vector3(0f, 0.192f, 0.006f), Vector3.zero, new Vector3(0.014f, 0.018f, 0.018f));

            steamFx = AttachSoftSteam(root.transform, new Vector3(0f, 0.135f, 0f), 0.075f, 5f);
            return root;
        }

        private static GameObject BuildKadhai(Transform parent, Vector3 localPos, out ParticleSystem steamFx)
        {
            var root = new GameObject("Cookware_Kadhai");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            var ironMat = GamePalette.MakeToon("Mat_KadhaiIron", new Color(0.20f, 0.21f, 0.24f), 0.20f, 0.30f, 0.0028f);
            var brassMat = GamePalette.MakeToon("Mat_KadhaiBrass", GamePalette.Brass, 0.30f, 0.44f, 0.0022f);
            var oilMat = GamePalette.MakeToon("Mat_GoldenOil", new Color(0.95f, 0.72f, 0.18f), 0.22f, 0.65f, 0f);
            var pakodaMat = GamePalette.MakeToon("Mat_FryingSnack", GamePalette.Saffron, 0.18f, 0.08f, 0.0018f);

            // Deep curved wok/kadhai lathe profile (bottom flat at y = 0!)
            var profile = new[]
            {
                new Vector2(0.000f, 0.000f),
                new Vector2(0.052f, 0.000f),
                new Vector2(0.082f, 0.016f),
                new Vector2(0.106f, 0.044f),
                new Vector2(0.120f, 0.076f),
                new Vector2(0.128f, 0.100f),
                new Vector2(0.134f, 0.106f),
                new Vector2(0.124f, 0.109f),
                new Vector2(0.114f, 0.098f),
                new Vector2(0.096f, 0.050f),
                new Vector2(0.052f, 0.012f),
                new Vector2(0.000f, 0.010f)
            };
            var kadhaiMesh = ProceduralMeshFactory.CreateLathe("Mesh_Kadhai", profile, 26);
            ProceduralMeshFactory.MakePart("Bowl", kadhaiMesh, ironMat, root.transform, Vector3.zero, Vector3.zero, Vector3.one);

            // Hammered copper/brass bottom accent collar
            ProceduralMeshFactory.MakePrimitive("CopperBase", PrimitiveType.Cylinder, brassMat, root.transform,
                new Vector3(0f, 0.009f, 0f), Vector3.zero, new Vector3(0.136f, 0.006f, 0.136f));

            // Dual curved loop side handles with riveted brackets
            for (int side = -1; side <= 1; side += 2)
            {
                var handle = new GameObject(side < 0 ? "LoopHandle_L" : "LoopHandle_R").transform;
                handle.SetParent(root.transform, false);
                handle.localPosition = new Vector3(side * 0.126f, 0.096f, 0f);

                // Side rivet bracket
                ProceduralMeshFactory.MakePrimitive("Bracket", PrimitiveType.Cube, brassMat, handle,
                    new Vector3(side * 0.008f, -0.006f, 0f), Vector3.zero, new Vector3(0.018f, 0.018f, 0.044f));

                // 3-segment curved ear loop handle
                ProceduralMeshFactory.MakePrimitive("LoopFront", PrimitiveType.Cylinder, ironMat, handle,
                    new Vector3(side * 0.018f, 0.012f, 0.018f), new Vector3(0f, 0f, -side * 38f), new Vector3(0.011f, 0.022f, 0.011f));
                ProceduralMeshFactory.MakePrimitive("LoopBack", PrimitiveType.Cylinder, ironMat, handle,
                    new Vector3(side * 0.018f, 0.012f, -0.018f), new Vector3(0f, 0f, -side * 38f), new Vector3(0.011f, 0.022f, 0.011f));
                ProceduralMeshFactory.MakePrimitive("LoopTop", PrimitiveType.Cylinder, brassMat, handle,
                    new Vector3(side * 0.029f, 0.026f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.012f, 0.022f, 0.012f));
            }

            // Simmering golden oil pool inside
            ProceduralMeshFactory.MakePrimitive("SimmeringOil", PrimitiveType.Cylinder, oilMat, root.transform,
                new Vector3(0f, 0.068f, 0f), Vector3.zero, new Vector3(0.208f, 0.006f, 0.208f));

            // 4 tiny golden snacks sizzling in the oil
            Vector3[] bits =
            {
                new Vector3(-0.042f, 0.072f, 0.024f),
                new Vector3(0.036f, 0.072f, -0.028f),
                new Vector3(0.018f, 0.072f, 0.044f),
                new Vector3(-0.028f, 0.072f, -0.036f)
            };
            for (int i = 0; i < bits.Length; i++)
            {
                ProceduralMeshFactory.MakePrimitive($"Fritter_{i}", PrimitiveType.Sphere, pakodaMat, root.transform,
                    bits[i], new Vector3(0f, i * 42f, 0f), new Vector3(0.034f, 0.018f, 0.028f));
            }

            steamFx = AttachSoftSteam(root.transform, new Vector3(0f, 0.092f, 0f), 0.085f, 6f);
            return root;
        }

        private static GameObject BuildPressureCooker(Transform parent, Vector3 localPos, out ParticleSystem steamFx)
        {
            var root = new GameObject("Cookware_PressureCooker");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            var alumMat = GamePalette.MakeToon("Mat_CookerAluminum", new Color(0.82f, 0.85f, 0.88f), 0.34f, 0.48f, 0.0028f);
            var blackMat = GamePalette.MakeToon("Mat_CookerBakelite", new Color(0.11f, 0.11f, 0.13f), 0.12f, 0.18f, 0.0022f);
            var brassMat = GamePalette.MakeToon("Mat_CookerBrass", GamePalette.Brass, 0.36f, 0.50f, 0.002f);
            var redMat = GamePalette.MakeToon("Mat_SafetyValve", GamePalette.Vermilion, 0.18f, 0.20f, 0.001f);

            // Classic rounded-belly Indian pressure cooker lathe profile
            var bodyProfile = new[]
            {
                new Vector2(0.000f, 0.000f),
                new Vector2(0.086f, 0.000f),
                new Vector2(0.106f, 0.018f),
                new Vector2(0.114f, 0.056f),
                new Vector2(0.112f, 0.104f),
                new Vector2(0.102f, 0.128f),
                new Vector2(0.108f, 0.138f),
                new Vector2(0.100f, 0.142f),
                new Vector2(0.000f, 0.142f)
            };
            ProceduralMeshFactory.MakePart("Body", ProceduralMeshFactory.CreateLathe("Mesh_CookerBody", bodyProfile, 26),
                alumMat, root.transform, Vector3.zero, Vector3.zero, Vector3.one);

            // Rubber sealing gasket ring
            ProceduralMeshFactory.MakePrimitive("GasketRing", PrimitiveType.Cylinder, blackMat, root.transform,
                new Vector3(0f, 0.139f, 0f), Vector3.zero, new Vector3(0.218f, 0.005f, 0.218f));

            // Flared interlocking domed lid
            var lidProfile = new[]
            {
                new Vector2(0.000f, 0.143f),
                new Vector2(0.112f, 0.143f),
                new Vector2(0.110f, 0.151f),
                new Vector2(0.094f, 0.163f),
                new Vector2(0.048f, 0.171f),
                new Vector2(0.000f, 0.172f)
            };
            ProceduralMeshFactory.MakePart("Lid", ProceduralMeshFactory.CreateLathe("Mesh_CookerLid", lidProfile, 26),
                alumMat, root.transform, Vector3.zero, Vector3.zero, Vector3.one);

            // Vent pipe & iconic brass whistle weight (seeti!)
            ProceduralMeshFactory.MakePrimitive("VentStem", PrimitiveType.Cylinder, alumMat, root.transform,
                new Vector3(0f, 0.180f, 0f), Vector3.zero, new Vector3(0.015f, 0.012f, 0.015f));
            ProceduralMeshFactory.MakePrimitive("WhistleBase", PrimitiveType.Cylinder, brassMat, root.transform,
                new Vector3(0f, 0.194f, 0f), Vector3.zero, new Vector3(0.026f, 0.012f, 0.026f));
            ProceduralMeshFactory.MakePrimitive("WhistleRing", PrimitiveType.Cylinder, brassMat, root.transform,
                new Vector3(0f, 0.209f, 0f), Vector3.zero, new Vector3(0.022f, 0.006f, 0.022f));
            ProceduralMeshFactory.MakePrimitive("WhistleKnob", PrimitiveType.Sphere, brassMat, root.transform,
                new Vector3(0f, 0.218f, 0f), Vector3.zero, new Vector3(0.016f, 0.014f, 0.016f));

            // Tiny red safety valve button on lid
            ProceduralMeshFactory.MakePrimitive("SafetyValve", PrimitiveType.Cylinder, redMat, root.transform,
                new Vector3(-0.048f, 0.170f, 0.022f), Vector3.zero, new Vector3(0.014f, 0.006f, 0.014f));

            // Main long black bakelite side handle (angled toward vendor -Z/+X corner)
            var hRoot = new GameObject("MainHandle").transform;
            hRoot.SetParent(root.transform, false);
            hRoot.localPosition = new Vector3(0.106f, 0.122f, -0.020f);
            hRoot.localEulerAngles = new Vector3(0f, 20f, 0f);
            ProceduralMeshFactory.MakePrimitive("HandleTang", PrimitiveType.Cube, alumMat, hRoot,
                new Vector3(0.024f, 0.002f, 0f), Vector3.zero, new Vector3(0.052f, 0.014f, 0.026f));
            ProceduralMeshFactory.MakePrimitive("HandleGrip", PrimitiveType.Cube, blackMat, hRoot,
                new Vector3(0.088f, 0.008f, 0f), new Vector3(0f, 0f, 8f), new Vector3(0.098f, 0.024f, 0.032f));
            // Upper lid matching bar locking into main handle
            ProceduralMeshFactory.MakePrimitive("LidHandleBar", PrimitiveType.Cube, blackMat, hRoot,
                new Vector3(0.030f, 0.034f, 0f), new Vector3(0f, 0f, -14f), new Vector3(0.084f, 0.014f, 0.022f));

            // Opposite black helper loop ear handle
            ProceduralMeshFactory.MakePrimitive("HelperHandle", PrimitiveType.Cube, blackMat, root.transform,
                new Vector3(-0.118f, 0.108f, 0.022f), new Vector3(0f, 20f, 0f), new Vector3(0.028f, 0.020f, 0.056f));

            steamFx = AttachSoftSteam(root.transform, new Vector3(0f, 0.228f, 0f), 0.018f, 7f);
            return root;
        }

        private static GameObject BuildTawaPan(Transform parent, Vector3 localPos, out ParticleSystem steamFx)
        {
            var root = new GameObject("Cookware_TawaPan");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            var ironMat = GamePalette.MakeToon("Mat_TawaCastIron", new Color(0.15f, 0.15f, 0.17f), 0.16f, 0.28f, 0.0026f);
            var oiledMat = GamePalette.MakeToon("Mat_TawaCenter", new Color(0.22f, 0.21f, 0.20f), 0.22f, 0.42f, 0f);
            var brassMat = GamePalette.MakeToon("Mat_TawaBrass", GamePalette.Brass, 0.30f, 0.44f, 0.002f);
            var woodMat = GamePalette.MakeToon("Mat_TawaWoodHandle", GamePalette.AgedTeak, 0.18f, 0.10f, 0.0024f);

            // Slightly concave flat cast-iron griddle disc
            var tawaProfile = new[]
            {
                new Vector2(0.000f, 0.000f),
                new Vector2(0.095f, 0.000f),
                new Vector2(0.120f, 0.006f),
                new Vector2(0.128f, 0.018f),
                new Vector2(0.122f, 0.022f),
                new Vector2(0.108f, 0.012f),
                new Vector2(0.000f, 0.009f)
            };
            ProceduralMeshFactory.MakePart("GriddleDisc", ProceduralMeshFactory.CreateLathe("Mesh_Tawa", tawaProfile, 28),
                ironMat, root.transform, Vector3.zero, Vector3.zero, Vector3.one);

            // Seasoned shiny center circle
            ProceduralMeshFactory.MakePrimitive("SeasonedCenter", PrimitiveType.Cylinder, oiledMat, root.transform,
                new Vector3(0f, 0.010f, 0f), Vector3.zero, new Vector3(0.188f, 0.002f, 0.188f));

            // Wooden handle angled cleanly toward the vendor side (-Z)
            var hRoot = new GameObject("WoodenHandle").transform;
            hRoot.SetParent(root.transform, false);
            hRoot.localPosition = new Vector3(0f, 0.016f, -0.118f);
            hRoot.localEulerAngles = new Vector3(-12f, 0f, 0f);

            // Riveted tang bracket
            ProceduralMeshFactory.MakePrimitive("Tang", PrimitiveType.Cube, brassMat, hRoot,
                new Vector3(0f, 0.002f, -0.022f), Vector3.zero, new Vector3(0.026f, 0.008f, 0.048f));
            // Brass ferrule collar
            ProceduralMeshFactory.MakePrimitive("Ferrule", PrimitiveType.Cylinder, brassMat, hRoot,
                new Vector3(0f, 0.004f, -0.048f), new Vector3(90f, 0f, 0f), new Vector3(0.026f, 0.010f, 0.026f));
            // Turned wooden grip
            ProceduralMeshFactory.MakePrimitive("WoodGrip", PrimitiveType.Cylinder, woodMat, hRoot,
                new Vector3(0f, 0.005f, -0.108f), new Vector3(90f, 0f, 0f), new Vector3(0.028f, 0.056f, 0.028f));
            // Hanging end cap ring
            ProceduralMeshFactory.MakePrimitive("EndCap", PrimitiveType.Sphere, brassMat, hRoot,
                new Vector3(0f, 0.005f, -0.166f), Vector3.zero, new Vector3(0.022f, 0.022f, 0.016f));

            steamFx = AttachSoftSteam(root.transform, new Vector3(0f, 0.028f, 0f), 0.075f, 4f);
            return root;
        }

        private static ParticleSystem AttachSoftSteam(Transform parent, Vector3 localPos, float radius, float rate)
        {
            var go = new GameObject("SteamFX");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.startColor = new Color(1f, 0.98f, 0.94f, 0.34f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 24;

            var emission = ps.emission;
            emission.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;

            var sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.45f, 1f, 1.8f));

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.65f, 0.25f), new GradientAlphaKey(0f, 1f) });
            colLife.color = grad;

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = ParticleTextureFactory.GetSteamMaterial();
            psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            psr.receiveShadows = false;

            return ps;
        }
    }
}
