using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Domain;
using ChaiThela.Gameplay;

namespace ChaiThela.Effects
{
    /// <summary>
    /// Upgrades both:
    /// 1. Dabba containers (Sugar, Chai Patti, Elaichi, Gud, Adrak): replaces spherical fill domes with
    ///    real cylindrical flat-edged procedural powder beds hugging the container walls, with natural
    ///    granular micro-relief and procedural textures.
    /// 2. Held Tea Spoon scoop visual (Step 2.24): curved concave-bottomed teardrop spoon-furrow mesh
    ///    that nestles naturally *inside* the spoon bowl with zero rim overhang.
    /// </summary>
    public class IngredientPowderDirector : MonoBehaviour
    {
        private static IngredientPowderDirector _instance;
        private static readonly Dictionary<IngredientId, Texture2D> _texCache = new Dictionary<IngredientId, Texture2D>();
        private static readonly Dictionary<IngredientId, Material> _matCache = new Dictionary<IngredientId, Material>();
        private static Mesh _jarPowderMesh;
        private static Mesh _spoonMoundMesh;

        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private float _scanTimer = 0.25f;
        private readonly HashSet<int> _upgradedRenderers = new HashSet<int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (_instance != null) return;
            var go = new GameObject("IngredientPowderDirector");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<IngredientPowderDirector>();
        }

        private void Update()
        {
            _scanTimer -= Time.deltaTime;
            if (_scanTimer > 0f) return;
            _scanTimer = 0.85f;
            ScanAndUpgradeDabbas();
            ScanAndUpgradeSpoons();
        }

        private void ScanAndUpgradeDabbas()
        {
#if UNITY_6000_4_OR_NEWER
            var dabbas = FindObjectsByType<IngredientDabba>(FindObjectsInactive.Include);
#else
            var dabbas = FindObjectsByType<IngredientDabba>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#endif
            for (int i = 0; i < dabbas.Length; i++)
            {
                var d = dabbas[i];
                if (d == null) continue;
                UpgradeDabba(d);
            }
        }

        private void UpgradeDabba(IngredientDabba dabba)
        {
            IngredientId id = dabba.Ingredient;
            if (id != IngredientId.Sugar && id != IngredientId.ChaiPatti &&
                id != IngredientId.Elaichi && id != IngredientId.Gud && id != IngredientId.Adrak)
                return;

            if (_jarPowderMesh == null) _jarPowderMesh = BuildCylindricalPowderBedMesh();

            var rends = dabba.GetComponentsInChildren<MeshRenderer>(true);
            if (rends == null || rends.Length < 2) return;

            MeshRenderer bodyRenderer = null;
            float maxVol = -1f;
            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                if (r == null) continue;
                Vector3 sz = r.bounds.size;
                float vol = sz.x * sz.y * sz.z;
                if (vol > maxVol) { maxVol = vol; bodyRenderer = r; }
            }

            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                if (r == null || r == bodyRenderer || r.transform == dabba.transform) continue;
                if (_upgradedRenderers.Contains(r.GetHashCode())) continue;

                string nm = r.gameObject.name.ToLowerInvariant();
                if (nm.Contains("dabba") || nm.Contains("jar") || nm.Contains("tin") || nm.Contains("body") ||
                    nm.Contains("cup") || nm.Contains("pot") || nm.Contains("lid") || nm.Contains("cap") ||
                    nm.Contains("rim") || nm.Contains("handle") || nm.Contains("outer") || nm.Contains("container") ||
                    nm.Contains("steel") || nm.Contains("brass") || nm.Contains("label") || nm.Contains("outline") ||
                    nm.Contains("shell") || nm.Contains("visualmodel"))
                    continue;

                bool isFill = nm.Contains("fill") || nm.Contains("powder") || nm.Contains("content") ||
                              nm.Contains("pile") || nm.Contains("mound") || nm.Contains("level");
                if (!isFill) continue;

                if (r.bounds.size.x > 0.16f || r.bounds.size.z > 0.16f) continue;

                var mf = r.GetComponent<MeshFilter>();
                if (mf != null)
                {
                    mf.sharedMesh = _jarPowderMesh;
                    float outerDia = bodyRenderer != null
                        ? Mathf.Min(bodyRenderer.bounds.size.x, bodyRenderer.bounds.size.z)
                        : 0.115f;
                    float targetWorldDia = Mathf.Clamp(outerDia * 0.87f, 0.055f, 0.145f);
                    Vector3 ps = r.transform.parent != null ? r.transform.parent.lossyScale : Vector3.one;
                    float sx = targetWorldDia / Mathf.Max(0.001f, Mathf.Abs(ps.x));
                    float sz = targetWorldDia / Mathf.Max(0.001f, Mathf.Abs(ps.z));
                    float sy = Mathf.Clamp(r.transform.localScale.y * 0.55f, 0.008f, 0.022f);
                    r.transform.localScale = new Vector3(sx, sy, sz);
                }

