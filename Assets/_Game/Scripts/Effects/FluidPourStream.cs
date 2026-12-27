using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;

namespace ChaiThela.Effects
{
    /// <summary>
    /// Stylized curved parabolic liquid pouring stream with a tapered LineRenderer,
    /// animated UV/width wobble, and automatic splash ParticleSystem burst at the target.
    /// Call FluidPourStream.PlayPour(start, end, color, duration) from any patila, jug, ketli, or purifier.
    /// </summary>
    public class FluidPourStream : MonoBehaviour
    {
        public static readonly Color MilkColor      = GamePalette.ChaiMilk;
        public static readonly Color WaterColor     = GamePalette.ChaiWater;
        public static readonly Color ChaiColor      = GamePalette.ChaiBrew;
        public static readonly Color KadakChaiColor = GamePalette.ChaiPerfect;
        public static readonly Color NimbuColor     = GamePalette.Hex("#EAE28C");

        private const int SegmentCount = 16;
        private const int MaxPoolSize = 12;

        private static readonly List<FluidPourStream> _pool = new List<FluidPourStream>();
        private static Transform _poolRoot;
        private static Texture2D _streamFlowTex;

        private LineRenderer _line;
        private Material _lineMat;
        private ParticleSystem _splashPS;
        private Material _splashMat;
        private readonly Vector3[] _positions = new Vector3[SegmentCount];

        private Vector3 _start;
        private Vector3 _end;
        private Color _liquidColor;
        private float _duration;
        private float _elapsed;
        private float _arcLift;
        private bool _active;
        private bool _splashFired;

        public bool IsPlaying => _active;

        /// <summary>
        /// Spawns or reuses a pooled parabolic pour stream from start to end.
        /// </summary>
        public static FluidPourStream PlayPour(Vector3 start, Vector3 end, Color liquidColor, float duration = 0.65f)
        {
            FluidPourStream stream = Acquire();
            stream.Begin(start, end, liquidColor, Mathf.Max(0.12f, duration));
            return stream;
        }

        /// <summary>
        /// Convenience overload taking source and target transforms.
        /// </summary>
        public static FluidPourStream PlayPour(Transform start, Transform end, Color liquidColor, float duration = 0.65f)
        {
            if (start == null || end == null) return null;
            return PlayPour(start.position, end.position, liquidColor, duration);
        }

        private static FluidPourStream Acquire()
        {
            for (int i = _pool.Count - 1; i >= 0; i--)
            {
                if (_pool[i] == null)
                {
                    _pool.RemoveAt(i);
                    continue;
                }
                if (!_pool[i]._active)
                    return _pool[i];
            }

            if (_poolRoot == null)
            {
                var rootGo = new GameObject("_FluidPourPool");
                DontDestroyOnLoad(rootGo);
                _poolRoot = rootGo.transform;
            }

            var go = new GameObject($"FluidPourStream_{_pool.Count}");
            go.transform.SetParent(_poolRoot, false);
            var stream = go.AddComponent<FluidPourStream>();
            stream.InitializeComponents();

            if (_pool.Count < MaxPoolSize)
                _pool.Add(stream);
            return stream;
        }

        private void InitializeComponents()
        {
            if (_line != null) return;

            _line = gameObject.AddComponent<LineRenderer>();
            _line.positionCount = SegmentCount;
            _line.useWorldSpace = true;
            _line.numCapVertices = 4;
            _line.numCornerVertices = 4;
            _line.textureMode = LineTextureMode.Tile;
            _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _line.receiveShadows = false;
            _line.alignment = LineAlignment.View;

            var curve = new AnimationCurve(
                new Keyframe(0.0f, 0.022f),
                new Keyframe(0.25f, 0.019f),
                new Keyframe(0.75f, 0.013f),
                new Keyframe(1.0f, 0.009f)
            );
            _line.widthCurve = curve;
            _line.widthMultiplier = 1f;

            _lineMat = CreateStreamMaterial();
            _line.material = _lineMat;

            // Landing splash ParticleSystem
            var splashGo = new GameObject("Splash");
            splashGo.transform.SetParent(transform, false);
            _splashPS = splashGo.AddComponent<ParticleSystem>();
            _splashPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = _splashPS.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.36f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.042f);
            main.gravityModifier = 0.9f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 32;

            var emission = _splashPS.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;

            var shape = _splashPS.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 38f;
            shape.radius = 0.018f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var sizeOverLife = _splashPS.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            var psr = _splashPS.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            psr.receiveShadows = false;

            _splashMat = new Material(ParticleTextureFactory.GetWaterDropMaterial()) { name = "Mat_FluidSplash" };
            psr.sharedMaterial = _splashMat;
        }

