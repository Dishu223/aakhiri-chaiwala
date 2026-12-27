using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.RailwayStation.Runtime
{
    /// <summary>
    /// GPU-instanced Neem, Ashoka & Bougainvillea foliage across the 10x expanded Chai Junction world.
    /// Automatically chunks Graphics.RenderMeshInstanced into <= 1023-instance slices and enforces
    /// strict keep-out around the station platforms, roads, and all 3 concentric circular track loops.
    /// </summary>
    [ExecuteAlways]
    public class StationInstancedFoliage : MonoBehaviour
    {
        public Material TrunkMaterial;
        public Material CanopyMaterial;
        public Material BougainvilleaMaterial;

        [SerializeField, HideInInspector] private Mesh _trunkMesh;
        [SerializeField, HideInInspector] private Mesh _canopyMesh;
        [SerializeField, HideInInspector] private Mesh _bougMesh;

        private readonly List<Matrix4x4[]> _trunkChunks = new List<Matrix4x4[]>();
        private readonly List<Matrix4x4[]> _canopyChunks = new List<Matrix4x4[]>();
        private readonly List<Matrix4x4[]> _bougChunks = new List<Matrix4x4[]>();
        private Bounds _worldBounds;

        private const int MaxBatchSize = 1023;

        private void OnEnable()
        {
            if (_trunkChunks.Count == 0 || _trunkMesh == null)
                BuildProceduralMeshesAndInstances();
        }

        private void OnDisable()
        {
            _trunkChunks.Clear();
            _canopyChunks.Clear();
            _bougChunks.Clear();
        }

        public void BuildProceduralMeshesAndInstances()
        {
            _worldBounds = new Bounds(new Vector3(0f, 12f, 110f), new Vector3(960f, 80f, 720f));

            if (_trunkMesh == null) _trunkMesh = BuildTrunkMesh();
            if (_canopyMesh == null) _canopyMesh = BuildCanopyClusterMesh();
            if (_bougMesh == null) _bougMesh = BuildBougainvilleaMesh();

            var trunks = new List<Matrix4x4>(768);
            var canopies = new List<Matrix4x4>(768);
            var bougs = new List<Matrix4x4>(256);

            // 1. Forecourt & Approach Avenue trees (south of station)
            for (float x = -110f; x <= 110f; x += 14f)
            {
                if (Mathf.Abs(x) < 16f) continue; // Keep main concourse avenue open
                AddTree(trunks, canopies, new Vector3(x, 0f, -38f), 1.15f, x * 17f);
                AddTree(trunks, canopies, new Vector3(x + 4f, 0f, -54f), 1.25f, x * 29f);
            }

            // 2. Decorative Bougainvillea bushes along forecourt & platform ends
            for (float x = -76f; x <= 76f; x += 12f)
            {
                if (Mathf.Abs(x) < 14f) continue;
                bougs.Add(Matrix4x4.TRS(new Vector3(x, 0.35f, -24.5f), Quaternion.Euler(0f, x * 23f, 0f), Vector3.one * 1.1f));
            }
            for (float x = -88f; x <= 88f; x += 16f)
            {
                if (Mathf.Abs(x) < 42f) continue;
                bougs.Add(Matrix4x4.TRS(new Vector3(x, 0.35f, 41.8f), Quaternion.Euler(0f, x * 31f, 0f), Vector3.one * 1.0f));
            }

            // 3. 10x Rural World Groves — Infield Farmland, Chai Town Perimeter, Highway & Outer Hills
            var rng = new System.Random(1947);
            int targetRuralTrees = 620;
            int placed = 0;
            int attempts = 0;
            while (placed < targetRuralTrees && attempts < 5000)
            {
                attempts++;
                float x = Mathf.Lerp(-430f, 430f, (float)rng.NextDouble());
                float z = Mathf.Lerp(-205f, 410f, (float)rng.NextDouble());
                if (IsInsideKeepOutZone(x, z)) continue;

                float scale = Mathf.Lerp(0.85f, 1.85f, (float)rng.NextDouble());
                float yaw = (float)rng.NextDouble() * 360f;
                AddTree(trunks, canopies, new Vector3(x, 0f, z), scale, yaw);
                placed++;
            }

            _trunkChunks.Clear();
            _canopyChunks.Clear();
            _bougChunks.Clear();
            ChunkList(trunks, _trunkChunks);
            ChunkList(canopies, _canopyChunks);
            ChunkList(bougs, _bougChunks);
        }

        private static bool IsInsideKeepOutZone(float x, float z)
        {
            // Core station + forecourt
            if (x > -105f && x < 105f && z > -46f && z < 46f) return true;
            // East-West highway south of station
            if (z > -82f && z < -62f) return true;
            // North-South bypass road at X = -270m
            if (x > -282f && x < -258f) return true;
            // Chai Town blocks south-west & south-east
            if (z > -160f && z < -86f && Mathf.Abs(x) < 190f) return true;

            // Keep clear of all 3 concentric circular stadium tracks (R in [100..121.8], HalfStraight = 200, Zc = 124.2)
            float clampedX = Mathf.Clamp(x, -200f, 200f);
            float dx = x - clampedX;
            float dz = z - 124.20f;
            float distFromSpine = Mathf.Sqrt(dx * dx + dz * dz);
            if (distFromSpine >= 91f && distFromSpine <= 132f) return true;

            return false;
        }

        private static void AddTree(List<Matrix4x4> trunks, List<Matrix4x4> canopies, Vector3 pos, float scale, float yaw)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 s = Vector3.one * scale;
            trunks.Add(Matrix4x4.TRS(pos, q, s));
            canopies.Add(Matrix4x4.TRS(pos + new Vector3(0f, 3.6f * scale, 0f), q, s));
        }

        private static void ChunkList(List<Matrix4x4> src, List<Matrix4x4[]> dst)
        {
            for (int i = 0; i < src.Count; i += MaxBatchSize)
            {
                int count = Mathf.Min(MaxBatchSize, src.Count - i);
                var arr = new Matrix4x4[count];
                src.CopyTo(i, arr, 0, count);
                dst.Add(arr);
            }
        }

        private void Update()
        {
            RenderChunks(_trunkMesh, TrunkMaterial, _trunkChunks, UnityEngine.Rendering.ShadowCastingMode.On);
            RenderChunks(_canopyMesh, CanopyMaterial, _canopyChunks, UnityEngine.Rendering.ShadowCastingMode.On);
            RenderChunks(_bougMesh, BougainvilleaMaterial, _bougChunks, UnityEngine.Rendering.ShadowCastingMode.Off);
        }

        private void RenderChunks(Mesh mesh, Material mat, List<Matrix4x4[]> chunks, UnityEngine.Rendering.ShadowCastingMode shadows)
        {
            if (mesh == null || mat == null || chunks.Count == 0) return;
            var rp = new RenderParams(mat)
            {
                worldBounds = _worldBounds,
                shadowCastingMode = shadows,
                receiveShadows = true
            };
            for (int i = 0; i < chunks.Count; i++)
                Graphics.RenderMeshInstanced(rp, mesh, 0, chunks[i]);
        }

        private static Mesh BuildTrunkMesh()
        {
            var m = new Mesh { name = "ChaiJn_TreeTrunk" };
            int segs = 7;
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i <= segs; i++)
            {
                float t = (float)i / segs;
                float a = t * Mathf.PI * 2f;
                Vector3 n = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                verts.Add(n * 0.32f); norms.Add(n); uvs.Add(new Vector2(t, 0f));
                verts.Add(n * 0.18f + Vector3.up * 3.8f); norms.Add(n); uvs.Add(new Vector2(t, 1f));
            }
            for (int i = 0; i < segs; i++)
            {
                int b = i * 2;
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 3);
                tris.Add(b); tris.Add(b + 3); tris.Add(b + 2);
            }
            m.SetVertices(verts); m.SetNormals(norms); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildCanopyClusterMesh()
        {
            var m = new Mesh { name = "ChaiJn_TreeCanopy" };
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            AddBlob(verts, norms, uvs, tris, new Vector3(0f, 0.8f, 0f), 2.35f, 1.85f);
            AddBlob(verts, norms, uvs, tris, new Vector3(1.25f, 0.25f, 0.65f), 1.65f, 1.35f);
            AddBlob(verts, norms, uvs, tris, new Vector3(-1.20f, 0.30f, -0.55f), 1.70f, 1.40f);
            AddBlob(verts, norms, uvs, tris, new Vector3(0.20f, 0.15f, -1.25f), 1.55f, 1.25f);
            m.SetVertices(verts); m.SetNormals(norms); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildBougainvilleaMesh()
        {
            var m = new Mesh { name = "ChaiJn_Bougainvillea" };
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            AddBlob(verts, norms, uvs, tris, Vector3.zero, 1.15f, 0.85f);
            AddBlob(verts, norms, uvs, tris, new Vector3(0.7f, -0.1f, 0.35f), 0.78f, 0.62f);
            m.SetVertices(verts); m.SetNormals(norms); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        private static void AddBlob(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris, Vector3 center, float rx, float ry)
        {
            int rings = 5, segs = 8;
            int baseIdx = verts.Count;
            for (int r = 0; r <= rings; r++)
            {
                float v = (float)r / rings;
                float phi = v * Mathf.PI;
                for (int s = 0; s <= segs; s++)
                {
                    float u = (float)s / segs;
                    float theta = u * Mathf.PI * 2f;
                    Vector3 dir = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                    verts.Add(center + new Vector3(dir.x * rx, dir.y * ry, dir.z * rx));
                    norms.Add(dir.normalized);
                    uvs.Add(new Vector2(u, v));
                }
            }
            int stride = segs + 1;
            for (int r = 0; r < rings; r++)
            for (int s = 0; s < segs; s++)
            {
                int i0 = baseIdx + r * stride + s;
                int i1 = i0 + 1;
                int i2 = i0 + stride;
                int i3 = i2 + 1;
                tris.Add(i0); tris.Add(i2); tris.Add(i3);
                tris.Add(i0); tris.Add(i3); tris.Add(i1);
            }
        }
    }
}
