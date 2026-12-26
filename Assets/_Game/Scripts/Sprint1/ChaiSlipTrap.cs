using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.UI;

namespace ChaiThela.Sprint1
{
    /// <summary>
    /// #45: Spilled chai puddle slip trap!
    /// Walking NPCs react with a funny comment from DialogueDatabase ("chai_slip").
    /// Running NPCs (agent.speed > 3.2f, e.g., fleeing from broom hit!) perform a comic slip,
    /// tip-over tilt & tumble with toast + "WHOOP-THUD!" sound!
    /// </summary>
    public class ChaiSlipTrap : MonoBehaviour
    {
        [Header("Detection Settings")]
        [SerializeField] private float slipRadius = 0.95f;
        [SerializeField] private float runningSpeedThreshold = 3.2f;
        [SerializeField] private float npcCooldownSeconds = 3.0f;
        [SerializeField] private float scanInterval = 0.12f;

        private readonly Dictionary<int, float> _cooldowns = new Dictionary<int, float>();
        private float _scanTimer;

        public int WalkCommentsTriggered { get; private set; }
        public int ComicSlipsTriggered { get; private set; }

        private void Update()
        {
            _scanTimer -= Time.deltaTime;
            if (_scanTimer > 0f) return;
            _scanTimer = scanInterval;

            // Prune expired cooldowns lazily
            if (_cooldowns.Count > 24)
            {
                var toRemove = new List<int>();
                foreach (var kv in _cooldowns)
                    if (kv.Value <= Time.time) toRemove.Add(kv.Key);
                for (int i = 0; i < toRemove.Count; i++)
                    _cooldowns.Remove(toRemove[i]);
            }

            // Detect agents crossing this trap object itself OR any ChaiSpill MessSpot if placed as a manager
            var agents = FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None);
            if (agents == null || agents.Length == 0) return;

            var ownMess = GetComponent<MessSpot>();
            if (ownMess != null && ownMess.Type == MessType.ChaiSpill)
            {
                CheckAgentsOverPoint(agents, transform.position);
                return;
            }

            var messes = FindObjectsByType<MessSpot>(FindObjectsSortMode.None);
            for (int m = 0; m < messes.Length; m++)
            {
                if (messes[m] == null || messes[m].Type != MessType.ChaiSpill) continue;
                CheckAgentsOverPoint(agents, messes[m].transform.position);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            var agent = other.GetComponentInParent<NavMeshAgent>();
            if (agent != null)
                HandleNpcOverSpill(agent);
        }

        private void CheckAgentsOverPoint(NavMeshAgent[] agents, Vector3 point)
        {
            float rSq = slipRadius * slipRadius;
            for (int i = 0; i < agents.Length; i++)
            {
                var a = agents[i];
                if (a == null || !a.isActiveAndEnabled) continue;
                Vector3 d = a.transform.position - point;
                if (d.x * d.x + d.z * d.z <= rSq && Mathf.Abs(d.y) < 1.2f)
                    HandleNpcOverSpill(a);
            }
        }

        public void HandleNpcOverSpill(NavMeshAgent agent)
        {
            if (agent == null) return;
            // Ignore dogs
            if (agent.GetComponent<StrayDogAI>() != null) return;

            int id = agent.GetEntityId().GetHashCode();
            if (_cooldowns.TryGetValue(id, out float nextTime) && Time.time < nextTime)
                return;
            _cooldowns[id] = Time.time + npcCooldownSeconds;

            string line = DialogueDatabase.GetRandom("chai_slip", "Arre! Chai phisal gayi, sambhal ke!");
            bool isRunning = agent.speed > runningSpeedThreshold || agent.velocity.magnitude > runningSpeedThreshold;

            if (isRunning)
            {
                ComicSlipsTriggered++;
                ProceduralAudioBank.Instance?.PlaySlapHit();
                SpeechBubble.Show(agent.transform, $"WHOOP-THUD! {line}", 3.2f, 2.0f);
                EconomyDomain.Instance?.RaiseToast("WHOOP-THUD! Running NPC slipped on spilled chai!", GamePalette.UiVermilion);
                StartCoroutine(PlayComicTumble(agent));
            }
            else
            {
                WalkCommentsTriggered++;
                SpeechBubble.Show(agent.transform, line, 2.8f, 2.0f);
            }
        }

        private IEnumerator PlayComicTumble(NavMeshAgent agent)
        {
            if (agent == null) yield break;

            bool hadAgent = agent.isActiveAndEnabled && agent.isOnNavMesh;
            float prevSpeed = agent.speed;
            if (hadAgent) agent.isStopped = true;

            Transform t = agent.transform;
            Quaternion startRot = t.rotation;
            Vector3 startPos = t.position;
            Quaternion fallRot = startRot * Quaternion.Euler(-82f, Random.Range(-30f, 30f), Random.Range(-18f, 18f));

            // 1) Quick slip-up hop & tip over
            float dur = 0.32f;
            float elapsed = 0f;
            while (elapsed < dur && agent != null)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                float arc = Mathf.Sin(u * Mathf.PI) * 0.42f;
                t.position = startPos + Vector3.up * arc;
                t.rotation = Quaternion.Slerp(startRot, fallRot, u * u);
                yield return null;
            }

            // 2) Tumble wobble on the ground
            elapsed = 0f;
            while (elapsed < 0.75f && agent != null)
            {
                elapsed += Time.deltaTime;
                float wobble = Mathf.Sin(elapsed * 20f) * (1f - elapsed / 0.75f) * 8f;
                t.rotation = fallRot * Quaternion.Euler(0f, 0f, wobble);
                yield return null;
            }

            // 3) Stand back up smoothly
            elapsed = 0f;
            while (elapsed < 0.38f && agent != null)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / 0.38f);
                t.position = Vector3.Lerp(t.position, startPos, u);
                t.rotation = Quaternion.Slerp(fallRot, startRot, u);
                yield return null;
            }

            if (agent != null)
            {
                t.position = startPos;
                t.rotation = startRot;
                if (hadAgent && agent.isOnNavMesh)
                {
                    agent.speed = prevSpeed;
                    agent.isStopped = false;
                }
            }
        }
    }
}
