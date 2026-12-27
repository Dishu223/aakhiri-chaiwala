using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.Domain
{
    public enum IngredientId
    {
        Water,
        Milk,
        ChaiPatti,
        Sugar,
        Gud,
        Adrak,
        Elaichi,
        KaliMirch
    }

    public enum CupType
    {
        Paper,
        CuttingGlass,
        Kulhad
    }

    public enum BrewQuality
    {
        None,
        Bad,
        Good,
        Perfect
    }

    public enum PaymentMethod
    {
        Cash,
        UPI
    }

public enum StallUpgradeId
    {
        ElaichiDabba,
        KaliMirchDabba,
        GudDabba,
        ServingTray,
        ExtraStools,
        BrassBell
    }

    public enum DayPhase
    {
        DawnOpen,
        MorningRush,
        AfternoonLull,
        EveningChaiRush,
        NightClose
    }

    public enum ThelaPaintScheme
    {
        ClassicRedTeak,
        RoyalTealBrass,
        MarigoldFestival,
        MonsoonSlate
    }

    public enum CosmeticToggle
    {
        Awning,
        WarmBulbs,
        DiwaliJhalar,
        MarigoldGarland,
        Signboard,
        GlassShowcase,
        BellAndRadio
    }

    public enum ToolKind
    {
        None,
        Spoon,
        MilkJug,
        WaterJug,
        Cup,
        Patila,
        Tray,
        RawSpice,
        CrushedSpice,
        Broom,
        WaterPipe,
        Litter,
        Furniture,
        // Phase 2 additions appended at end to preserve serialized enum ints
        Gamcha,
        Channi,
        Lighter
    }

    [Serializable]
    public class IngredientCatalogEntry
    {
        public IngredientId Id;
        public string DisplayName;
        public string ShortLabel;
        public int PackCostINR;
        public int UnitsPerPack;
        public string UnitLabel;
        public Color Tint;
        public bool IsLiquidMl;

        public IngredientCatalogEntry(IngredientId id, string name, string shortLabel, int cost, int units, Color tint, string unitLabel = "units", bool isLiquidMl = false)
        {
            Id = id;
            DisplayName = name;
            ShortLabel = shortLabel;
            PackCostINR = cost;
            UnitsPerPack = units;
            Tint = tint;
            UnitLabel = unitLabel;
            IsLiquidMl = isLiquidMl;
        }
    }

    [Serializable]
    public struct ChaiScoreResult
    {
        public bool RecipeMatched;
        public int Mismatches;
        public BrewQuality Quality;
        public bool IsStrained;
        public float CupCleanliness;
        public float PatienceRatio;
        public int BasePriceINR;
        public int QualityBonusINR;
        public int StrainDeltaINR;
        public int PatienceBonusINR;
        public int EnvironmentBonusINR;
        public int FinalPayINR;
        public int TipINR;
        public float ReputationDelta;
        public PaymentMethod Method;
        public string ReactionLine;
        public bool IsNegative;

        public int TotalCollectedINR => FinalPayINR + TipINR;
    }

    [Serializable]
    public struct DailyHisabReport
    {
        public int Day;
        public int CupsServed;
        public int PerfectKadakCups;
        public int UnstrainedCups;
        public int AngryWalkouts;
        public int GrossSalesINR;
        public int TipsINR;
        public int RestockSpendINR;
        public int RentINR;
        public int NetProfitINR;
        public float ReputationDelta;
        public float ReputationTotal;
        public int CashInHandINR;
    }

    [Serializable]
    public class CustomerOrder
    {
        public int OrderId;
        public string CustomerName;
        public string RequestLine;
        public CupType PreferredCup;
        public bool WantsAdrak;
        public bool WantsElaichi;
        public bool WantsKaliMirch;
        public bool WantsGud;
        public bool LessSugar;
        public int BasePriceINR;
        public float PatienceSeconds;
        public float RemainingSeconds;
        public bool IsSeated;
        public PaymentMethod PreferredPayment = PaymentMethod.Cash;

        public string GetCompactTags()
        {
            var tags = new List<string>();
            if (PreferredCup == CupType.Kulhad) tags.Add("Kulhad");
            else if (PreferredCup == CupType.CuttingGlass) tags.Add("Cutting");
            else tags.Add("Cup");

            if (WantsGud) tags.Add("Gud (No Sugar)");
            else if (LessSugar) tags.Add("Kam Cheeni");
            if (WantsAdrak) tags.Add("Adrak");
            if (WantsElaichi) tags.Add("Elaichi");
            if (WantsKaliMirch) tags.Add("Kali Mirch");
            return string.Join(" · ", tags);
        }

        public bool MatchesBrew(Dictionary<IngredientId, int> added, CupType cupUsed, out int mismatches)
        {
            mismatches = 0;
            int milk = added.TryGetValue(IngredientId.Milk, out int m) ? m : 0;
            int patti = added.TryGetValue(IngredientId.ChaiPatti, out int p) ? p : 0;
            int sugar = added.TryGetValue(IngredientId.Sugar, out int s) ? s : 0;
            int gud = added.TryGetValue(IngredientId.Gud, out int g) ? g : 0;
            int adrak = added.TryGetValue(IngredientId.Adrak, out int a) ? a : 0;
            int elaichi = added.TryGetValue(IngredientId.Elaichi, out int e) ? e : 0;
            int kali = added.TryGetValue(IngredientId.KaliMirch, out int k) ? k : 0;

            if (milk < 1) mismatches += 2;
            if (patti < 1) mismatches += 2;
            if (WantsGud)
            {
                if (gud < 1) mismatches += 2;
                if (sugar >= 1) mismatches += 1;
            }
            else if (LessSugar && sugar >= 2) mismatches += 1;
            else if (!LessSugar && sugar < 1 && gud < 1) mismatches += 1;
            if (WantsAdrak && adrak < 1) mismatches += 1;
            if (WantsElaichi && elaichi < 1) mismatches += 1;
            if (WantsKaliMirch && kali < 1) mismatches += 1;
            if (cupUsed != PreferredCup) mismatches += (PreferredCup == CupType.Kulhad ? 2 : 1);

            return mismatches == 0;
        }
    }

    public struct BrewSnapshot
    {
        public Dictionary<IngredientId, int> Ingredients;
        public BrewQuality Quality;
        public int ServingsRemaining;
        public string Summary;
    }

    [Serializable]
    public class CupCatalogEntry
    {
        public CupType Type;
        public string DisplayName;
        public int PackCostINR;
        public int UnitsPerPack;

        public CupCatalogEntry(CupType type, string displayName, int packCostINR, int unitsPerPack)
        {
            Type = type;
            DisplayName = displayName;
            PackCostINR = packCostINR;
            UnitsPerPack = unitsPerPack;
        }
    }

    [Serializable]
    public class StallUpgradeEntry
    {
        public StallUpgradeId Id;
        public string DisplayName;
        public string ShortLabel;
        public string Description;
        public int CostINR;
        public int OrderBonusINR;
        public bool UnlocksIngredient;
        public IngredientId UnlockedIngredient;

        public StallUpgradeEntry(
            StallUpgradeId id,
            string displayName,
            string shortLabel,
            string description,
            int costINR,
            int orderBonusINR = 0,
            bool unlocksIngredient = false,
            IngredientId unlockedIngredient = IngredientId.Water)
        {
            Id = id;
            DisplayName = displayName;
            ShortLabel = shortLabel;
            Description = description;
            CostINR = costINR;
            OrderBonusINR = orderBonusINR;
            UnlocksIngredient = unlocksIngredient;
            UnlockedIngredient = unlockedIngredient;
        }
    }
}
