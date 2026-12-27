using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Gameplay;
using ChaiThela.Sprint1;

namespace ChaiThela.Effects
{
    /// <summary>
    /// Additive, zero-breaking-change tactile feel & juice director for Aakhiri Chai (Unity 6.5, URP 17).
    /// - Rest-pose-safe Patila micro-rattle during boiling peak & boil-over grace countdown.
    /// - Drift-free additive CameraPivot micro-impulses (landing dip, strafe roll, pour roll, thak-thak kick).
    /// - Pooled URP particle bursts (wet tea-leaf dump, glossy liquid splashes, strained gold sparkles).
    /// - Dedicated soft-limited micro-foley audio layer (thak-thak double rim smack, boil warning tick).
    /// </summary>
    public class ChaiFeelJuiceDirector : MonoBehaviour
    {
        public static ChaiFeelJuiceDirector Instance { get; private set; }

        [Header("Camera Micro-Feel")]
        [SerializeField] private float maxStrafeRollDeg = 1.6f;
        [SerializeField] private float strafeRollSmooth = 10f;
        [SerializeField] private float impulseDecay = 12f;

        private struct PatilaTrackState
        {
            public GrabbableItem Grab;
            public bool WasReadyForNeedle;
            public bool WasBrewComplete;
            public Vector3 RestLocalPos;
            public bool HasRestPos;
            public bool IsRattling;
        }

        private readonly Dictionary<ChaiPatila, PatilaTrackState> _patilaStates = new Dictionary<ChaiPatila, PatilaTrackState>();
        private readonly List<ChaiPatila> _stalePatilas = new List<ChaiPatila>();
        private float _patilaScanTimer;

        // Additive camera rig (always subtracted before re-applying so PlayerController never drifts!)
        private Transform _camPivot;
        private Vector3 _lastAppliedPosOffset;
        private Vector3 _lastAppliedEulerOffset;
        private Vector3 _impulseEuler;
        private float _impulsePosY;
        private float _currentStrafeRoll;
        private bool _wasGrounded = true;
        private float _lastAirVelY;

        // Pooled URP particle systems + shared texture/material
        private Texture2D _softDotTex;
        private Material _leafMat;
        private Material _sparkMat;
        private Material _splashMat;
        private ParticleSystem _leafBurstPS;
        private ParticleSystem _sparkBurstPS;
        private ParticleSystem _splashBurstPS;

        // Soft-limited procedural micro-foley
        private AudioSource _foleySrcA;
        private AudioSource _foleySrcB;
        private AudioClip _thakClip;
        private AudioClip _warnTickClip;
        private float _warnTickTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("ChaiFeelJuiceDirector");
            DontDestroyOnLoad(go);
            go.AddComponent<ChaiFeelJuiceDirector>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            SetupParticlePools();
            SetupFoleyAudio();
        }

        private void OnEnable()
        {
            ChaiPatila.OnChaiPoured += HandleChaiPoured;
            ChanniStrainer.OnTeaStrained += HandleTeaStrained;
            ChanniStrainer.OnChanniEmptied += HandleChanniEmptied;
        }

        private void OnDisable()
        {
            ChaiPatila.OnChaiPoured -= HandleChaiPoured;
            ChanniStrainer.OnTeaStrained -= HandleTeaStrained;
            ChanniStrainer.OnChanniEmptied -= HandleChanniEmptied;
            RestoreAllPatilaPositions();
            ClearCameraOffset();
        }

        private void OnDestroy()
        {
            if (_softDotTex != null) Destroy(_softDotTex);
            if (_leafMat != null) Destroy(_leafMat);
            if (_sparkMat != null) Destroy(_sparkMat);
            if (_splashMat != null) Destroy(_splashMat);
            if (_thakClip != null) Destroy(_thakClip);
            if (_warnTickClip != null) Destroy(_warnTickClip);
            if (Instance == this) Instance = null;
        }

