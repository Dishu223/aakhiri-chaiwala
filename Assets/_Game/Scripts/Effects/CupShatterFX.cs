using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;

namespace ChaiThela.Effects
{
    /// <summary>
    /// Procedural, super-satisfying cup & kulhad shatter director:
    /// - Spawns 12-16 real 3D jagged wedge shards with individual Rigidbody physics & tumble spin.
    /// - Matches the exact cup material (glossy translucent shards for CuttingGlass, terracotta for Kulhad).
    /// - If filled with chai/liquid, bursts falling liquid droplets + places a subtle spreading puddle disc.
    /// - Synthesizes crisp glass-shatter / clay-crack AudioClips procedurally on first use (zero missing assets!).
    /// - Shards bounce, settle, linger for 15 seconds, then smoothly fade out & shrink over the final 2.5s.
    /// </summary>
    public class CupShatterFX : MonoBehaviour
    {
        public static CupShatterFX Instance { get; private set; }

        private static Mesh _shardMesh;
        private static Material _glassShardMat;
        private static Material _kulhadShardMat;
        private static Material _puddleMat;
        private static AudioClip _glassShatterClip;
        private static AudioClip _kulhadBreakClip;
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

            var entries = new List<ShardEntry>(shardCount);
            float baseSpeed = Mathf.Clamp(incomingVelocity.magnitude * 0.45f, 1.1f, 3.8f);

            for (int i = 0; i < shardCount; i++)
            {
                GameObject piece = new GameObject($"Shard_{i}");
                piece.transform.SetParent(shardRoot.transform, true);

                float angle = (i / (float)shardCount) * Mathf.PI * 2f + Random.Range(-0.22f, 0.22f);
                float ringR = Random.Range(0.008f, 0.032f);
                piece.transform.position = origin + new Vector3(Mathf.Cos(angle) * ringR, Random.Range(0f, 0.055f), Mathf.Sin(angle) * ringR);
                piece.transform.rotation = Random.rotation;

                // Varied jagged shard proportions
                Vector3 sc = new Vector3(
                    Random.Range(0.014f, 0.034f),
                    Random.Range(0.004f, 0.009f),
                    Random.Range(0.016f, 0.038f));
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

                Vector3 outDir = new Vector3(Mathf.Cos(angle), Random.Range(0.28f, 0.85f), Mathf.Sin(angle)).normalized;
                rb.linearVelocity = outDir * (baseSpeed * Random.Range(0.65f, 1.35f)) + incomingVelocity * 0.18f;
                rb.angularVelocity = Random.insideUnitSphere * Random.Range(8f, 22f);

                entries.Add(new ShardEntry
                {
                    Tr = piece.transform,
                    Rend = mr,
                    BaseScale = sc,
                    BaseColor = shardBaseColor
                });
            }

            // Crisp dust/micro-chip burst particle system
            SpawnMicroChipBurst(origin, nrm, shardBaseColor, isGlass);

            // Liquid splash + puddle if cup had chai/water inside!
            if (wasFilled)
            {
                SpawnLiquidSplash(origin, nrm, liquidColor);
                GameObject puddle = SpawnPuddle(impactPos + nrm * 0.004f, nrm, liquidColor);
                if (puddle != null)
                {
                    puddle.transform.SetParent(shardRoot.transform, true);
                    entries.Add(new ShardEntry
                    {
                        Tr = puddle.transform,
                        Rend = puddle.GetComponent<Renderer>(),
                        BaseScale = puddle.transform.localScale,
                        BaseColor = new Color(liquidColor.r, liquidColor.g, liquidColor.b, 0.72f)
                    });
                }
            }

            // Synthesized crunch/shatter sound
            AudioClip clip = isGlass ? _glassShatterClip : _kulhadBreakClip;
            if (clip != null)
                AudioSource.PlayClipAtPoint(clip, origin, 0.78f);

            // Crisp micro camera punch + floating feedback text
            UI.GameJuiceFX.Instance?.Shake(isGlass ? 0.035f : 0.028f, 0.16f);
            UI.GameJuiceFX.Instance?.SpawnFloatingText(isGlass ? "SHATTER!" : "CRACK!", GamePalette.UiVermilion, null, 24);

            StartCoroutine(LingerAndFadeRoutine(shardRoot, entries));
        }

