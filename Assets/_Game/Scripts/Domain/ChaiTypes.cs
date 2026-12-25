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
        Furniture
    }

    [Serializable]
    public class IngredientCatalogEntry
    {
        public IngredientId Id;
        public string DisplayName;
        public string ShortLabel;
        public int PackCostINR;
        public int UnitsPerPack;
        public Color Tint;

        public IngredientCatalogEntry(IngredientId id, string name, string shortLabel, int cost, int units, Color tint)
        {
            Id = id;
            DisplayName = name;
            ShortLabel = shortLabel;
            PackCostINR = cost;
            UnitsPerPack = units;
            Tint = tint;
        }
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
            if (cupUsed != PreferredCup && PreferredCup == CupType.Kulhad) mismatches += 1;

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
}
