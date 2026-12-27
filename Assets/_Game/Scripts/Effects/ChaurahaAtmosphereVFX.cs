using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using ChaiThela.Core;
using ChaiThela.Gameplay;
using ChaiThela.World;

namespace ChaiThela.Effects
{
    /// <summary>
    /// Ultra-low-cost, high-craft URP 17 ambient particle & atmosphere director for Indian Chauraha:
    /// 1. Golden Sunbeam Dust Motes (dawn/day/golden dusk)
    /// 2. Drifting Neem Tree Leaves (custom leaf sprite, gentle flutter)
    /// 3. Streetlamp Moth / Firefly Swarms (dusk & night around lamps)
    /// 4. Warm Additive Lamp Halo Sprites (1-quad volumetric glow under lamps)
    /// 5. Agarbatti (Incense) Curling Smoke Wisp (near stall / Tulsi planter)
    /// 6. Warm Brass Diya / Stall Micro-Embers (dusk & night)
    /// 7. Festive Marigold Petal Breeze (custom petal sprite)
    /// 8. Low Dawn & Night Crossroads Mist Wisps
    /// All systems cap maxParticles <= 32, disable shadows, and share cached procedural textures.
    /// </summary>
    public class ChaurahaAtmosphereVFX : MonoBehaviour
    {
        public static ChaurahaAtmosphereVFX Instance { get; private set; }

        [Header("Global Toggles")]
        public bool EnableDayMotes = true;
        public bool EnableNeemLeaves = true;
        public bool EnableNightFirefliesAndHalos = true;
        public bool EnableAgarbattiAndEmbers = true;
        public bool EnableMarigoldPetals = true;
        public bool EnableLowMist = true;

        private Transform _vfxRoot;
        private ParticleSystem _dustMotesPS;
        private ParticleSystem _marigoldPS;
        private ParticleSystem _lowMistPS;
        private readonly List<ParticleSystem> _leafSystems = new List<ParticleSystem>();
        private readonly List<ParticleSystem> _fireflySystems = new List<ParticleSystem>();
        private readonly List<ParticleSystem> _haloSystems = new List<ParticleSystem>();
        private readonly List<ParticleSystem> _emberSystems = new List<ParticleSystem>();
        private readonly List<ParticleSystem> _incenseSystems = new List<ParticleSystem>();

        // Cached procedural sprites & materials (zero per-frame allocs!)
        private static Texture2D _softGlowTex;
        private static Texture2D _leafTex;
        private static Texture2D _petalTex;
        private static Material _moteMat;
        private static Material _leafMat;
        private static Material _petalMat;
        private static Material _fireflyMat;
        private static Material _haloMat;
        private static Material _incenseMat;
        private static Material _emberMat;
        private static Material _mistMat;

        private float _syncTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            BuildAllAtmosphereSystems();
            SyncWithTimeOfDay(force: true);
        }

        private void Update()
        {
            _syncTimer -= Time.deltaTime;
            if (_syncTimer <= 0f)
            {
                _syncTimer = 0.5f;
                SyncWithTimeOfDay(force: false);
            }
        }