        private static Texture2D GetFlowTexture()
        {
            if (_streamFlowTex != null) return _streamFlowTex;

            const int w = 64;
            const int h = 16;
            _streamFlowTex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                float edge = 1f - Mathf.Abs(v * 2f - 1f);
                float bodyAlpha = Mathf.SmoothStep(0.05f, 0.95f, edge);

                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    float streak = 0.78f + 0.22f * Mathf.Sin(u * Mathf.PI * 6f + v * 3f);
                    float highlight = Mathf.Pow(Mathf.Clamp01(edge), 3f) * 0.22f;
                    float c = Mathf.Clamp01(streak + highlight);
                    _streamFlowTex.SetPixel(x, y, new Color(c, c, c, bodyAlpha));
                }
            }
            _streamFlowTex.Apply();
            return _streamFlowTex;
        }

        private static Material CreateStreamMaterial()
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s == null) s = Shader.Find("Sprites/Default");

            if (s == null) return null;
            var mat = new Material(s) { name = "Mat_FluidPourStream" };
            var tex = GetFlowTexture();
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.94f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.10f);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return mat;
        }

        private void Begin(Vector3 start, Vector3 end, Color liquidColor, float duration)
        {
            InitializeComponents();

            _start = start;
            _end = end;
            _liquidColor = liquidColor;
            _duration = duration;
            _elapsed = 0f;
            _splashFired = false;
            _active = true;

            float horizDist = Vector2.Distance(new Vector2(start.x, start.z), new Vector2(end.x, end.z));
            _arcLift = Mathf.Clamp(0.06f + horizDist * 0.28f, 0.05f, 0.26f);

            gameObject.SetActive(true);
            _line.enabled = true;

            Color tint = liquidColor;
            tint.a = 0.92f;
            if (_lineMat.HasProperty("_BaseColor")) _lineMat.SetColor("_BaseColor", tint);
            if (_lineMat.HasProperty("_Color")) _lineMat.SetColor("_Color", tint);
            _line.startColor = tint;
            _line.endColor = new Color(tint.r, tint.g, tint.b, 0.78f);

            Color splashTint = liquidColor;
            splashTint.a = 0.85f;
            if (_splashMat.HasProperty("_BaseColor")) _splashMat.SetColor("_BaseColor", splashTint);
            if (_splashMat.HasProperty("_Color")) _splashMat.SetColor("_Color", splashTint);

            _splashPS.transform.position = _end;
            UpdateCurve(0f, 0.2f);
        }

        private void Update()
        {
            if (!_active) return;

            _elapsed += Time.deltaTime;
            float norm = Mathf.Clamp01(_elapsed / _duration);

            // Fast head extend (0 -> 0.22), steady pour, clean tail retract (0.78 -> 1.0)
            float headT = Mathf.Clamp01(norm / 0.22f);
            float tailT = norm > 0.78f ? Mathf.Clamp01((norm - 0.78f) / 0.22f) : 0f;

            if (!_splashFired && headT >= 0.85f)
            {
                _splashFired = true;
                var main = _splashPS.main;
                main.startColor = _liquidColor;
                _splashPS.transform.position = _end;
                _splashPS.Emit(14);
            }

            if (norm > 0.25f && norm < 0.78f && Random.value < Time.deltaTime * 22f)
            {
                _splashPS.Emit(1);
            }

            UpdateCurve(tailT, headT);

            // Animated flowing UV offset + subtle organic width wobble
            Vector2 uvOffset = new Vector2(-_elapsed * 4.2f, 0f);
            if (_lineMat.HasProperty("_BaseMap")) _lineMat.SetTextureOffset("_BaseMap", uvOffset);
            if (_lineMat.HasProperty("_MainTex")) _lineMat.SetTextureOffset("_MainTex", uvOffset);

            float wobble = 1f + Mathf.Sin(_elapsed * 32f) * 0.14f;
            float fadeWidth = Mathf.Clamp01(1f - tailT * 0.65f);
            _line.widthMultiplier = wobble * fadeWidth;

            if (_elapsed >= _duration + 0.4f)
            {
                _active = false;
                _line.enabled = false;
                gameObject.SetActive(false);
            }
            else if (_elapsed >= _duration)
            {
                _line.enabled = false;
            }
        }

        private void UpdateCurve(float tMin, float tMax)
        {
            Vector3 control = Vector3.Lerp(_start, _end, 0.42f) + Vector3.up * _arcLift;

            for (int i = 0; i < SegmentCount; i++)
            {
                float u = (float)i / (SegmentCount - 1);
                float t = Mathf.Lerp(tMin, tMax, u);
                float oneMinus = 1f - t;
                Vector3 p = oneMinus * oneMinus * _start
                          + 2f * oneMinus * t * control
                          + t * t * _end;

                // Subtle lateral ripple while mid-stream
                float ripple = Mathf.Sin(t * 14f - _elapsed * 22f) * 0.0045f * Mathf.Sin(t * Mathf.PI);
                p.x += ripple;
                _positions[i] = p;
            }

            _line.SetPositions(_positions);
        }

        private void OnDestroy()
        {
            if (_lineMat != null) Destroy(_lineMat);
            if (_splashMat != null) Destroy(_splashMat);
        }
    }
}
