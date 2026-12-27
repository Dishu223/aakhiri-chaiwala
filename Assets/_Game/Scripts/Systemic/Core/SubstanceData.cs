using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.Systemic
{
    /// <summary>
    /// Physical state of any substance in the game.
    /// Containers declare which states they logically accept (flags),
    /// enabling Minecraft-like flexibility without hardcoded vessel scripts.
    /// </summary>
    [Flags]
    public enum SubstanceState
    {
        None          = 0,
        Liquid        = 1 << 0, // Water, Milk, Chai, Nimbu Paani, Juice
        Paste         = 1 << 1, // Mint Chutney, Imli Chutney, Besan Batter
        DryGranular   = 1 << 2, // Chai Patti, Sugar, Gud, Crushed Spices, Sev
        BulkFood      = 1 << 3, // Poha, Chana, Maggi
        DiscretePiece = 1 << 4  // Samosa, Bread Pakoda, Jalebi, Biscuit, Soda Bottle
    }

    [Flags]
    public enum SubstanceTag
    {
        None          = 0,
        Drinkable     = 1 << 0,
        TeaBase       = 1 << 1,
        Dairy         = 1 << 2,
        Spice         = 1 << 3,
        Sweetener     = 1 << 4,
        Chutney       = 1 << 5,
        FriedSnack    = 1 << 6,
        Topping       = 1 << 7, // Can layer on top of BulkFood (e.g. Sev, Jalebi on Poha!)
        Perishable    = 1 << 8, // Decays faster unless chilled
        ServesHot     = 1 << 9,
        ServesCold    = 1 << 10,
        CursedTrigger = 1 << 11 // Mixing with incompatible categories triggers Cursed Concoction comedy
    }

    /// <summary>
    /// Data-driven definition for every liquid, spice, chutney, bulk food, or snack.
    /// Adding Poha, Samosa, Bread Pakoda, Jalebi, or Hill-Station Maggi requires ZERO new container code.
    /// </summary>
    [CreateAssetMenu(fileName = "Sub_NewSubstance", menuName = "AakhiriChaiwala/Systemic/Substance Data")]
    public class SubstanceData : ScriptableObject
    {
        [Header("Identity")]
        public string Id = "water";
        public string DisplayName = "Water";
        public string HinglishName = "Paani";

        [Header("Physical Properties")]
        public SubstanceState State = SubstanceState.Liquid;
        public SubstanceTag Tags = SubstanceTag.Drinkable;
        public Color VisualColor = new Color(0.56f, 0.77f, 0.84f, 0.85f);
        [Tooltip("Pour viscosity multiplier: 0.5 = thin water, 1.0 = milk/chai, 2.4 = chutney/syrup.")]
        public float Viscosity = 1.0f;
        [Tooltip("Weight per unit: kg/L for liquids, kg/kg for dry, kg/piece for discrete items.")]
        public float WeightPerUnitKg = 0.001f; // 1g per ml for water
        [Tooltip("Default transfer amount for one scoop/piece.")]
        public float StandardPortionUnits = 150f;

        [Header("Temperature & Decay")]
        public float IdealServeTempC = 22f;
        [Tooltip("Freshness lost per real-time minute at room temperature (0 = never spoils).")]
        public float RoomTempDecayPerMin = 0.0f;
        [Tooltip("Degrees C lost per minute when sitting uncovered.")]
        public float CoolingRatePerMin = 4.5f;
        public bool RuinedByRainIfUncovered = false;

        [Header("Economy & Street Appeal")]
        public int BasePriceINR = 10;
        public int WholesaleUnitCostINR = 4;
        [Tooltip("Optional prefab for discrete food pieces (Samosa, Jalebi, Bread Pakoda, Biscuit, Bottle).")]
        public GameObject PieceVisualPrefab;
    }

    /// <summary>
    /// Runtime registry so any script (Chhotu AI, Recipes, Save/Load) can look up substances by Id.
    /// </summary>
    public static class SubstanceRegistry
    {
        private static readonly Dictionary<string, SubstanceData> _byId = new Dictionary<string, SubstanceData>(StringComparer.OrdinalIgnoreCase);

        public static IEnumerable<SubstanceData> All => _byId.Values;

        public static void Register(SubstanceData data)
        {
            if (data == null || string.IsNullOrEmpty(data.Id)) return;
            _byId[data.Id] = data;
        }

        public static SubstanceData Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return _byId.TryGetValue(id, out var d) ? d : null;
        }

        public static void RegisterAllFromResources(string resourcesFolder = "Systemic/Substances")
        {
            var all = Resources.LoadAll<SubstanceData>(resourcesFolder);
            for (int i = 0; i < all.Length; i++)
                Register(all[i]);
        }
    }
}
