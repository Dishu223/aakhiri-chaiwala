using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.Systemic
{
    public enum FoodQualityTier
    {
        Ruined,     // Soggy from rain, burnt, or completely stale
        Cursed,     // Hilarious incompatible mix (e.g. Mint Chutney in Masala Chai!)
        Stale,      // Cold or aging food — lower tips
        Good,       // Solid everyday street serve
        Fresh,      // Piping hot / crisp / cold as intended
        KadakGold   // Peak craft + ideal temperature + fresh — max tips & rep!
    }

    /// <summary>
    /// Tracks live heat, freshness decay, craft score, toppings (e.g. Jalebi on Poha),
    /// and Cursed Concoction flags for any container compartment.
    /// </summary>
    [Serializable]
    public class FoodQualityState
    {
        public float TemperatureC = 24f;
        [Range(0f, 1f)] public float Freshness01 = 1f;
        [Range(0f, 1f)] public float CraftScore01 = 0.75f;
        public bool IsWetFromRain = false;
        public bool IsCursedMix = false;
        public string CursedRecipeName = "";

        // Layered toppings on top of a base (e.g. Poha + Sev + Jalebi in a paper katori!)
        public List<string> ToppingIds = new List<string>();

        public void Reset(float startTempC = 24f, float craft = 0.75f)
        {
            TemperatureC = startTempC;
            Freshness01 = 1f;
            CraftScore01 = Mathf.Clamp01(craft);
            IsWetFromRain = false;
            IsCursedMix = false;
            CursedRecipeName = "";
            ToppingIds.Clear();
        }

        public FoodQualityState Clone()
        {
            var copy = new FoodQualityState
            {
                TemperatureC = TemperatureC,
                Freshness01 = Freshness01,
                CraftScore01 = CraftScore01,
                IsWetFromRain = IsWetFromRain,
                IsCursedMix = IsCursedMix,
                CursedRecipeName = CursedRecipeName,
                ToppingIds = new List<string>(ToppingIds)
            };
            return copy;
        }

        /// <summary>
        /// Updates temperature and freshness decay over time.
        /// Call from UniversalContainer.Update().
        /// </summary>
        public void TickDecay(
            SubstanceData primary,
            float deltaSeconds,
            float ambientTempC,
            bool isInsulatedOrHeatedCase,
            bool isRefrigerated,
            bool isExposedToRain)
        {
            if (primary == null || deltaSeconds <= 0f) return;
            float dtMin = deltaSeconds / 60f;

            // Rain ruins exposed dry/fried items
            if (isExposedToRain && primary.RuinedByRainIfUncovered)
            {
                IsWetFromRain = true;
                Freshness01 = Mathf.Max(0f, Freshness01 - dtMin * 1.5f);
            }

            // Temperature drift
            float targetTemp = isRefrigerated ? 5f : (isInsulatedOrHeatedCase ? Mathf.Max(ambientTempC, primary.IdealServeTempC) : ambientTempC);
            float rate = isInsulatedOrHeatedCase ? primary.CoolingRatePerMin * 0.15f : primary.CoolingRatePerMin;
            TemperatureC = Mathf.MoveTowards(TemperatureC, targetTemp, rate * dtMin);

            // Freshness decay
            if (primary.RoomTempDecayPerMin > 0f)
            {
                float decayMult = 1f;
                if (isRefrigerated && (primary.Tags & SubstanceTag.Perishable) != 0)
                    decayMult = 0.08f; // Mini-fridge slows milk spoilage drastically!
                else if (isInsulatedOrHeatedCase && (primary.Tags & SubstanceTag.ServesHot) != 0)
                    decayMult = 0.25f; // Warming glass display case keeps samosas crisp!

                Freshness01 = Mathf.Max(0f, Freshness01 - primary.RoomTempDecayPerMin * decayMult * dtMin);
            }
        }

        public FoodQualityTier EvaluateTier(SubstanceData primary)
        {
            if (IsCursedMix) return FoodQualityTier.Cursed;
            if (IsWetFromRain || Freshness01 <= 0.12f) return FoodQualityTier.Ruined;

            float tempScore = 1f;
            if (primary != null)
            {
                if ((primary.Tags & SubstanceTag.ServesHot) != 0)
                    tempScore = Mathf.InverseLerp(32f, primary.IdealServeTempC - 5f, TemperatureC);
                else if ((primary.Tags & SubstanceTag.ServesCold) != 0)
                    tempScore = Mathf.InverseLerp(26f, primary.IdealServeTempC + 4f, TemperatureC);
            }

            float composite = (Freshness01 * 0.40f) + (tempScore * 0.30f) + (CraftScore01 * 0.30f);

            // Bonus for thoughtful combos like Poha + Jalebi or Sev!
            if (ToppingIds.Count > 0) composite = Mathf.Min(1f, composite + 0.08f * ToppingIds.Count);

            if (composite >= 0.86f) return FoodQualityTier.KadakGold;
            if (composite >= 0.68f) return FoodQualityTier.Fresh;
            if (composite >= 0.45f) return FoodQualityTier.Good;
            return FoodQualityTier.Stale;
        }

        public float GetTipMultiplier(SubstanceData primary)
        {
            return EvaluateTier(primary) switch
            {
                FoodQualityTier.KadakGold => 1.65f,
                FoodQualityTier.Fresh     => 1.25f,
                FoodQualityTier.Good      => 1.00f,
                FoodQualityTier.Stale     => 0.45f,
                FoodQualityTier.Cursed    => 0.0f, // Unless served to CursedConcoctionLover!
                _                         => 0.0f
            };
        }

        public int GetReputationDelta(SubstanceData primary)
        {
            return EvaluateTier(primary) switch
            {
                FoodQualityTier.KadakGold => +3,
                FoodQualityTier.Fresh     => +2,
                FoodQualityTier.Good      => +1,
                FoodQualityTier.Stale     => -1,
                FoodQualityTier.Cursed    => -2,
                _                         => -3
            };
        }
    }
}