        private void LateUpdate()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            UpdatePatilaTensionAndRattle(dt);
            UpdateCameraFeel(dt);
        }

        private void HandleChaiPoured(ChaiPatila patila, CupItem cup, bool wasStrained)
        {
            // Subtle tactile pour roll impulse
            AddCameraImpulse(new Vector3(0.45f, 0f, 0.35f), -0.004f);

            if (cup != null)
            {
                Vector3 splashPos = cup.transform.position + Vector3.up * 0.09f;
                Color tint = wasStrained ? new Color(0.76f, 0.42f, 0.16f, 0.92f) : new Color(0.68f, 0.36f, 0.14f, 0.92f);
                EmitLiquidSplash(splashPos, tint);
                if (wasStrained) EmitGoldSparks(splashPos + Vector3.up * 0.02f, 10);
            }
        }

        private void HandleTeaStrained(ChanniStrainer channi, CupItem cup, float residue)
        {
            Vector3 pos = cup != null
                ? cup.transform.position + Vector3.up * 0.11f
                : (channi != null ? channi.transform.position : transform.position);
            EmitGoldSparks(pos, 12);
            AddCameraImpulse(new Vector3(-0.35f, 0f, 0f), 0.002f);
        }

        private void HandleChanniEmptied(ChanniStrainer channi)
        {
            Vector3 pos = channi != null ? channi.transform.position + Vector3.down * 0.02f : transform.position;
            EmitLeafDump(pos);
            PlayThakThak();
            AddCameraImpulse(new Vector3(-0.75f, 0f, 0.25f), -0.010f);
        }

        public void AddCameraImpulse(Vector3 eulerDeg, float posY)
        {
            _impulseEuler += eulerDeg;
            _impulsePosY += posY;
            _impulseEuler.x = Mathf.Clamp(_impulseEuler.x, -4f, 4f);
            _impulseEuler.z = Mathf.Clamp(_impulseEuler.z, -4f, 4f);
            _impulsePosY = Mathf.Clamp(_impulsePosY, -0.09f, 0.03f);
        }

        private void UpdatePatilaTensionAndRattle(float dt)
        {
            _patilaScanTimer -= dt;
            if (_patilaScanTimer <= 0f)
            {
                _patilaScanTimer = 1.0f;
                _stalePatilas.Clear();
                foreach (var kv in _patilaStates)
                    if (kv.Key == null) _stalePatilas.Add(kv.Key);
                for (int i = 0; i < _stalePatilas.Count; i++)
                    _patilaStates.Remove(_stalePatilas[i]);

#if UNITY_6000_4_OR_NEWER
                var patilas = FindObjectsByType<ChaiPatila>();
#else
                var patilas = FindObjectsByType<ChaiPatila>(FindObjectsSortMode.None);
#endif
                for (int i = 0; i < patilas.Length; i++)
                {
                    var p = patilas[i];
                    if (p == null || _patilaStates.ContainsKey(p)) continue;
                    var grab = p.GetComponent<GrabbableItem>();
                    _patilaStates[p] = new PatilaTrackState
                    {
                        Grab = grab,
                        WasReadyForNeedle = p.IsReadyForNeedle,
                        WasBrewComplete = p.IsBrewComplete,
                        RestLocalPos = p.transform.localPosition,
                        HasRestPos = grab == null || !grab.IsHeld
                    };
                }
            }

            bool anyUrgent = false;
            var keys = new List<ChaiPatila>(_patilaStates.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                var p = keys[i];
                if (p == null) continue;
                var st = _patilaStates[p];

                // Transition: just hit boil peak!
                if (p.IsReadyForNeedle && !st.WasReadyForNeedle)
                {
                    PlayWarnTick(1.0f);
                    EmitGoldSparks(p.transform.position + Vector3.up * 0.14f, 8);
                }
                // Transition: brew completed!
                if (p.IsBrewComplete && !st.WasBrewComplete)
                {
                    if (p.FinalQuality == ChaiThela.Domain.BrewQuality.Perfect)
                    {
                        AddCameraImpulse(new Vector3(-0.8f, 0f, 0f), 0.008f);
                        EmitGoldSparks(p.transform.position + Vector3.up * 0.15f, 18);
                    }
                    else if (p.FinalQuality == ChaiThela.Domain.BrewQuality.Bad)
                    {
                        AddCameraImpulse(new Vector3(1.1f, 0f, 1.4f), -0.014f);
                    }
                }

                st.WasReadyForNeedle = p.IsReadyForNeedle;
                st.WasBrewComplete = p.IsBrewComplete;

                bool isHeld = st.Grab != null && st.Grab.IsHeld;
                bool shouldRattle = p.IsHeating && !isHeld && (p.IsReadyForNeedle || p.BrewProgress > 0.85f);
                if (shouldRattle)
                {
                    anyUrgent = true;
                    if (!st.HasRestPos)
                    {
                        st.RestLocalPos = p.transform.localPosition;
                        st.HasRestPos = true;
                    }
                    float intensity = p.IsReadyForNeedle ? 1f : Mathf.InverseLerp(0.85f, 1f, p.BrewProgress);
                    float amp = Mathf.Lerp(0.0012f, 0.0038f, intensity);
                    float t = Time.unscaledTime * Mathf.Lerp(28f, 44f, intensity);
                    p.transform.localPosition = st.RestLocalPos + new Vector3(
                        Mathf.Sin(t * 1.37f) * amp,
                        Mathf.Abs(Mathf.Sin(t)) * (amp * 0.6f),
                        Mathf.Cos(t * 1.71f) * amp);
                    st.IsRattling = true;
                }
                else
                {
                    if (st.IsRattling && st.HasRestPos && !isHeld)
                    {
                        p.transform.localPosition = st.RestLocalPos;
                    }
                    st.IsRattling = false;
                    if (!isHeld)
                    {
                        st.RestLocalPos = p.transform.localPosition;
                        st.HasRestPos = true;
                    }
                    else
                    {
                        st.HasRestPos = false;
                    }
                }
                _patilaStates[p] = st;
            }

            if (anyUrgent)
            {
                _warnTickTimer -= dt;
                if (_warnTickTimer <= 0f)
                {
                    _warnTickTimer = 1.15f;
                    PlayWarnTick(0.85f);
                }
            }
            else
            {
                _warnTickTimer = 0.25f;
            }
        }

        private void RestoreAllPatilaPositions()
        {
            foreach (var kv in _patilaStates)
            {
                bool isHeld = kv.Value.Grab != null && kv.Value.Grab.IsHeld;
                if (kv.Key != null && kv.Value.IsRattling && kv.Value.HasRestPos && !isHeld)
                    kv.Key.transform.localPosition = kv.Value.RestLocalPos;
            }
        }

        private void UpdateCameraFeel(float dt)
        {
            var pc = PlayerController.Instance;
            if (pc == null) { ClearCameraOffset(); return; }

            Transform targetPivot = pc.CameraPivot != null ? pc.CameraPivot : null;
            if (targetPivot == null) { ClearCameraOffset(); return; }

            if (_camPivot != targetPivot)
            {
                ClearCameraOffset();
                _camPivot = targetPivot;
            }

            // Strip last frame's additive offset before reading/applying fresh offsets (zero drift!)
            _camPivot.localPosition -= _lastAppliedPosOffset;
            _camPivot.localEulerAngles -= _lastAppliedEulerOffset;
            _lastAppliedPosOffset = Vector3.zero;
            _lastAppliedEulerOffset = Vector3.zero;

            if (pc.ControlsLocked || pc.IsCursorFree) return;

            var cc = pc.GetComponent<CharacterController>();
            float targetRoll = 0f;
            if (cc != null)
            {
                float rightVel = Vector3.Dot(cc.velocity, pc.transform.right);
                targetRoll = Mathf.Clamp(-rightVel * 0.35f, -maxStrafeRollDeg, maxStrafeRollDeg);

                bool grounded = cc.isGrounded;
                if (!_wasGrounded && grounded)
                {
                    float impact = Mathf.Clamp01(Mathf.Abs(_lastAirVelY) / 9f);
                    AddCameraImpulse(new Vector3(impact * 1.4f, 0f, 0f), -Mathf.Lerp(0.032f, 0.075f, impact));
                }
                _wasGrounded = grounded;
                if (!grounded) _lastAirVelY = cc.velocity.y;
            }

            float kRoll = 1f - Mathf.Exp(-strafeRollSmooth * dt);
            float kImp = 1f - Mathf.Exp(-impulseDecay * dt);
            _currentStrafeRoll = Mathf.Lerp(_currentStrafeRoll, targetRoll, kRoll);
            _impulseEuler = Vector3.Lerp(_impulseEuler, Vector3.zero, kImp);
            _impulsePosY = Mathf.Lerp(_impulsePosY, 0f, kImp);

            _lastAppliedPosOffset = new Vector3(0f, _impulsePosY, 0f);
            _lastAppliedEulerOffset = new Vector3(_impulseEuler.x, _impulseEuler.y, _impulseEuler.z + _currentStrafeRoll);

            _camPivot.localPosition += _lastAppliedPosOffset;
            _camPivot.localEulerAngles += _lastAppliedEulerOffset;
        }

        private void ClearCameraOffset()
        {
            if (_camPivot != null)
            {
                _camPivot.localPosition -= _lastAppliedPosOffset;
                _camPivot.localEulerAngles -= _lastAppliedEulerOffset;
            }
            _lastAppliedPosOffset = Vector3.zero;
            _lastAppliedEulerOffset = Vector3.zero;
            _camPivot = null;
        }

        private void SetupParticlePools()
        {
            _softDotTex = CreateSoftCircleTexture(32);
            Shader pSh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (pSh == null) pSh = Shader.Find("Particles/Standard Unlit");
            if (pSh == null) pSh = Shader.Find("Sprites/Default");

            _leafMat = MakeParticleMat("Mat_JuiceLeafDump", pSh, new Color(0.28f, 0.16f, 0.08f, 0.95f));
            _sparkMat = MakeParticleMat("Mat_JuiceGoldSpark", pSh, new Color(1.0f, 0.80f, 0.28f, 0.95f));
            _splashMat = MakeParticleMat("Mat_JuiceLiquidSplash", pSh, new Color(0.75f, 0.42f, 0.16f, 0.90f));

            _leafBurstPS = CreateBurstPS("JuiceLeafDumpPS", _leafMat, 0.42f, 0.016f, 1.8f, 48);
            _sparkBurstPS = CreateBurstPS("JuiceGoldSparkPS", _sparkMat, 0.55f, 0.018f, -0.25f, 64);
            _splashBurstPS = CreateBurstPS("JuiceLiquidSplashPS", _splashMat, 0.30f, 0.014f, 1.4f, 48);
        }

        private Material MakeParticleMat(string matName, Shader sh, Color tint)
        {
            var m = new Material(sh) { name = matName };
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", _softDotTex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", _softDotTex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_SrcBlend")) m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetInt("_ZWrite", 0);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return m;
        }

        private ParticleSystem CreateBurstPS(string psName, Material mat, float lifetime, float size, float gravity, int maxP)
        {
            var go = new GameObject(psName);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.7f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.85f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.3f);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxP;

            var em = ps.emission;
            em.enabled = false;

            var psr = ps.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = mat;
            psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        private void EmitLeafDump(Vector3 worldPos)
        {
            if (_leafBurstPS == null) return;
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < 14; i++)
            {
                ep.position = worldPos + Random.insideUnitSphere * 0.03f;
                ep.velocity = new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(-0.9f, -0.2f), Random.Range(-0.35f, 0.35f));
                _leafBurstPS.Emit(ep, 1);
            }
        }

        private void EmitGoldSparks(Vector3 worldPos, int count)
        {
            if (_sparkBurstPS == null) return;
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                ep.position = worldPos + Random.insideUnitSphere * 0.04f;
                ep.velocity = new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(0.25f, 0.95f), Random.Range(-0.45f, 0.45f));
                _sparkBurstPS.Emit(ep, 1);
            }
        }

        private void EmitLiquidSplash(Vector3 worldPos, Color tint)
        {
            if (_splashBurstPS == null) return;
            var ep = new ParticleSystem.EmitParams { startColor = tint };
            for (int i = 0; i < 8; i++)
            {
                ep.position = worldPos + Random.insideUnitSphere * 0.025f;
                ep.velocity = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.35f, 0.85f), Random.Range(-0.4f, 0.4f));
                _splashBurstPS.Emit(ep, 1);
            }
        }

        private void SetupFoleyAudio()
        {
            _foleySrcA = gameObject.AddComponent<AudioSource>();
            _foleySrcA.playOnAwake = false;
            _foleySrcA.spatialBlend = 0f;
            _foleySrcA.volume = 0.50f;

            _foleySrcB = gameObject.AddComponent<AudioSource>();
            _foleySrcB.playOnAwake = false;
            _foleySrcB.spatialBlend = 0f;
            _foleySrcB.volume = 0.45f;

            _thakClip = BuildThakThakClip();
            _warnTickClip = BuildWarnTickClip();
        }

        private void PlayThakThak()
        {
            if (_foleySrcA != null && _thakClip != null)
            {
                _foleySrcA.pitch = Random.Range(0.95f, 1.05f);
                _foleySrcA.PlayOneShot(_thakClip, 0.55f);
            }
        }

        private void PlayWarnTick(float vol)
        {
            if (_foleySrcB != null && _warnTickClip != null)
            {
                _foleySrcB.pitch = Random.Range(0.96f, 1.08f);
                _foleySrcB.PlayOneShot(_warnTickClip, Mathf.Clamp01(vol * 0.30f));
            }
        }

        private static AudioClip BuildThakThakClip()
        {
            const int sr = 44100;
            const float dur = 0.24f;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                float s = 0f;
                // Tap 1 at 0.00s
                if (t < 0.075f)
                {
                    float e = Mathf.Exp(-t * 58f);
                    float f = Mathf.Lerp(520f, 145f, t / 0.075f);
                    s += Mathf.Sin(2f * Mathf.PI * f * t) * e * 0.65f;
                }
                // Tap 2 at 0.11s (slightly brighter)
                if (t >= 0.11f && t < 0.195f)
                {
                    float t2 = t - 0.11f;
                    float e = Mathf.Exp(-t2 * 52f);
                    float f = Mathf.Lerp(610f, 175f, t2 / 0.085f);
                    s += Mathf.Sin(2f * Mathf.PI * f * t2) * e * 0.78f;
                }
                data[i] = (float)System.Math.Tanh(s);
            }
            var clip = AudioClip.Create("SFX_ThakThak", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildWarnTickClip()
        {
            const int sr = 44100;
            const float dur = 0.07f;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 48f);
                float sig = Mathf.Sin(2f * Mathf.PI * 1040f * t) * 0.35f + Mathf.Sin(2f * Mathf.PI * 1560f * t) * 0.15f;
                data[i] = (float)System.Math.Tanh(sig * env);
            }
            var clip = AudioClip.Create("SFX_BoilWarnTick", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static Texture2D CreateSoftCircleTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Tex_JuiceSoftDot",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                float a = r * r;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply(false, true);
            return tex;
        }
    }
}