        private void BuildAllAtmosphereSystems()
        {
            if (_vfxRoot != null) return;
            var rootGo = new GameObject("ChaurahaAtmosphereVFX_Root");
            rootGo.transform.SetParent(transform, false);
            _vfxRoot = rootGo.transform;

            Vector3 stallPos = ThelaController.Instance != null
                ? ThelaController.Instance.transform.position
                : new Vector3(-9.8f, 0.16f, 10.2f);

            // 1. Golden Sunbeam Dust Motes around stall & chauraha corner
            if (EnableDayMotes)
                _dustMotesPS = CreateDustMotes(stallPos + new Vector3(0f, 1.8f, 0f));

            // 2. Drifting Neem Leaves from every NeemTree in scene (capped at 4 nearest trees)
            if (EnableNeemLeaves)
            {
                var trees = FindWorldObjectsByPrefix("NeemTree", 4);
                for (int i = 0; i < trees.Count; i++)
                    _leafSystems.Add(CreateNeemLeaves(trees[i].position + new Vector3(0f, 3.6f, 0f), i));
            }

            // 3 & 4. Streetlamp Fireflies & 1-Quad Warm Additive Lamp Halos (snapped strictly to real bulb/light transforms!)
            if (EnableNightFirefliesAndHalos)
            {
                var lamps = FindWorldObjectsByPrefix("StreetLamp", 6);
                for (int i = 0; i < lamps.Count; i++)
                {
                    Transform bulbTf = FindBulbAnchor(lamps[i]);
                    if (bulbTf == null) continue;
                    Vector3 bulbPos = bulbTf.position;
                    _fireflySystems.Add(CreateLampFireflies(bulbPos, i));
                    _haloSystems.Add(CreateLampHalo(bulbPos, 2.0f, i));
                }

                // Only place a stall overhead halo if a real stall overhead light exists in the scene
                var stallLight = FindStallOverheadLight(stallPos);
                if (stallLight != null)
                    _haloSystems.Add(CreateLampHalo(stallLight.transform.position, 1.1f, 99));
            }

            // 5 & 6. Agarbatti Incense Smoke & Brass Diya Warm Embers (ONLY if those props actually exist in scene — no floating lights!)
            if (EnableAgarbattiAndEmbers)
            {
                var tulsi = FindWorldObjectsByPrefix("Env_TulsiPlanterPedestal", 2);
                for (int i = 0; i < tulsi.Count; i++)
                    _incenseSystems.Add(CreateAgarbattiWisp(tulsi[i].position + new Vector3(0f, 0.85f, 0.14f), i));

                var diyas = FindWorldObjectsByPrefix("Env_BrassDiyaLampStand", 2);
                for (int i = 0; i < diyas.Count; i++)
                    _emberSystems.Add(CreateWarmEmbers(diyas[i].position + new Vector3(0f, 0.88f, 0f), i));
            }

            // 7. Festive Marigold Petal Breeze near the stall corner
            if (EnableMarigoldPetals)
                _marigoldPS = CreateMarigoldPetals(stallPos + new Vector3(0.5f, 2.4f, -0.5f));

            // 8. Low Crossroads Atmospheric Mist (dawn & quiet night)
            if (EnableLowMist)
                _lowMistPS = CreateLowMist(stallPos + new Vector3(4.5f, 0.45f, -5.5f));
        }

        private void SyncWithTimeOfDay(bool force)
        {
            float hours = TimeCycleController.Instance != null ? TimeCycleController.Instance.Hours : 17.0f;
            bool isNightOrLateDusk = hours < 6.0f || hours >= 17.6f;
            bool isDayOrGolden = hours >= 6.0f && hours < 19.0f;
            bool isDawnOrNight = hours < 7.2f || hours >= 20.0f;

            SetEmission(_dustMotesPS, isDayOrGolden);
            SetEmission(_lowMistPS, isDawnOrNight);

            for (int i = 0; i < _fireflySystems.Count; i++)
                SetEmission(_fireflySystems[i], isNightOrLateDusk);
            for (int i = 0; i < _haloSystems.Count; i++)
                SetEmission(_haloSystems[i], isNightOrLateDusk);
            for (int i = 0; i < _emberSystems.Count; i++)
                SetEmission(_emberSystems[i], isNightOrLateDusk);
        }

        private static void SetEmission(ParticleSystem ps, bool enabled)
        {
            if (ps == null) return;
            var em = ps.emission;
            if (em.enabled != enabled)
            {
                em.enabled = enabled;
                if (enabled && !ps.isPlaying) ps.Play();
            }
        }

        private static List<Transform> FindWorldObjectsByPrefix(string prefix, int maxCount)
        {
            var result = new List<Transform>(maxCount);
            var world = GameObject.Find("World_IndianChauraha");
            Transform root = world != null ? world.transform : null;
            if (root == null) return result;

            var all = root.GetComponentsInChildren<Transform>(false);
            for (int i = 0; i < all.Length && result.Count < maxCount; i++)
            {
                if (all[i] != null && all[i].name.StartsWith(prefix))
                    result.Add(all[i]);
            }
            return result;
        }

        // ==================== PARTICLE SYSTEM BUILDERS (ZERO SHADOWS, ULTRA-LOW CAP) ====================

