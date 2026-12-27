using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.EngineTech
{
    /// <summary>
    /// Procedural PBR Material & Texture Synthesizer for Unity 6.5 URP 17 (DX12):
    /// Implements Procedural Generation, Procedural Noise (fBm + periodic Voronoi),
    /// Trim Sheets (thela teak/brass/steel/vermilion/rubber), Normal Maps (Sobel),
    /// Roughness Maps (packed as Smoothness = 1 - Roughness in _MetallicGlossMap Alpha),
    /// Displacement Maps (_ParallaxMap), Procedural HDRI Dusk Skybox (RGBAHalf),
    /// and lightweight URP-safe Subsurface Scattering tinting for chai/milk/kulhad.
    /// </summary>
    public static class ChaiProceduralMaterialSynth
    {
        public struct PbrMapBundle
        {
            public Texture2D Albedo;
            public Texture2D NormalMap;
            public Texture2D MetallicGlossMap; // R = Metallic, A = Smoothness (1 - Roughness)
            public Texture2D HeightMap;        // Displacement / Parallax map
        }

        private static readonly Dictionary<string, PbrMapBundle> _bundleCache = new Dictionary<string, PbrMapBundle>();
        private static readonly MaterialPropertyBlock _sssBlock = new MaterialPropertyBlock();
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public static float Fbm2D(float x, float y, int octaves = 4)
        {
            float sum = 0f;
            float amp = 0.5f;
            float freq = 1f;
            float norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Mathf.PerlinNoise(x * freq, y * freq) * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2.03f;
            }
            return norm > 0f ? sum / norm : 0f;
        }

        public static float Voronoi2D(float x, float y, int cells = 6)
        {
            float gx = x * cells;
            float gy = y * cells;
            int ix = Mathf.FloorToInt(gx);
            int iy = Mathf.FloorToInt(gy);
            float minDist = 10f;
            for (int oy = -1; oy <= 1; oy++)
            {
                for (int ox = -1; ox <= 1; ox++)
                {
                    int cx = ((ix + ox) % cells + cells) % cells;
                    int cy = ((iy + oy) % cells + cells) % cells;
                    float rx = Hash01(cx * 127 + cy * 311);
                    float ry = Hash01(cx * 269 + cy * 183);
                    float dx = (ix + ox + rx) - gx;
                    float dy = (iy + oy + ry) - gy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d < minDist) minDist = d;
                }
            }
            return Mathf.Clamp01(minDist);
        }

        private static float Hash01(int n)
        {
            unchecked
            {
                uint x = (uint)n;
                x = (x << 13) ^ x;
                uint h = (x * (x * x * 15731u + 789221u) + 1376312589u) & 0x7fffffffu;
                return h / 2147483647f;
            }
        }

        /// <summary>
        /// Builds a 5-band Trim Sheet (Teak Wood, Hammered Brass, Brushed Steel, Vermilion Enamel, Rubber/Asphalt)
        /// with synchronized Albedo, Normal, Metallic/Smoothness (inverted Roughness), and Height/Displacement maps.
        /// </summary>
        public static PbrMapBundle BuildThelaTrimSheet(int size = 512)
        {
            string key = $"trim_{size}";
            if (_bundleCache.TryGetValue(key, out var cached) && cached.Albedo != null) return cached;

            var albedo = new Texture2D(size, size, TextureFormat.RGBA32, true, false) { wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp };
            var mg = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp };
            var height = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp };

            float[] hBuf = new float[size * size];
            Color[] aPx = new Color[size * size];
            Color[] mgPx = new Color[size * size];
            Color[] hPx = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    int idx = y * size + x;

                    Color col;
                    float metallic;
                    float roughness;
                    float h;

                    if (v < 0.25f) // Band 0: Aged Teak Wood
                    {
                        float grain = Fbm2D(u * 14f, v * 2.5f, 4);
                        col = Color.Lerp(new Color(0.28f, 0.16f, 0.08f), new Color(0.42f, 0.25f, 0.13f), grain);
                        metallic = 0.0f;
                        roughness = Mathf.Lerp(0.48f, 0.72f, grain);
                        h = grain;
                    }
                    else if (v < 0.45f) // Band 1: Hammered Brass
                    {
                        float dimple = Voronoi2D(u * 2f, v * 4f, 8);
                        col = Color.Lerp(new Color(0.76f, 0.56f, 0.22f), new Color(0.92f, 0.74f, 0.34f), 1f - dimple);
                        metallic = 0.90f;
                        roughness = Mathf.Lerp(0.22f, 0.42f, dimple);
                        h = 1f - dimple * 0.6f;
                    }
                    else if (v < 0.70f) // Band 2: Brushed Stainless Steel
                    {
                        float streak = Fbm2D(u * 24f, v * 4f, 3);
                        col = Color.Lerp(new Color(0.72f, 0.75f, 0.78f), new Color(0.88f, 0.90f, 0.93f), streak);
                        metallic = 0.88f;
                        roughness = Mathf.Lerp(0.26f, 0.48f, streak);
                        h = 0.5f + (streak - 0.5f) * 0.35f;
                    }
                    else if (v < 0.85f) // Band 3: Painted Vermilion Enamel
                    {
                        float wear = Fbm2D(u * 8f, v * 8f, 3);
                        col = Color.Lerp(new Color(0.74f, 0.19f, 0.12f), new Color(0.88f, 0.28f, 0.16f), wear);
                        metallic = 0.08f;
                        roughness = Mathf.Lerp(0.28f, 0.52f, wear);
                        h = 0.5f + (wear - 0.5f) * 0.25f;
                    }
                    else // Band 4: Dark Rubber / Asphalt Trim
                    {
                        float grit = Voronoi2D(u * 3f, v * 3f, 10) * 0.5f + Fbm2D(u * 12f, v * 12f, 3) * 0.5f;
                        col = Color.Lerp(new Color(0.11f, 0.11f, 0.13f), new Color(0.22f, 0.22f, 0.25f), grit);
                        metallic = 0.0f;
                        roughness = Mathf.Lerp(0.75f, 0.95f, grit);
                        h = grit;
                    }

                    aPx[idx] = col;
                    float smoothness = Mathf.Clamp01(1f - roughness);
                    mgPx[idx] = new Color(metallic, 0f, 0f, smoothness);
                    hBuf[idx] = h;
                    hPx[idx] = new Color(h, h, h, 1f);
                }
            }

            albedo.SetPixels(aPx); albedo.Apply(true, false);
            mg.SetPixels(mgPx); mg.Apply(true, false);
            height.SetPixels(hPx); height.Apply(true, false);

            var normal = BuildSobelNormalMap(hBuf, size, size, 2.2f, TextureWrapMode.Repeat, TextureWrapMode.Clamp);
            var bundle = new PbrMapBundle { Albedo = albedo, NormalMap = normal, MetallicGlossMap = mg, HeightMap = height };
            _bundleCache[key] = bundle;
            return bundle;
        }

        public static PbrMapBundle BuildTerracottaKulhadMaps(int size = 256)
        {
            string key = $"kulhad_{size}";
            if (_bundleCache.TryGetValue(key, out var cached) && cached.Albedo != null) return cached;

            var albedo = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
            var mg = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            var height = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            float[] hBuf = new float[size * size];
            Color[] aPx = new Color[size * size];
            Color[] mgPx = new Color[size * size];
            Color[] hPx = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    int idx = y * size + x;
                    float pores = Voronoi2D(u, v, 14) * 0.45f + Fbm2D(u * 10f, v * 10f, 4) * 0.55f;
                    float latheRing = Mathf.Sin(v * Mathf.PI * 26f) * 0.08f;
                    float h = Mathf.Clamp01(pores + latheRing);
                    aPx[idx] = Color.Lerp(new Color(0.58f, 0.27f, 0.16f), new Color(0.76f, 0.41f, 0.25f), h);
                    float smoothness = Mathf.Clamp01(1f - Mathf.Lerp(0.78f, 0.94f, pores));
                    mgPx[idx] = new Color(0f, 0f, 0f, smoothness);
                    hBuf[idx] = h;
                    hPx[idx] = new Color(h, h, h, 1f);
                }
            }
            albedo.SetPixels(aPx); albedo.Apply(true, false);
            mg.SetPixels(mgPx); mg.Apply(true, false);
            height.SetPixels(hPx); height.Apply(true, false);
            var normal = BuildSobelNormalMap(hBuf, size, size, 1.8f, TextureWrapMode.Repeat, TextureWrapMode.Repeat);
            var bundle = new PbrMapBundle { Albedo = albedo, NormalMap = normal, MetallicGlossMap = mg, HeightMap = height };
            _bundleCache[key] = bundle;
            return bundle;
        }

        public static PbrMapBundle BuildBrushedSteelMaps(int size = 256)
        {
            string key = $"steel_{size}";
            if (_bundleCache.TryGetValue(key, out var cached) && cached.Albedo != null) return cached;

            var albedo = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
            var mg = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            var height = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            float[] hBuf = new float[size * size];
            Color[] aPx = new Color[size * size];
            Color[] mgPx = new Color[size * size];
            Color[] hPx = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    int idx = y * size + x;
                    float brush = Fbm2D(u * 28f, v * 3f, 3);
                    aPx[idx] = Color.Lerp(new Color(0.74f, 0.77f, 0.80f), new Color(0.90f, 0.92f, 0.95f), brush);
                    float smoothness = Mathf.Clamp01(1f - Mathf.Lerp(0.24f, 0.45f, brush));
                    mgPx[idx] = new Color(0.88f, 0f, 0f, smoothness);
                    hBuf[idx] = brush;
                    hPx[idx] = new Color(brush, brush, brush, 1f);
                }
            }
            albedo.SetPixels(aPx); albedo.Apply(true, false);
            mg.SetPixels(mgPx); mg.Apply(true, false);
            height.SetPixels(hPx); height.Apply(true, false);
            var normal = BuildSobelNormalMap(hBuf, size, size, 1.1f, TextureWrapMode.Repeat, TextureWrapMode.Repeat);
            var bundle = new PbrMapBundle { Albedo = albedo, NormalMap = normal, MetallicGlossMap = mg, HeightMap = height };
            _bundleCache[key] = bundle;
            return bundle;
        }

        /// <summary>
        /// Generates a linear RGBAHalf equirectangular HDRI skybox (Indian Chai Dusk / Warm Sodium Street Night)
        /// so metallic patilas, kettles, and wet road surfaces get rich HDR reflections.
        /// </summary>
        public static Texture2D BuildDuskHdriEquirect(int width = 512, int height = 256)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBAHalf, false, true);
            tex.wrapModeU = TextureWrapMode.Repeat;
            tex.wrapModeV = TextureWrapMode.Clamp;
            Color[] px = new Color[width * height];

            Color zenith = new Color(0.03f, 0.05f, 0.14f, 1f);
            Color midSky = new Color(0.10f, 0.11f, 0.24f, 1f);
            Color horizon = new Color(0.75f, 0.34f, 0.16f, 1f);
            Color ground = new Color(0.06f, 0.05f, 0.06f, 1f);

            for (int y = 0; y < height; y++)
            {
                float v = y / (float)(height - 1); // 0 = nadir, 0.5 = horizon, 1 = zenith
                for (int x = 0; x < width; x++)
                {
                    float u = x / (float)(width - 1);
                    Color c;
                    if (v >= 0.5f)
                    {
                        float t = (v - 0.5f) * 2f;
                        c = t < 0.25f
                            ? Color.Lerp(horizon, midSky, t / 0.25f)
                            : Color.Lerp(midSky, zenith, (t - 0.25f) / 0.75f);

                        // Warm sunset / sodium street-lamp HDR lobes for metallic specular bounce
                        float lobe1 = Mathf.Exp(-Mathf.Pow((u - 0.22f) * 9f, 2f) - Mathf.Pow((v - 0.55f) * 14f, 2f));
                        float lobe2 = Mathf.Exp(-Mathf.Pow((u - 0.76f) * 12f, 2f) - Mathf.Pow((v - 0.62f) * 16f, 2f));
                        c += new Color(3.6f, 1.85f, 0.65f, 0f) * lobe1;
                        c += new Color(2.4f, 1.35f, 0.45f, 0f) * lobe2;

                        // Subtle starfield near zenith
                        if (t > 0.35f && Hash01(x * 733 + y * 1997) > 0.9965f)
                            c += new Color(1.5f, 1.6f, 1.9f, 0f) * t;
                    }
                    else
                    {
                        float t = v * 2f;
                        c = Color.Lerp(ground, horizon * 0.45f, Mathf.Pow(t, 3f));
                    }
                    c.a = 1f;
                    px[y * width + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }

        public static Material CreateUrpPbrMaterial(string name, Color tint, PbrMapBundle maps, float bumpScale = 0.85f, float parallax = 0.018f)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (sh == null) return null;
            var mat = new Material(sh) { name = name };
            mat.SetColor("_BaseColor", tint);
            if (maps.Albedo != null) mat.SetTexture("_BaseMap", maps.Albedo);
            if (maps.NormalMap != null)
            {
                mat.SetTexture("_BumpMap", maps.NormalMap);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (maps.MetallicGlossMap != null)
            {
                mat.SetTexture("_MetallicGlossMap", maps.MetallicGlossMap);
                mat.SetFloat("_Smoothness", 1f);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (maps.HeightMap != null && parallax > 0.0001f)
            {
                mat.SetTexture("_ParallaxMap", maps.HeightMap);
                mat.SetFloat("_Parallax", Mathf.Clamp(parallax, 0f, 0.035f));
                mat.EnableKeyword("_PARALLAXMAP");
            }
            return mat;
        }

        /// <summary>
        /// URP-safe fake Subsurface Scattering (backlit warm wrap emission) for brewing chai, milk,
        /// and thin terracotta kulhads without requiring HDRP Diffusion Profiles.
        /// </summary>
        public static void ApplyFakeSubsurfaceTint(Renderer target, Color baseColor, Color sssColor, float intensity)
        {
            if (target == null) return;
            target.GetPropertyBlock(_sssBlock);
            _sssBlock.SetColor(BaseColorId, baseColor);
            _sssBlock.SetColor(EmissionColorId, sssColor * Mathf.Clamp(intensity, 0f, 0.65f));
            target.SetPropertyBlock(_sssBlock);
        }

        private static Texture2D BuildSobelNormalMap(float[] h, int w, int ht, float strength, TextureWrapMode wrapU, TextureWrapMode wrapV)
        {
            var nTex = new Texture2D(w, ht, TextureFormat.RGBA32, true, true) { wrapModeU = wrapU, wrapModeV = wrapV };
            Color[] px = new Color[w * ht];
            for (int y = 0; y < ht; y++)
            {
                int ym = (y - 1 + ht) % ht;
                int yp = (y + 1) % ht;
                for (int x = 0; x < w; x++)
                {
                    int xm = (x - 1 + w) % w;
                    int xp = (x + 1) % w;
                    float tl = h[yp * w + xm]; float t = h[yp * w + x]; float tr = h[yp * w + xp];
                    float l  = h[y  * w + xm];                          float r  = h[y  * w + xp];
                    float bl = h[ym * w + xm]; float b = h[ym * w + x]; float br = h[ym * w + xp];

                    float dX = (tr + 2f * r + br) - (tl + 2f * l + bl);
                    float dY = (bl + 2f * b + br) - (tl + 2f * t + tr);
                    Vector3 n = new Vector3(-dX * strength, -dY * strength, 1f).normalized;
                    px[y * w + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }
            nTex.SetPixels(px);
            nTex.Apply(true, false);
            return nTex;
        }
    }
}
