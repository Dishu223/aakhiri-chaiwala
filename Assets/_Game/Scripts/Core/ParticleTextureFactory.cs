using UnityEngine;

namespace ChaiThela.Core
{
    /// <summary>
    /// Procedural stylized textures & cached materials for Aakhiri Chai ParticleSystems:
    /// Soft Puffs, Domain-Warped Curling Steam, Teardrop Droplets, Hot Sparks, Glow Rings,
    /// Embossed Brass Coins, 4-Point Diamond Glints (Fireflies/Dust Motes), and Spice Specks!
    /// </summary>
    public static class ParticleTextureFactory
    {
        private static Texture2D _softPuffTex, _wispyCurlTex, _teardropTex, _sparkStreakTex, _ringGlowTex, _coinDiscTex, _starSparkleTex, _spiceSpeckTex;
        private static Material _steamMat, _waterMat, _spiceDustMat;
        private static Material _curlingSteamMat, _sparkAddMat, _ringGlowAddMat, _coinMat, _fireflyAddMat, _spiceSpeckMat, _rainStreakMat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            _softPuffTex = _wispyCurlTex = _teardropTex = _sparkStreakTex = _ringGlowTex = _coinDiscTex = _starSparkleTex = _spiceSpeckTex = null;
            _steamMat = _waterMat = _spiceDustMat = null;
            _curlingSteamMat = _sparkAddMat = _ringGlowAddMat = _coinMat = _fireflyAddMat = _spiceSpeckMat = _rainStreakMat = null;
        }

