using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.Systemic
{
    public enum NpcArchetype
    {
        RegularEveryday,
        ImpatientCommuter,      // "Jaldi dena bhaiya, train aa rahi hai!"
        StingyHaggler,          // "₹10 mein itna chhota cup?!"
        GenerousUncle,          // "Sabki chai meri taraf se!"
        OfficeGroupLeader,      // Orders 4-6 items on a ServingTray
        StoolSquatter,          // Buys 1 cutting chai, reads broadsheet for 4 mins
        FreeloaderChampu,       // Tries to sneak off without paying!
        FoodVlogger,            // Viral 1.5x footfall OR cringe roast reel!
        LocalNeta,              // Demands free chai with dramatic swagger
        ChaiSnob,               // Roasts stale food or chai served in a katori!
        CursedConcoctionLover   // Secretly pays ₹100 for Mint Chutney Chai!
    }

    public enum NpcMood
    {
        Chill,
        Rushed,
        Hungry,
        Grumpy,
        SoakedByRain,
        Delighted,
        Disgusted
    }

    /// <summary>
    /// Voice-ready Hinglish dialogue entry: displays crisp speech bubbles today,
    /// and plays VoiceClip automatically whenever you drop in generated offline voice lines later!
    /// </summary>
    [Serializable]
    public struct VoiceReadyLine
    {
        public string HinglishText;
        public AudioClip OptionalVoiceClip;
    }

    [Serializable]
    public class RegularCustomerProfile
    {
        public string RegularId = "sharmaji";
        public string DisplayName = "Sharma Ji";
        public NpcArchetype Archetype = NpcArchetype.RegularEveryday;
        [Range(0, 5)] public int LoyaltyHearts = 0;
        public int VisitsCount = 0;
        public int UdhariOwedINR = 0; // Monthly khata credit tab!
        public string UsualOrderSubstanceId = "masala_chai";
        public VesselArchetype PreferredVessel = VesselArchetype.CuttingGlass;
        public string LastVisitMemoryTag = "";
    }

    /// <summary>
    /// Comedy-first Advanced NPC Brain.
    /// Evaluates FoodQualityState, weird container choices (chai in a katori!), Cursed Concoctions,
    /// StallAuraStats (Parle-G / Cold-Drinks), and street chaos events (like Dog Swarm on Rival!).
    /// Designed to layer cleanly alongside or upgrade CustomerAgent.
    /// </summary>
    public class AdvancedNpcBrain : MonoBehaviour
    {
        [Header("Identity & Mood")]
        public string DisplayName = "Raju";
        public NpcArchetype Archetype = NpcArchetype.RegularEveryday;
        public NpcMood CurrentMood = NpcMood.Chill;
        public RegularCustomerProfile RegularProfile;

        [Header("Voice-Ready Audio")]
        public AudioSource VoiceSource;

        public event Action<string> OnSpeakLine;

        public float ComputeAdjustedPatience(float basePatienceSec)
        {
            float mult = StallAuraStats.Instance != null ? StallAuraStats.Instance.PatienceMultiplier : 1f;
            if (Archetype == NpcArchetype.ImpatientCommuter) mult *= 0.65f;
            if (Archetype == NpcArchetype.StoolSquatter) mult *= 1.6f;
            if (CurrentMood == NpcMood.SoakedByRain) mult *= 1.2f; // Happy to shelter under awning!
            return basePatienceSec * mult;
        }

        /// <summary>
        /// Evaluates a served UniversalContainer and returns tip multiplier, reputation delta, and a comedy line!
        /// </summary>
        public void EvaluateServedContainer(
            UniversalContainer served,
            VesselArchetype expectedVessel,
            out int bonusTipINR,
            out int reputationDelta,
            out VoiceReadyLine reactionLine)
        {
            bonusTipINR = 0;
            reputationDelta = 0;

            if (served == null || served.Primary == null || served.Primary.IsEmpty)
            {
                reactionLine = new VoiceReadyLine { HinglishText = "Bhaiya, khali bartan de diya?! Hawa peeyun kya?!" };
                reputationDelta = -3;
                Speak(reactionLine);
                return;
            }

            var comp = served.Primary;
            var tier = comp.Quality.EvaluateTier(comp.CurrentSubstance);

            // 1. Cursed Concoction Comedy! (e.g., Mint Chutney in Masala Chai)
            if (tier == FoodQualityTier.Cursed)
            {
                if (Archetype == NpcArchetype.CursedConcoctionLover)
                {
                    bonusTipINR = 80;
                    reputationDelta = +2;
                    reactionLine = new VoiceReadyLine { HinglishText = $"OHO! {comp.Quality.CursedRecipeName}?! MASTERPIECE! Ye lo ₹100!" };
                }
                else
                {
                    CurrentMood = NpcMood.Disgusted;
                    reputationDelta = -3;
                    reactionLine = new VoiceReadyLine { HinglishText = "CHHEE! Ye chai hai ya zeher?! *runs to bushes*" };
                }
                Speak(reactionLine);
                return;
            }

            // 2. Weird Container Comedy! (e.g., Chai served inside a Steel Katori!)
            bool servedInWeirdVessel = served.Archetype != expectedVessel &&
                (served.Archetype == VesselArchetype.SteelKatori || served.Archetype == VesselArchetype.PaperDona) &&
                (comp.CurrentSubstance.Tags & SubstanceTag.Drinkable) != 0;

            if (servedInWeirdVessel)
            {
                if (Archetype == NpcArchetype.ChaiSnob)
                {
                    reputationDelta = -2;
                    reactionLine = new VoiceReadyLine { HinglishText = "Katori mein chai?! Main koi billi hoon kya?!" };
                }
                else
                {
                    bonusTipINR = 2;
                    reputationDelta = +1;
                    reactionLine = new VoiceReadyLine { HinglishText = "Haha bhaiya katori mein chai?! Chalo thandi jaldi hogi!" };
                }
                Speak(reactionLine);
                return;
            }

            // 3. Standard Quality + Stall Aura Evaluation
            float auraTip = StallAuraStats.Instance != null ? StallAuraStats.Instance.TipMultiplier : 1f;
            float qualityTipMult = comp.Quality.GetTipMultiplier(comp.CurrentSubstance);
            reputationDelta = comp.Quality.GetReputationDelta(comp.CurrentSubstance);
            bonusTipINR = Mathf.RoundToInt(comp.CurrentSubstance.BasePriceINR * 0.25f * qualityTipMult * auraTip);

            if (Archetype == NpcArchetype.GenerousUncle && tier >= FoodQualityTier.Good)
                bonusTipINR += 25;

            // Bonus comedy praise for Poha + Jalebi layering!
            if (comp.Quality.ToppingIds.Contains("jalebi"))
            {
                bonusTipINR += 10;
                reactionLine = new VoiceReadyLine { HinglishText = "Poha ke upar garma-garam Jalebi! Indore yaad aa gaya bhaiya!" };
            }
            else if (tier == FoodQualityTier.KadakGold)
            {
                CurrentMood = NpcMood.Delighted;
                reactionLine = new VoiceReadyLine { HinglishText = "AAH! Ekdum KADAK! Dil khush kar diya bhaiya!" };
            }
            else if (tier == FoodQualityTier.Stale || tier == FoodQualityTier.Ruined)
            {
                CurrentMood = NpcMood.Grumpy;
                reactionLine = new VoiceReadyLine { HinglishText = "Thanda pad gaya bhaiya... garam case lagwa lo!" };
            }
            else
            {
                reactionLine = new VoiceReadyLine { HinglishText = "Badhiya hai bhaiya, shukriya!" };
            }

            // Update Regular Loyalty
            if (RegularProfile != null)
            {
                RegularProfile.VisitsCount++;
                if (tier >= FoodQualityTier.Fresh && RegularProfile.LoyaltyHearts < 5)
                    RegularProfile.LoyaltyHearts++;
            }

            Speak(reactionLine);
        }

        /// <summary>
        /// Called when the player pushes an overloaded creaking thela past this NPC!
        /// </summary>
        public void ReactToOverloadedThela()
        {
            Speak(new VoiceReadyLine { HinglishText = "Arey bhaiya thela toot jayega! Auto ke tyre lagwa lo!" });
        }

        /// <summary>
        /// Called when player tosses Parle-G near the Rival Tapri and stray dogs swarm their queue!
        /// </summary>
        public void ReactToRivalDogSwarm()
        {
            Speak(new VoiceReadyLine { HinglishText = "BHAAGO! Kutta samosa leke bhaag gaya! Chalo uss thele pe chalte hain!" });
        }

        public void Speak(VoiceReadyLine line)
        {
            if (VoiceSource != null && line.OptionalVoiceClip != null)
                VoiceSource.PlayOneShot(line.OptionalVoiceClip);

            OnSpeakLine?.Invoke(line.HinglishText);
        }
    }
}
