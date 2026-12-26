using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.Systemic
{
    /// <summary>
    /// Aggregates all live passive attributes from your customized cart & props.
    /// </summary>
    public class StallAuraStats : MonoBehaviour
    {
        public static StallAuraStats Instance { get; private set; }

        [Range(0f, 1f)] public float HygieneScore01 = 1f;

        private readonly List<StallAuraContributor> _contributors = new List<StallAuraContributor>();

        public float PatienceMultiplier { get; private set; } = 1f;
        public float TipMultiplier { get; private set; } = 1f;
        public float ReputationMultiplier { get; private set; } = 1f;
        public float FootfallMultiplier { get; private set; } = 1f;

        public event Action OnStatsRecalculated;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void Register(StallAuraContributor c)
        {
            if (c != null && !_contributors.Contains(c))
            {
                _contributors.Add(c);
                Recalculate();
            }
        }

        public void Unregister(StallAuraContributor c)
        {
            if (c != null && _contributors.Remove(c))
                Recalculate();
        }

        public void SetHygiene(float score01)
        {
            HygieneScore01 = Mathf.Clamp01(score01);
            Recalculate();
        }

        public void Recalculate()
        {
            float pat = 1f;
            float tip = 1f;
            float rep = 1f;
            float foot = 1f;

            for (int i = _contributors.Count - 1; i >= 0; i--)
            {
                var c = _contributors[i];
                if (c == null) { _contributors.RemoveAt(i); continue; }
                if (!c.IsActive) continue;

                pat += c.PatienceBonus;
                tip += c.TipBonus;
                rep += c.ReputationBonus;
                foot += c.FootfallBonus;
            }

            float hygieneFactor = Mathf.Lerp(0.55f, 1.15f, HygieneScore01);
            PatienceMultiplier = Mathf.Clamp(pat, 0.5f, 2.5f);
            TipMultiplier = Mathf.Clamp(tip * hygieneFactor, 0.35f, 3.0f);
            ReputationMultiplier = Mathf.Clamp(rep * hygieneFactor, 0.5f, 2.5f);
            FootfallMultiplier = Mathf.Clamp(foot * hygieneFactor, 0.4f, 3.0f);

            OnStatsRecalculated?.Invoke();
        }
    }
}