        public static Texture2D GetSoftPuffTexture()
        {
            if (_softPuffTex != null) return _softPuffTex;
            int size = 64;
            _softPuffTex = MakeTex(size, size);
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - r) / r, dy = (y + 0.5f - r) / r;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float noise = Mathf.PerlinNoise(x * 0.12f + 3.1f, y * 0.12f + 7.4f) * 0.25f;
                float a = Mathf.Clamp01(1f - (dist + noise * 0.4f));
                _softPuffTex.SetPixel(x, y, new Color(1f, 0.98f, 0.95f, a * a * a));
            }
            _softPuffTex.Apply();
            return _softPuffTex;
        }

        public static Texture2D GetWispyCurlTexture()
        {
            if (_wispyCurlTex != null) return _wispyCurlTex;
            int size = 128;
            _wispyCurlTex = MakeTex(size, size);
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f - r) / r, ny = (y + 0.5f - r) / r;
                float warpX = nx + Mathf.Sin(ny * 5.2f) * 0.19f;
                float dist = Mathf.Sqrt(warpX * warpX + ny * ny);
                float n1 = Mathf.PerlinNoise(x * 0.06f + 1.7f, y * 0.06f + 4.3f);
                float n2 = Mathf.PerlinNoise(x * 0.14f + 8.1f, y * 0.14f + 2.9f) * 0.45f;
                float wisp = Mathf.Clamp01((n1 + n2) * 0.85f);
                float a = Mathf.Clamp01(1f - dist) * wisp;
                a = a * a;
                _wispyCurlTex.SetPixel(x, y, new Color(1f, 0.97f, 0.92f, a));
            }
            _wispyCurlTex.Apply();
            return _wispyCurlTex;
        }

        public static Texture2D GetTeardropTexture()
        {
            if (_teardropTex != null) return _teardropTex;
            int size = 64;
            _teardropTex = MakeTex(size, size);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / size * 2f - 1f;
                float ny = (y + 0.5f) / size * 2f - 1f;
                float pinch = Mathf.Lerp(1.0f, 3.2f, Mathf.Clamp01((ny + 0.3f) * 0.7f));
                float d = Mathf.Sqrt(nx * nx * pinch * pinch + ny * ny);
                float a = Mathf.Clamp01(1f - d);
                float spec = Mathf.Clamp01(1f - Mathf.Sqrt((nx + 0.18f) * (nx + 0.18f) * 9f + (ny + 0.25f) * (ny + 0.25f) * 9f)) * 0.5f;
                _teardropTex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a * a + spec * a)));
            }
            _teardropTex.Apply();
            return _teardropTex;
        }

        public static Texture2D GetSparkStreakTexture()
        {
            if (_sparkStreakTex != null) return _sparkStreakTex;
            int w = 64, h = 32;
            _sparkStreakTex = MakeTex(w, h);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float nx = (x + 0.5f) / w * 2f - 1f;
                float ny = (y + 0.5f) / h * 2f - 1f;
                float d = Mathf.Sqrt(nx * nx + ny * ny * 3.8f);
                float core = Mathf.Clamp01(1f - d * 1.35f);
                float halo = Mathf.Clamp01(1f - d);
                float a = Mathf.Clamp01(core * core + halo * halo * 0.55f);
                _sparkStreakTex.SetPixel(x, y, new Color(1f, 0.96f, 0.84f, a));
            }
            _sparkStreakTex.Apply();
            return _sparkStreakTex;
        }

        public static Texture2D GetRingGlowTexture()
        {
            if (_ringGlowTex != null) return _ringGlowTex;
            int size = 128;
            _ringGlowTex = MakeTex(size, size);
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f - r) / r, ny = (y + 0.5f - r) / r;
                float dist = Mathf.Sqrt(nx * nx + ny * ny);
                float band = Mathf.Exp(-Mathf.Pow((dist - 0.78f) / 0.10f, 2f));
                float inner = Mathf.Exp(-Mathf.Pow((dist - 0.56f) / 0.05f, 2f)) * 0.35f;
                _ringGlowTex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(band + inner)));
            }
            _ringGlowTex.Apply();
            return _ringGlowTex;
        }

        public static Texture2D GetCoinDiscTexture()
        {
            if (_coinDiscTex != null) return _coinDiscTex;
            int size = 64;
            _coinDiscTex = MakeTex(size, size);
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f - r) / r, ny = (y + 0.5f - r) / r;
                float d = Mathf.Sqrt(nx * nx + ny * ny);
                float a = Mathf.Clamp01((0.92f - d) * 14f);
                float rim = Mathf.Abs(d - 0.72f) < 0.09f ? 1.18f : 0.92f;
                float shine = Mathf.Clamp01(1f - Mathf.Abs(nx + ny - 0.35f) * 3.5f) * 0.35f;
                Color col = new Color(Mathf.Clamp01(1.0f * rim + shine), Mathf.Clamp01(0.82f * rim + shine), Mathf.Clamp01(0.26f * rim + shine * 0.7f), a);
                _coinDiscTex.SetPixel(x, y, col);
            }
            _coinDiscTex.Apply();
            return _coinDiscTex;
        }

        public static Texture2D GetStarSparkleTexture()
        {
            if (_starSparkleTex != null) return _starSparkleTex;
            int size = 64;
            _starSparkleTex = MakeTex(size, size);
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = Mathf.Abs((x + 0.5f - r) / r);
                float ny = Mathf.Abs((y + 0.5f - r) / r);
                float rad = Mathf.Sqrt(nx * nx + ny * ny);
                float star = Mathf.Clamp01(0.18f / (Mathf.Pow(nx, 0.75f) + Mathf.Pow(ny, 0.75f) + 0.08f) - 0.16f);
                float glow = Mathf.Clamp01(1f - rad);
                float a = Mathf.Clamp01(star * glow + glow * glow * glow * 0.65f);
                _starSparkleTex.SetPixel(x, y, new Color(1f, 0.98f, 0.90f, a));
            }
            _starSparkleTex.Apply();
            return _starSparkleTex;
        }

        public static Texture2D GetSpiceSpeckTexture()
        {
            if (_spiceSpeckTex != null) return _spiceSpeckTex;
            int size = 64;
            _spiceSpeckTex = MakeTex(size, size);
            Vector2[] grains = { new(0.0f, 0.0f), new(0.32f, 0.24f), new(-0.28f, 0.30f), new(0.26f, -0.32f), new(-0.34f, -0.22f) };
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f - r) / r, ny = (y + 0.5f - r) / r;
                float a = 0f;
                for (int g = 0; g < grains.Length; g++)
                {
                    float d = Vector2.Distance(new Vector2(nx, ny), grains[g]);
                    a = Mathf.Max(a, Mathf.Clamp01((0.24f - d) * 6f));
                }
                _spiceSpeckTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            _spiceSpeckTex.Apply();
            return _spiceSpeckTex;
        }

        private static Texture2D MakeTex(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            return t;
        }

        private static Material CreateParticleMat(string name, Texture2D tex, Color tint, bool additive = false)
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
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + (additive ? 15 : 0);
            return mat;
        }

        // Original 3 getters preserved 100%
        public static Material GetSteamMaterial()     => _steamMat     ??= CreateParticleMat("Mat_SoftSteam", GetWispyCurlTexture(), new Color(1f, 0.97f, 0.92f, 0.30f), false);
        public static Material GetWaterDropMaterial() => _waterMat     ??= CreateParticleMat("Mat_SoftWater", GetTeardropTexture(),  new Color(0.76f, 0.93f, 1f, 0.65f), false);
        public static Material GetSpiceDustMaterial() => _spiceDustMat ??= CreateParticleMat("Mat_SpiceDust", GetStarSparkleTexture(), new Color(1f, 0.84f, 0.44f, 0.75f), true);

        // New Pro VFX Materials
        public static Material GetCurlingSteamMaterial()   => _curlingSteamMat ??= CreateParticleMat("Mat_CurlingSteam", GetWispyCurlTexture(), new Color(1f, 0.96f, 0.90f, 0.36f), false);
        public static Material GetSparkAdditiveMaterial()  => _sparkAddMat     ??= CreateParticleMat("Mat_SparkAdd", GetSparkStreakTexture(), new Color(1f, 0.82f, 0.40f, 1f), true);
        public static Material GetRingGlowAdditiveMaterial()=> _ringGlowAddMat ??= CreateParticleMat("Mat_RingGlowAdd", GetRingGlowTexture(), GamePalette.Marigold, true);
        public static Material GetCoinMaterial()           => _coinMat         ??= CreateParticleMat("Mat_BrassCoin", GetCoinDiscTexture(), new Color(1f, 0.94f, 0.72f, 1f), false);
        public static Material GetFireflyAdditiveMaterial()=> _fireflyAddMat   ??= CreateParticleMat("Mat_FireflyAdd", GetStarSparkleTexture(), GamePalette.WarmBulbGlow, true);
        public static Material GetSpiceSpeckMaterial()     => _spiceSpeckMat   ??= CreateParticleMat("Mat_SpiceSpeck", GetSpiceSpeckTexture(), Color.white, false);
        public static Material GetRainStreakMaterial()     => _rainStreakMat   ??= CreateParticleMat("Mat_RainStreak", GetTeardropTexture(), new Color(0.82f, 0.91f, 0.98f, 0.55f), false);
    }
}
