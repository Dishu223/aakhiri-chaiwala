using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using ChaiThela.Core;
using ChaiThela.Gameplay;
using ChaiThela.Systemic;

namespace ChaiThela.EngineTech
{
    /// <summary>
    /// Runtime Engine Tech Bootstrap for Unity 6.5 URP 17 (DX12):
    /// - Safe Ground Walkability & Player Movement Un-Trap Guard
    /// - Frustum Culling, Billboard Impostors, Object Pooling, Particle Systems
    /// - Procedural Dusk HDRI, Soft Shadows, Volumetric Fog Cones, ACES + Camera-Only Motion Blur, Fake SSS
    /// </summary>
    [DefaultExecutionOrder(-150)]
    public class ChaiEngineTechBootstrap : MonoBehaviour
    {
        public static ChaiEngineTechBootstrap Instance { get; private set; }

        [Header("Post-FX & Atmosphere")]
        public bool EnableAcesAndMotionBlur = true;
        [Range(0f, 0.25f)] public float MotionBlurIntensity = 0.16f;
        public bool EnableProceduralDuskHdri = true;
        public bool EnableVolumetricLightCones = false;

        private struct BillboardEntry
        {
            public Transform Target;
            public float MaxDistSq;
        }

        private readonly List<BillboardEntry> _billboards = new List<BillboardEntry>();
        private readonly Plane[] _frustumPlanes = new Plane[6];
        private int _frustumFrame = -1;

        private UnityEngine.Pool.ObjectPool<ParticleSystem> _steamPool;
        private UnityEngine.Pool.ObjectPool<ParticleSystem> _sparkPool;
        private Material _sharedParticleMat;
        private Texture2D _sharedParticleTex;
        private Material _volumetricConeMat;
        private Material _hdriSkyMat;
        private VolumeProfile _runtimeVolumeProfile;
        private CharacterController _cachedCC;
        private float _nextCcLookupTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            EnsureInstance();
        }

