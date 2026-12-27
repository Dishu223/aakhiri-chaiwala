#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ChaiThela.EditorTools.RailwayStation
{
    /// <summary>
    /// High-throughput procedural mesh batcher (v2 AAA Upgrade) with:
    /// - True beveled/chamfered 3D boxes with smooth analytical fillet normals
    /// - Catmull-Rom subdivided smooth lathe domes (eliminates faceted domes/chhatris)
    /// - Smooth subdivided arch vaults, fluted columns, and 3-tier molded cornices
    /// - Deterministic fBm + Voronoi noise-displaced ballast beds, corrugated canopies & ground aprons
    /// - Automatic mesh.RecalculateTangents() so URP _BumpMap normal maps render cleanly on DX12!
    /// </summary>
    public class StationMeshBatcher
    {
        private class Bucket
        {
            public Material Mat;
            public readonly List<Vector3> Verts = new List<Vector3>(8192);
            public readonly List<Vector3> Norms = new List<Vector3>(8192);
            public readonly List<Vector2> Uvs   = new List<Vector2>(8192);
            public readonly List<int>     Tris  = new List<int>(16384);
            public bool CastShadows = true;
        }

        private readonly Dictionary<Material, Bucket> _buckets = new Dictionary<Material, Bucket>();
        private readonly List<Bucket> _ordered = new List<Bucket>();

        public int TotalTriangles { get; private set; }
        public int DrawCallCount => _ordered.Count;

        private Bucket GetBucket(Material mat, bool castShadows = true)
        {
            if (!_buckets.TryGetValue(mat, out var b))
            {
                b = new Bucket { Mat = mat, CastShadows = castShadows };
                _buckets[mat] = b;
                _ordered.Add(b);
            }
            return b;
        }

        // ─── Core Primitives ──────────────────────────────────────────────────

        public void AddQuad(Material mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector2 uvD, bool castShadows = true)
        {
            if (mat == null) return;
            var bk = GetBucket(mat, castShadows);
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            int i0 = bk.Verts.Count;
            bk.Verts.Add(a); bk.Verts.Add(b); bk.Verts.Add(c); bk.Verts.Add(d);
            bk.Norms.Add(n); bk.Norms.Add(n); bk.Norms.Add(n); bk.Norms.Add(n);
            bk.Uvs.Add(uvA); bk.Uvs.Add(uvB); bk.Uvs.Add(uvC); bk.Uvs.Add(uvD);
            bk.Tris.Add(i0); bk.Tris.Add(i0 + 1); bk.Tris.Add(i0 + 2);
            bk.Tris.Add(i0); bk.Tris.Add(i0 + 2); bk.Tris.Add(i0 + 3);
            TotalTriangles += 2;
        }

        public void AddBox(Material mat, Vector3 center, Vector3 size, Quaternion rot = default, float uvScale = 0.5f, bool castShadows = true)
        {
            if (mat == null) return;
            if (rot.x == 0f && rot.y == 0f && rot.z == 0f && rot.w == 0f) rot = Quaternion.identity;
            Vector3 h = size * 0.5f;

            Vector3[] corners =
            {
                new Vector3(-h.x, -h.y, -h.z), new Vector3( h.x, -h.y, -h.z),
                new Vector3( h.x,  h.y, -h.z), new Vector3(-h.x,  h.y, -h.z),
                new Vector3(-h.x, -h.y,  h.z), new Vector3( h.x, -h.y,  h.z),
                new Vector3( h.x,  h.y,  h.z), new Vector3(-h.x,  h.y,  h.z),
            };
            for (int i = 0; i < 8; i++) corners[i] = center + rot * corners[i];

            float ux = Mathf.Max(0.01f, size.x * uvScale);
            float uy = Mathf.Max(0.01f, size.y * uvScale);
            float uz = Mathf.Max(0.01f, size.z * uvScale);

            AddQuad(mat, corners[0], corners[3], corners[2], corners[1], new Vector2(0,0), new Vector2(0,uy), new Vector2(ux,uy), new Vector2(ux,0), castShadows);
            AddQuad(mat, corners[5], corners[6], corners[7], corners[4], new Vector2(0,0), new Vector2(0,uy), new Vector2(ux,uy), new Vector2(ux,0), castShadows);
            AddQuad(mat, corners[4], corners[7], corners[3], corners[0], new Vector2(0,0), new Vector2(0,uy), new Vector2(uz,uy), new Vector2(uz,0), castShadows);
            AddQuad(mat, corners[1], corners[2], corners[6], corners[5], new Vector2(0,0), new Vector2(0,uy), new Vector2(uz,uy), new Vector2(uz,0), castShadows);
            AddQuad(mat, corners[3], corners[7], corners[6], corners[2], new Vector2(0,0), new Vector2(0,uz), new Vector2(ux,uz), new Vector2(ux,0), castShadows);
            AddQuad(mat, corners[4], corners[0], corners[1], corners[5], new Vector2(0,0), new Vector2(0,uz), new Vector2(ux,uz), new Vector2(ux,0), castShadows);
        }

        // ─── v2 Bevels & Subdivisions ─────────────────────────────────────────

        /// <summary>
        /// True rounded/chamfered 3D box (corners + edges) via rounded-cube SDF projection.
        /// Smooth fillet normals catch golden-hour specular rim highlights instead of harsh 90° edges.
        /// </summary>
        public void AddBeveledBox(
            Material mat,
            Vector3 center,
            Vector3 size,
            float bevel = 0.04f,
            int bevelSegs = 2,
            Quaternion rot = default,
            float uvScale = 0.5f,
            bool castShadows = true)
        {
            if (mat == null) return;
            if (rot.x == 0f && rot.y == 0f && rot.z == 0f && rot.w == 0f) rot = Quaternion.identity;

            Vector3 half = size * 0.5f;
            float maxBevel = Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.42f;
            if (maxBevel < 0.002f)
            {
                AddBox(mat, center, size, rot, uvScale, castShadows);
                return;
            }

            float r = Mathf.Clamp(bevel, 0.002f, maxBevel);
            int s = Mathf.Clamp(bevelSegs, 1, 3);
            Vector3 inner = new Vector3(
                Mathf.Max(0f, half.x - r),
                Mathf.Max(0f, half.y - r),
                Mathf.Max(0f, half.z - r));

            int n = 2 * s + 1;
            Vector3[] faceNormals = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            Vector3[] faceRight   = { Vector3.back, Vector3.forward, Vector3.right, Vector3.right, Vector3.right, Vector3.left };
            Vector3[] faceUp      = { Vector3.up, Vector3.up, Vector3.back, Vector3.forward, Vector3.up, Vector3.up };

            var bk = GetBucket(mat, castShadows);
            int[] grid = new int[(n + 1) * (n + 1)];

            for (int f = 0; f < 6; f++)
            {
                Vector3 fn = faceNormals[f];
                Vector3 fr = faceRight[f];
                Vector3 fu = faceUp[f];

                float halfR = Mathf.Abs(Vector3.Dot(fr, half));
                float halfU = Mathf.Abs(Vector3.Dot(fu, half));
                float halfN = Mathf.Abs(Vector3.Dot(fn, half));
                float inR = Mathf.Max(0f, halfR - r);
                float inU = Mathf.Max(0f, halfU - r);

                for (int iy = 0; iy <= n; iy++)
                {
                    float vCoord = MapBevelAxis(iy, s, n, inU, r);
                    for (int ix = 0; ix <= n; ix++)
                    {
                        float uCoord = MapBevelAxis(ix, s, n, inR, r);
                        Vector3 p = fr * uCoord + fu * vCoord + fn * halfN;

                        Vector3 clamped = new Vector3(
                            Mathf.Clamp(p.x, -inner.x, inner.x),
                            Mathf.Clamp(p.y, -inner.y, inner.y),
                            Mathf.Clamp(p.z, -inner.z, inner.z));

                        Vector3 delta = p - clamped;
                        float len = delta.magnitude;
                        Vector3 localN = len > 1e-6f ? (delta / len) : fn;
                        Vector3 localP = clamped + localN * r;

                        Vector3 worldP = center + rot * localP;
                        Vector3 worldN = (rot * localN).normalized;
                        Vector2 uv = new Vector2((uCoord + halfR) * uvScale, (vCoord + halfU) * uvScale);

                        grid[iy * (n + 1) + ix] = bk.Verts.Count;
                        bk.Verts.Add(worldP);
                        bk.Norms.Add(worldN);
                        bk.Uvs.Add(uv);
                    }
                }

                for (int iy = 0; iy < n; iy++)
                {
                    for (int ix = 0; ix < n; ix++)
                    {
                        int i00 = grid[iy * (n + 1) + ix];
                        int i10 = grid[iy * (n + 1) + ix + 1];
                        int i01 = grid[(iy + 1) * (n + 1) + ix];
                        int i11 = grid[(iy + 1) * (n + 1) + ix + 1];

                        bk.Tris.Add(i00); bk.Tris.Add(i01); bk.Tris.Add(i11);
                        bk.Tris.Add(i00); bk.Tris.Add(i11); bk.Tris.Add(i10);
                        TotalTriangles += 2;
                    }
                }
            }
        }

        private static float MapBevelAxis(int idx, int s, int n, float innerHalf, float r)
        {
            if (idx <= s)
            {
                float t = (float)idx / s;
                return -innerHalf - r * Mathf.Cos(t * Mathf.PI * 0.5f);
            }
            if (idx >= n - s)
            {
                float t = (float)(idx - (n - s)) / s;
                return innerHalf + r * Mathf.Sin(t * Mathf.PI * 0.5f);
            }
            return 0f;
        }

        /// <summary>3-tier stepped beveled cornice for Indo-Saracenic rooflines & Clock Tower ledges.</summary>
        public void AddMoldedCornice(Material mat, Vector3 center, float length, float totalDepth, float totalHeight, Quaternion rot = default)
        {
            if (rot.x == 0f && rot.y == 0f && rot.z == 0f && rot.w == 0f) rot = Quaternion.identity;
            float h1 = totalHeight * 0.28f;
            float h2 = totalHeight * 0.36f;
            float h3 = totalHeight * 0.36f;
            AddBeveledBox(mat, center + rot * Vector3.up * (-totalHeight * 0.5f + h1 * 0.5f), new Vector3(length, h1, totalDepth * 0.72f), h1 * 0.22f, 1, rot);
            AddBeveledBox(mat, center + rot * Vector3.up * (-totalHeight * 0.5f + h1 + h2 * 0.5f), new Vector3(length + 0.08f, h2, totalDepth * 0.88f), h2 * 0.24f, 1, rot);
            AddBeveledBox(mat, center + rot * Vector3.up * (totalHeight * 0.5f - h3 * 0.5f), new Vector3(length + 0.16f, h3, totalDepth), h3 * 0.26f, 2, rot);
        }

        /// <summary>Fluted heritage column with subtle classical entasis bulge.</summary>
        public void AddFlutedColumn(Material mat, Vector3 baseCenter, float height, float baseRadius, float topRadius, int flutes = 12, float fluteDepth = 0.014f, int heightSegs = 6)
        {
            if (mat == null) return;
            int radial = flutes * 2;
            var bk = GetBucket(mat, true);
            int baseIdx = bk.Verts.Count;
            int stride = radial + 1;

            for (int y = 0; y <= heightSegs; y++)
            {
                float t = (float)y / heightSegs;
                float entasis = Mathf.Sin(t * Mathf.PI) * 0.04f;
                float rBase = Mathf.Lerp(baseRadius, topRadius, t) * (1f + entasis);
                float py = t * height;

                for (int i = 0; i <= radial; i++)
                {
                    float frac = (float)i / radial;
                    float ang = frac * Mathf.PI * 2f;
                    float fluteMask = Mathf.SmoothStep(0f, 1f, t / 0.14f) * Mathf.SmoothStep(0f, 1f, (1f - t) / 0.14f);
                    float flute = -Mathf.Abs(Mathf.Sin(ang * flutes * 0.5f)) * fluteDepth * fluteMask;
                    float rad = rBase + flute;

                    Vector3 p = baseCenter + new Vector3(Mathf.Cos(ang) * rad, py, Mathf.Sin(ang) * rad);
                    Vector3 n = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)).normalized;
                    bk.Verts.Add(p);
                    bk.Norms.Add(n);
                    bk.Uvs.Add(new Vector2(frac * 2f, py * 0.5f));
                }
            }

            for (int y = 0; y < heightSegs; y++)
            for (int i = 0; i < radial; i++)
            {
                int i00 = baseIdx + y * stride + i;
                int i10 = i00 + 1;
                int i01 = baseIdx + (y + 1) * stride + i;
                int i11 = i01 + 1;
                bk.Tris.Add(i00); bk.Tris.Add(i01); bk.Tris.Add(i11);
                bk.Tris.Add(i00); bk.Tris.Add(i11); bk.Tris.Add(i10);
                TotalTriangles += 2;
            }
        }

        /// <summary>
        /// High-resolution Catmull-Rom subdivided lathe dome with analytical smooth normals.
        /// Eliminates all flat facets on the Clock Tower golden dome & corner chhatris!
        /// </summary>
        public void AddSubdividedLatheDome(
            Material mat,
            Vector3 baseCenter,
            Vector2[] controlProfile,
            int radialSegs = 40,
            int profileSubdivs = 4,
            float uvScaleU = 2f,
            float uvScaleV = 1f)
        {
            if (mat == null || controlProfile == null || controlProfile.Length < 2) return;
            radialSegs = Mathf.Max(16, radialSegs);
            profileSubdivs = Mathf.Max(1, profileSubdivs);

            var profile = new List<Vector2>((controlProfile.Length - 1) * profileSubdivs + 1);
            for (int i = 0; i < controlProfile.Length - 1; i++)
            {
                Vector2 p0 = controlProfile[Mathf.Max(0, i - 1)];
                Vector2 p1 = controlProfile[i];
                Vector2 p2 = controlProfile[i + 1];
                Vector2 p3 = controlProfile[Mathf.Min(controlProfile.Length - 1, i + 2)];

                for (int s = 0; s < profileSubdivs; s++)
                {
                    float t = (float)s / profileSubdivs;
                    Vector2 pt = CatmullRom(p0, p1, p2, p3, t);
                    pt.x = Mathf.Max(0.002f, pt.x);
                    profile.Add(pt);
                }
            }
            Vector2 last = controlProfile[controlProfile.Length - 1];
            last.x = Mathf.Max(0.002f, last.x);
            profile.Add(last);

            int ringCount = profile.Count;
            float[] arcV = new float[ringCount];
            for (int i = 1; i < ringCount; i++)
                arcV[i] = arcV[i - 1] + Vector2.Distance(profile[i - 1], profile[i]);
            float totalArc = Mathf.Max(1e-4f, arcV[ringCount - 1]);

            Vector2[] profNorm = new Vector2[ringCount];
            for (int i = 0; i < ringCount; i++)
            {
                Vector2 prev = profile[Mathf.Max(0, i - 1)];
                Vector2 next = profile[Mathf.Min(ringCount - 1, i + 1)];
                Vector2 tan = (next - prev).normalized;
                profNorm[i] = new Vector2(tan.y, -tan.x).normalized;
                if (profNorm[i].sqrMagnitude < 1e-6f) profNorm[i] = Vector2.up;
            }

            var bk = GetBucket(mat, true);
            int baseIdx = bk.Verts.Count;
            int stride = radialSegs + 1;

            for (int r = 0; r < ringCount; r++)
            {
                float radius = profile[r].x;
                float y = profile[r].y;
                float nr = profNorm[r].x;
                float ny = profNorm[r].y;
                float v = (arcV[r] / totalArc) * uvScaleV;

                for (int a = 0; a <= radialSegs; a++)
                {
                    float uFrac = (float)a / radialSegs;
                    float theta = uFrac * Mathf.PI * 2f;
                    float c = Mathf.Cos(theta);
                    float s = Mathf.Sin(theta);

                    bk.Verts.Add(baseCenter + new Vector3(c * radius, y, s * radius));
                    bk.Norms.Add(new Vector3(c * nr, ny, s * nr).normalized);
                    bk.Uvs.Add(new Vector2(uFrac * uvScaleU, v));
                }
            }

            for (int r = 0; r < ringCount - 1; r++)
            for (int a = 0; a < radialSegs; a++)
            {
                int i00 = baseIdx + r * stride + a;
                int i10 = i00 + 1;
                int i01 = baseIdx + (r + 1) * stride + a;
                int i11 = i01 + 1;
                bk.Tris.Add(i00); bk.Tris.Add(i01); bk.Tris.Add(i11);
                bk.Tris.Add(i00); bk.Tris.Add(i11); bk.Tris.Add(i10);
                TotalTriangles += 2;
            }
        }

        private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        /// <summary>Upgraded LatheDome routes automatically to Catmull-Rom smooth subdivision!</summary>
        public void AddLatheDome(Material mat, Vector3 baseCenter, Vector2[] radiusHeightPairs, int segs = 16)
        {
            AddSubdividedLatheDome(mat, baseCenter, radiusHeightPairs, Mathf.Max(36, segs * 2), 4);
        }

        /// <summary>Smooth subdivided barrel-vault arch ribbon (used for FOB corrugated roofs).</summary>
        public void AddArchRibbon(Material mat, Vector3 center, float radius, float lengthAlongZ, float thickness, int segs = 10)
        {
            if (mat == null) return;
            int subSegs = Mathf.Max(24, segs * 3);
            float hz = lengthAlongZ * 0.5f;
            float rIn = Mathf.Max(0.1f, radius - thickness * 0.5f);
            float rOut = radius + thickness * 0.5f;

            var bk = GetBucket(mat, true);
            int baseOut = bk.Verts.Count;
            // Outer curved vault + subtle longitudinal corrugation noise
            int zSteps = Mathf.Max(8, Mathf.RoundToInt(lengthAlongZ / 3.5f));
            for (int iz = 0; iz <= zSteps; iz++)
            {
                float tz = (float)iz / zSteps;
                float z = Mathf.Lerp(-hz, hz, tz);
                for (int ia = 0; ia <= subSegs; ia++)
                {
                    float ta = (float)ia / subSegs;
                    float a = Mathf.PI * ta;
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    float dent = FbmPerlin((center.x + ca * rOut) * 0.35f, (center.z + z) * 0.35f, 2) * 0.018f;
                    Vector3 pos = center + new Vector3(ca * (rOut + dent), sa * (rOut + dent), z);
                    Vector3 n = new Vector3(ca, sa, 0f).normalized;
                    bk.Verts.Add(pos);
                    bk.Norms.Add(n);
                    bk.Uvs.Add(new Vector2(ta * radius * 1.4f, tz * lengthAlongZ * 0.45f));
                }
            }
            int stride = subSegs + 1;
            for (int iz = 0; iz < zSteps; iz++)
            for (int ia = 0; ia < subSegs; ia++)
            {
                int i00 = baseOut + iz * stride + ia;
                int i10 = i00 + 1;
                int i01 = baseOut + (iz + 1) * stride + ia;
                int i11 = i01 + 1;
                bk.Tris.Add(i00); bk.Tris.Add(i10); bk.Tris.Add(i11);
                bk.Tris.Add(i00); bk.Tris.Add(i11); bk.Tris.Add(i01);
                TotalTriangles += 2;
            }

            // Inner soffit surface
            int baseIn = bk.Verts.Count;
            for (int iz = 0; iz <= 1; iz++)
            {
                float z = iz == 0 ? -hz : hz;
                for (int ia = 0; ia <= subSegs; ia++)
                {
                    float ta = (float)ia / subSegs;
                    float a = Mathf.PI * ta;
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    bk.Verts.Add(center + new Vector3(ca * rIn, sa * rIn, z));
                    bk.Norms.Add(new Vector3(-ca, -sa, 0f).normalized);
                    bk.Uvs.Add(new Vector2(ta * radius * 1.4f, iz * lengthAlongZ * 0.45f));
                }
            }
            for (int ia = 0; ia < subSegs; ia++)
            {
                int i00 = baseIn + ia;
                int i10 = i00 + 1;
                int i01 = baseIn + stride + ia;
                int i11 = i01 + 1;
                bk.Tris.Add(i00); bk.Tris.Add(i01); bk.Tris.Add(i11);
                bk.Tris.Add(i00); bk.Tris.Add(i11); bk.Tris.Add(i10);
                TotalTriangles += 2;
            }
        }

        // ─── v2 Deterministic Noise Displacement ──────────────────────────────

        private static float Hash21(float x, float z)
        {
            float h = Mathf.Sin(x * 127.1f + z * 311.7f) * 43758.5453123f;
            return h - Mathf.Floor(h);
        }

        private static float FbmPerlin(float x, float z, int octaves = 3, float lacunarity = 2.05f, float gain = 0.5f)
        {
            float sum = 0f, amp = 0.5f, freq = 1f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += (Mathf.PerlinNoise(x * freq + 17.3f, z * freq + 41.7f) * 2f - 1f) * amp;
                norm += amp;
                freq *= lacunarity;
                amp *= gain;
            }
            return sum / Mathf.Max(1e-4f, norm);
        }

        private static float VoronoiEdge(float x, float z)
        {
            float ix = Mathf.Floor(x), iz = Mathf.Floor(z);
            float fx = x - ix, fz = z - iz;
            float d1 = 8f, d2 = 8f;
            for (int oz = -1; oz <= 1; oz++)
            for (int ox = -1; ox <= 1; ox++)
            {
                float rx = ox + Hash21(ix + ox, iz + oz) - fx;
                float rz = oz + Hash21(ix + ox + 13.7f, iz + oz + 7.1f) - fz;
                float d = rx * rx + rz * rz;
                if (d < d1) { d2 = d1; d1 = d; }
                else if (d < d2) { d2 = d; }
            }
            return Mathf.Clamp01(Mathf.Sqrt(d2) - Mathf.Sqrt(d1));
        }

        /// <summary>
        /// Subdivided trapezoidal crushed-granite ballast bed with deterministic fBm + Voronoi
        /// vertex displacement and smooth cross-section normals!
        /// </summary>
        public void AddDisplacedBallastBed(
            Material mat,
            float zCenter,
            float xMin,
            float xMax,
            float bottomWidth,
            float topWidth,
            float height,
            int segsX = 140,
            int segsZ = 10,
            float amp = 0.042f,
            float uvScale = 0.55f)
        {
            if (mat == null) return;
            var bk = GetBucket(mat, true);
            int baseIdx = bk.Verts.Count;
            int strideZ = segsZ + 1;
            float halfBot = bottomWidth * 0.5f;
            float halfTop = topWidth * 0.5f;
            float slopeDenom = Mathf.Max(0.05f, halfBot - halfTop);

            Vector3[] gridPos = new Vector3[(segsX + 1) * strideZ];
            Vector2[] gridUv  = new Vector2[(segsX + 1) * strideZ];

            for (int ix = 0; ix <= segsX; ix++)
            {
                float tx = (float)ix / segsX;
                float x = Mathf.Lerp(xMin, xMax, tx);

                for (int iz = 0; iz <= segsZ; iz++)
                {
                    float tz = (float)iz / segsZ;
                    float s = tz * 2f - 1f; // -1..+1
                    float absS = Mathf.Abs(s);
                    float z = zCenter + s * halfBot;

                    float distFromEdge = halfBot - absS * halfBot;
                    float slopeT = Mathf.Clamp01(distFromEdge / slopeDenom);
                    float y = height * slopeT;

                    float macro = FbmPerlin(x * 0.42f, z * 0.42f, 3);
                    float micro = VoronoiEdge(x * 3.4f, z * 3.4f) * 2f - 1f;
                    float edgeFade = Mathf.SmoothStep(0f, 1f, (1f - absS) * 4.5f);
                    // Keep crest displacement subtler so concrete sleepers seat cleanly
                    float crestScale = Mathf.Lerp(1.0f, 0.45f, slopeT);
                    y += (macro * 0.65f + micro * 0.35f) * amp * edgeFade * crestScale;

                    int idx = ix * strideZ + iz;
                    gridPos[idx] = new Vector3(x, Mathf.Max(0f, y), z);
                    gridUv[idx]  = new Vector2((x - xMin) * uvScale, tz * bottomWidth * uvScale);
                }
            }

            // Compute smooth central-difference normals
            for (int ix = 0; ix <= segsX; ix++)
            for (int iz = 0; iz <= segsZ; iz++)
            {
                int idx = ix * strideZ + iz;
                Vector3 pL = gridPos[Mathf.Max(0, ix - 1) * strideZ + iz];
                Vector3 pR = gridPos[Mathf.Min(segsX, ix + 1) * strideZ + iz];
                Vector3 pB = gridPos[ix * strideZ + Mathf.Max(0, iz - 1)];
                Vector3 pF = gridPos[ix * strideZ + Mathf.Min(segsZ, iz + 1)];
                Vector3 n = Vector3.Cross(pF - pB, pR - pL).normalized;
                if (n.y < 0f) n = -n;
                if (n.sqrMagnitude < 1e-4f) n = Vector3.up;

                bk.Verts.Add(gridPos[idx]);
                bk.Norms.Add(n);
                bk.Uvs.Add(gridUv[idx]);
            }

            for (int ix = 0; ix < segsX; ix++)
            for (int iz = 0; iz < segsZ; iz++)
            {
                int i00 = baseIdx + ix * strideZ + iz;
                int i10 = baseIdx + (ix + 1) * strideZ + iz;
                int i01 = i00 + 1;
                int i11 = i10 + 1;
                bk.Tris.Add(i00); bk.Tris.Add(i01); bk.Tris.Add(i11);
                bk.Tris.Add(i00); bk.Tris.Add(i11); bk.Tris.Add(i10);
                TotalTriangles += 2;
            }
        }

        /// <summary>Subdivided corrugated roof sheet with subtle weathering warp/dent noise.</summary>
        public void AddCorrugatedCanopySheet(
            Material mat,
            Vector3 center,
            float lengthX,
            float widthZ,
            float slopeDegX,
            int segsX = 32,
            int segsZ = 8,
            float uvScale = 0.5f)
        {
            if (mat == null) return;
            var bk = GetBucket(mat, true);
            int baseIdx = bk.Verts.Count;
            int strideZ = segsZ + 1;
            Quaternion rot = Quaternion.Euler(slopeDegX, 0f, 0f);
            float hx = lengthX * 0.5f;
            float hz = widthZ * 0.5f;

            Vector3[] pts = new Vector3[(segsX + 1) * strideZ];
            Vector2[] uvs = new Vector2[(segsX + 1) * strideZ];

            for (int ix = 0; ix <= segsX; ix++)
            {
                float tx = (float)ix / segsX;
                float lx = Mathf.Lerp(-hx, hx, tx);
                for (int iz = 0; iz <= segsZ; iz++)
                {
                    float tz = (float)iz / segsZ;
                    float lz = Mathf.Lerp(-hz, hz, tz);
                    float rib = Mathf.Sin(lx * 14f) * 0.018f;
                    float warp = FbmPerlin((center.x + lx) * 0.25f, (center.z + lz) * 0.25f, 2) * 0.022f;
                    pts[ix * strideZ + iz] = center + rot * new Vector3(lx, rib + warp, lz);
                    uvs[ix * strideZ + iz] = new Vector2(tx * lengthX * uvScale, tz * widthZ * uvScale);
                }
            }

            for (int ix = 0; ix <= segsX; ix++)
            for (int iz = 0; iz <= segsZ; iz++)
            {
                int idx = ix * strideZ + iz;
                Vector3 pL = pts[Mathf.Max(0, ix - 1) * strideZ + iz];
                Vector3 pR = pts[Mathf.Min(segsX, ix + 1) * strideZ + iz];
                Vector3 pB = pts[ix * strideZ + Mathf.Max(0, iz - 1)];
                Vector3 pF = pts[ix * strideZ + Mathf.Min(segsZ, iz + 1)];
                Vector3 n = Vector3.Cross(pF - pB, pR - pL).normalized;
                if (n.y < 0f) n = -n;
                if (n.sqrMagnitude < 1e-4f) n = Vector3.up;

                bk.Verts.Add(pts[idx]);
                bk.Norms.Add(n);
                bk.Uvs.Add(uvs[idx]);
            }

            for (int ix = 0; ix < segsX; ix++)
            for (int iz = 0; iz < segsZ; iz++)
            {
                int i00 = baseIdx + ix * strideZ + iz;
                int i10 = baseIdx + (ix + 1) * strideZ + iz;
                int i01 = i00 + 1;
                int i11 = i10 + 1;
                bk.Tris.Add(i00); bk.Tris.Add(i01); bk.Tris.Add(i11);
                bk.Tris.Add(i00); bk.Tris.Add(i11); bk.Tris.Add(i10);
                TotalTriangles += 2;
            }
        }

        /// <summary>Subtle noise-displaced ground plane clamped flat under tracks and roadways.</summary>
        public void AddDisplacedGroundApron(Material mat, float xMin, float xMax, float zMin, float zMax, float baseY, int segsX = 48, int segsZ = 24, float amp = 0.055f, float uvScale = 0.12f)
        {
            if (mat == null) return;
            var bk = GetBucket(mat, false);
            int baseIdx = bk.Verts.Count;
            int strideZ = segsZ + 1;

            Vector3[] pts = new Vector3[(segsX + 1) * strideZ];
            Vector2[] uvs = new Vector2[(segsX + 1) * strideZ];

            for (int ix = 0; ix <= segsX; ix++)
            {
                float tx = (float)ix / segsX;
                float x = Mathf.Lerp(xMin, xMax, tx);
                for (int iz = 0; iz <= segsZ; iz++)
                {
                    float tz = (float)iz / segsZ;
                    float z = Mathf.Lerp(zMin, zMax, tz);
                    // Keep core station footprint (-78..78, -32..42) completely flat so zero clipping occurs!
                    float outsideCore = Mathf.Max(
                        Mathf.SmoothStep(0f, 1f, (Mathf.Abs(x) - 78f) / 14f),
                        Mathf.Max(
                            Mathf.SmoothStep(0f, 1f, (-33f - z) / 10f),
                            Mathf.SmoothStep(0f, 1f, (z - 42f) / 10f)));
                    float dy = FbmPerlin(x * 0.08f, z * 0.08f, 3) * amp * outsideCore;
                    pts[ix * strideZ + iz] = new Vector3(x, baseY + dy, z);
                    uvs[ix * strideZ + iz] = new Vector2((x - xMin) * uvScale, (z - zMin) * uvScale);
                }
            }

            for (int ix = 0; ix <= segsX; ix++)
            for (int iz = 0; iz <= segsZ; iz++)
            {
                int idx = ix * strideZ + iz;
                Vector3 pL = pts[Mathf.Max(0, ix - 1) * strideZ + iz];
                Vector3 pR = pts[Mathf.Min(segsX, ix + 1) * strideZ + iz];
                Vector3 pB = pts[ix * strideZ + Mathf.Max(0, iz - 1)];
                Vector3 pF = pts[ix * strideZ + Mathf.Min(segsZ, iz + 1)];
                Vector3 n = Vector3.Cross(pF - pB, pR - pL).normalized;
                if (n.y < 0f) n = -n;
                if (n.sqrMagnitude < 1e-4f) n = Vector3.up;

                bk.Verts.Add(pts[idx]);
                bk.Norms.Add(n);
                bk.Uvs.Add(uvs[idx]);
            }

            for (int ix = 0; ix < segsX; ix++)
            for (int iz = 0; iz < segsZ; iz++)
            {
                int i00 = baseIdx + ix * strideZ + iz;
                int i10 = baseIdx + (ix + 1) * strideZ + iz;
                int i01 = i00 + 1;
                int i11 = i10 + 1;
                bk.Tris.Add(i00); bk.Tris.Add(i01); bk.Tris.Add(i11);
                bk.Tris.Add(i00); bk.Tris.Add(i11); bk.Tris.Add(i10);
                TotalTriangles += 2;
            }
        }

        // ─── Existing Helpers (Preserved 100% Backwards-Compatible) ───────────

        public void AddSignPanel(Material mat, Vector3 center, Vector3 size, Quaternion rot, bool castShadows = true)
        {
            if (mat == null) return;
            Vector3 h = size * 0.5f;
            Vector3[] c =
            {
                new Vector3(-h.x, -h.y, -h.z), new Vector3( h.x, -h.y, -h.z),
                new Vector3( h.x,  h.y, -h.z), new Vector3(-h.x,  h.y, -h.z),
                new Vector3(-h.x, -h.y,  h.z), new Vector3( h.x, -h.y,  h.z),
                new Vector3( h.x,  h.y,  h.z), new Vector3(-h.x,  h.y,  h.z),
            };
            for (int i = 0; i < 8; i++) c[i] = center + rot * c[i];
            AddQuad(mat, c[0], c[3], c[2], c[1], new Vector2(0,0), new Vector2(0,1), new Vector2(1,1), new Vector2(1,0), castShadows);
            AddQuad(mat, c[5], c[6], c[7], c[4], new Vector2(0,0), new Vector2(0,1), new Vector2(1,1), new Vector2(1,0), castShadows);
        }

        public void AddTrapezoid(Material mat, Vector3 baseCenter, float lengthX, float bottomWidthZ, float topWidthZ, float heightY, float uvScale = 0.5f)
        {
            float hx = lengthX * 0.5f;
            float bz = bottomWidthZ * 0.5f;
            float tz = topWidthZ * 0.5f;
            Vector3 b0 = baseCenter + new Vector3(-hx, 0f, -bz);
            Vector3 b1 = baseCenter + new Vector3( hx, 0f, -bz);
            Vector3 b2 = baseCenter + new Vector3( hx, 0f,  bz);
            Vector3 b3 = baseCenter + new Vector3(-hx, 0f,  bz);
            Vector3 t0 = baseCenter + new Vector3(-hx, heightY, -tz);
            Vector3 t1 = baseCenter + new Vector3( hx, heightY, -tz);
            Vector3 t2 = baseCenter + new Vector3( hx, heightY,  tz);
            Vector3 t3 = baseCenter + new Vector3(-hx, heightY,  tz);

            float ux = lengthX * uvScale;
            float uz = topWidthZ * uvScale;
            float us = Mathf.Sqrt(heightY * heightY + (bz - tz) * (bz - tz)) * uvScale;

            AddQuad(mat, t0, t3, t2, t1, new Vector2(0,0), new Vector2(0,uz), new Vector2(ux,uz), new Vector2(ux,0));
            AddQuad(mat, b0, t0, t1, b1, new Vector2(0,0), new Vector2(0,us), new Vector2(ux,us), new Vector2(ux,0));
            AddQuad(mat, b2, t2, t3, b3, new Vector2(0,0), new Vector2(0,us), new Vector2(ux,us), new Vector2(ux,0));
            AddQuad(mat, b3, t3, t0, b0, new Vector2(0,0), new Vector2(0,us), new Vector2(uz,us), new Vector2(uz,0));
            AddQuad(mat, b1, t1, t2, b2, new Vector2(0,0), new Vector2(0,us), new Vector2(uz,us), new Vector2(uz,0));
        }

        public void AddCylinder(Material mat, Vector3 p0, Vector3 p1, float rBottom, float rTop, int segs = 12, bool caps = true, bool castShadows = true)
        {
            if (mat == null) return;
            Vector3 axis = p1 - p0;
            float len = axis.magnitude;
            if (len < 0.0005f) return;
            Vector3 dir = axis / len;
            Vector3 side = Mathf.Abs(Vector3.Dot(dir, Vector3.up)) < 0.95f
                ? Vector3.Cross(dir, Vector3.up).normalized
                : Vector3.Cross(dir, Vector3.right).normalized;
            Vector3 fwd = Vector3.Cross(side, dir).normalized;

            var bk = GetBucket(mat, castShadows);
            int baseIdx = bk.Verts.Count;

            for (int i = 0; i <= segs; i++)
            {
                float t = (float)i / segs;
                float a = t * Mathf.PI * 2f;
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);
                Vector3 radial = side * ca + fwd * sa;

                bk.Verts.Add(p0 + radial * rBottom);
                bk.Norms.Add(radial);
                bk.Uvs.Add(new Vector2(t * 2f, 0f));

                bk.Verts.Add(p1 + radial * rTop);
                bk.Norms.Add(radial);
                bk.Uvs.Add(new Vector2(t * 2f, len * 0.5f));
            }

            for (int i = 0; i < segs; i++)
            {
                int i0 = baseIdx + i * 2;
                int i1 = i0 + 1;
                int i2 = i0 + 2;
                int i3 = i0 + 3;
                bk.Tris.Add(i0); bk.Tris.Add(i1); bk.Tris.Add(i3);
                bk.Tris.Add(i0); bk.Tris.Add(i3); bk.Tris.Add(i2);
                TotalTriangles += 2;
            }

            if (caps)
            {
                if (rTop > 0.0005f)
                {
                    int tc = bk.Verts.Count;
                    bk.Verts.Add(p1); bk.Norms.Add(dir); bk.Uvs.Add(new Vector2(0.5f, 0.5f));
                    for (int i = 0; i < segs; i++)
                    {
                        float a0 = (float)i / segs * Mathf.PI * 2f;
                        float a1 = (float)(i + 1) / segs * Mathf.PI * 2f;
                        Vector3 v0 = p1 + (side * Mathf.Cos(a0) + fwd * Mathf.Sin(a0)) * rTop;
                        Vector3 v1 = p1 + (side * Mathf.Cos(a1) + fwd * Mathf.Sin(a1)) * rTop;
                        int k = bk.Verts.Count;
                        bk.Verts.Add(v0); bk.Norms.Add(dir); bk.Uvs.Add(Vector2.zero);
                        bk.Verts.Add(v1); bk.Norms.Add(dir); bk.Uvs.Add(Vector2.one);
                        bk.Tris.Add(tc); bk.Tris.Add(k); bk.Tris.Add(k + 1);
                        TotalTriangles += 1;
                    }
                }
                if (rBottom > 0.0005f)
                {
                    int bc = bk.Verts.Count;
                    bk.Verts.Add(p0); bk.Norms.Add(-dir); bk.Uvs.Add(new Vector2(0.5f, 0.5f));
                    for (int i = 0; i < segs; i++)
                    {
                        float a0 = (float)i / segs * Mathf.PI * 2f;
                        float a1 = (float)(i + 1) / segs * Mathf.PI * 2f;
                        Vector3 v0 = p0 + (side * Mathf.Cos(a0) + fwd * Mathf.Sin(a0)) * rBottom;
                        Vector3 v1 = p0 + (side * Mathf.Cos(a1) + fwd * Mathf.Sin(a1)) * rBottom;
                        int k = bk.Verts.Count;
                        bk.Verts.Add(v0); bk.Norms.Add(-dir); bk.Uvs.Add(Vector2.zero);
                        bk.Verts.Add(v1); bk.Norms.Add(-dir); bk.Uvs.Add(Vector2.one);
                        bk.Tris.Add(bc); bk.Tris.Add(k + 1); bk.Tris.Add(k);
                        TotalTriangles += 1;
                    }
                }
            }
        }

        public void AddStrut(Material mat, Vector3 p0, Vector3 p1, float thickness, bool castShadows = true)
        {
            Vector3 diff = p1 - p0;
            float len = diff.magnitude;
            if (len < 0.001f) return;
            Vector3 mid = (p0 + p1) * 0.5f;
            Quaternion rot = Quaternion.LookRotation(diff / len, Mathf.Abs(diff.y / len) > 0.95f ? Vector3.right : Vector3.up);
            AddBox(mat, mid, new Vector3(thickness, thickness, len), rot, 0.5f, castShadows);
        }

        public void AddSaggingWire(Material mat, Vector3 p0, Vector3 p1, float sagMeters, float radius, int segments = 8, bool castShadows = false)
        {
            Vector3 prev = p0;
            for (int i = 1; i <= segments; i++)
            {
                float t = (float)i / segments;
                Vector3 curr = Vector3.Lerp(p0, p1, t);
                curr.y -= 4f * sagMeters * t * (1f - t);
                AddCylinder(mat, prev, curr, radius, radius, 5, false, castShadows);
                prev = curr;
            }
        }


        /// <summary>
        /// Builds all buckets in this batcher as NON-STATIC (or static) meshes appended into a shared
        /// mesh container asset, ideal for articulated dynamic train cars & wheelsets!
        /// </summary>
        public void BuildAndSaveDynamicPart(
            Transform parent,
            string meshContainerAssetPath,
            ref Mesh firstAssetMesh,
            string namePrefix,
            bool markStatic = false)
        {
            for (int i = 0; i < _ordered.Count; i++)
            {
                var bk = _ordered[i];
                if (bk.Verts.Count == 0) continue;

                var mesh = new Mesh
                {
                    name = $"{namePrefix}_{i:00}_{(bk.Mat != null ? bk.Mat.name : "Mat")}",
                    indexFormat = IndexFormat.UInt32
                };
                mesh.SetVertices(bk.Verts);
                mesh.SetNormals(bk.Norms);
                mesh.SetUVs(0, bk.Uvs);
                mesh.SetTriangles(bk.Tris, 0);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();

                if (firstAssetMesh == null)
                {
                    if (AssetDatabase.LoadAssetAtPath<Object>(meshContainerAssetPath) != null)
                        AssetDatabase.DeleteAsset(meshContainerAssetPath);
                    firstAssetMesh = mesh;
                    AssetDatabase.CreateAsset(mesh, meshContainerAssetPath);
                }
                else
                {
                    AssetDatabase.AddObjectToAsset(mesh, firstAssetMesh);
                }

                var go = new GameObject(mesh.name);
                go.transform.SetParent(parent, false);
                go.isStatic = markStatic;
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = bk.Mat;
                mr.shadowCastingMode = bk.CastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
        }

        /// <summary>Builds all combined meshes with RecalculateTangents() for URP PBR normal maps!</summary>
        public void BuildAndSave(Transform parent, string meshContainerAssetPath)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(meshContainerAssetPath) != null)
                AssetDatabase.DeleteAsset(meshContainerAssetPath);

            Mesh firstMesh = null;
            for (int i = 0; i < _ordered.Count; i++)
            {
                var bk = _ordered[i];
                if (bk.Verts.Count == 0) continue;

                var mesh = new Mesh
                {
                    name = $"ChaiJn_Batch_{i:00}_{(bk.Mat != null ? bk.Mat.name : "Mat")}",
                    indexFormat = IndexFormat.UInt32
                };
                mesh.SetVertices(bk.Verts);
                mesh.SetNormals(bk.Norms);
                mesh.SetUVs(0, bk.Uvs);
                mesh.SetTriangles(bk.Tris, 0);
                mesh.RecalculateTangents(); // Essential for URP _BumpMap & TransmissiveGlass parallax!
                mesh.RecalculateBounds();

                if (firstMesh == null)
                {
                    firstMesh = mesh;
                    AssetDatabase.CreateAsset(mesh, meshContainerAssetPath);
                }
                else
                {
                    AssetDatabase.AddObjectToAsset(mesh, firstMesh);
                }

                var go = new GameObject(mesh.name);
                go.transform.SetParent(parent, false);
                go.isStatic = true;
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = bk.Mat;
                mr.shadowCastingMode = bk.CastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }

            AssetDatabase.SaveAssets();
        }
    }
}
#endif
