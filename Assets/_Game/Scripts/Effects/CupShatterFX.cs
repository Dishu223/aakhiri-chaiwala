using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;

namespace ChaiThela.Effects
{
    /// <summary>
    /// Procedural, super-satisfying cup &amp; kulhad shatter director:
    /// - Spawns 13-15 real 3D jagged wedge shards with individual Rigidbody physics &amp; tumble spin.
    /// - Matches the exact cup material (glossy translucent shards for CuttingGlass, terracotta for Kulhad).
    /// - Step 2.24: Uses stylized 4x4 animated flipbook particles (LiquidSplash &amp; SmokePuff) and a bold,
    ///   unmistakable 2x-larger spilled puddle with 5 fading satellite droplets.
    /// - Routes shatter SFX strictly through ChaiAudioPlayer.Play(...) / ChaiAudioClipBankSO.
    /// - Shards &amp; puddle linger for 15 seconds, then smoothly fade out &amp; shrink over the final 2.5s.
    /// </summary>
    public class CupShatterFX : MonoBehaviour
    {
        public static CupShatterFX Instance { get; private set; }

        private static Mesh _shardMesh;
        private static Material _glassShardMat;
        private static Material _kulhadShardMat;
        private static Material _puddleMat;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private const float LingerSeconds = 15.0f;
        private const float FadeDuration = 2.5f;

        private struct ShardEntry
        {
            public Transform Tr;
            public Renderer Rend;
            public Vector3 BaseScale;
            public Color BaseColor;
            public bool SkipScale;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private static CupShatterFX Ensure()
        {
            if (Instance == null)
            {
                var go = new GameObject("CupShatterFX");
                Instance = go.AddComponent<CupShatterFX>();
            }
            return Instance;
        }

        public static void Shatter(
            Vector3 impactPos,
            Vector3 impactNormal,
            Vector3 incomingVelocity,
            CupType cupType,
            bool wasFilled,
            Color liquidColor)
        {
            var fx = Ensure();
            fx.SpawnShatterInternal(impactPos, impactNormal, incomingVelocity, cupType, wasFilled, liquidColor);
        }