        private static void EnsureInstance()
        {
            if (Instance != null) return;
            var existing = FindFirstObjectByType<ChaiEngineTechBootstrap>();
            if (existing != null) { Instance = existing; return; }
            var go = new GameObject("[ChaiEngineTech]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<ChaiEngineTechBootstrap>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitParticlePools();
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void Start()
        {
            OnSceneReady();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            OnSceneReady();
        }

        public void OnSceneReady()
        {
            EnsureGroundWalkabilityAndFreePlayer();
            ApplyPostFXAndLighting();
            HookSceneBurnersAndLights();
            ApplySubsurfaceToVessels();
        }

        /// <summary>
        /// Ensures an unconditional 600x600 safety floor flush at y = -0.02m AND disables any
        /// accidental oversized ground BoxColliders that could encapsulate and freeze the player's CharacterController.
        /// </summary>
        private void EnsureGroundWalkabilityAndFreePlayer()
        {
            _cachedCC = FindFirstObjectByType<CharacterController>();
            Vector3 playerPos = _cachedCC != null ? _cachedCC.transform.position : Vector3.zero;
            Vector3 playerBodyCheck = playerPos + Vector3.up * 0.9f;

            // 1. Disable any enclosing or huge compound ground BoxCollider that traps the player
            var boxes = FindObjectsByType<BoxCollider>(FindObjectsSortMode.None);
            for (int i = 0; i < boxes.Length; i++)
            {
                var bc = boxes[i];
                if (bc == null || !bc.enabled || bc.isTrigger) continue;
                if (bc.gameObject.name == "ChaiThela_SafetyGroundCollider") continue;
                if (_cachedCC != null && bc.transform.IsChildOf(_cachedCC.transform)) continue;

                string n = bc.gameObject.name.ToLowerInvariant();
                bool isGroundLike = n.Contains("ground") || n.Contains("floor") || n.Contains("road") ||
                                    n.Contains("sidewalk") || n.Contains("asphalt") || n.Contains("platform") ||
                                    n.Contains("chauraha") || n.Contains("street");

                bool enclosesPlayer = bc.bounds.Contains(playerBodyCheck);
                bool hugeTallCompound = bc.bounds.size.y > 0.75f && (bc.bounds.size.x > 12f || bc.bounds.size.z > 12f);

                if (isGroundLike && (enclosesPlayer || hugeTallCompound))
                {
                    bc.enabled = false;
                    Debug.Log($"[ChaiEngineTech] Disabled enclosing ground BoxCollider on '{bc.gameObject.name}' (bounds={bc.bounds.size}) to prevent player movement freeze.");
                }
            }

            // 2. Only repair FLAT ground meshes (height <= 0.45m) whose MeshCollider is broken.
            var renderers = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                var mr = renderers[i];
                if (mr == null) continue;
                string n = mr.gameObject.name.ToLowerInvariant();
                if (!(n.Contains("ground") || n.Contains("floor") || n.Contains("road") ||
                      n.Contains("sidewalk") || n.Contains("asphalt"))) continue;
                if (mr.bounds.size.y > 0.45f) continue;

                var mc = mr.GetComponent<MeshCollider>();
                if (mc != null && (mc.sharedMesh == null || !mc.enabled))
                {
                    mc.enabled = false;
                    var bc = mr.GetComponent<BoxCollider>();
                    if (bc == null) bc = mr.gameObject.AddComponent<BoxCollider>();
                    bc.enabled = true;
                    bc.isTrigger = false;
                }
            }

            // 3. Guarantee player layer collides with Default layer (0)
            int safeLayer = 0;
            if (_cachedCC != null && Physics.GetIgnoreLayerCollision(_cachedCC.gameObject.layer, safeLayer))
                Physics.IgnoreLayerCollision(_cachedCC.gameObject.layer, safeLayer, false);

            // 4. Unconditional 600x600 safety floor flush at y = -0.02m (top face strictly below player feet)
            var safetyGo = GameObject.Find("ChaiThela_SafetyGroundCollider");
            if (safetyGo == null)
            {
                safetyGo = new GameObject("ChaiThela_SafetyGroundCollider");
                safetyGo.layer = safeLayer;
                safetyGo.transform.position = new Vector3(0f, -1.02f, 0f);
                var bc = safetyGo.AddComponent<BoxCollider>();
                bc.size = new Vector3(600f, 2.0f, 600f);
                bc.isTrigger = false;
            }
            Physics.SyncTransforms();

            // 5. Ensure CharacterController is enabled and not embedded underground
            if (_cachedCC != null)
            {
                if (!_cachedCC.enabled) _cachedCC.enabled = true;
                if (_cachedCC.transform.position.y < -0.15f)
                {
                    _cachedCC.enabled = false;
                    _cachedCC.transform.position = new Vector3(_cachedCC.transform.position.x, 0.25f, _cachedCC.transform.position.z);
                    _cachedCC.enabled = true;
                }

                var strayRb = _cachedCC.GetComponent<Rigidbody>();
                if (strayRb != null)
                {
                    strayRb.isKinematic = true;
                    strayRb.constraints = RigidbodyConstraints.None;
                }
            }
        }

        private void InitParticlePools()
        {
            Shader pShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            if (pShader == null) return;
            _sharedParticleTex = CreateSoftRadialTexture(64);
            _sharedParticleMat = new Material(pShader) { name = "Mat_PooledParticleSoft" };
            _sharedParticleMat.SetTexture("_BaseMap", _sharedParticleTex);
            if (_sharedParticleMat.HasProperty("_Surface")) _sharedParticleMat.SetFloat("_Surface", 1f);
            _sharedParticleMat.renderQueue = 3000;

            _steamPool = new UnityEngine.Pool.ObjectPool<ParticleSystem>(
                createFunc: () => CreatePooledSystem("PooledSteam", new Color(0.96f, 0.94f, 0.90f, 0.35f), 0.14f, 1.3f, 0.25f),
                actionOnGet: ps => { if (ps != null) ps.gameObject.SetActive(true); },
                actionOnRelease: ps => { if (ps != null) { ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); ps.gameObject.SetActive(false); } },
                actionOnDestroy: ps => { if (ps != null) Destroy(ps.gameObject); },
                collectionCheck: false, defaultCapacity: 8, maxSize: 32);

            _sparkPool = new UnityEngine.Pool.ObjectPool<ParticleSystem>(
                createFunc: () => CreatePooledSystem("PooledSparks", new Color(1.0f, 0.65f, 0.18f, 0.95f), 0.04f, 0.55f, 1.4f),
                actionOnGet: ps => { if (ps != null) ps.gameObject.SetActive(true); },
                actionOnRelease: ps => { if (ps != null) { ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); ps.gameObject.SetActive(false); } },
                actionOnDestroy: ps => { if (ps != null) Destroy(ps.gameObject); },
                collectionCheck: false, defaultCapacity: 8, maxSize: 32);
        }

        private ParticleSystem CreatePooledSystem(string label, Color tint, float size, float lifetime, float speed)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startColor = tint;
            main.startSize = size;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 22f;
            shape.radius = 0.06f;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = _sharedParticleMat;
            go.SetActive(false);
            return ps;
        }

        public ParticleSystem SpawnSteamBurst(Vector3 pos, float intensity = 1f)
        {
            if (_steamPool == null) return null;
            var ps = _steamPool.Get();
            ps.transform.position = pos;
            ps.Emit(Mathf.Clamp(Mathf.RoundToInt(8 * intensity), 3, 20));
            StartCoroutine(ReleaseAfter(_steamPool, ps, 1.6f));
            return ps;
        }

        public ParticleSystem SpawnSparkBurst(Vector3 pos, Color tint)
        {
            if (_sparkPool == null) return null;
            var ps = _sparkPool.Get();
            ps.transform.position = pos;
            var main = ps.main;
            main.startColor = tint;
            ps.Emit(14);
            StartCoroutine(ReleaseAfter(_sparkPool, ps, 0.8f));
            return ps;
        }

        public ParticleSystem SpawnDustPuff(Vector3 pos, float scale = 1f)
        {
            return SpawnSteamBurst(pos, scale * 0.7f);
        }

        private System.Collections.IEnumerator ReleaseAfter(UnityEngine.Pool.ObjectPool<ParticleSystem> pool, ParticleSystem ps, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (ps != null && ps.gameObject.activeSelf)
                pool.Release(ps);
        }

        public bool IsBoundsVisible(Bounds worldBounds)
        {
            Camera cam = Camera.main;
            if (cam == null) return true;
            if (_frustumFrame != Time.frameCount)
            {
                GeometryUtility.CalculateFrustumPlanes(cam, _frustumPlanes);
                _frustumFrame = Time.frameCount;
            }
            return GeometryUtility.TestPlanesAABB(_frustumPlanes, worldBounds);
        }

        public void RegisterBillboard(Transform target, float maxVisibleDist = 120f)
        {
            if (target == null) return;
            _billboards.Add(new BillboardEntry { Target = target, MaxDistSq = maxVisibleDist * maxVisibleDist });
        }

        private void LateUpdate()
        {
            if (_cachedCC == null && Time.unscaledTime >= _nextCcLookupTime)
            {
                _cachedCC = FindFirstObjectByType<CharacterController>();
                _nextCcLookupTime = Time.unscaledTime + 1.5f;
            }
            if (_cachedCC != null && _cachedCC.transform.position.y < -1.5f)
            {
                _cachedCC.enabled = false;
                _cachedCC.transform.position = new Vector3(
                    Mathf.Clamp(_cachedCC.transform.position.x, -280f, 280f),
                    0.35f,
                    Mathf.Clamp(_cachedCC.transform.position.z, -280f, 280f));
                _cachedCC.enabled = true;
            }

            if (_billboards.Count == 0) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 camPos = cam.transform.position;

            for (int i = _billboards.Count - 1; i >= 0; i--)
            {
                var b = _billboards[i];
                if (b.Target == null) { _billboards.RemoveAt(i); continue; }
                Vector3 toCam = camPos - b.Target.position;
                bool inRange = toCam.sqrMagnitude <= b.MaxDistSq;
                if (b.Target.gameObject.activeSelf != inRange)
                    b.Target.gameObject.SetActive(inRange);
                if (!inRange) continue;
                toCam.y = 0f;
                if (toCam.sqrMagnitude > 0.001f)
                    b.Target.rotation = Quaternion.LookRotation(-toCam.normalized, Vector3.up);
            }
        }

        public void ApplyPostFXAndLighting()
        {
            if (EnableProceduralDuskHdri && (RenderSettings.skybox == null || RenderSettings.skybox.name.Contains("Default-Skybox")))
            {
                Shader skySh = Shader.Find("Skybox/Panoramic");
                if (skySh != null)
                {
                    if (_hdriSkyMat == null)
                    {
                        _hdriSkyMat = new Material(skySh) { name = "Mat_ChaiDuskProceduralHDRI" };
                        _hdriSkyMat.SetTexture("_MainTex", ChaiProceduralMaterialSynth.BuildDuskHdriEquirect(512, 256));
                        _hdriSkyMat.SetFloat("_Mapping", 1f);
                        _hdriSkyMat.SetFloat("_Exposure", 1.1f);
                    }
                    RenderSettings.skybox = _hdriSkyMat;
                    RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
                    DynamicGI.UpdateEnvironment();
                }
            }

            var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                var l = lights[i];
                if (l == null || l.type == LightType.Rectangle) continue;
                if (l.shadows != LightShadows.None)
                {
                    l.shadows = LightShadows.Soft;
                    var uld = l.GetComponent<UniversalAdditionalLightData>() ?? l.gameObject.AddComponent<UniversalAdditionalLightData>();
                    uld.softShadowQuality = SoftShadowQuality.High;
                }
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            if (RenderSettings.fogDensity < 0.002f) RenderSettings.fogDensity = 0.0045f;

            if (EnableAcesAndMotionBlur)
            {
                var vol = FindFirstObjectByType<Volume>();
                if (vol == null)
                {
                    var vGo = new GameObject("ChaiEngineTech_GlobalVolume");
                    vol = vGo.AddComponent<Volume>();
                    vol.isGlobal = true;
                    vol.priority = 5f;
                    _runtimeVolumeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                    vol.sharedProfile = _runtimeVolumeProfile;
                }
                VolumeProfile prof = vol.profile != null ? vol.profile : vol.sharedProfile;
                if (prof != null)
                {
                    if (!prof.TryGet<Tonemapping>(out var tm) || tm == null)
                        tm = prof.Add<Tonemapping>(true);
                    tm.active = true;
                    tm.mode.Override(TonemappingMode.ACES);

                    if (!prof.TryGet<MotionBlur>(out var mb) || mb == null)
                        mb = prof.Add<MotionBlur>(true);
                    mb.active = true;
                    mb.mode.Override(MotionBlurMode.CameraOnly);
                    mb.quality.Override(MotionBlurQuality.Medium);
                    mb.intensity.Override(Mathf.Clamp(MotionBlurIntensity, 0f, 0.25f));
                    mb.clamp.Override(0.03f);
                }

                Camera cam = Camera.main;
                if (cam != null)
                {
                    cam.allowHDR = true;
                    var ucd = cam.GetComponent<UniversalAdditionalCameraData>();
                    if (ucd != null) ucd.renderPostProcessing = true;
                }
            }
        }

        private void HookSceneBurnersAndLights()
        {
            var burners = FindObjectsByType<ModularGasBurner>(FindObjectsSortMode.None);
            for (int i = 0; i < burners.Length; i++)
            {
                var b = burners[i];
                if (b == null) continue;
                b.OnComicGasPoof -= HandleGasPoof;
                b.OnComicGasPoof += HandleGasPoof;
            }

            if (!EnableVolumetricLightCones) return;
            var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            int added = 0;
            for (int i = 0; i < lights.Length && added < 4; i++)
            {
                var l = lights[i];
                if (l == null || l.type != LightType.Point || l.range < 3.5f) continue;
                if (l.transform.Find("VolumetricLightCone") != null) continue;
                CreateVolumetricLightCone(l.transform, l.color);
                added++;
            }
        }

        private void HandleGasPoof(ModularGasBurner burner)
        {
            Vector3 pos = burner != null ? burner.transform.position + Vector3.up * 0.12f : transform.position;
            SpawnSparkBurst(pos, new Color(1.0f, 0.55f, 0.15f, 1f));
        }

        private void ApplySubsurfaceToVessels()
        {
            var vessels = FindObjectsByType<UniversalContainer>(FindObjectsSortMode.None);
            for (int i = 0; i < vessels.Length; i++)
            {
                var uc = vessels[i];
                if (uc == null) continue;
                if (uc.Archetype == VesselArchetype.ClayKulhad)
                {
                    var mr = uc.GetComponentInChildren<MeshRenderer>();
                    if (mr != null)
                        ChaiProceduralMaterialSynth.ApplyFakeSubsurfaceTint(mr, new Color(0.72f, 0.36f, 0.21f), new Color(0.45f, 0.16f, 0.06f), 0.14f);
                }
            }
        }

        private void CreateVolumetricLightCone(Transform parent, Color lightColor)
        {
            if (_volumetricConeMat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent");
                if (sh == null) return;
                _volumetricConeMat = new Material(sh) { name = "Mat_VolumetricLightCone" };
                if (_volumetricConeMat.HasProperty("_Surface")) _volumetricConeMat.SetFloat("_Surface", 1f);
                if (_volumetricConeMat.HasProperty("_Blend")) _volumetricConeMat.SetFloat("_Blend", 2f);
                if (_volumetricConeMat.HasProperty("_SrcBlend")) _volumetricConeMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                if (_volumetricConeMat.HasProperty("_DstBlend")) _volumetricConeMat.SetFloat("_DstBlend", (float)BlendMode.One);
                if (_volumetricConeMat.HasProperty("_ZWrite")) _volumetricConeMat.SetFloat("_ZWrite", 0f);
                _volumetricConeMat.SetOverrideTag("RenderType", "Transparent");
                _volumetricConeMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _volumetricConeMat.renderQueue = (int)RenderQueue.Transparent;
            }

            var coneGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            coneGo.name = "VolumetricLightCone";
            var col = coneGo.GetComponent<Collider>();
            if (col != null) Destroy(col);
            coneGo.transform.SetParent(parent, false);
            coneGo.transform.localPosition = new Vector3(0f, -1.6f, 0f);
            coneGo.transform.localScale = new Vector3(1.8f, 1.6f, 1.8f);
            var mr = coneGo.GetComponent<MeshRenderer>();
            mr.sharedMaterial = _volumetricConeMat;
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", new Color(lightColor.r, lightColor.g, lightColor.b, 0.055f));
            mr.SetPropertyBlock(mpb);
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private static Texture2D CreateSoftRadialTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
            Color[] px = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    float a = r * r;
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (_sharedParticleMat != null) Destroy(_sharedParticleMat);
            if (_sharedParticleTex != null) Destroy(_sharedParticleTex);
            if (_volumetricConeMat != null) Destroy(_volumetricConeMat);
            if (_hdriSkyMat != null) Destroy(_hdriSkyMat);
            if (_runtimeVolumeProfile != null) Destroy(_runtimeVolumeProfile);
        }
    }
}
