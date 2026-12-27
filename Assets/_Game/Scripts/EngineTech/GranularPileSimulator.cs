using UnityEngine;

namespace ChaiThela.EngineTech
{
    /// <summary>
    /// Real-time granular Sand / Chai-Patti / Sugar / Masala Pile Simulator using a zero-GC
    /// heightfield cellular-automata angle-of-repose relaxation solver, gated by camera frustum culling.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class GranularPileSimulator : MonoBehaviour
    {
        public enum GranularPreset
        {
            ChaiPatti,
            Sugar,
            SpiceMasala,
            RoadDust
        }

        [Header("Granular Pile Settings")]
        public GranularPreset Preset = GranularPreset.ChaiPatti;
        [Range(12, 48)] public int Resolution = 24;
        public float WorldSize = 0.22f;
        public float ReposeSlope = 0.65f;
        public float InitialHeight = 0.045f;

        private float[] _heights;
        private float[] _nextHeights;
        private Vector3[] _verts;
        private Vector2[] _uvs;
        private int[] _tris;
        private Mesh _mesh;
        private MeshRenderer _mr;
        private bool _dirty = true;
        private float _stepAccum;
        private readonly int[] _nb = new int[4];

        private void Awake()
        {
            _mr = GetComponent<MeshRenderer>();
            InitGrid();
            ApplyPresetMaterial();
            RebuildMesh();
        }

        private void InitGrid()
        {
            int n = Mathf.Clamp(Resolution, 12, 48);
            Resolution = n;
            int count = n * n;
            _heights = new float[count];
            _nextHeights = new float[count];
            _verts = new Vector3[count];
            _uvs = new Vector2[count];
            _tris = new int[(n - 1) * (n - 1) * 6];

            int t = 0;
            for (int z = 0; z < n - 1; z++)
            {
                for (int x = 0; x < n - 1; x++)
                {
                    int i0 = z * n + x;
                    _tris[t++] = i0;
                    _tris[t++] = i0 + n;
                    _tris[t++] = i0 + 1;
                    _tris[t++] = i0 + 1;
                    _tris[t++] = i0 + n;
                    _tris[t++] = i0 + n + 1;
                }
            }

            _mesh = new Mesh { name = $"GranularPile_{Preset}", indexFormat = UnityEngine.Rendering.IndexFormat.UInt16 };
            _mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = _mesh;

            ResetPile(InitialHeight);
        }

        private void ApplyPresetMaterial()
        {
            if (_mr == null) return;
            Color tint = Preset switch
            {
                GranularPreset.ChaiPatti   => new Color(0.16f, 0.09f, 0.06f),
                GranularPreset.Sugar       => new Color(0.95f, 0.94f, 0.90f),
                GranularPreset.SpiceMasala => new Color(0.66f, 0.38f, 0.14f),
                _                          => new Color(0.56f, 0.47f, 0.36f)
            };
            var maps = ChaiProceduralMaterialSynth.BuildTerracottaKulhadMaps(128);
            var mat = ChaiProceduralMaterialSynth.CreateUrpPbrMaterial($"Mat_Granular_{Preset}", tint, maps, 0.9f, 0.01f);
            if (mat != null) _mr.sharedMaterial = mat;
        }

        public void ResetPile(float initialHeight = 0.045f)
        {
            int n = Resolution;
            float half = (n - 1) * 0.5f;
            for (int z = 0; z < n; z++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - half) / half;
                    float dz = (z - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dz * dz);
                    float mound = Mathf.Clamp01(1f - r * r) * initialHeight;
                    float noise = ChaiProceduralMaterialSynth.Fbm2D(x * 0.25f, z * 0.25f, 2) * 0.006f;
                    _heights[z * n + x] = Mathf.Max(0f, mound + noise * (1f - Mathf.Clamp01(r)));
                }
            }
            _dirty = true;
        }

        public void AddGrain(Vector2 normalizedUv, float amount)
        {
            int cx = Mathf.Clamp(Mathf.RoundToInt(normalizedUv.x * (Resolution - 1)), 1, Resolution - 2);
            int cz = Mathf.Clamp(Mathf.RoundToInt(normalizedUv.y * (Resolution - 1)), 1, Resolution - 2);
            _heights[cz * Resolution + cx] += Mathf.Max(0f, amount);
            _dirty = true;
        }

        public float Scoop(Vector2 normalizedUv, float radiusUv, float maxAmount)
        {
            int n = Resolution;
            float cx = normalizedUv.x * (n - 1);
            float cz = normalizedUv.y * (n - 1);
            float rad = Mathf.Max(1.2f, radiusUv * (n - 1));
            float taken = 0f;

            for (int z = 1; z < n - 1; z++)
            {
                for (int x = 1; x < n - 1; x++)
                {
                    float dist = Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz));
                    if (dist > rad) continue;
                    int idx = z * n + x;
                    float falloff = 1f - (dist / rad);
                    float remove = Mathf.Min(_heights[idx], maxAmount * falloff * 0.25f);
                    _heights[idx] -= remove;
                    taken += remove;
                }
            }
            if (taken > 0.0001f) _dirty = true;
            return taken;
        }

        private void Update()
        {
            if (!_dirty) return;
            if (ChaiEngineTechBootstrap.Instance != null && _mr != null &&
                !ChaiEngineTechBootstrap.Instance.IsBoundsVisible(_mr.bounds))
                return;

            _stepAccum += Time.deltaTime;
            if (_stepAccum < 0.033f) return;
            _stepAccum = 0f;

            float maxDelta = StepRelaxation();
            RebuildMesh();
            if (maxDelta < 0.0004f) _dirty = false;
        }

        private float StepRelaxation()
        {
            int n = Resolution;
            float cellStep = WorldSize / Mathf.Max(1, n - 1);
            float talus = ReposeSlope * cellStep;
            System.Array.Copy(_heights, _nextHeights, _heights.Length);
            float maxDelta = 0f;

            for (int z = 1; z < n - 1; z++)
            {
                for (int x = 1; x < n - 1; x++)
                {
                    int idx = z * n + x;
                    float h = _heights[idx];
                    _nb[0] = idx - 1; _nb[1] = idx + 1; _nb[2] = idx - n; _nb[3] = idx + n;
                    for (int k = 0; k < 4; k++)
                    {
                        int ni = _nb[k];
                        float diff = h - _heights[ni];
                        if (diff > talus)
                        {
                            float flow = (diff - talus) * 0.22f;
                            _nextHeights[idx] -= flow;
                            _nextHeights[ni] += flow;
                            if (flow > maxDelta) maxDelta = flow;
                        }
                    }
                }
            }
            System.Array.Copy(_nextHeights, _heights, _heights.Length);
            return maxDelta;
        }

        private void RebuildMesh()
        {
            int n = Resolution;
            float inv = 1f / (n - 1);

            for (int z = 0; z < n; z++)
            {
                for (int x = 0; x < n; x++)
                {
                    int idx = z * n + x;
                    float u = x * inv;
                    float v = z * inv;
                    _verts[idx] = new Vector3((u - 0.5f) * WorldSize, _heights[idx], (v - 0.5f) * WorldSize);
                    _uvs[idx] = new Vector2(u, v);
                }
            }

            _mesh.vertices = _verts;
            _mesh.uv = _uvs;
            _mesh.triangles = _tris;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
        }
    }
}
