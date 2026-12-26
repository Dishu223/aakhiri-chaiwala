using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Gameplay;
using ChaiThela.World;

namespace ChaiThela.Effects
{
    /// <summary>
    /// Stylized stall & world VFX director:
    /// - Boiling bubble ring pulse + curling rising steam over active/boiling ChaiPatilas
    /// - Subtle cooking sizzle/smoke puffs over heated GasKnob burners
    /// - Soft, cozy dusk/dawn/night fog tint syncing alongside TimeCycleController
    /// - Toggleable stylized rain sheet (angled streaks, ground splash ripples, tin-roof audio filter hook)
    /// </summary>
    public class StallVFXDirector : MonoBehaviour
    {
        public static StallVFXDirector Instance { get; private set; }

        [Header("Rain Settings")]
        [SerializeField] private bool startWithRain;
        [SerializeField] private float rainAreaRadius = 18f;
        [SerializeField] private float rainHeight = 11f;

        [Header("Audio Hook")]
        [SerializeField] private bool isUnderTinRoof;

        public bool IsRaining { get; private set; }
        public bool IsUnderTinRoof => isUnderTinRoof;

        private class PatilaFX
        {
            public ChaiPatila Patila;
            public GameObject BubbleRing;
            public ParticleSystem SteamPS;
            public Material RingMat;
            public float Phase;
        }

        private class BurnerFX
        {
            public GasKnob Knob;
            public ParticleSystem SizzlePS;
        }

        private readonly Dictionary<ChaiPatila, PatilaFX> _patilaFx = new Dictionary<ChaiPatila, PatilaFX>();
        private readonly Dictionary<GasKnob, BurnerFX> _burnerFx = new Dictionary<GasKnob, BurnerFX>();
        private readonly List<ChaiPatila> _stalePatilas = new List<ChaiPatila>();
        private readonly List<GasKnob> _staleBurners = new List<GasKnob>();

        private float _scanTimer;
        private Transform _rainRoot;
        private ParticleSystem _rainStreaksPS;
        private ParticleSystem _rainSplashPS;
        private AudioSource _rainAudio;
        private AudioLowPassFilter _rainLowPass;
        private AudioClip _rainClip;
        private Material _rainStreakMat;
        private Material _rainRippleMat;
        private GameObject _puddlePreview;

        private Mesh _bubbleRingMesh;
        private Material _sizzleMat;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            _bubbleRingMesh = CreateTorusRingMesh(0.068f, 0.008f, 20);
            _sizzleMat = CreateSoftSmokeMat("Mat_BurnerSizzle", new Color(0.95f, 0.88f, 0.78f, 0.20f));

            SetupRainRig();
            SetRainActive(startWithRain);
        }

        private void Start()
        {
            ScanWorldSources();
        }

        private void Update()
        {
            _scanTimer -= Time.deltaTime;
            if (_scanTimer <= 0f)
            {
                _scanTimer = 1.25f;
                ScanWorldSources();
            }

            UpdatePatilaFX();
            UpdateBurnerFX();
            UpdateFogSync();
            UpdateRainFollowAndAudio();
        }