        private void SpawnShatterInternal(
            Vector3 impactPos,
            Vector3 impactNormal,
            Vector3 incomingVelocity,
            CupType cupType,
            bool wasFilled,
            Color liquidColor)
        {
            EnsureAssets();

            bool isGlass = cupType == CupType.CuttingGlass;
            Material shardMat = isGlass ? _glassShardMat : _kulhadShardMat;
            Color shardBaseColor = isGlass
                ? new Color(0.86f, 0.94f, 0.98f, 0.78f)
                : new Color(0.72f, 0.37f, 0.21f, 1.0f);

            int shardCount = isGlass ? 15 : 13;
            Vector3 nrm = impactNormal.sqrMagnitude > 0.01f ? impactNormal.normalized : Vector3.up;
            Vector3 origin = impactPos + nrm * 0.03f;

            var shardRoot = new GameObject(isGlass ? "GlassShatterGroup" : "KulhadShatterGroup");
            shardRoot.transform.position = origin;

            var entries = new List<ShardEntry>(shardCount + 6);
            float baseSpeed = Mathf.Clamp(incomingVelocity.magnitude * 0.30f, 0.72f, 2.25f);

            for (int i = 0; i < shardCount; i++)
            {
                GameObject piece = new GameObject($"Shard_{i}");
                piece.transform.SetParent(shardRoot.transform, true);

                float angle = (i / (float)shardCount) * Mathf.PI * 2f + Random.Range(-0.22f, 0.22f);
                float ringR = Random.Range(0.004f, 0.018f);
                piece.transform.position = origin + new Vector3(Mathf.Cos(angle) * ringR, Random.Range(0f, 0.030f), Mathf.Sin(angle) * ringR);
                piece.transform.rotation = Random.rotation;

                float roll = (i < 3) ? 0.90f : Random.value;
                Vector3 sc;
                if (roll < 0.38f)
                {
                    sc = new Vector3(Random.Range(0.006f, 0.011f), Random.Range(0.002f, 0.004f), Random.Range(0.007f, 0.012f));
                }
                else if (roll < 0.78f)
                {
                    sc = new Vector3(Random.Range(0.012f, 0.022f), Random.Range(0.003f, 0.006f), Random.Range(0.014f, 0.024f));
                }
                else
                {
                    sc = new Vector3(Random.Range(0.025f, 0.042f), Random.Range(0.006f, 0.011f), Random.Range(0.028f, 0.045f));
                }
                piece.transform.localScale = sc;

                MeshFilter mf = piece.AddComponent<MeshFilter>();
                mf.sharedMesh = _shardMesh;
                MeshRenderer mr = piece.AddComponent<MeshRenderer>();
                mr.sharedMaterial = shardMat;

                BoxCollider bc = piece.AddComponent<BoxCollider>();
                bc.size = new Vector3(1.0f, 1.0f, 1.0f);

                Rigidbody rb = piece.AddComponent<Rigidbody>();
                rb.mass = isGlass ? 0.018f : 0.025f;
                rb.collisionDetectionMode = CollisionDetectionMode.Discrete;

                Vector3 outDir = new Vector3(Mathf.Cos(angle), Random.Range(0.22f, 0.62f), Mathf.Sin(angle)).normalized;
                rb.linearVelocity = outDir * (baseSpeed * Random.Range(0.55f, 1.15f)) + incomingVelocity * 0.12f;
                rb.angularVelocity = Random.insideUnitSphere * Random.Range(8f, 22f);

                entries.Add(new ShardEntry
                {
                    Tr = piece.transform,
                    Rend = mr,
                    BaseScale = sc,
                    BaseColor = shardBaseColor
                });
            }

            // Flipbook smoke/dust shatter puff burst
            SpawnMicroChipBurst(origin, nrm, shardBaseColor, isGlass);

            // Liquid splash flipbook + bold 2x puddle + 5 satellite splash drops
            if (wasFilled)
            {
                SpawnLiquidSplash(origin, nrm, liquidColor);
                SpawnPuddle(impactPos + nrm * 0.012f, nrm, liquidColor, shardRoot.transform, entries);
            }

            ChaiThela.Audio.ChaiAudioPlayer.Play(isGlass ? "CupShatterGlass" : "KulhadBreak", origin, 1f);

            if (UI.GameJuiceFX.Instance != null) UI.GameJuiceFX.Instance.Shake(isGlass ? 0.035f : 0.028f, 0.16f);
            if (UI.GameJuiceFX.Instance != null) UI.GameJuiceFX.Instance.SpawnFloatingText(isGlass ? "SHATTER!" : "CRACK!", GamePalette.UiVermilion, null, 24);

            StartCoroutine(LingerAndFadeRoutine(shardRoot, entries));
        }

        private void SpawnMicroChipBurst(Vector3 pos, Vector3 normal, Color col, bool isGlass)
        {
            var go = new GameObject("ShatterBurst");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(normal);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.25f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.30f, 0.62f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.65f, 1.85f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.055f, isGlass ? 0.11f : 0.13f);
            main.startColor = new Color(col.r, col.g, col.b, 0.85f);
            main.gravityModifier = 0.35f;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(isGlass ? 16 : 12)) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 65f;
            shape.radius = 0.04f;

            FlipbookParticleUtility.ApplyFlipbook(ps, FlipbookKind.SmokePuff);
            ps.Play();
        }

        private void SpawnLiquidSplash(Vector3 pos, Vector3 normal, Color liqCol)
        {
            var go = new GameObject("ChaiSplashBurst");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(normal);

            bool isMilk = IsMilkColor(liqCol);
            Color burstCol = isMilk ? new Color(0.98f, 0.97f, 0.93f, 0.97f) : liqCol;

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.25f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.36f, 0.72f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.65f, 1.80f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.065f, 0.145f);
            main.startColor = burstCol;
            main.gravityModifier = 0.95f;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 62f;
            shape.radius = 0.05f;

