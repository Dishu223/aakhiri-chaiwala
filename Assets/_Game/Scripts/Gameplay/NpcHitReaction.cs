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
        }

        private readonly List<MatBackup> _mats = new List<MatBackup>();
        private float _flashTimer;
        private bool _fleeing;
        private Vector3 _fleeTarget;
        private NavMeshAgent _agent;
        private float _fleeLifetime;
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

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
            var renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null || r is ParticleSystemRenderer) continue;
                var m = r.material;
                if (m != null && m.HasProperty(EmissionId))
                    _mats.Add(new MatBackup { Mat = m, BaseEmission = m.GetColor(EmissionId) });
            }
        }

        public void TakeHit(Vector3 fromPos)
        {
            _flashTimer = 0.16f;
            for (int i = 0; i < _mats.Count; i++)
                if (_mats[i].Mat != null)
                    _mats[i].Mat.SetColor(EmissionId, Color.white * 2.4f);

            ProceduralAudioBank.Instance?.PlayBad();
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

        private void Update()
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer <= 0f)
                {
                    for (int i = 0; i < _mats.Count; i++)
                        if (_mats[i].Mat != null)
                            _mats[i].Mat.SetColor(EmissionId, _mats[i].BaseEmission);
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
