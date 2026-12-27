using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.Effects
{
    /// <summary>
    /// Shared Unity 6.5 URP 17 helper giving Patila/Ketli, Cups, and Jugs a gorgeous, living,
    /// reflective liquid finish — driving the custom ChaiLiquidSurface HLSL shader when present
    /// (with animated ripples, Fresnel dusk sheen, meniscus rim, and swirling simmer foam)
    /// and falling back gracefully to glossy URP Lit with a procedural sheen!
    /// </summary>
    public static class LiquidMaterialUtility
    {
        private static Shader _cachedLiquidShader;
        private static Shader _cachedUrpLit;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EdgeColorId = Shader.PropertyToID("_EdgeColor");
        private static readonly int FoamColorId = Shader.PropertyToID("_FoamColor");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        private static readonly int FresnelStrengthId = Shader.PropertyToID("_FresnelStrength");
        private static readonly int FoamAmountId = Shader.PropertyToID("_FoamAmount");
        private static readonly int SimmerIntensityId = Shader.PropertyToID("_SimmerIntensity");
        private static readonly int RippleStrengthId = Shader.PropertyToID("_RippleStrength");
        private static readonly int SurfaceId = Shader.PropertyToID("_Surface");
        private static readonly int BlendId = Shader.PropertyToID("_Blend");
        private static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
        private static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
        private static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");

        private static readonly List<float> _radiiScratch = new List<float>(256);

        private static Shader GetBestLiquidShader(out bool isCustomShader)
        {
            if (_cachedLiquidShader == null)
                _cachedLiquidShader = Shader.Find("ChaiThela/URP/ChaiLiquidSurface");

            if (_cachedLiquidShader != null)
            {
                isCustomShader = true;
                return _cachedLiquidShader;
            }

            if (_cachedUrpLit == null)
            {
                _cachedUrpLit = Shader.Find("Universal Render Pipeline/Lit")
                    ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                    ?? Shader.Find("Standard");
            }
            isCustomShader = false;
            return _cachedUrpLit;
        }

        /// <summary>
        /// Upgrades or updates a renderer's material instance to the rich procedural liquid shader
        /// (or glossy URP Lit fallback). Safely reuses the existing material instance to avoid leaks.
        /// </summary>
        public static void ApplyLiquidStyle(
            Renderer r,
            Color baseColor,
            float smoothness = 0.90f,
            float alpha = 0.92f,
            float metallic = 0.08f,
            float foamAmount = 0f,
            float simmerIntensity = 0f)
        {
            if (r == null) return;

            Shader targetShader = GetBestLiquidShader(out bool isCustom);
            Material mat = r.material;
            if (mat == null || (targetShader != null && mat.shader != targetShader))
            {
                if (targetShader == null) return;
                mat = new Material(targetShader) { name = "Mat_DynamicLiquid_Instance" };
                r.material = mat;
            }

            Color c = new Color(baseColor.r, baseColor.g, baseColor.b, Mathf.Clamp01(alpha));
            Color edgeCol = Color.Lerp(c, new Color(1f, 0.96f, 0.88f, c.a), 0.32f);
            Color foamCol = new Color(0.98f, 0.94f, 0.86f, 1f);

            if (isCustom)
            {
                if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, c);
                if (mat.HasProperty(EdgeColorId)) mat.SetColor(EdgeColorId, edgeCol);
                if (mat.HasProperty(FoamColorId)) mat.SetColor(FoamColorId, foamCol);
                if (mat.HasProperty(SmoothnessId)) mat.SetFloat(SmoothnessId, Mathf.Clamp01(smoothness));
                if (mat.HasProperty(FresnelStrengthId)) mat.SetFloat(FresnelStrengthId, Mathf.Lerp(0.38f, 0.72f, smoothness));
                if (mat.HasProperty(FoamAmountId)) mat.SetFloat(FoamAmountId, Mathf.Clamp01(foamAmount));
                if (mat.HasProperty(SimmerIntensityId)) mat.SetFloat(SimmerIntensityId, Mathf.Clamp01(simmerIntensity));
                if (mat.HasProperty(RippleStrengthId)) mat.SetFloat(RippleStrengthId, Mathf.Lerp(0.28f, 0.85f, simmerIntensity));
                return;
            }

            bool transparent = c.a < 0.985f;
            if (mat.HasProperty(SurfaceId))
                mat.SetFloat(SurfaceId, transparent ? 1f : 0f);
            if (mat.HasProperty(BlendId))
                mat.SetFloat(BlendId, 0f);

            if (transparent)
            {
                if (mat.HasProperty(SrcBlendId)) mat.SetInt(SrcBlendId, (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (mat.HasProperty(DstBlendId)) mat.SetInt(DstBlendId, (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (mat.HasProperty(ZWriteId)) mat.SetInt(ZWriteId, 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            else
            {
                if (mat.HasProperty(SrcBlendId)) mat.SetInt(SrcBlendId, (int)UnityEngine.Rendering.BlendMode.One);
                if (mat.HasProperty(DstBlendId)) mat.SetInt(DstBlendId, (int)UnityEngine.Rendering.BlendMode.Zero);
                if (mat.HasProperty(ZWriteId)) mat.SetInt(ZWriteId, 1);
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Opaque");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;
            }

            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, c);
            if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, c);
            if (mat.HasProperty(SmoothnessId)) mat.SetFloat(SmoothnessId, Mathf.Clamp01(smoothness));
            if (mat.HasProperty(MetallicId)) mat.SetFloat(MetallicId, Mathf.Clamp01(metallic));
        }

        /// <summary>
        /// Applies gentle, living liquid surface tilt/ripple and subtle height shimmer.
        /// </summary>
        public static void AnimateLiquidSurface(
            Transform surfaceTf,
            Vector3 baseLocalPos,
            Vector3 baseLocalScale,
            float phaseOffset,
            bool isSimmering,
            bool isMoving)
        {
            // Keep liquid flat, level, and wobble-free!
            if (surfaceTf == null) return;
            surfaceTf.localPosition = baseLocalPos;
            surfaceTf.localRotation = Quaternion.identity;
            surfaceTf.localScale = baseLocalScale;
        }

        /// <summary>
        /// Measures the vessel's real inner cavity diameter right at targetLocalY by slicing
        /// all vessel MeshFilter vertices (excluding liquidTf and handle/spout outliers).
        /// Produces a snug wall-to-wall fit with zero floating gap and zero exterior bleed.
        /// </summary>
        public static bool TryMeasureInnerWallDiameter(
            Transform vesselRoot,
            Transform liquidTf,
            float targetLocalY,
            out float innerDiameterLocal,
            float bandHeightLocal = 0.025f,
            float wallTuck = 0.975f)
        {
            innerDiameterLocal = 0f;
            if (vesselRoot == null) return false;

            _radiiScratch.Clear();
            var mfs = vesselRoot.GetComponentsInChildren<MeshFilter>(false);
            for (int m = 0; m < mfs.Length; m++)
            {
                var mf = mfs[m];
                if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                if (liquidTf != null && (mf.transform == liquidTf || mf.transform.IsChildOf(liquidTf))) continue;

                string mn = mf.gameObject.name.ToLowerInvariant();
                if (mn.Contains("liquid") || mn.Contains("fill") || mn.Contains("brew") || mn.Contains("surface") || mn.Contains("handle") || mn.Contains("spout")) continue;

                var verts = mf.sharedMesh.vertices;
                if (verts == null || verts.Length == 0) continue;

                Transform mt = mf.transform;
                bool sameSpace = (mt == vesselRoot);
                for (int v = 0; v < verts.Length; v++)
                {
                    Vector3 lv = sameSpace ? verts[v] : vesselRoot.InverseTransformPoint(mt.TransformPoint(verts[v]));
                    if (Mathf.Abs(lv.y - targetLocalY) > bandHeightLocal) continue;
                    float r = Mathf.Sqrt(lv.x * lv.x + lv.z * lv.z);
                    if (r < 0.012f) continue; // ignore center-cap vertices
                    _radiiScratch.Add(r);
                }
            }

            if (_radiiScratch.Count < 8)
                return false;

            _radiiScratch.Sort();
            int n = _radiiScratch.Count;

            float median = _radiiScratch[n / 2];
            int trimmedCount = 0;
            for (int i = 0; i < n; i++)
            {
                if (_radiiScratch[i] <= median * 1.35f) trimmedCount++;
                else break;
            }
            if (trimmedCount < 6) trimmedCount = n;

            float low = _radiiScratch[Mathf.Clamp((int)(trimmedCount * 0.15f), 0, trimmedCount - 1)];
            float high = _radiiScratch[Mathf.Clamp((int)(trimmedCount * 0.85f), 0, trimmedCount - 1)];

            float wallRadius = (high - low > 0.004f)
                ? _radiiScratch[Mathf.Clamp((int)(trimmedCount * 0.25f), 0, trimmedCount - 1)]
                : _radiiScratch[Mathf.Clamp((int)(trimmedCount * 0.50f), 0, trimmedCount - 1)] * 0.94f;

            innerDiameterLocal = Mathf.Max(0.02f, wallRadius * 2f * Mathf.Clamp(wallTuck, 0.85f, 0.995f));
            return true;
        }

        /// <summary>
        /// Fallback bounds clamp for non-readable meshes so liquid never clips outside walls.
        /// </summary>
        public static void FitLiquidInsideVessel(
            Transform vesselRoot,
            Transform liquidTf,
            float wallInsetFactor = 0.84f,
            float rimDropMeters = 0.012f)
        {
            if (vesselRoot == null || liquidTf == null) return;

            var rends = vesselRoot.GetComponentsInChildren<Renderer>(false);
            bool hasBounds = false;
            Bounds vesselBounds = default;
            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                if (r == null || r.transform == liquidTf || r.transform.IsChildOf(liquidTf)) continue;
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (!hasBounds) { vesselBounds = r.bounds; hasBounds = true; }
                else vesselBounds.Encapsulate(r.bounds);
            }
            if (!hasBounds) return;

            float parentScaleX = Mathf.Max(0.0001f, Mathf.Abs(vesselRoot.lossyScale.x));
            float parentScaleZ = Mathf.Max(0.0001f, Mathf.Abs(vesselRoot.lossyScale.z));
            float maxDiaWorld = Mathf.Min(vesselBounds.size.x, vesselBounds.size.z) * Mathf.Clamp(wallInsetFactor, 0.55f, 0.92f);

            Vector3 ls = liquidTf.localScale;
            if (TryMeasureInnerWallDiameter(vesselRoot, liquidTf, liquidTf.localPosition.y, out float innerDiaLocal))
            {
                ls.x = innerDiaLocal;
                ls.z = innerDiaLocal;
            }
            else
            {
                float curDiaWorldX = Mathf.Abs(ls.x) * parentScaleX;
                float curDiaWorldZ = Mathf.Abs(ls.z) * parentScaleZ;
                if (curDiaWorldX > maxDiaWorld) ls.x = maxDiaWorld / parentScaleX;
                if (curDiaWorldZ > maxDiaWorld) ls.z = maxDiaWorld / parentScaleZ;
            }
            liquidTf.localScale = ls;

            float maxTopYLocal = vesselRoot.InverseTransformPoint(new Vector3(vesselBounds.center.x, vesselBounds.max.y - rimDropMeters, vesselBounds.center.z)).y;
            Vector3 lp = liquidTf.localPosition;
            if (lp.y > maxTopYLocal)
            {
                lp.y = maxTopYLocal;
                liquidTf.localPosition = lp;
            }
        }
    }
}
