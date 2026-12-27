#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ChaiThela.EditorTools.RailwayStation
{
    public struct PbrTextureSet
    {
        public Texture2D NormalMap;
        public Texture2D MetallicGlossMap; // R = Metallic, A = Smoothness
        public Texture2D OcclusionMap;     // Grayscale cavity AO
    }

    /// <summary>
    /// Generates DX12/URP17-safe Sobel tangent-space Normal Maps, Metallic/Smoothness Mask Maps,
    /// and Cavity Ambient Occlusion Maps from procedural heightfields.
    /// Persists Normal Maps as PNG + TextureImporterType.NormalMap so Unity handles DXT5nm/BC5 swizzling!
    /// </summary>
    public static class StationPBRMapGenerator
    {
        public static PbrTextureSet GenerateAndPersist(
            string texDir,
            string key,
            float[] heightField,
            int size,
            float normalStrength,
            float baseMetallic,
            float baseSmoothness,
            float smoothnessVar,
            float aoStrength,
            bool repeat = true)
        {
            Directory.CreateDirectory(texDir);

            var normalTex     = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            var metalGlossTex = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            var aoTex         = new Texture2D(size, size, TextureFormat.RGBA32, true, true);

            Color[] nPixels = new Color[size * size];
            Color[] mPixels = new Color[size * size];
            Color[] aPixels = new Color[size * size];

            int Wrap(int v) => repeat ? (v % size + size) % size : Mathf.Clamp(v, 0, size - 1);
            float H(int x, int y) => heightField[Wrap(y) * size + Wrap(x)];

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float tl = H(x - 1, y + 1), tc = H(x, y + 1), tr = H(x + 1, y + 1);
                float ml = H(x - 1, y),                        mr = H(x + 1, y);
                float bl = H(x - 1, y - 1), bc = H(x, y - 1), br = H(x + 1, y - 1);

                float dx = (tr + 2f * mr + br) - (tl + 2f * ml + bl);
                float dy = (tl + 2f * tc + tr) - (bl + 2f * bc + br);

                Vector3 n = new Vector3(-dx * normalStrength, -dy * normalStrength, 1f).normalized;
                int idx = y * size + x;
                nPixels[idx] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);

                float h = H(x, y);
                float avg = (tc + bc + ml + mr) * 0.25f;
                float cavity = Mathf.Clamp01((h - avg) * 3.5f + 0.5f);
                float ao = Mathf.Lerp(1f, Mathf.Lerp(0.38f, 1f, Mathf.Clamp01(h * 0.55f + cavity * 0.45f)), aoStrength);
                aPixels[idx] = new Color(ao, ao, ao, 1f);

                float smooth = Mathf.Clamp01(baseSmoothness + (h - 0.5f) * smoothnessVar);
                float metal  = Mathf.Clamp01(baseMetallic * Mathf.Lerp(0.75f, 1f, ao));
                mPixels[idx] = new Color(metal, 0f, 0f, smooth);
            }

            normalTex.SetPixels(nPixels);     normalTex.Apply(false, false);
            metalGlossTex.SetPixels(mPixels); metalGlossTex.Apply(false, false);
            aoTex.SetPixels(aPixels);         aoTex.Apply(false, false);

            string nPath = $"{texDir}/{key}_Normal.png";
            string mPath = $"{texDir}/{key}_MetallicGloss.png";
            string aPath = $"{texDir}/{key}_AO.png";

            File.WriteAllBytes(nPath, normalTex.EncodeToPNG());
            File.WriteAllBytes(mPath, metalGlossTex.EncodeToPNG());
            File.WriteAllBytes(aPath, aoTex.EncodeToPNG());

            Object.DestroyImmediate(normalTex);
            Object.DestroyImmediate(metalGlossTex);
            Object.DestroyImmediate(aoTex);

            return new PbrTextureSet
            {
                NormalMap        = ConfigureAndLoad(nPath, isNormalMap: true,  repeat),
                MetallicGlossMap = ConfigureAndLoad(mPath, isNormalMap: false, repeat),
                OcclusionMap     = ConfigureAndLoad(aPath, isNormalMap: false, repeat)
            };
        }

        public static float[] ExtractLuminanceHeight(Texture2D source)
        {
            int w = source.width;
            int h = source.height;
            Color[] px = source.GetPixels();
            float[] heights = new float[w * h];
            for (int i = 0; i < px.Length; i++)
                heights[i] = px[i].grayscale;
            return heights;
        }

        private static Texture2D ConfigureAndLoad(string assetPath, bool isNormalMap, bool repeat)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType        = isNormalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture        = false;
                importer.wrapMode           = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                importer.anisoLevel         = 8;
                importer.mipmapEnabled      = true;
                importer.alphaIsTransparency = false;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        public static void ApplyPbrSet(
            Material mat,
            PbrTextureSet set,
            float bumpScale = 1f,
            float occlusionStrength = 0.85f,
            float glossMapScale = 1f,
            bool enableClearCoat = false,
            float clearCoatMask = 0.65f,
            float clearCoatSmoothness = 0.90f)
        {
            if (mat == null) return;
            if (set.NormalMap != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", set.NormalMap);
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (set.MetallicGlossMap != null && mat.HasProperty("_MetallicGlossMap"))
            {
                mat.SetTexture("_MetallicGlossMap", set.MetallicGlossMap);
                if (mat.HasProperty("_SmoothnessTextureChannel")) mat.SetFloat("_SmoothnessTextureChannel", 0f);
                if (mat.HasProperty("_GlossMapScale")) mat.SetFloat("_GlossMapScale", glossMapScale);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (set.OcclusionMap != null && mat.HasProperty("_OcclusionMap"))
            {
                mat.SetTexture("_OcclusionMap", set.OcclusionMap);
                if (mat.HasProperty("_OcclusionStrength")) mat.SetFloat("_OcclusionStrength", occlusionStrength);
                mat.EnableKeyword("_OCCLUSIONMAP");
            }
            if (enableClearCoat)
            {
                if (mat.HasProperty("_ClearCoatMask")) mat.SetFloat("_ClearCoatMask", clearCoatMask);
                if (mat.HasProperty("_ClearCoatSmoothness")) mat.SetFloat("_ClearCoatSmoothness", clearCoatSmoothness);
                mat.EnableKeyword("_CLEARCOAT");
            }
            EditorUtility.SetDirty(mat);
        }
    }
}
#endif
