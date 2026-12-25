using UnityEngine;

namespace ChaiThela.Core
{
    /// <summary>
    /// Procedural soft radial puff & droplet textures for ParticleSystem renderers
    /// so steam, spice dust, and water sprays never look like opaque squares!
    /// </summary>
    public static class ParticleTextureFactory
    {
        private static Texture2D _softPuffTex;
        private static Material _steamMat;
        private static Material _waterMat;
        private static Material _spiceDustMat;

        public static Texture2D GetSoftPuffTexture()
        {
            if (_softPuffTex != null) return _softPuffTex;
            int size = 64;
            _softPuffTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            _softPuffTex.wrapMode = TextureWrapMode.Clamp;
            _softPuffTex.filterMode = FilterMode.Bilinear;
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - r) / r;
                    float dy = (y + 0.5f - r) / r;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float noise = Mathf.PerlinNoise(x * 0.12f + 3.1f, y * 0.12f + 7.4f) * 0.25f;
                    float alpha = Mathf.Clamp01(1f - (dist + noise * 0.4f));
                    alpha = alpha * alpha * alpha; // silky Gaussian-like edge
                    _softPuffTex.SetPixel(x, y, new Color(1f, 0.98f, 0.95f, alpha));
                }
            }
            _softPuffTex.Apply();
            return _softPuffTex;
        }

        private static Material CreateSoftParticleMat(string name, Color tint)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (s == null) s = Shader.Find("Particles/Standard Unlit");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Unlit");
            var mat = new Material(s) { name = name };
            var tex = GetSoftPuffTexture();
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return mat;
        }

        public static Material GetSteamMaterial()
        {
            if (_steamMat == null)
                _steamMat = CreateSoftParticleMat("Mat_SoftSteam", new Color(1f, 0.97f, 0.92f, 0.24f));
            return _steamMat;
        }

        public static Material GetWaterDropMaterial()
        {
            if (_waterMat == null)
                _waterMat = CreateSoftParticleMat("Mat_SoftWater", new Color(0.72f, 0.92f, 1f, 0.58f));
            return _waterMat;
        }

        public static Material GetSpiceDustMaterial()
        {
            if (_spiceDustMat == null)
                _spiceDustMat = CreateSoftParticleMat("Mat_SpiceDust", new Color(0.92f, 0.78f, 0.45f, 0.52f));
            return _spiceDustMat;
        }
    }
}