                Material mat = GetPowderMaterial(id);
                if (mat != null)
                    r.sharedMaterial = mat;

                _upgradedRenderers.Add(r.GetHashCode());
            }
        }

        private void ScanAndUpgradeSpoons()
        {
            var interactor = PlayerInteractor.Instance;
            if (interactor == null) return;
            for (int h = 0; h < 2; h++)
            {
                var item = interactor.GetHand(h);
                if (item == null || item.Kind != ToolKind.Spoon || !item.HasLoadedScoop) continue;

                if (_spoonMoundMesh == null) _spoonMoundMesh = BuildSpoonFurrowMesh();
                Material mat = GetPowderMaterial(item.LoadedSpice);

                var mfs = item.GetComponentsInChildren<MeshFilter>(true);
                for (int i = 0; i < mfs.Length; i++)
                {
                    var mf = mfs[i];
                    if (mf == null) continue;
                    string nm = mf.gameObject.name.ToLowerInvariant();
                    if (!(nm.Contains("scoop") || nm.Contains("powder") || nm.Contains("load") || nm.Contains("spice") || nm.Contains("pile")))
                        continue;

                    if (mf.sharedMesh != _spoonMoundMesh)
                        mf.sharedMesh = _spoonMoundMesh;

                    var mr = mf.GetComponent<MeshRenderer>();
                    if (mr != null && mat != null && mr.sharedMaterial != mat)
                        mr.sharedMaterial = mat;
                }
            }
        }

        private static Mesh BuildCylindricalPowderBedMesh()
        {
            int seg = 28;
            int rings = 4;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            verts.Add(new Vector3(0f, 0.56f, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));

            for (int r = 1; r <= rings; r++)
            {
                float t = r / (float)rings;
                float rad = 0.5f * t;
                float baseH = Mathf.Lerp(0.56f, 0.44f, t * t);
                for (int i = 0; i <= seg; i++)
                {
                    float ang = (i / (float)seg) * Mathf.PI * 2f;
                    float x = Mathf.Cos(ang) * rad;
                    float z = Mathf.Sin(ang) * rad;
                    float ripple = (Mathf.PerlinNoise(x * 5.2f + 2.3f, z * 5.2f + 1.7f) - 0.5f) * 0.14f;
                    verts.Add(new Vector3(x, baseH + ripple * (1f - t * 0.55f), z));
                    uvs.Add(new Vector2(0.5f + x, 0.5f + z));
                }
            }

            for (int i = 0; i < seg; i++)
            {
                tris.Add(0);
                tris.Add(1 + i + 1);
                tris.Add(1 + i);
            }

            for (int r = 1; r < rings; r++)
            {
                int rowA = 1 + (r - 1) * (seg + 1);
                int rowB = 1 + r * (seg + 1);
                for (int i = 0; i < seg; i++)
                {
                    int a = rowA + i;
                    int b = rowB + i;
                    tris.Add(a); tris.Add(a + 1); tris.Add(b);
                    tris.Add(a + 1); tris.Add(b + 1); tris.Add(b);
                }
            }

            int topOuterStart = 1 + (rings - 1) * (seg + 1);
            int botStart = verts.Count;
            for (int i = 0; i <= seg; i++)
            {
                Vector3 tv = verts[topOuterStart + i];
                verts.Add(new Vector3(tv.x, -0.5f, tv.z));
                uvs.Add(new Vector2(i / (float)seg, 0f));
            }
            for (int i = 0; i < seg; i++)
            {
                int a = topOuterStart + i;
                int b = botStart + i;
                tris.Add(a); tris.Add(a + 1); tris.Add(b);
                tris.Add(a + 1); tris.Add(b + 1); tris.Add(b);
            }

            var m = new Mesh { name = "ProcMesh_PowderBedCyl" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// Step 2.24: Natural teardrop spoon-furrow mesh with a concave dipped underside that nestles
        /// smoothly inside the spoon bowl (zero flat hovering disc or rim overhang!).
        /// </summary>
        private static Mesh BuildSpoonFurrowMesh()
        {
            const int seg = 22;
            const int rings = 4;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Top center crown sitting gently above bowl center
            verts.Add(new Vector3(0f, 0.14f, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));

            // Top granular domed surface tapering snugly inside the spoon furrow
            for (int r = 1; r <= rings; r++)
            {
                float t = r / (float)rings;
                float rz = 0.44f * t;
                float topH = Mathf.Lerp(0.14f, -0.055f, t * t);
                for (int i = 0; i <= seg; i++)
                {
                    float ang = (i / (float)seg) * Mathf.PI * 2f;
                    float sinA = Mathf.Sin(ang);
                    float cosA = Mathf.Cos(ang);

                    // Teardrop taper: slightly narrower at tip (+Z), fuller in belly (-Z)
                    float teardrop = Mathf.Lerp(1.04f, 0.72f, (sinA + 1f) * 0.5f);
                    float x = cosA * (0.33f * t * teardrop);
                    float z = sinA * rz;

                    // Bowl-following furrow dip across the long axis so edges curl INSIDE the rim
                    float furrowDip = -0.038f * (x * x / 0.12f) - 0.024f * (z * z / 0.20f);
                    float bump = (Mathf.PerlinNoise(x * 8.5f + 3.2f, z * 8.5f + 5.7f) - 0.5f) * 0.052f * (1f - t * 0.65f);
                    verts.Add(new Vector3(x, topH + furrowDip + bump, z));
                    uvs.Add(new Vector2(0.5f + x, 0.5f + z));
                }
            }

            // Center fan (+Y outward winding)
            for (int i = 0; i < seg; i++)
            {
                tris.Add(0);
                tris.Add(1 + i + 1);
                tris.Add(1 + i);
            }

            // Top rings
            for (int r = 1; r < rings; r++)
            {
                int rowA = 1 + (r - 1) * (seg + 1);
                int rowB = 1 + r * (seg + 1);
                for (int i = 0; i < seg; i++)
                {
                    int a = rowA + i;
                    int b = rowB + i;
                    tris.Add(a); tris.Add(a + 1); tris.Add(b);
                    tris.Add(a + 1); tris.Add(b + 1); tris.Add(b);
                }
            }

            // Underside belly closing cleanly into the spoon bowl cavity so it never looks hollow from side angles
            int bottomCenterIdx = verts.Count;
            verts.Add(new Vector3(0f, -0.17f, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));
            int outerRowStart = 1 + (rings - 1) * (seg + 1);
            for (int i = 0; i < seg; i++)
            {
                tris.Add(bottomCenterIdx);
                tris.Add(outerRowStart + i);
                tris.Add(outerRowStart + i + 1);
            }

            var m = new Mesh { name = "ProcMesh_SpoonFurrow" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Material GetPowderMaterial(IngredientId id)
        {
            if (_matCache.TryGetValue(id, out var cached) && cached != null)
                return cached;

            Texture2D tex = GetPowderTexture(id);
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (sh == null) sh = Shader.Find("Sprites/Default");

            var mat = new Material(sh) { name = $"Mat_Powder_{id}" };
            if (mat.HasProperty(BaseMapId)) mat.SetTexture(BaseMapId, tex);
            if (mat.HasProperty(MainTexId)) mat.SetTexture(MainTexId, tex);
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, Color.white);
            if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, Color.white);

            float smoothness = id == IngredientId.Sugar ? 0.36f : 0.06f;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);

            _matCache[id] = mat;
            return mat;
        }

        private static Texture2D GetPowderTexture(IngredientId id)
        {
            if (_texCache.TryGetValue(id, out var cached) && cached != null)
                return cached;

            const int res = 256;
            var tex = new Texture2D(res, res, TextureFormat.RGBA32, true)
            {
                name = $"Tex_Powder_{id}",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            Color baseCol, darkFleck, brightSpark;
            float sparkChance;

            switch (id)
            {
                case IngredientId.Sugar:
                    baseCol = new Color(0.95f, 0.96f, 0.98f, 1f);
                    darkFleck = new Color(0.79f, 0.83f, 0.89f, 1f);
                    brightSpark = new Color(1.00f, 1.00f, 1.00f, 1f);
                    sparkChance = 0.24f;
                    break;
                case IngredientId.ChaiPatti:
                    baseCol = new Color(0.14f, 0.085f, 0.055f, 1f);
                    darkFleck = new Color(0.05f, 0.030f, 0.018f, 1f);
                    brightSpark = new Color(0.32f, 0.20f, 0.11f, 1f);
                    sparkChance = 0.16f;
                    break;
                case IngredientId.Elaichi:
                    baseCol = new Color(0.46f, 0.50f, 0.28f, 1f);
                    darkFleck = new Color(0.24f, 0.26f, 0.13f, 1f);
                    brightSpark = new Color(0.68f, 0.72f, 0.45f, 1f);
                    sparkChance = 0.12f;
                    break;
                default:
                    baseCol = new Color(0.60f, 0.40f, 0.21f, 1f);
                    darkFleck = new Color(0.36f, 0.22f, 0.10f, 1f);
                    brightSpark = new Color(0.82f, 0.62f, 0.36f, 1f);
                    sparkChance = 0.14f;
                    break;
            }

            var pixels = new Color[res * res];
            var rng = new System.Random((int)id * 7919 + 42);
            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float n = (float)rng.NextDouble();
                    float macro = Mathf.PerlinNoise(x * 0.07f + (int)id, y * 0.07f + 3.1f);
                    Color c = Color.Lerp(darkFleck, baseCol, Mathf.Clamp01(0.35f + macro * 0.55f + (n - 0.5f) * 0.45f));
                    if (n > 1f - sparkChance) c = Color.Lerp(c, brightSpark, 0.75f);
                    else if (n < 0.16f) c = Color.Lerp(c, darkFleck, 0.65f);
                    pixels[y * res + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, true);
            _texCache[id] = tex;
            return tex;
        }
    }
}
