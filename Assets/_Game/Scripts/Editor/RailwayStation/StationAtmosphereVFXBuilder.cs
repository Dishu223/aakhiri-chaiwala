#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ChaiThela.EditorTools.RailwayStation
{
    /// <summary>
    /// Procedural atmospheric Particle Systems for Chai Junction (zero external sprites):
    /// 1. Warm curling Chai Kettle Steam at PF1 Chai Prime Bay
    /// 2. WDM-3A Diesel Locomotive exhaust haze on Track 3
    /// 3. Floating Golden Dust Motes drifting through platform canopy volumetric pools
    /// 4. Evening Moths / Insects fluttering around fluorescent platform lights
    /// </summary>
    public static class StationAtmosphereVFXBuilder
    {
        public static void Build(Transform parent)
        {
            var vfxRoot = new GameObject("Station_Atmosphere_Particles");
            vfxRoot.transform.SetParent(parent, false);

            var softSprite = EnsureSoftParticleTexture();
            var steamMat   = EnsureParticleMat("Mat_Particle_SteamAlpha", softSprite, additive: false);
            var glowMat    = EnsureParticleMat("Mat_Particle_GlowAdditive", softSprite, additive: true);

            // 1. PF1 Chai Kettle Steam (Hero Chai Bay around X = 0, Z = -5.6)
            CreateChaiSteam(vfxRoot.transform, new Vector3(0.4f, 2.05f, -5.8f), steamMat);

            // 2. WDM-3A Diesel Locomotive Exhaust Stack on Track 3 (X = -32.85, Z = +24.2)
            CreateDieselExhaust(vfxRoot.transform, new Vector3(-31.5f, 4.45f, 24.2f), steamMat);

            // 3. Golden Dust Motes drifting through key platform bays
            CreateDustMotes(vfxRoot.transform, "VFX_DustMotes_PF1_ChaiBay", new Vector3(0f, 3.2f, -4.5f), new Vector3(24f, 3.2f, 6.5f), glowMat);
            CreateDustMotes(vfxRoot.transform, "VFX_DustMotes_PF23_Island", new Vector3(0f, 3.2f, 15.8f), new Vector3(32f, 3.2f, 8.5f), glowMat);

            // 4. Evening Moths orbiting warm canopy lamps & forecourt portico lights
            Vector3[] lampPositions =
            {
                new Vector3( 0f,   4.35f, -5.2f),
                new Vector3(-16f,  4.35f, -5.2f),
                new Vector3( 16f,  4.35f, -5.2f),
                new Vector3( 0f,   4.45f, 15.8f),
                new Vector3(-24f,  4.45f, 15.8f),
                new Vector3( 0f,   6.20f, -24.0f),
            };
            for (int i = 0; i < lampPositions.Length; i++)
                CreateLampMoths(vfxRoot.transform, $"VFX_LampMoths_{i + 1:00}", lampPositions[i], glowMat);
        }

        private static void CreateChaiSteam(Transform parent, Vector3 pos, Material mat)
        {
            var go = new GameObject("VFX_ChaiKettle_Steam");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.52f);
            main.startColor = new Color(1.0f, 0.94f, 0.84f, 0.28f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 80;

            var emission = ps.emission;
            emission.rateOverTime = 14f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 14f;
            shape.radius = 0.22f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 2.4f));

            var colOverLifetime = ps.colorOverLifetime;
            colOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.92f, 0.80f), 0f), new GradientColorKey(new Color(0.95f, 0.88f, 0.82f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.32f, 0.2f), new GradientAlphaKey(0f, 1f) });
            colOverLifetime.color = grad;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.22f;
            noise.frequency = 0.8f;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
        }

        private static void CreateDieselExhaust(Transform parent, Vector3 pos, Material mat)
        {
            var go = new GameObject("VFX_WDM3A_DieselExhaust");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.2f, 5.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.1f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.65f, 1.15f);
            main.startColor = new Color(0.42f, 0.40f, 0.44f, 0.22f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 90;

            var emission = ps.emission;
            emission.rateOverTime = 12f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.28f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 3.6f));

            var colOverLifetime = ps.colorOverLifetime;
            colOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(0.35f, 0.34f, 0.38f), 0f), new GradientColorKey(new Color(0.55f, 0.48f, 0.50f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.24f, 0.18f), new GradientAlphaKey(0f, 1f) });
            colOverLifetime.color = grad;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(0.45f); // gentle evening breeze drift

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
        }

        private static void CreateDustMotes(Transform parent, string name, Vector3 pos, Vector3 boxScale, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5.0f, 9.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.085f);
            main.startColor = new Color(1.0f, 0.82f, 0.48f, 0.42f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 180;

            var emission = ps.emission;
            emission.rateOverTime = 22f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxScale;

            var colOverLifetime = ps.colorOverLifetime;
            colOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.84f, 0.52f), 0f), new GradientColorKey(new Color(1f, 0.72f, 0.38f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.48f, 0.35f), new GradientAlphaKey(0.42f, 0.75f), new GradientAlphaKey(0f, 1f) });
            colOverLifetime.color = grad;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.18f;
            noise.frequency = 0.45f;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
        }

        private static void CreateLampMoths(Transform parent, string name, Vector3 pos, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.055f);
            main.startColor = new Color(1.0f, 0.90f, 0.65f, 0.75f);
            main.maxParticles = 24;

            var emission = ps.emission;
            emission.rateOverTime = 7f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.55f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.orbitalY = new ParticleSystem.MinMaxCurve(2.2f);
            vel.radial = new ParticleSystem.MinMaxCurve(-0.18f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.45f;
            noise.frequency = 2.4f;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
        }

        private static Texture2D EnsureSoftParticleTexture()
        {
            Directory.CreateDirectory(StationMaterialBank.TexDir);
            string path = $"{StationMaterialBank.TexDir}/Tex_SoftParticle.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;

            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = (x - c) / c;
                float dy = (y - c) / c;
                float d2 = dx * dx + dy * dy;
                float a = Mathf.Exp(-d2 * 3.8f) * Mathf.Clamp01(1f - d2);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material EnsureParticleMat(string name, Texture2D sprite, bool additive)
        {
            Directory.CreateDirectory(StationMaterialBank.MatDir);
            string path = $"{StationMaterialBank.MatDir}/{name}.mat";
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(sh) { name = name }; AssetDatabase.CreateAsset(mat, path); }
            else { mat.shader = sh; }

            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", sprite);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", sprite);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
            if (mat.HasProperty("_Blend"))   mat.SetFloat("_Blend", additive ? 2f : 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (additive) mat.EnableKeyword("_BLENDMODE_ADD");
            else mat.DisableKeyword("_BLENDMODE_ADD");
            mat.renderQueue = (int)RenderQueue.Transparent + 10;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
#endif
