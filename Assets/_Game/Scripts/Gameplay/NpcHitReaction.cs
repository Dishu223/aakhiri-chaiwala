using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Attached to NPCs & customers so hitting them with the broom/stick triggers
    /// a crisp white hit flash, knockback hop, and fleeing sprint away from the player!
    /// </summary>
    public class NpcHitReaction : MonoBehaviour
    {
        private struct MatBackup
        {
            public Material Mat;
            public Color BaseEmission;
            public bool HadKeyword;
            public Color BaseColor;
        }

        public bool IsConstable;

        private readonly List<MatBackup> _mats = new List<MatBackup>();
        private float _flashTimer;
        private bool _fleeing;
        private Vector3 _fleeTarget;
        private NavMeshAgent _agent;
        private float _fleeLifetime;
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private static readonly string[] ShoutLines =
        {
            "Arey bhaiya! Maaro mat!",
            "Oye! Police bulaun kya?!",
            "Pagal ho gaya chaiwala!",
            "Meri chai chhodo, bhaago!"
        };

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
        }

        private void CacheRenderers()
        {
            _mats.Clear();
            var renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null || !r.enabled || r is ParticleSystemRenderer) continue;
                var mats = r.materials;
                for (int mIdx = 0; mIdx < mats.Length; mIdx++)
                {
                    var m = mats[mIdx];
                    if (m == null) continue;
                    _mats.Add(new MatBackup
                    {
                        Mat = m,
                        BaseEmission = m.HasProperty(EmissionId) ? m.GetColor(EmissionId) : Color.black,
                        HadKeyword = m.IsKeywordEnabled("_EMISSION"),
                        BaseColor = m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : Color.white
                    });
                }
            }
        }

        public void TakeHit(Vector3 fromPos)
        {
            // Collect live renderers (including Blender FBX attached after Awake!)
            if (_mats.Count == 0) CacheRenderers();

            _flashTimer = 0.22f;
            for (int i = 0; i < _mats.Count; i++)
            {
                var m = _mats[i].Mat;
                if (m == null) continue;
                if (m.HasProperty(EmissionId))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor(EmissionId, Color.white * 1.85f);
                }
                if (m.HasProperty(BaseColorId))
                    m.SetColor(BaseColorId, Color.white);
            }

            UI.GameJuiceFX.Instance?.Shake(0.055f, 0.16f);
            UI.GameJuiceFX.Instance?.BurstGoldAt(transform.position + Vector3.up * 1.25f);
            ProceduralAudioBank.Instance?.PlayBad();

            // Hitting a Constable: -₹1000 fine & skip to next morning with transition!
            bool hitConstable = IsConstable || gameObject.name.IndexOf("Constable", System.StringComparison.OrdinalIgnoreCase) >= 0;
            if (hitConstable)
            {
                if (EconomyDomain.Instance != null)
                {
                    EconomyDomain.Instance.CashINR = Mathf.Max(0, EconomyDomain.Instance.CashINR - 1000);
                    EconomyDomain.Instance.RaiseToast("Hitting Constable! Fined -₹1,000 & held overnight!", GamePalette.UiVermilion);
                }
                StartCoroutine(ConstableArrestTransition());
                return;
            }

            EconomyDomain.Instance?.RaiseToast(ShoutLines[Random.Range(0, ShoutLines.Length)], GamePalette.UiVermilion);

            // Disable ambient walker / order waiting behavior & flee!
            var walker = GetComponent<AmbientWalker>();
            if (walker != null) walker.enabled = false;

            var cust = GetComponent<CustomerAgent>();
            if (cust != null) cust.ForceFlee();

            Vector3 dir = (transform.position - fromPos);
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            dir.Normalize();

            _fleeTarget = transform.position + dir * 24f;
            _fleeing = true;
            _fleeLifetime = 6.5f;

            if (_agent == null) _agent = GetComponent<NavMeshAgent>();
            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.isStopped = false;
                _agent.speed = 5.4f;
                if (NavMesh.SamplePosition(_fleeTarget, out NavMeshHit hit, 10f, NavMesh.AllAreas))
                    _fleeTarget = hit.position;
                _agent.SetDestination(_fleeTarget);
            }
        }

        private System.Collections.IEnumerator ConstableArrestTransition()
        {
            if (PlayerController.Instance != null) PlayerController.Instance.ControlsLocked = true;

            var cgo = new GameObject("ArrestFadeCanvas");
            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 250;
            var img = new GameObject("Fade").AddComponent<UnityEngine.UI.Image>();
            img.transform.SetParent(cgo.transform, false);
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            img.color = new Color(0.06f, 0.04f, 0.04f, 0f);

            var lbl = UI.UIThemeFactory.CreateText("Msg", cgo.transform, "FINED ₹1,000\nSPENT NIGHT IN CHOWKI...", 34, GamePalette.Marigold, TextAnchor.MiddleCenter, FontStyle.Bold);
            lbl.rectTransform.sizeDelta = new Vector2(900f, 180f);
            lbl.color = new Color(lbl.color.r, lbl.color.g, lbl.color.b, 0f);

            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                float a = Mathf.Clamp01(t / 0.7f);
                img.color = new Color(0.06f, 0.04f, 0.04f, a * 0.96f);
                lbl.color = new Color(GamePalette.Marigold.r, GamePalette.Marigold.g, GamePalette.Marigold.b, a);
                yield return null;
            }

            if (World.TimeCycleController.Instance != null)
            {
                World.TimeCycleController.Instance.CurrentDay += 1;
                World.TimeCycleController.Instance.Hours = 7.0f;
                World.TimeCycleController.Instance.ApplyLighting();
            }

            yield return new WaitForSeconds(1.25f);

            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                float a = 1f - Mathf.Clamp01(t / 0.7f);
                img.color = new Color(0.06f, 0.04f, 0.04f, a * 0.96f);
                lbl.color = new Color(GamePalette.Marigold.r, GamePalette.Marigold.g, GamePalette.Marigold.b, a);
                yield return null;
            }

            Destroy(cgo);
            if (PlayerController.Instance != null) PlayerController.Instance.ControlsLocked = false;
        }

        private void Update()
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer <= 0f)
                {
                    for (int i = 0; i < _mats.Count; i++)
                    {
                        var b = _mats[i];
                        if (b.Mat == null) continue;
                        if (b.Mat.HasProperty(EmissionId))
                        {
                            b.Mat.SetColor(EmissionId, b.BaseEmission);
                            if (!b.HadKeyword) b.Mat.DisableKeyword("_EMISSION");
                        }
                        if (b.Mat.HasProperty(BaseColorId))
                            b.Mat.SetColor(BaseColorId, b.BaseColor);
                    }
                }
            }

            if (_fleeing)
            {
                _fleeLifetime -= Time.deltaTime;
                if (_agent == null || !_agent.isOnNavMesh)
                    transform.position += (_fleeTarget - transform.position).normalized * 5.2f * Time.deltaTime;

                if (_fleeLifetime <= 0f || Vector3.Distance(transform.position, _fleeTarget) < 1.2f)
                    Destroy(gameObject);
            }
        }
    }
}
