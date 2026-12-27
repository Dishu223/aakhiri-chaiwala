using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Sprint1;
using ChaiThela.World;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Additive, zero-breaking-change gameplay loop enhancer for Aakhiri Chai (Unity 6.5):
    /// - "Garam-Garam!" freshness bonus window (0-35s Hot +₹3, 35-75s Warm +₹0, >75s Lukewarm toast).
    /// - Tapri Serve Streak multiplier (3-4: 1.25x, 5-7: 1.5x, 8+: 1.75x on bonus tips, capped ₹20).
    /// - 3-stage customer mood & Hinglish impatience bubbles (Calm >60%, Restless 30-60%, Critical <30%).
    /// - Rush phase callout toasts synced to TimeCycleController.
    /// - Zero Object.GetInstanceID() calls (strictly reference-keyed dictionaries for Unity 6.5).
    /// </summary>
    public class ServeStreakAndFreshnessManager : MonoBehaviour
    {
        public static ServeStreakAndFreshnessManager Instance { get; private set; }

        public int CurrentStreak { get; private set; }
        public int BestStreak { get; private set; }

        private readonly Dictionary<ChaiPatila, float> _brewCompleteTimes = new Dictionary<ChaiPatila, float>();
        private readonly Dictionary<CustomerAgent, int> _customerMoodStage = new Dictionary<CustomerAgent, int>();
        private readonly HashSet<CupItem> _strainedBonusPaid = new HashSet<CupItem>();
        private readonly List<CustomerAgent> _staleCustomers = new List<CustomerAgent>();
        private readonly List<ChaiPatila> _stalePatilas = new List<ChaiPatila>();

        private float _lastPatilaReadyTime = -999f;
        private float _moodPollTimer;
        private string _lastPhaseLabel = "";
        private AmbientNpcSpawner _boundSpawner;
        private TimeCycleController _boundTimeCycle;

        private static readonly string[] RestlessLines =
        {
            "Bhaiya kitni der? Office late ho raha hai!",
            "Arre yaar, chai ban rahi hai ya zindagi?",
            "Thoda jaldi karo bhaiya, bus nikal jayegi!"
        };

        private static readonly string[] CriticalLines =
        {
            "Jaldi karo yaar, warna aage badhta hoon!",
            "Bahut der ho gayi bhaiya, last chance!",
            "Bas 1 minute aur rukunga bhaiya!"
        };

        private static readonly string[] HappyServeLines =
        {
            "Wah! Ekdum jhakaas garam chai!",
            "Ahaa! Aaj ka din ban gaya bhaiya!",
            "Bilkul tapri-level kadak, shukriya!"
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("ServeStreakAndFreshnessManager");
            DontDestroyOnLoad(go);
            go.AddComponent<ServeStreakAndFreshnessManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnEnable()
        {
            ChaiPatila.OnChaiPoured += HandleChaiPoured;
            ChanniStrainer.OnTeaStrained += HandleTeaStrained;
            EnsureInstanceEventBindings();
        }

        private void OnDisable()
        {
            ChaiPatila.OnChaiPoured -= HandleChaiPoured;
            ChanniStrainer.OnTeaStrained -= HandleTeaStrained;
            if (_boundSpawner != null)
            {
                _boundSpawner.OnOrdersUpdated -= HandleOrdersUpdated;
                _boundSpawner = null;
            }
            if (_boundTimeCycle != null)
            {
                _boundTimeCycle.OnNewDay -= HandleNewDay;
                _boundTimeCycle = null;
            }
        }

        private void EnsureInstanceEventBindings()
        {
            var spawner = AmbientNpcSpawner.Instance;
            if (spawner != _boundSpawner)
            {
                if (_boundSpawner != null) _boundSpawner.OnOrdersUpdated -= HandleOrdersUpdated;
                _boundSpawner = spawner;
                if (_boundSpawner != null) _boundSpawner.OnOrdersUpdated += HandleOrdersUpdated;
            }
            var cycle = TimeCycleController.Instance;
            if (cycle != _boundTimeCycle)
            {
                if (_boundTimeCycle != null) _boundTimeCycle.OnNewDay -= HandleNewDay;
                _boundTimeCycle = cycle;
                if (_boundTimeCycle != null) _boundTimeCycle.OnNewDay += HandleNewDay;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            _moodPollTimer -= Time.deltaTime;
            if (_moodPollTimer > 0f) return;
            _moodPollTimer = 0.25f;

            EnsureInstanceEventBindings();
            PollPatilaFreshness();
            PollCustomerMoods();
            PollRushPhase();
        }

        private void HandleNewDay(int day)
        {
            CurrentStreak = 0;
            _strainedBonusPaid.Clear();
            _customerMoodStage.Clear();
            _brewCompleteTimes.Clear();
        }

        private void HandleOrdersUpdated()
        {
            var spawner = AmbientNpcSpawner.Instance;
            if (spawner == null || spawner.ActiveCustomers == null) return;

            for (int i = 0; i < spawner.ActiveCustomers.Count; i++)
            {
                var c = spawner.ActiveCustomers[i];
                if (c == null || _customerMoodStage.ContainsKey(c)) continue;
                _customerMoodStage[c] = 0; // Calm
            }
        }

        private void HandleChaiPoured(ChaiPatila patila, CupItem cup, bool wasStrained)
        {
            if (patila == null) return;
            if (_brewCompleteTimes.TryGetValue(patila, out float doneTime))
                _lastPatilaReadyTime = doneTime;
            else
                _lastPatilaReadyTime = Time.time;

            // Prune destroyed cup entries occasionally
            if (_strainedBonusPaid.Count > 64)
                _strainedBonusPaid.RemoveWhere(c => c == null);
        }

        private void HandleTeaStrained(ChanniStrainer channi, CupItem cup, float residue)
        {
            if (cup == null) return;
            if (_strainedBonusPaid.Contains(cup))
            {
                EconomyDomain.Instance?.RaiseToast("Cup already strained once!", GamePalette.UiParchmentDark);
                return;
            }
            _strainedBonusPaid.Add(cup);
        }

        private void PollPatilaFreshness()
        {
            _stalePatilas.Clear();
            foreach (var kv in _brewCompleteTimes)
                if (kv.Key == null) _stalePatilas.Add(kv.Key);
            for (int i = 0; i < _stalePatilas.Count; i++)
                _brewCompleteTimes.Remove(_stalePatilas[i]);

#if UNITY_6000_4_OR_NEWER
            var patilas = FindObjectsByType<ChaiPatila>();
#else
            var patilas = FindObjectsByType<ChaiPatila>(FindObjectsSortMode.None);
#endif
            for (int i = 0; i < patilas.Length; i++)
            {
                var p = patilas[i];
                if (p == null) continue;
                if (p.IsBrewComplete && p.ServingsRemaining > 0)
                {
                    if (!_brewCompleteTimes.ContainsKey(p))
                        _brewCompleteTimes[p] = Time.time;
                }
                else
                {
                    _brewCompleteTimes.Remove(p);
                }
            }
        }

        private void PollCustomerMoods()
        {
            var spawner = AmbientNpcSpawner.Instance;
            if (spawner == null || spawner.ActiveCustomers == null) return;

            var activeSet = new HashSet<CustomerAgent>();
            for (int i = 0; i < spawner.ActiveCustomers.Count; i++)
            {
                var c = spawner.ActiveCustomers[i];
                if (c == null || c.Order == null) continue;
                activeSet.Add(c);

                float maxSec = Mathf.Max(1f, c.Order.PatienceSeconds);
                float ratio = Mathf.Clamp01(c.Order.RemainingSeconds / maxSec);

                if (!_customerMoodStage.TryGetValue(c, out int prevStage))
                    prevStage = 0;

                int stage = ratio < 0.30f ? 2 : (ratio < 0.60f ? 1 : 0);
                if (stage > prevStage)
                {
                    _customerMoodStage[c] = stage;
                    string line = stage == 2
                        ? CriticalLines[Random.Range(0, CriticalLines.Length)]
                        : RestlessLines[Random.Range(0, RestlessLines.Length)];
                    UI.SpeechBubble.Show(c.transform, line, 2.8f, 2.35f);
                }
            }

            // Detect closed orders (removed from active list) cleanly without mutating CustomerAgent
            _staleCustomers.Clear();
            foreach (var kv in _customerMoodStage)
            {
                if (kv.Key == null || !activeSet.Contains(kv.Key))
                    _staleCustomers.Add(kv.Key);
            }
            for (int i = 0; i < _staleCustomers.Count; i++)
            {
                var closed = _staleCustomers[i];
                _customerMoodStage.Remove(closed);
                if (closed == null || closed.Order == null) continue;
                // Only award streak bonus when customer did NOT time out
                if (closed.Order.RemainingSeconds > 0.05f)
                    RegisterSuccessfulServe(closed.transform);
                else
                    BreakStreak("Customer left — streak reset!");
            }
        }

        private void PollRushPhase()
        {
            var cycle = TimeCycleController.Instance;
            if (cycle == null) return;
            string phase = cycle.GetPhaseLabel();
            if (phase == _lastPhaseLabel || string.IsNullOrEmpty(phase)) return;
            _lastPhaseLabel = phase;

            if (phase.Contains("Morning Rush") || phase.Contains("Golden Dusk") || phase.Contains("Rush"))
            {
                EconomyDomain.Instance?.RaiseToast($"{phase} shuru! Garam-Garam streak tips active!", GamePalette.Marigold);
            }
        }

        private void RegisterSuccessfulServe(Transform customerTf)
        {
            CurrentStreak++;
            if (CurrentStreak > BestStreak) BestStreak = CurrentStreak;

            float age = Time.time - _lastPatilaReadyTime;
            int freshBonus = (age >= 0f && age <= 35f) ? 3 : 0;
            float streakMult = CurrentStreak >= 8 ? 1.75f : (CurrentStreak >= 5 ? 1.50f : (CurrentStreak >= 3 ? 1.25f : 1.0f));
            int totalBonus = Mathf.Min(20, Mathf.RoundToInt((freshBonus + (CurrentStreak >= 3 ? 2 : 0)) * streakMult));

            if (totalBonus > 0)
            {
                string tag = freshBonus > 0 ? $"Garam-Garam ×{CurrentStreak}!" : $"Streak ×{CurrentStreak}!";
                EconomyDomain.Instance?.RecordSale(0, totalBonus, tag);
            }

            if (CurrentStreak >= 3 && customerTf != null)
            {
                string line = HappyServeLines[Random.Range(0, HappyServeLines.Length)];
                UI.SpeechBubble.Show(customerTf, line, 2.4f, 2.35f);
            }
        }

        private void BreakStreak(string msg)
        {
            if (CurrentStreak >= 2)
                EconomyDomain.Instance?.RaiseToast(msg, GamePalette.UiVermilion);
            CurrentStreak = 0;
        }
    }
}