        /// <summary>
        /// Enables or disables the stylized rain sheet, ripples, and tin-roof audio.
        /// </summary>
        public void SetRainActive(bool active)
        {
            IsRaining = active;
            if (_rainRoot != null)
                _rainRoot.gameObject.SetActive(active);

            if (_rainStreaksPS != null)
            {
                var em = _rainStreaksPS.emission;
                em.enabled = active;
                if (active && !_rainStreaksPS.isPlaying) _rainStreaksPS.Play();
                else if (!active && _rainStreaksPS.isPlaying) _rainStreaksPS.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            if (_rainSplashPS != null)
            {
                var em = _rainSplashPS.emission;
                em.enabled = active;
                if (active && !_rainSplashPS.isPlaying) _rainSplashPS.Play();
                else if (!active && _rainSplashPS.isPlaying) _rainSplashPS.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            if (_puddlePreview != null)
                _puddlePreview.SetActive(active);

            if (_rainAudio != null)
            {
                if (active && !_rainAudio.isPlaying) _rainAudio.Play();
            }
        }

        /// <summary>
        /// Modulates the rain audio low-pass filter and subtle metallic resonance when sheltered under a tin roof.
        /// </summary>
        public void SetUnderTinRoof(bool underRoof)
        {
            isUnderTinRoof = underRoof;
        }

        private void ScanWorldSources()
        {
            // Prune destroyed patilas
            _stalePatilas.Clear();
            foreach (var kv in _patilaFx)
                if (kv.Key == null) _stalePatilas.Add(kv.Key);
            for (int i = 0; i < _stalePatilas.Count; i++)
                _patilaFx.Remove(_stalePatilas[i]);

            var patilas = FindObjectsByType<ChaiPatila>(FindObjectsSortMode.None);
            for (int i = 0; i < patilas.Length; i++)
            {
                var p = patilas[i];
                if (p == null || _patilaFx.ContainsKey(p)) continue;
                _patilaFx[p] = CreatePatilaFX(p);
            }

            // Prune destroyed gas knobs
            _staleBurners.Clear();
            foreach (var kv in _burnerFx)
                if (kv.Key == null) _staleBurners.Add(kv.Key);
            for (int i = 0; i < _staleBurners.Count; i++)
                _burnerFx.Remove(_staleBurners[i]);

            var knobs = FindObjectsByType<GasKnob>(FindObjectsSortMode.None);
            for (int i = 0; i < knobs.Length; i++)
            {
                var k = knobs[i];
                if (k == null || _burnerFx.ContainsKey(k)) continue;
                _burnerFx[k] = CreateBurnerFX(k);
            }
        }

        private PatilaFX CreatePatilaFX(ChaiPatila patila)
        {
            var fx = new PatilaFX
            {
                Patila = patila,
                Phase = Random.Range(0f, Mathf.PI * 2f)
            };

            // Boiling bubble ring
            var ringGo = new GameObject("BoilBubbleRing");
            ringGo.transform.SetParent(patila.transform, false);
            ringGo.transform.localPosition = new Vector3(0f, 0.115f, 0f);
            var mf = ringGo.AddComponent<MeshFilter>();
            mf.sharedMesh = _bubbleRingMesh;
            var mr = ringGo.AddComponent<MeshRenderer>();
            fx.RingMat = GamePalette.MakeLitTransparent("Mat_BoilBubbleRing", new Color(1f, 0.96f, 0.88f, 0.55f));
            mr.sharedMaterial = fx.RingMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ringGo.SetActive(false);
            fx.BubbleRing = ringGo;

            // Curling rising steam
            var steamGo = new GameObject("CurlingSteamFX");
            steamGo.transform.SetParent(patila.transform, false);
            steamGo.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            var ps = steamGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.18f, 0.36f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.15f);
            main.startColor = new Color(1f, 0.97f, 0.92f, 0.30f);
            main.gravityModifier = -0.04f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 28;

            var em = ps.emission;
            em.enabled = false;
            em.rateOverTime = 8f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.065f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
            vel.y = new ParticleSystem.MinMaxCurve(0f, 0.04f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);

            var sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.45f),
                new Keyframe(0.5f, 1.15f),
                new Keyframe(1f, 1.85f)));

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.95f, 0.88f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.45f, 0.2f), new GradientAlphaKey(0f, 1f) });
            colLife.color = grad;

            var psr = ps.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = ParticleTextureFactory.GetSteamMaterial();
            psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fx.SteamPS = ps;

            return fx;
        }

        private BurnerFX CreateBurnerFX(GasKnob knob)
        {
            Transform anchor = knob.FlameVisual != null ? knob.FlameVisual.transform : knob.transform;
            var sizzleGo = new GameObject("BurnerSizzleFX");
            sizzleGo.transform.SetParent(anchor, false);
            sizzleGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);

            var ps = sizzleGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.075f);
            main.startColor = new Color(1f, 0.92f, 0.82f, 0.22f);
            main.gravityModifier = -0.08f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 18;

            var em = ps.emission;
            em.enabled = false;
            em.rateOverTime = 5f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.055f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var psr = ps.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = _sizzleMat;
            psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            return new BurnerFX { Knob = knob, SizzlePS = ps };
        }

        private void UpdatePatilaFX()
        {
            foreach (var kv in _patilaFx)
            {
                var p = kv.Key;
                var fx = kv.Value;
                if (p == null) continue;

                bool boiling = p.IsHeating && p.BrewProgress > 0.35f && !p.IsBrewComplete;
                bool peak = p.IsReadyForNeedle;
                bool hotReady = p.IsBrewComplete && p.ServingsRemaining > 0;

                if (fx.BubbleRing != null)
                {
                    bool showRing = boiling || peak;
                    fx.BubbleRing.SetActive(showRing);
                    if (showRing)
                    {
                        float speed = peak ? 7.5f : Mathf.Lerp(3.2f, 6.2f, p.BrewProgress);
                        fx.Phase += Time.deltaTime * speed;
                        float pulse = 0.78f + Mathf.Abs(Mathf.Sin(fx.Phase)) * 0.32f;
                        fx.BubbleRing.transform.localScale = new Vector3(pulse, 1f, pulse);
                        float y = p.LiquidDisc != null ? p.LiquidDisc.localPosition.y + 0.006f : 0.115f;
                        fx.BubbleRing.transform.localPosition = new Vector3(0f, y, 0f);

                        if (fx.RingMat != null && fx.RingMat.HasProperty("_BaseColor"))
                        {
                            float alpha = Mathf.Lerp(0.18f, peak ? 0.72f : 0.48f, Mathf.Abs(Mathf.Cos(fx.Phase)));
                            fx.RingMat.SetColor("_BaseColor", new Color(1f, 0.96f, 0.88f, alpha));
                        }
                    }
                }

                if (fx.SteamPS != null)
                {
                    bool emit = boiling || peak || hotReady;
                    var em = fx.SteamPS.emission;
                    em.enabled = emit;
                    if (emit)
                    {
                        em.rateOverTime = peak ? 14f : boiling ? Mathf.Lerp(5f, 11f, p.BrewProgress) : 4.5f;
                        if (!fx.SteamPS.isPlaying) fx.SteamPS.Play();
                    }
                }
            }
        }

        private void UpdateBurnerFX()
        {
            foreach (var kv in _burnerFx)
            {
                var k = kv.Key;
                var fx = kv.Value;
                if (k == null || fx.SizzlePS == null) continue;

                bool active = k.IsGasOn;
                var em = fx.SizzlePS.emission;
                em.enabled = active;
                if (active && !fx.SizzlePS.isPlaying)
                    fx.SizzlePS.Play();
            }
        }

        private void UpdateFogSync()
        {
            var cycle = TimeCycleController.Instance;
            if (cycle == null) return;

            float t = cycle.Hours;
            // Subtle, cozy fog tint modulation — keeps TimeCycleController colors warm and never murky
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;

            float baseDensity = cycle.IsNight ? 0.0085f : (t >= 15.8f && t < 19.3f ? 0.0064f : 0.0046f);
            if (IsRaining)
            {
                Color rainTint = cycle.IsNight ? GamePalette.Hex("#202940") : GamePalette.Hex("#8FA0B0");
                RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, rainTint, 0.28f);
                RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, baseDensity + 0.0038f, Time.deltaTime * 2f);
            }
            else
            {
                RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, baseDensity, Time.deltaTime * 2f);
            }
        }

        private void SetupRainRig()
        {
            var rootGo = new GameObject("StylizedRainRig");
            rootGo.transform.SetParent(transform, false);
            _rainRoot = rootGo.transform;

            // Angled rain streaks
            var streaksGo = new GameObject("RainStreaks");
            streaksGo.transform.SetParent(_rainRoot, false);
            streaksGo.transform.localPosition = new Vector3(0f, rainHeight, 0f);
            streaksGo.transform.localRotation = Quaternion.Euler(8f, 0f, -6f);

            _rainStreaksPS = streaksGo.AddComponent<ParticleSystem>();
            var main = _rainStreaksPS.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(18f, 22f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.07f);
            main.startColor = new Color(0.80f, 0.89f, 0.98f, 0.48f);
            main.gravityModifier = 0.25f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 600;

            var em = _rainStreaksPS.emission;
            em.enabled = false;
            em.rateOverTime = 240f;

            var shape = _rainStreaksPS.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(rainAreaRadius * 2f, 0.5f, rainAreaRadius * 2f);

            var psr = _rainStreaksPS.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Stretch;
            psr.velocityScale = 0.055f;
            psr.lengthScale = 2.4f;
            psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _rainStreakMat = CreateSoftSmokeMat("Mat_RainStreak", new Color(0.82f, 0.91f, 1f, 0.52f));
            psr.sharedMaterial = _rainStreakMat;

            // Ground splash ripples
            var splashGo = new GameObject("RainGroundRipples");
            splashGo.transform.SetParent(_rainRoot, false);
            splashGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);

            _rainSplashPS = splashGo.AddComponent<ParticleSystem>();
            var sMain = _rainSplashPS.main;
            sMain.loop = true;
            sMain.playOnAwake = false;
            sMain.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.35f);
            sMain.startSpeed = 0f;
            sMain.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            sMain.startColor = new Color(0.82f, 0.91f, 1f, 0.34f);
            sMain.simulationSpace = ParticleSystemSimulationSpace.World;
            sMain.maxParticles = 140;

            var sEm = _rainSplashPS.emission;
            sEm.enabled = false;
            sEm.rateOverTime = 65f;

            var sShape = _rainSplashPS.shape;
            sShape.enabled = true;
            sShape.shapeType = ParticleSystemShapeType.Box;
            sShape.scale = new Vector3(rainAreaRadius * 1.4f, 0.1f, rainAreaRadius * 1.4f);

            var sSize = _rainSplashPS.sizeOverLifetime;
            sSize.enabled = true;
            sSize.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.25f, 1f, 1.8f));

            var sPsr = _rainSplashPS.GetComponent<ParticleSystemRenderer>();
            sPsr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            sPsr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _rainRippleMat = CreateSoftSmokeMat("Mat_RainRipple", new Color(0.82f, 0.91f, 1f, 0.35f));
            sPsr.sharedMaterial = _rainRippleMat;

            // Optional exported puddle FBX (gracefully skipped if missing)
            var puddleAnchor = new GameObject("RainPuddleDecal");
            puddleAnchor.transform.SetParent(_rainRoot, false);
            puddleAnchor.transform.localPosition = new Vector3(2.2f, 0.01f, -2.0f);
            var visual = BlenderAssetIntegrator.TryAttachByKey(
                puddleAnchor, "RainPuddle", Vector3.zero, Vector3.zero, 2.2f, fitByHeight: false, disablePrimitiveRenderers: true);
            if (visual != null)
            {
                _puddlePreview = puddleAnchor;
                _puddlePreview.SetActive(false);
            }
            else
            {
                Destroy(puddleAnchor);
            }

            // Procedural tin-roof rain audio loop + low-pass filter hook
            _rainAudio = rootGo.AddComponent<AudioSource>();
            _rainAudio.loop = true;
            _rainAudio.playOnAwake = false;
            _rainAudio.spatialBlend = 0f;
            _rainAudio.volume = 0f;
            _rainClip = BuildRainNoiseClip(2.4f);
            _rainAudio.clip = _rainClip;

            _rainLowPass = rootGo.AddComponent<AudioLowPassFilter>();
            _rainLowPass.cutoffFrequency = 4800f;
            _rainLowPass.lowpassResonanceQ = 1.0f;

            _rainRoot.gameObject.SetActive(false);
        }

        private void UpdateRainFollowAndAudio()
        {
            if (_rainRoot != null && Camera.main != null && IsRaining)
            {
                Vector3 camPos = Camera.main.transform.position;
                _rainRoot.position = new Vector3(camPos.x, 0f, camPos.z);
            }

            if (_rainAudio != null)
            {
                float targetVol = IsRaining ? (isUnderTinRoof ? 0.24f : 0.16f) : 0f;
                _rainAudio.volume = Mathf.MoveTowards(_rainAudio.volume, targetVol, Time.deltaTime * 0.6f);
                if (!IsRaining && _rainAudio.volume <= 0.004f && _rainAudio.isPlaying)
                    _rainAudio.Stop();
            }

            if (_rainLowPass != null)
            {
                float targetCutoff = isUnderTinRoof ? 1850f : 5200f;
                float targetQ = isUnderTinRoof ? 2.1f : 1.0f;
                _rainLowPass.cutoffFrequency = Mathf.Lerp(_rainLowPass.cutoffFrequency, targetCutoff, Time.deltaTime * 3.5f);
                _rainLowPass.lowpassResonanceQ = Mathf.Lerp(_rainLowPass.lowpassResonanceQ, targetQ, Time.deltaTime * 3.5f);
            }
        }

        private static Material CreateSoftSmokeMat(string name, Color tint)
        {
            var mat = new Material(ParticleTextureFactory.GetSteamMaterial()) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            return mat;
        }

        private static Mesh CreateTorusRingMesh(float radius, float tubeRadius, int segments)
        {
            var mesh = new Mesh { name = "BoilBubbleRing" };
            int tubeSegs = 8;
            var verts = new List<Vector3>(segments * tubeSegs);
            var tris = new List<int>(segments * tubeSegs * 6);

            for (int i = 0; i < segments; i++)
            {
                float a = (float)i / segments * Mathf.PI * 2f;
                Vector3 center = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                Vector3 radDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                for (int j = 0; j < tubeSegs; j++)
                {
                    float b = (float)j / tubeSegs * Mathf.PI * 2f;
                    verts.Add(center + radDir * (Mathf.Cos(b) * tubeRadius) + Vector3.up * (Mathf.Sin(b) * tubeRadius));
                }
            }

            for (int i = 0; i < segments; i++)
            {
                int nextI = (i + 1) % segments;
                for (int j = 0; j < tubeSegs; j++)
                {
                    int nextJ = (j + 1) % tubeSegs;
                    int i0 = i * tubeSegs + j;
                    int i1 = nextI * tubeSegs + j;
                    int i2 = nextI * tubeSegs + nextJ;
                    int i3 = i * tubeSegs + nextJ;
                    tris.Add(i0); tris.Add(i2); tris.Add(i1);
                    tris.Add(i0); tris.Add(i3); tris.Add(i2);
                }
            }

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        private static AudioClip BuildRainNoiseClip(float durationSeconds)
        {
            const int sr = 44100;
            int n = Mathf.CeilToInt(sr * durationSeconds);
            float[] data = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float white = (Random.value * 2f - 1f);
                lp += (white - lp) * 0.14f;
                // Gentle droplet ticks mixed with steady rain bed
                float tick = Random.value > 0.9992f ? (Random.value * 0.45f) : 0f;
                data[i] = Mathf.Clamp((lp * 0.65f + tick) * 0.55f, -1f, 1f);
            }
            var clip = AudioClip.Create("ProceduralRainLoop", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void OnDestroy()
        {
            if (_rainStreakMat != null) Destroy(_rainStreakMat);
            if (_rainRippleMat != null) Destroy(_rainRippleMat);
            if (_sizzleMat != null) Destroy(_sizzleMat);
            if (_bubbleRingMesh != null) Destroy(_bubbleRingMesh);
            if (_rainClip != null) Destroy(_rainClip);
            foreach (var kv in _patilaFx)
                if (kv.Value.RingMat != null) Destroy(kv.Value.RingMat);
        }
    }
}
