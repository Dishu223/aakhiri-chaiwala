using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Audio;
using ChaiThela.UI;

namespace ChaiThela.Sprint1
{
    /// <summary>
    /// #89 Brass Bell: rings to attract nearby NPCs.
    /// Spamming 5x within 6 seconds triggers a funny Hinglish SpeechBubble on the nearest NPC!
    /// </summary>
    public class BrassBellInteract : MonoBehaviour, IInteractable
    {
        public float SpamWindowSeconds = 6f;
        public int SpamThreshold = 5;
        public float AttractRadius = 14f;

        private readonly List<float> _ringTimestamps = new List<float>();
        private float _swingTimer;
        private Quaternion _baseRot;

        public string PromptTitle => "Brass Counter Bell";
        public string PromptAction => "[E] Ring Bell";

        private void Awake()
        {
            _baseRot = transform.localRotation;
        }

        private void Update()
        {
            if (_swingTimer <= 0f) return;
            _swingTimer -= Time.deltaTime;
            float angle = Mathf.Sin(_swingTimer * 28f) * 18f * Mathf.Clamp01(_swingTimer / 0.65f);
            transform.localRotation = _baseRot * Quaternion.Euler(0f, 0f, angle);
            if (_swingTimer <= 0f)
                transform.localRotation = _baseRot;
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor) => PlayBell();

        public void OnSecondaryInteract(PlayerInteractor interactor) => PlayBell();

        /// <summary>
        /// Rings the brass bell, attracts nearby NPC attention, and checks spam threshold.
        /// </summary>
        public void PlayBell()
        {
            ProceduralAudioBank.Instance?.PlayBell();
            _swingTimer = 0.65f;

            float now = Time.time;
            _ringTimestamps.Add(now);
            _ringTimestamps.RemoveAll(t => now - t > SpamWindowSeconds);

            var nearest = FindNearestNpc();
            if (_ringTimestamps.Count >= SpamThreshold)
            {
                _ringTimestamps.Clear();
                string line = DialogueDatabase.GetRandom("bell_spam", "Bas kar bhai, mandir hai kya!");
                if (nearest != null)
                    SpeechBubble.Show(nearest.transform, line, 3.6f);
                EconomyDomain.Instance?.RaiseToast(line, GamePalette.Marigold);
                return;
            }

            if (nearest != null)
            {
                Vector3 dir = transform.position - nearest.transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                    nearest.transform.rotation = Quaternion.LookRotation(dir.normalized);
                EconomyDomain.Instance?.RaiseToast("*Ting-ting!* Nearby customers glanced over.", GamePalette.UiBrass);
            }
            else
            {
                EconomyDomain.Instance?.RaiseToast("*Ting-ting!* Brass bell echoes down the lane.", GamePalette.UiBrass);
            }
        }

        private CustomerAgent FindNearestNpc()
        {
            var agents = FindObjectsByType<CustomerAgent>(FindObjectsSortMode.None);
            CustomerAgent best = null;
            float bestDist = AttractRadius;
            for (int i = 0; i < agents.Length; i++)
            {
                var a = agents[i];
                if (a == null) continue;
                float d = Vector3.Distance(transform.position, a.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = a;
                }
            }
            return best;
        }
    }
}
