using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ChaiThela.Effects
{
    public enum FlipbookKind
    {
        SmokePuff,
        LiquidSplash,
        SparkStar
    }

    /// <summary>
    /// Step 2.24 Procedural 4x4 Animated Flipbook Particle Utility.
    /// Generates crisp stylized cartoon 16-frame sprite sheets (256x256 RGBA32) with URP Transparent
    /// Particles/Unlit materials and configures TextureSheetAnimationModule automatically!
    /// Zero opaque squares, zero external sprite asset setup required.
    /// </summary>
    public static class FlipbookParticleUtility
    {
        private const int Tiles = 4;
        private const int TileSize = 64;
        private const int SheetSize = Tiles * TileSize; // 256x256

        private static readonly Dictionary<FlipbookKind, Texture2D> _texCache = new Dictionary<FlipbookKind, Texture2D>();
        private static readonly Dictionary<FlipbookKind, Material> _matCache = new Dictionary<FlipbookKind, Material>();

        public static void ApplyFlipbook(ParticleSystem ps, FlipbookKind kind)
        {
            if (ps == null) return;

            var tsa = ps.textureSheetAnimation;
            tsa.enabled = true;
            tsa.mode = ParticleSystemAnimationMode.Grid;
            tsa.numTilesX = Tiles;
            tsa.numTilesY = Tiles;
            tsa.animation = ParticleSystemAnimationType.WholeSheet;
            tsa.cycleCount = 1;
            tsa.frameOverTime = new ParticleSystem.MinMaxCurve(0f, 1f);

            var psr = ps.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                psr.sharedMaterial = GetFlipbookMaterial(kind);
                psr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        public static Material GetFlipbookMaterial(FlipbookKind kind)
        {
            if (_matCache.TryGetValue(kind, out var cached) && cached != null)
                return cached;

            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");

            var m = new Material(sh) { name = $"Mat_Flipbook_{kind}" };
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            if (m.HasProperty("_AlphaClip")) m.SetFloat("_AlphaClip", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHATEST_ON");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;

            Texture2D tex = GetFlipbookTexture(kind);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);

            _matCache[kind] = m;
            return m;
        }

        public static Texture2D GetFlipbookTexture(FlipbookKind kind)
        {
            if (_texCache.TryGetValue(kind, out var cached) && cached != null)
                return cached;

            var tex = new Texture2D(SheetSize, SheetSize, TextureFormat.RGBA32, false)
            {
                name = $"Tex_Flipbook_{kind}",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[SheetSize * SheetSize];
            int totalFrames = Tiles * Tiles;

            for (int frame = 0; frame < totalFrames; frame++)
            {
                float t = frame / (float)(totalFrames - 1);
                int tx = frame % Tiles;
                int ty = (Tiles - 1) - (frame / Tiles); // Top-to-bottom row order matching Unity UV grid

                int ox = tx * TileSize;
                int oy = ty * TileSize;

                for (int y = 0; y < TileSize; y++)
                {
                    float py = (y / (float)(TileSize - 1) - 0.5f) * 2f;
                    for (int x = 0; x < TileSize; x++)
                    {
                        float px = (x / (float)(TileSize - 1) - 0.5f) * 2f;
                        float a = SampleFrameAlpha(kind, px, py, t);
                        byte ab = (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255);
                        pixels[(oy + y) * SheetSize + (ox + x)] = new Color32(255, 255, 255, ab);
                    }
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _texCache[kind] = tex;
            return tex;
        }

        private static float SampleFrameAlpha(FlipbookKind kind, float px, float py, float t)
        {
            float d = Mathf.Sqrt(px * px + py * py);
            float ang = Mathf.Atan2(py, px);

            switch (kind)
            {
                case FlipbookKind.SparkStar:
                {
                    // Cartoon 4-point twinkle star: punchy pop-in -> crisp diamond burst -> clean fade
                    float scale = Mathf.Lerp(0.18f, 0.92f, Mathf.Sin(t * Mathf.PI * 0.65f));
                    float starR = scale * (0.42f + 0.58f * Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 2f)), 3.2f));
                    float core = 1f - Mathf.SmoothStep(starR * 0.55f, starR, d);
                    float lifeFade = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
                    return Mathf.Clamp01(core * (0.35f + 0.65f * lifeFade));
                }

                case FlipbookKind.LiquidSplash:
                {
                    // Cartoon splash ring expanding outward and breaking into 5 discrete droplets
                    float ringR = Mathf.Lerp(0.12f, 0.78f, t);
                    float lobe = 0.14f * Mathf.Sin(ang * 5f + 0.6f);
                    float thickness = Mathf.Lerp(0.28f, 0.08f, t);
                    float ring = 1f - Mathf.SmoothStep(thickness * 0.45f, thickness, Mathf.Abs(d - (ringR + lobe)));
                    float centerDrop = t < 0.45f ? (1f - Mathf.SmoothStep(0.18f, 0.36f * (1f - t), d)) : 0f;
                    float breakMask = t > 0.35f ? Mathf.SmoothStep(0.15f, 0.55f, Mathf.Cos(ang * 5f + 0.6f)) : 1f;
                    float fade = 1f - Mathf.SmoothStep(0.55f, 1.0f, t);
                    return Mathf.Clamp01(Mathf.Max(centerDrop, ring * breakMask) * fade);
                }

                default: // SmokePuff — billowing stylized cartoon puff with 3 orbiting lobes
                {
                    float grow = Mathf.Lerp(0.32f, 0.86f, Mathf.Sqrt(t));
                    float drift = t * 0.16f;
                    float c1 = PuffCircle(px - drift, py - drift * 0.7f, grow * 0.56f);
                    float c2 = PuffCircle(px + 0.24f * grow, py - 0.12f * grow, grow * 0.42f);
                    float c3 = PuffCircle(px - 0.22f * grow, py + 0.16f * grow, grow * 0.38f);
                    float shape = Mathf.Max(c1, Mathf.Max(c2, c3));
                    float edgeFade = Mathf.Clamp01(shape);
                    float fade = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
                    return Mathf.Clamp01(edgeFade * (0.25f + 0.75f * fade));
                }
            }
        }

        private static float PuffCircle(float x, float y, float radius)
        {
            if (radius <= 1e-4f) return 0f;
            float d = Mathf.Sqrt(x * x + y * y) / radius;
            // Crisp cel-styled soft rim
            return 1f - Mathf.SmoothStep(0.62f, 1.0f, d);
        }
    }
}
