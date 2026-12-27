using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    public enum MessType
    {
        LitterCup,
        ChaiSpill
    }

    public class MessSpot : MonoBehaviour
    {
        public MessType Type;
        public float CleanProgress; // 0..1
    }

    /// <summary>
    /// Tracks stall cleanliness (0-100%), spawns dropped cups & chai spills near the thela,
    /// handles Phool Jhaadu broom sweeping and Water Pipe spraying with juicy feedback!
    /// </summary>
    public class CleaningSystem : MonoBehaviour
    {
        public static CleaningSystem Instance { get; private set; }

        public Transform StallCenter;
        public ParticleSystem WaterSprayFx;

        private readonly List<MessSpot> _messes = new List<MessSpot>();
        private float _lastSpraySound;
        private Material _spillMat;
        private Material _litterMat;
        private Mesh _cupMesh;

        private void Awake()
        {
            Instance = this;
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit") ?? Shader.Find("Standard");
            if (litShader != null)
            {
                _spillMat = new Material(litShader) { name = "Mat_ChaiSpill_Glossy" };
                Color spillCol = new Color(GamePalette.ChaiBrew.r, GamePalette.ChaiBrew.g, GamePalette.ChaiBrew.b, 0.90f);
                if (_spillMat.HasProperty("_Surface")) _spillMat.SetFloat("_Surface", 1f);
                if (_spillMat.HasProperty("_Blend")) _spillMat.SetFloat("_Blend", 0f);
                if (_spillMat.HasProperty("_SrcBlend")) _spillMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (_spillMat.HasProperty("_DstBlend")) _spillMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (_spillMat.HasProperty("_ZWrite")) _spillMat.SetInt("_ZWrite", 0);
                _spillMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _spillMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                if (_spillMat.HasProperty("_BaseColor")) _spillMat.SetColor("_BaseColor", spillCol);
                if (_spillMat.HasProperty("_Color")) _spillMat.SetColor("_Color", spillCol);
                if (_spillMat.HasProperty("_Smoothness")) _spillMat.SetFloat("_Smoothness", 0.94f);
                if (_spillMat.HasProperty("_Metallic")) _spillMat.SetFloat("_Metallic", 0.10f);
            }
            else
            {
                _spillMat = GamePalette.MakeToon("Mat_ChaiSpill", GamePalette.ChaiBrew, 0.05f, 0.35f, 0f);
            }
            _litterMat = GamePalette.MakeToon("Mat_LitterCup", GamePalette.UiParchmentDark, 0.12f, 0.05f, 0.002f);
            _cupMesh = ProceduralMeshFactory.CreatePaperCupMesh();
        }

        private void Start()
        {
            // Seed 3 small messes around the stall so the player can immediately test broom & water pipe!
            if (StallCenter != null)
            {
                SpawnLitter(StallCenter.position + new Vector3(1.5f, 0.05f, 1.4f));
                SpawnLitter(StallCenter.position + new Vector3(-1.3f, 0.05f, 1.8f));
                SpawnSpill(StallCenter.position + new Vector3(0.4f, 0.02f, 1.7f));
            }
            UpdateCleanlinessScore();
        }

        public void SpawnLitter(Vector3 worldPos)
        {
            if (_messes.Count >= 18) return;
            var go = new GameObject("Mess_LitterCup");
            go.transform.position = new Vector3(worldPos.x, 0.035f, worldPos.z);
            go.transform.rotation = Quaternion.Euler(Random.Range(75f, 100f), Random.Range(0f, 360f), 0f);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = _cupMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _litterMat;
            var sc = go.AddComponent<SphereCollider>();
            sc.radius = 0.18f;
            var m = go.AddComponent<MessSpot>();
            m.Type = MessType.LitterCup;
            _messes.Add(m);
            UpdateCleanlinessScore();
        }

        public void SpawnSpill(Vector3 worldPos)
        {
            if (_messes.Count >= 18) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Mess_ChaiSpill";
            go.transform.position = new Vector3(worldPos.x, 0.015f, worldPos.z);
            go.transform.localScale = new Vector3(Random.Range(0.55f, 0.9f), 0.006f, Random.Range(0.5f, 0.85f));
            go.GetComponent<Renderer>().sharedMaterial = _spillMat;
            var m = go.AddComponent<MessSpot>();
            m.Type = MessType.ChaiSpill;
            go.AddComponent<ChaiThela.Sprint1.ChaiSlipTrap>();
            _messes.Add(m);
            UpdateCleanlinessScore();
        }

        public void TrySweep(Vector3 origin, Vector3 forward)
        {
            ProceduralAudioBank.Instance?.PlaySweep();
            int swept = 0;
            for (int i = _messes.Count - 1; i >= 0; i--)
            {
                var m = _messes[i];
                if (m == null) { _messes.RemoveAt(i); continue; }
                Vector3 to = m.transform.position - origin;
                float dist = to.magnitude;
                if (dist < 4.0f && Vector3.Dot(forward, to.normalized) > 0.35f)
                {
                    if (m.Type == MessType.LitterCup)
                    {
                        Destroy(m.gameObject);
                        _messes.RemoveAt(i);
                        swept++;
                    }
                    else
                    {
                        m.CleanProgress += 0.4f;
                        m.transform.localScale *= 0.72f;
                        if (m.CleanProgress >= 0.8f)
                        {
                            Destroy(m.gameObject);
                            _messes.RemoveAt(i);
                            swept++;
                        }
                    }
                }
            }
            if (swept > 0)
            {
                EconomyDomain.Instance?.RaiseToast($"Swept {swept} spot{(swept > 1 ? "s" : "")} clean!", GamePalette.UiSage);
                UpdateCleanlinessScore();
            }
        }

        private float _sprayStreamCooldown;

        public void SprayWater(Vector3 origin, Vector3 forward)
        {
            if (WaterSprayFx != null)
            {
                WaterSprayFx.transform.position = origin + forward * 0.6f + Vector3.down * 0.15f;
                WaterSprayFx.transform.rotation = Quaternion.LookRotation(forward);
                if (!WaterSprayFx.isPlaying) WaterSprayFx.Play();
            }

            _sprayStreamCooldown -= Time.deltaTime;
            if (_sprayStreamCooldown <= 0f)
            {
                _sprayStreamCooldown = 0.08f;
                Vector3 target = origin + forward * 4.5f;
                if (Physics.Raycast(origin, forward, out RaycastHit hit, 5.5f, ~0, QueryTriggerInteraction.Ignore))
                    target = hit.point;
                Effects.FluidPourStream.PlayPour(origin + forward * 0.45f + Vector3.down * 0.18f, target, Effects.FluidPourStream.WaterColor, 0.16f);
            }

            if (Time.time - _lastSpraySound > 0.24f)
            {
                ProceduralAudioBank.Instance?.PlaySpray();
                _lastSpraySound = Time.time;
            }

            bool cleaned = false;
            for (int i = _messes.Count - 1; i >= 0; i--)
            {
                var m = _messes[i];
                if (m == null) { _messes.RemoveAt(i); continue; }
                Vector3 to = m.transform.position - origin;
                if (to.magnitude < 5.2f && Vector3.Dot(forward, to.normalized) > 0.72f)
                {
                    m.CleanProgress += Time.deltaTime * 1.35f;
                    float shrink = Mathf.Clamp01(1f - m.CleanProgress);
                    if (m.Type == MessType.ChaiSpill)
                        m.transform.localScale = new Vector3(0.75f * shrink, 0.006f, 0.70f * shrink);
                    if (m.CleanProgress >= 1f)
                    {
                        Destroy(m.gameObject);
                        _messes.RemoveAt(i);
                        cleaned = true;
                    }
                }
            }
            if (cleaned)
            {
                EconomyDomain.Instance?.RaiseToast("Washed sparkling clean!", GamePalette.UiSage);
                UpdateCleanlinessScore();
            }
        }

        private void UpdateCleanlinessScore()
        {
            float score = Mathf.Clamp(100f - _messes.Count * 9.5f, 15f, 100f);
            EconomyDomain.Instance?.SetCleanliness(score);
        }

        public void ClearAllMesses()
        {
            for (int i = _messes.Count - 1; i >= 0; i--)
                if (_messes[i] != null) Destroy(_messes[i].gameObject);
            _messes.Clear();
            UpdateCleanlinessScore();
        }

        public int ActiveMessCount => _messes.Count;
    }
}