        private ParticleSystem CreateBasePS(string name, Vector3 worldPos, Material mat, int maxParticles)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_vfxRoot, false);
            go.transform.position = worldPos;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.maxParticles = maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = true;

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.material = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            return ps;
        }

        private ParticleSystem CreateDustMotes(Vector3 pos)
        {
            var ps = CreateBasePS("VFX_GoldenDustMotes", pos, GetMoteMat(), 32);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 8.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.03f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.065f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.88f, 0.60f, 0.45f), new Color(1f, 0.96f, 0.80f, 0.65f));
            main.gravityModifier = -0.005f;

            var em = ps.emission;
            em.rateOverTime = 5f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(8.0f, 3.2f, 8.0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeInOutGradient();

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.12f;
            noise.frequency = 0.35f;
            return ps;
        }

        private ParticleSystem CreateNeemLeaves(Vector3 pos, int idx)
        {
            var ps = CreateBasePS($"VFX_NeemLeaves_{idx}", pos, GetLeafMat(), 16);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.16f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.32f, 0.62f, 0.28f, 0.92f), new Color(0.68f, 0.62f, 0.26f, 0.92f));
            main.gravityModifier = 0.055f;

            var em = ps.emission;
            em.rateOverTime = 1.8f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 2.1f;

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-1.4f, 1.4f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.45f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeInOutGradient();
            return ps;
        }

        private ParticleSystem CreateLampFireflies(Vector3 pos, int idx)
        {
            var ps = CreateBasePS($"VFX_LampFireflies_{idx}", pos, GetFireflyMat(), 14);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 4.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.42f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.07f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.84f, 0.42f, 0.85f), new Color(1f, 0.95f, 0.72f, 0.95f));

            var em = ps.emission;
            em.rateOverTime = 3.5f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.65f;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.55f;
            noise.frequency = 1.1f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeInOutGradient();
            return ps;
        }

        private ParticleSystem CreateLampHalo(Vector3 pos, float size, int idx)
        {
            var ps = CreateBasePS($"VFX_LampHalo_{idx}", pos, GetHaloMat(), 2);
            var main = ps.main;
            main.startLifetime = 10f;
            main.startSpeed = 0f;
            main.startSize = size;
            main.startColor = new Color(1f, 0.76f, 0.42f, 0.22f);

            var em = ps.emission;
            em.rateOverTime = 0.25f;

            var sh = ps.shape;
            sh.enabled = false;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeInOutGradient();
            return ps;
        }

        private ParticleSystem CreateAgarbattiWisp(Vector3 pos, int idx)
        {
            var ps = CreateBasePS($"VFX_AgarbattiSmoke_{idx}", pos, GetIncenseMat(), 22);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.8f, 4.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.14f, 0.22f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            main.startColor = new Color(0.92f, 0.90f, 0.96f, 0.22f);
            main.gravityModifier = -0.025f;

            var em = ps.emission;
            em.rateOverTime = 5.5f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 6f;
            sh.radius = 0.015f;

            var sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.4f, 1f, 2.2f));

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.16f;
            noise.frequency = 0.75f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeInOutGradient();
            return ps;
        }

        private ParticleSystem CreateWarmEmbers(Vector3 pos, int idx)
        {
            var ps = CreateBasePS($"VFX_WarmEmbers_{idx}", pos, GetEmberMat(), 14);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.16f, 0.34f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.038f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.56f, 0.14f, 0.95f), new Color(1f, 0.85f, 0.35f, 0.95f));
            main.gravityModifier = -0.04f;

            var em = ps.emission;
            em.rateOverTime = 4.2f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 18f;
            sh.radius = 0.05f;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.24f;
            noise.frequency = 1.3f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeInOutGradient();
            return ps;
        }

        private ParticleSystem CreateMarigoldPetals(Vector3 pos)
        {
            var ps = CreateBasePS("VFX_MarigoldPetals", pos, GetPetalMat(), 14);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.2f, 6.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.20f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.085f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.62f, 0.10f, 0.92f), new Color(1f, 0.78f, 0.16f, 0.92f));
            main.gravityModifier = 0.045f;

            var em = ps.emission;
            em.rateOverTime = 1.6f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(4.5f, 1.2f, 4.5f);

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-2.0f, 2.0f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.28f;
            noise.frequency = 0.55f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeInOutGradient();
            return ps;
        }

        private ParticleSystem CreateLowMist(Vector3 pos)
        {
            var ps = CreateBasePS("VFX_LowGroundMist", pos, GetMistMat(), 12);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(7.0f, 11.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
            main.startSize = new ParticleSystem.MinMaxCurve(2.2f, 3.8f);
            main.startColor = new Color(0.86f, 0.84f, 0.82f, 0.09f);

            var em = ps.emission;
            em.rateOverTime = 1.1f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(14f, 0.4f, 14f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeInOutGradient();
            return ps;
        }

        private static ParticleSystem.MinMaxGradient FadeInOutGradient()
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.78f), new GradientAlphaKey(0f, 1f) }
            );
            return new ParticleSystem.MinMaxGradient(g);
        }

        // ==================== PROCEDURAL SPRITES & URP PARTICLE MATERIALS ====================

        private static Texture2D GetSoftGlowTexture()
        {
            if (_softGlowTex != null) return _softGlowTex;
            const int sz = 64;
            _softGlowTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            float half = sz * 0.5f;
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dy = (y + 0.5f - half) / half;
                float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                float a = d * d * d;
                _softGlowTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            _softGlowTex.Apply();
            return _softGlowTex;
        }

        private static Texture2D GetLeafTexture()
        {
            if (_leafTex != null) return _leafTex;
            const int sz = 64;
            _leafTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float u = (x + 0.5f) / sz * 2f - 1f;
                float v = (y + 0.5f) / sz * 2f - 1f;
                // Tapered neem leaf silhouette: width narrows cleanly toward both tips
                float maxHalfW = 0.42f * Mathf.Clamp01(1f - v * v);
                float edge = maxHalfW - Mathf.Abs(u);
                float a = Mathf.Clamp01(edge * 14f);
                float vein = Mathf.Abs(u) < 0.04f ? 0.85f : 1f;
                _leafTex.SetPixel(x, y, new Color(vein, vein, vein, a));
            }
            _leafTex.Apply();
            return _leafTex;
        }

        private static Texture2D GetPetalTexture()
        {
            if (_petalTex != null) return _petalTex;
            const int sz = 64;
            _petalTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float u = (x + 0.5f) / sz * 2f - 1f;
                float v = (y + 0.5f) / sz * 2f - 1f;
                float d = (u * u) / 0.38f + (v * v) / 0.68f;
                float a = Mathf.Clamp01((1f - d) * 6f);
                _petalTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            _petalTex.Apply();
            return _petalTex;
        }

        private static Material CreateParticleMat(string name, Texture2D tex, Color tint, bool additive)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                       ?? Shader.Find("Particles/Standard Unlit")
                       ?? Shader.Find("Universal Render Pipeline/Unlit");
            var mat = new Material(s) { name = name };
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f);
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            if (mat.HasProperty("_SrcBlendAlpha")) mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (mat.HasProperty("_DstBlendAlpha")) mat.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHAMODULATE_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            return mat;
        }

        private static Material GetMoteMat() => _moteMat ??= CreateParticleMat("Mat_VFX_DustMote", GetSoftGlowTexture(), Color.white, true);
        private static Material GetLeafMat() => _leafMat ??= CreateParticleMat("Mat_VFX_NeemLeaf", GetLeafTexture(), Color.white, false);
        private static Material GetPetalMat() => _petalMat ??= CreateParticleMat("Mat_VFX_MarigoldPetal", GetPetalTexture(), Color.white, false);
        private static Material GetFireflyMat() => _fireflyMat ??= CreateParticleMat("Mat_VFX_Firefly", GetSoftGlowTexture(), Color.white, true);
        private static Material GetHaloMat() => _haloMat ??= CreateParticleMat("Mat_VFX_LampHalo", GetSoftGlowTexture(), Color.white, true);
        private static Material GetIncenseMat() => _incenseMat ??= CreateParticleMat("Mat_VFX_Incense", ParticleTextureFactory.GetSoftPuffTexture(), Color.white, false);
        private static Material GetEmberMat() => _emberMat ??= CreateParticleMat("Mat_VFX_Ember", GetSoftGlowTexture(), Color.white, true);
        private static Material GetMistMat() => _mistMat ??= CreateParticleMat("Mat_VFX_LowMist", ParticleTextureFactory.GetSoftPuffTexture(), Color.white, false);

        private static Transform FindBulbAnchor(Transform lampRoot)
        {
            if (lampRoot == null) return null;
            var light = lampRoot.GetComponentInChildren<Light>(false);
            if (light != null) return light.transform;

            var children = lampRoot.GetComponentsInChildren<Transform>(false);
            for (int i = 0; i < children.Length; i++)
            {
                string n = children[i].name.ToLowerInvariant();
                if (n.Contains("bulb") || n.Contains("head") || n.Contains("glow") || n.Contains("fixture"))
                    return children[i];
            }
            return null;
        }

        private static Light FindStallOverheadLight(Vector3 stallPos)
        {
#if UNITY_6000_4_OR_NEWER
            var lights = FindObjectsByType<Light>();
#else
            var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
#endif
            Light best = null;
            float bestDist = 2.5f;
            for (int i = 0; i < lights.Length; i++)
            {
                var l = lights[i];
                if (l == null || !l.enabled || l.type == LightType.Directional) continue;
                float d = Vector3.Distance(l.transform.position, stallPos + Vector3.up * 1.5f);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = l;
                }
            }
            return best;
        }
    }
}