            FlipbookParticleUtility.ApplyFlipbook(ps, FlipbookKind.LiquidSplash);
            ps.Play();
        }

        private static bool IsMilkColor(Color c) => c.r > 0.80f && c.g > 0.78f && c.b > 0.70f;

        private static Mesh _organicPuddleMesh;
        private static Texture2D _organicPuddleTex;
        private static Material _organicPuddleMat;

        private GameObject SpawnPuddle(Vector3 pos, Vector3 normal, Color liqCol, Transform parentRoot, List<ShardEntry> entries)
        {
            if (_organicPuddleMesh == null) _organicPuddleMesh = BuildOrganicPuddleMesh(0);
            if (_organicPuddleTex == null) _organicPuddleTex = BuildOrganicPuddleTexture();

            var root = new GameObject("SpilledChaiPuddle");
            root.transform.position = pos;
            root.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal) *
                                      Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            if (parentRoot != null)
                root.transform.SetParent(parentRoot, true);

            var mf = root.AddComponent<MeshFilter>();
            mf.sharedMesh = _organicPuddleMesh;
            var mr = root.AddComponent<MeshRenderer>();
            if (_organicPuddleMat == null)
            {
                _organicPuddleMat = new Material(_puddleMat) { name = "Mat_OrganicPuddle_Shared" };
                if (_organicPuddleMat.HasProperty("_BaseMap")) _organicPuddleMat.SetTexture("_BaseMap", _organicPuddleTex);
                if (_organicPuddleMat.HasProperty("_MainTex")) _organicPuddleMat.SetTexture("_MainTex", _organicPuddleTex);
                if (_organicPuddleMat.HasProperty("_Smoothness")) _organicPuddleMat.SetFloat("_Smoothness", 0.90f);
                if (_organicPuddleMat.HasProperty("_BaseColor")) _organicPuddleMat.SetColor("_BaseColor", Color.white);
                if (_organicPuddleMat.HasProperty("_Color")) _organicPuddleMat.SetColor("_Color", Color.white);
                _organicPuddleMat.renderQueue = 3015;
            }
            var mat = _organicPuddleMat;
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;

            bool isMilk = IsMilkColor(liqCol);
            Color tint = isMilk
                ? new Color(0.98f, 0.97f, 0.93f, 0.97f)
                : new Color(liqCol.r, liqCol.g, liqCol.b, Mathf.Clamp(liqCol.a, 0.88f, 0.96f));
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor(BaseColorId, tint);
            mpb.SetColor(ColorId, tint);
            mr.SetPropertyBlock(mpb);

            float mainRadius = Random.Range(0.42f, 0.58f);
            root.transform.localScale = new Vector3(mainRadius, 1f, mainRadius * Random.Range(0.80f, 1.18f));

            entries.Add(new ShardEntry
            {
                Tr = root.transform,
                Rend = mr,
                BaseScale = root.transform.localScale,
                BaseColor = tint
            });

            // 5 organic satellite splash droplets around the puddle (faded smoothly with parent entries)
            for (int i = 0; i < 5; i++)
            {
                var drop = new GameObject($"SplashDrop_{i}");
                drop.transform.SetParent(root.transform, false);
                float ang = (i / 5f) * Mathf.PI * 2f + Random.Range(-0.35f, 0.35f);
                float dist = Random.Range(0.56f, 0.94f);
                drop.transform.localPosition = new Vector3(Mathf.Cos(ang) * dist, 0.0008f, Mathf.Sin(ang) * dist);
                drop.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                float ds = Random.Range(0.18f, 0.32f);
                drop.transform.localScale = new Vector3(ds, 1f, ds * Random.Range(0.75f, 1.25f));
                drop.AddComponent<MeshFilter>().sharedMesh = _organicPuddleMesh;
                var dmr = drop.AddComponent<MeshRenderer>();
                dmr.sharedMaterial = mat;
                dmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                dmr.receiveShadows = true;
                dmr.SetPropertyBlock(mpb);

                entries.Add(new ShardEntry
                {
                    Tr = drop.transform,
                    Rend = dmr,
                    BaseScale = drop.transform.localScale,
                    BaseColor = tint,
                    SkipScale = true
                });
            }
            return root;
        }

        private static Mesh BuildOrganicPuddleMesh(int seed)
        {
            const int seg = 36;
            var verts = new Vector3[seg + 1];
            var uvs = new Vector2[seg + 1];
            var tris = new int[seg * 3];

            verts[0] = new Vector3(0f, 0.002f, 0f);
            uvs[0] = new Vector2(0.5f, 0.5f);

            for (int i = 0; i < seg; i++)
            {
                float a = (i / (float)seg) * Mathf.PI * 2f;
                float r = 0.44f
                    + Mathf.Sin(a * 3f + 0.6f + seed) * 0.088f
                    + Mathf.Cos(a * 5f - 1.2f) * 0.056f
                    + Mathf.Sin(a * 7f + 2.1f) * 0.032f
                    + Mathf.Cos(a * 11f) * 0.014f;
                float x = Mathf.Cos(a) * r;
                float z = Mathf.Sin(a) * r;
                verts[i + 1] = new Vector3(x, 0.0005f, z);
                uvs[i + 1] = new Vector2(0.5f + x, 0.5f + z);
            }

            for (int i = 0; i < seg; i++)
            {
                int next = (i + 1) % seg;
                tris[i * 3] = 0;
                tris[i * 3 + 1] = next + 1;
                tris[i * 3 + 2] = i + 1;
            }

            var m = new Mesh { name = "ProcMesh_OrganicPuddle" };
            m.vertices = verts; m.uv = uvs; m.triangles = tris;
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        private static Texture2D BuildOrganicPuddleTexture()
        {
            const int S = 128;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "Tex_OrganicLiquidPuddle", wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = x / (float)(S - 1);
                float v = y / (float)(S - 1);
                float dx = (u - 0.5f) * 2f;
                float dy = (v - 0.5f) * 2f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float n1 = Mathf.PerlinNoise(u * 6.5f + 1.4f, v * 6.5f + 3.7f);
                float n2 = Mathf.PerlinNoise(u * 14f + 5.2f, v * 14f + 2.1f);
                float warp = dist + (n1 - 0.5f) * 0.28f + (n2 - 0.5f) * 0.10f;

                float lum = Mathf.Lerp(0.90f, 1.0f, Mathf.Clamp01(n1 * 0.70f + n2 * 0.30f));
                float alpha = 1f - Mathf.SmoothStep(0.76f, 0.98f, warp);
                tex.SetPixel(x, y, new Color(lum, lum, lum, alpha));
            }
            tex.Apply(true);
            return tex;
        }

        private IEnumerator LingerAndFadeRoutine(GameObject root, List<ShardEntry> entries)
        {
            float waitBeforeFade = Mathf.Max(1.0f, LingerSeconds - FadeDuration);
            yield return new WaitForSeconds(waitBeforeFade);

            var mpb = new MaterialPropertyBlock();
            float elapsed = 0f;
            while (elapsed < FadeDuration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / FadeDuration);
                float keep = 1f - (u * u);

                for (int i = 0; i < entries.Count; i++)
                {
                    var e = entries[i];
                    if (e.Tr == null) continue;
                    if (!e.SkipScale) e.Tr.localScale = e.BaseScale * keep;
                    if (e.Rend != null)
                    {
                        Color c = e.BaseColor;
                        c.a *= keep;
                        mpb.SetColor(BaseColorId, c);
                        mpb.SetColor(ColorId, c);
                        e.Rend.SetPropertyBlock(mpb);
                    }
                }
                yield return null;
            }

            if (root != null) Destroy(root);
        }

        private static void EnsureAssets()
        {
            if (_shardMesh == null)
            {
                _shardMesh = new Mesh { name = "CupShardWedge" };
                _shardMesh.vertices = new[]
                {
                    new Vector3(-0.50f, -0.50f, -0.35f),
                    new Vector3( 0.52f, -0.50f, -0.18f),
                    new Vector3( 0.08f, -0.50f,  0.55f),
                    new Vector3(-0.46f,  0.50f, -0.30f),
                    new Vector3( 0.48f,  0.50f, -0.16f),
                    new Vector3( 0.05f,  0.50f,  0.50f),
                };
                _shardMesh.triangles = new[]
                {
                    0, 1, 2,
                    3, 5, 4,
                    0, 3, 4, 0, 4, 1,
                    1, 4, 5, 1, 5, 2,
                    2, 5, 3, 2, 3, 0,
                };
                _shardMesh.RecalculateNormals();
                _shardMesh.RecalculateBounds();
            }

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (lit == null) lit = Shader.Find("Sprites/Default");

            if (_glassShardMat == null)
            {
                _glassShardMat = new Material(lit) { name = "Mat_GlassShard_Shared" };
                Color gc = new Color(0.86f, 0.94f, 0.98f, 0.78f);
                if (_glassShardMat.HasProperty(BaseColorId)) _glassShardMat.SetColor(BaseColorId, gc);
                if (_glassShardMat.HasProperty(ColorId)) _glassShardMat.SetColor(ColorId, gc);
                if (_glassShardMat.HasProperty("_Smoothness")) _glassShardMat.SetFloat("_Smoothness", 0.95f);
                if (_glassShardMat.HasProperty("_Surface")) _glassShardMat.SetFloat("_Surface", 1f);
                _glassShardMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _glassShardMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                _glassShardMat.SetInt("_ZWrite", 0);
                if (_glassShardMat.HasProperty("_Blend")) _glassShardMat.SetFloat("_Blend", 0f);
                if (_glassShardMat.HasProperty("_AlphaClip")) _glassShardMat.SetFloat("_AlphaClip", 0f);
                _glassShardMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _glassShardMat.DisableKeyword("_ALPHATEST_ON");
                _glassShardMat.SetOverrideTag("RenderType", "Transparent");
                _glassShardMat.renderQueue = 3010;
            }

            if (_kulhadShardMat == null)
            {
                _kulhadShardMat = new Material(lit) { name = "Mat_KulhadShard_Shared" };
                Color kc = new Color(0.72f, 0.37f, 0.21f, 1.0f);
                if (_kulhadShardMat.HasProperty(BaseColorId)) _kulhadShardMat.SetColor(BaseColorId, kc);
                if (_kulhadShardMat.HasProperty(ColorId)) _kulhadShardMat.SetColor(ColorId, kc);
                if (_kulhadShardMat.HasProperty("_Smoothness")) _kulhadShardMat.SetFloat("_Smoothness", 0.16f);
                if (_kulhadShardMat.HasProperty("_Surface")) _kulhadShardMat.SetFloat("_Surface", 1f);
                _kulhadShardMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _kulhadShardMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                _kulhadShardMat.SetInt("_ZWrite", 1);
                if (_kulhadShardMat.HasProperty("_Blend")) _kulhadShardMat.SetFloat("_Blend", 0f);
                if (_kulhadShardMat.HasProperty("_AlphaClip")) _kulhadShardMat.SetFloat("_AlphaClip", 0f);
                _kulhadShardMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _kulhadShardMat.DisableKeyword("_ALPHATEST_ON");
                _kulhadShardMat.SetOverrideTag("RenderType", "Transparent");
                _kulhadShardMat.renderQueue = 3008;
            }

            if (_puddleMat == null)
            {
                _puddleMat = new Material(lit) { name = "Mat_ChaiPuddle_Shared" };
                Color pc = new Color(0.68f, 0.34f, 0.12f, 0.90f);
                if (_puddleMat.HasProperty(BaseColorId)) _puddleMat.SetColor(BaseColorId, pc);
                if (_puddleMat.HasProperty(ColorId)) _puddleMat.SetColor(ColorId, pc);
                if (_puddleMat.HasProperty("_Smoothness")) _puddleMat.SetFloat("_Smoothness", 0.88f);
                if (_puddleMat.HasProperty("_Surface")) _puddleMat.SetFloat("_Surface", 1f);
                _puddleMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _puddleMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                _puddleMat.SetInt("_ZWrite", 0);
                if (_puddleMat.HasProperty("_Blend")) _puddleMat.SetFloat("_Blend", 0f);
                if (_puddleMat.HasProperty("_AlphaClip")) _puddleMat.SetFloat("_AlphaClip", 0f);
                _puddleMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _puddleMat.DisableKeyword("_ALPHATEST_ON");
                _puddleMat.SetOverrideTag("RenderType", "Transparent");
                _puddleMat.renderQueue = 3005;
            }
        }
    }
}