        private void SpawnMicroChipBurst(Vector3 pos, Vector3 normal, Color col, bool isGlass)
        {
            var go = new GameObject("ShatterBurst");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(normal);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.25f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.005f, isGlass ? 0.013f : 0.018f);
            main.startColor = col;
            main.gravityModifier = 1.4f;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(isGlass ? 22 : 16)) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 65f;
            shape.radius = 0.03f;

            var psr = go.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
                psr.sharedMaterial = isGlass ? _glassShardMat : _kulhadShardMat;

            ps.Play();
        }

        private void SpawnLiquidSplash(Vector3 pos, Vector3 normal, Color liqCol)
        {
            var go = new GameObject("ChaiSplashBurst");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(normal);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.25f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.65f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.0f, 2.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.010f, 0.024f);
            main.startColor = liqCol;
            main.gravityModifier = 1.25f;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 20) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 62f;
            shape.radius = 0.04f;

            var psr = go.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
                psr.sharedMaterial = _puddleMat;

            ps.Play();
        }

        private GameObject SpawnPuddle(Vector3 pos, Vector3 normal, Color liqCol)
        {
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "SpilledChaiPuddle";
            Collider c = disc.GetComponent<Collider>();
            if (c != null) Destroy(c);
            disc.transform.position = pos;
            disc.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal);
            disc.transform.localScale = new Vector3(0.24f, 0.002f, 0.24f);
            var mr = disc.GetComponent<Renderer>();
            if (mr != null)
            {
                mr.sharedMaterial = _puddleMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var mpb = new MaterialPropertyBlock();
                Color pc = new Color(liqCol.r, liqCol.g, liqCol.b, 0.72f);
                mpb.SetColor(BaseColorId, pc);
                mpb.SetColor(ColorId, pc);
                mr.SetPropertyBlock(mpb);
            }
            return disc;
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
                    e.Tr.localScale = e.BaseScale * keep;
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
                // Irregular sharp wedge prism (looks like a genuine broken glass/clay shard!)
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
                    0, 1, 2, // bottom
                    3, 5, 4, // top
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
                _glassShardMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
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
                _kulhadShardMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _kulhadShardMat.renderQueue = 3008;
            }

            if (_puddleMat == null)
            {
                _puddleMat = new Material(lit) { name = "Mat_ChaiPuddle_Shared" };
                Color pc = new Color(0.68f, 0.34f, 0.12f, 0.72f);
                if (_puddleMat.HasProperty(BaseColorId)) _puddleMat.SetColor(BaseColorId, pc);
                if (_puddleMat.HasProperty(ColorId)) _puddleMat.SetColor(ColorId, pc);
                if (_puddleMat.HasProperty("_Smoothness")) _puddleMat.SetFloat("_Smoothness", 0.88f);
                if (_puddleMat.HasProperty("_Surface")) _puddleMat.SetFloat("_Surface", 1f);
                _puddleMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _puddleMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                _puddleMat.SetInt("_ZWrite", 0);
                _puddleMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _puddleMat.renderQueue = 3005;
            }

            if (_glassShatterClip == null) _glassShatterClip = BuildShatterClip(true);
            if (_kulhadBreakClip == null) _kulhadBreakClip = BuildShatterClip(false);
        }

        private static AudioClip BuildShatterClip(bool isGlass)
        {
            const int sr = 22050;
            float dur = isGlass ? 0.42f : 0.30f;
            int len = Mathf.RoundToInt(sr * dur);
            float[] data = new float[len];

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * (isGlass ? 11f : 15f));
                float noise = (Random.value * 2f - 1f) * env * 0.55f;

                float chime = 0f;
                if (isGlass)
                {
                    // High sparkling glass tinkles
                    chime += Mathf.Sin(t * 2f * Mathf.PI * 3420f) * Mathf.Exp(-t * 14f) * 0.25f;
                    chime += Mathf.Sin(t * 2f * Mathf.PI * 5180f) * Mathf.Exp(-t * 20f) * 0.18f;
                    chime += Mathf.Sin(t * 2f * Mathf.PI * 7240f) * Mathf.Exp(-t * 26f) * 0.14f;
                }
                else
                {
                    // Duller terracotta ceramic crunch
                    chime += Mathf.Sin(t * 2f * Mathf.PI * 620f) * Mathf.Exp(-t * 24f) * 0.35f;
                    chime += Mathf.Sin(t * 2f * Mathf.PI * 1180f) * Mathf.Exp(-t * 32f) * 0.20f;
                }
                data[i] = Mathf.Clamp(noise + chime, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(isGlass ? "ProcGlassShatter" : "ProcKulhadBreak", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
