using UnityEngine;

namespace ChaiThela.Systemic
{
    /// <summary>
    /// Auto-seeds 35 authentic Indian street-stall substances into SubstanceRegistry before scene load
    /// so every UniversalContainer, stove recipe, and cross-asset interaction works out of the box
    /// without requiring manual ScriptableObject creation.
    /// </summary>
    public static class SubstanceCatalogBootstrap
    {
        private static bool _initialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void EnsureCatalogLoaded()
        {
            if (_initialized) return;
            _initialized = true;

            SubstanceRegistry.RegisterAllFromResources("Systemic/Substances");

            // ─── LIQUIDS (12) ─────────────────────────────────────────────────
            Reg("water", "Water", "Paani", SubstanceState.Liquid, SubstanceTag.Drinkable,
                new Color(0.56f, 0.77f, 0.84f, 0.72f), 0.60f, 0.001f, 120f, 22f, 0.00f, false, 0);
            Reg("filtered_water", "Filtered Water", "RO Paani", SubstanceState.Liquid,
                SubstanceTag.Drinkable | SubstanceTag.ServesCold,
                new Color(0.65f, 0.88f, 0.96f, 0.70f), 0.55f, 0.001f, 120f, 14f, 0.00f, false, 5);
            Reg("milk", "Whole Milk", "Doodh", SubstanceState.Liquid,
                SubstanceTag.Drinkable | SubstanceTag.Dairy | SubstanceTag.Perishable,
                new Color(0.97f, 0.95f, 0.90f, 1.00f), 1.10f, 0.001f, 120f, 18f, 0.06f, false, 12);
            Reg("masala_chai", "Masala Chai", "Kadak Chai", SubstanceState.Liquid,
                SubstanceTag.Drinkable | SubstanceTag.TeaBase | SubstanceTag.Dairy | SubstanceTag.ServesHot | SubstanceTag.Perishable,
                new Color(0.62f, 0.36f, 0.18f, 1.00f), 1.00f, 0.001f, 120f, 84f, 0.05f, true, 15);
            Reg("adrak_chai", "Adrak Chai", "Adrakwali Chai", SubstanceState.Liquid,
                SubstanceTag.Drinkable | SubstanceTag.TeaBase | SubstanceTag.Dairy | SubstanceTag.Spice | SubstanceTag.ServesHot | SubstanceTag.Perishable,
                new Color(0.66f, 0.39f, 0.19f, 1.00f), 1.00f, 0.001f, 120f, 86f, 0.05f, true, 18);
            Reg("elaichi_chai", "Elaichi Chai", "Elaichiwali Chai", SubstanceState.Liquid,
                SubstanceTag.Drinkable | SubstanceTag.TeaBase | SubstanceTag.Dairy | SubstanceTag.Spice | SubstanceTag.ServesHot | SubstanceTag.Perishable,
                new Color(0.68f, 0.44f, 0.24f, 1.00f), 1.00f, 0.001f, 120f, 84f, 0.05f, true, 18);
            Reg("gud_chai", "Jaggery Chai", "Gud Wali Chai", SubstanceState.Liquid,
                SubstanceTag.Drinkable | SubstanceTag.TeaBase | SubstanceTag.Dairy | SubstanceTag.Sweetener | SubstanceTag.ServesHot | SubstanceTag.Perishable,
                new Color(0.54f, 0.30f, 0.14f, 1.00f), 1.15f, 0.001f, 120f, 84f, 0.05f, true, 20);
            Reg("black_tea", "Black Tea", "Sulaimani Chai", SubstanceState.Liquid,
                SubstanceTag.Drinkable | SubstanceTag.TeaBase | SubstanceTag.ServesHot,
                new Color(0.36f, 0.14f, 0.06f, 0.92f), 0.70f, 0.001f, 120f, 80f, 0.03f, true, 12);
            Reg("nimbu_paani", "Nimbu Paani", "Shikanji", SubstanceState.Liquid,
                SubstanceTag.Drinkable | SubstanceTag.ServesCold | SubstanceTag.Perishable,
                new Color(0.88f, 0.92f, 0.44f, 0.80f), 0.65f, 0.001f, 150f, 8f, 0.04f, false, 15);
            Reg("cold_coffee", "Cold Coffee", "Thandi Coffee", SubstanceState.Liquid,
                SubstanceTag.Drinkable | SubstanceTag.Dairy | SubstanceTag.Sweetener | SubstanceTag.ServesCold | SubstanceTag.Perishable,
                new Color(0.58f, 0.40f, 0.26f, 1.00f), 1.25f, 0.001f, 150f, 7f, 0.05f, false, 30);
            Reg("thanda_cola", "Masala Soda", "Thanda", SubstanceState.Liquid,
                SubstanceTag.Drinkable | SubstanceTag.ServesCold,
                new Color(0.24f, 0.12f, 0.08f, 0.92f), 0.70f, 0.001f, 150f, 6f, 0.01f, false, 20);
            Reg("cooking_oil", "Frying Oil", "Garam Tel", SubstanceState.Liquid,
                SubstanceTag.CursedTrigger,
                new Color(0.92f, 0.76f, 0.20f, 0.85f), 1.60f, 0.0009f, 100f, 175f, 0.01f, true, 0);

            // ─── PASTES / CHUTNEYS / BATTERS (4) ──────────────────────────────
            Reg("mint_chutney", "Mint Chutney", "Hari Chutney", SubstanceState.Paste,
                SubstanceTag.Chutney | SubstanceTag.Spice | SubstanceTag.Topping | SubstanceTag.Perishable | SubstanceTag.CursedTrigger,
                new Color(0.22f, 0.62f, 0.24f, 1.00f), 2.40f, 0.001f, 30f, 16f, 0.08f, true, 5);
            Reg("imli_chutney", "Tamarind Chutney", "Meethi Chutney", SubstanceState.Paste,
                SubstanceTag.Chutney | SubstanceTag.Sweetener | SubstanceTag.Topping | SubstanceTag.Perishable | SubstanceTag.CursedTrigger,
                new Color(0.42f, 0.18f, 0.10f, 1.00f), 2.60f, 0.001f, 30f, 18f, 0.04f, true, 5);
            Reg("besan_batter", "Besan Batter", "Ghol", SubstanceState.Paste,
                SubstanceTag.Perishable | SubstanceTag.CursedTrigger,
                new Color(0.92f, 0.78f, 0.34f, 1.00f), 2.80f, 0.001f, 60f, 22f, 0.09f, true, 0);
            Reg("jalebi_syrup", "Sugar Syrup", "Chashni", SubstanceState.Paste,
                SubstanceTag.Sweetener | SubstanceTag.Topping | SubstanceTag.ServesHot,
                new Color(0.96f, 0.72f, 0.22f, 0.88f), 3.00f, 0.0012f, 40f, 65f, 0.01f, true, 8);

            // ─── DRY GRANULARS & SPICES (11) ──────────────────────────────────
            Reg("chai_patti", "Tea Leaves", "Chai Patti", SubstanceState.DryGranular,
                SubstanceTag.TeaBase,
                new Color(0.18f, 0.11f, 0.07f, 1.00f), 1.30f, 0.0006f, 20f, 24f, 0.00f, true, 0);
            Reg("sugar", "Sugar", "Cheeni", SubstanceState.DryGranular,
                SubstanceTag.Sweetener,
                new Color(0.96f, 0.95f, 0.92f, 1.00f), 1.20f, 0.0008f, 20f, 24f, 0.00f, true, 0);
            Reg("gud", "Jaggery", "Desi Gud", SubstanceState.DryGranular,
                SubstanceTag.Sweetener,
                new Color(0.58f, 0.32f, 0.12f, 1.00f), 1.70f, 0.0009f, 25f, 24f, 0.01f, true, 0);
            Reg("adrak", "Crushed Ginger", "Kuta Adrak", SubstanceState.DryGranular,
                SubstanceTag.Spice | SubstanceTag.Perishable,
                new Color(0.76f, 0.60f, 0.36f, 1.00f), 1.60f, 0.0008f, 15f, 22f, 0.06f, true, 0);
            Reg("elaichi", "Crushed Cardamom", "Kuti Elaichi", SubstanceState.DryGranular,
                SubstanceTag.Spice,
                new Color(0.48f, 0.60f, 0.36f, 1.00f), 1.40f, 0.0006f, 10f, 24f, 0.00f, true, 0);
            Reg("kali_mirch", "Black Pepper", "Kali Mirch", SubstanceState.DryGranular,
                SubstanceTag.Spice,
                new Color(0.16f, 0.14f, 0.12f, 1.00f), 1.35f, 0.0007f, 10f, 24f, 0.00f, true, 0);
            Reg("salt", "Kala Namak", "Kala Namak", SubstanceState.DryGranular,
                SubstanceTag.Spice,
                new Color(0.84f, 0.72f, 0.74f, 1.00f), 1.25f, 0.001f, 8f, 24f, 0.00f, true, 0);
            Reg("coffee", "Coffee Powder", "Instant Coffee", SubstanceState.DryGranular,
                SubstanceTag.TeaBase,
                new Color(0.28f, 0.16f, 0.09f, 1.00f), 1.30f, 0.0005f, 15f, 24f, 0.00f, true, 0);
            Reg("sev", "Nylon Sev", "Sev", SubstanceState.DryGranular,
                SubstanceTag.FriedSnack | SubstanceTag.Topping,
                new Color(0.95f, 0.78f, 0.24f, 1.00f), 1.50f, 0.0005f, 25f, 24f, 0.03f, true, 5);
            Reg("chai_masala", "House Masala", "Secret Masala", SubstanceState.DryGranular,
                SubstanceTag.Spice | SubstanceTag.Topping,
                new Color(0.54f, 0.34f, 0.18f, 1.00f), 1.40f, 0.0006f, 10f, 24f, 0.00f, true, 4);
            Reg("tea_sludge", "Used Tea Sludge", "Bachi Patti", SubstanceState.DryGranular,
                SubstanceTag.CursedTrigger,
                new Color(0.12f, 0.08f, 0.05f, 1.00f), 2.00f, 0.0008f, 20f, 24f, 0.00f, false, 0);

            // ─── BULK FOODS (3) ───────────────────────────────────────────────
            Reg("poha", "Indori Poha", "Kanda Poha", SubstanceState.BulkFood,
                SubstanceTag.ServesHot | SubstanceTag.Perishable,
                new Color(0.98f, 0.82f, 0.30f, 1.00f), 0.0f, 0.001f, 120f, 68f, 0.07f, true, 25);
            Reg("maggi", "Pahadi Maggi", "Masala Maggi", SubstanceState.BulkFood,
                SubstanceTag.ServesHot | SubstanceTag.Perishable,
                new Color(0.95f, 0.74f, 0.20f, 1.00f), 0.0f, 0.001f, 140f, 78f, 0.08f, true, 35);
            Reg("chana_chaat", "Masala Chana", "Chana Jor", SubstanceState.BulkFood,
                SubstanceTag.Spice | SubstanceTag.Perishable,
                new Color(0.62f, 0.42f, 0.22f, 1.00f), 0.0f, 0.001f, 100f, 45f, 0.06f, true, 20);

            // ─── DISCRETE PIECES (6) ──────────────────────────────────────────
            Reg("samosa", "Crispy Samosa", "Garam Samosa", SubstanceState.DiscretePiece,
                SubstanceTag.FriedSnack | SubstanceTag.ServesHot | SubstanceTag.Perishable,
                new Color(0.85f, 0.55f, 0.25f, 1.00f), 0.0f, 0.12f, 1f, 72f, 0.05f, true, 15);
            Reg("bread_pakoda", "Bread Pakoda", "Bread Pakoda", SubstanceState.DiscretePiece,
                SubstanceTag.FriedSnack | SubstanceTag.ServesHot | SubstanceTag.Perishable,
                new Color(0.90f, 0.68f, 0.22f, 1.00f), 0.0f, 0.16f, 1f, 70f, 0.05f, true, 20);
            Reg("jalebi", "Hot Jalebi", "Garam Jalebi", SubstanceState.DiscretePiece,
                SubstanceTag.Sweetener | SubstanceTag.FriedSnack | SubstanceTag.Topping | SubstanceTag.ServesHot | SubstanceTag.Perishable,
                new Color(0.96f, 0.58f, 0.14f, 1.00f), 0.0f, 0.08f, 1f, 62f, 0.06f, true, 20);
            Reg("parle_g", "Parle-G Biscuit", "Parle-G", SubstanceState.DiscretePiece,
                SubstanceTag.Sweetener | SubstanceTag.Topping,
                new Color(0.84f, 0.62f, 0.30f, 1.00f), 0.0f, 0.05f, 1f, 24f, 0.01f, true, 5);
            Reg("lemon", "Fresh Lemon", "Nimbu", SubstanceState.DiscretePiece,
                SubstanceTag.Spice | SubstanceTag.ServesCold | SubstanceTag.Perishable,
                new Color(0.92f, 0.88f, 0.20f, 1.00f), 0.0f, 0.06f, 1f, 16f, 0.02f, false, 5);
            Reg("soda_bottle", "Chilled Soda Bottle", "Thanda Bottle", SubstanceState.DiscretePiece,
                SubstanceTag.Drinkable | SubstanceTag.ServesCold,
                new Color(0.86f, 0.18f, 0.14f, 1.00f), 0.0f, 0.32f, 1f, 6f, 0.00f, false, 20);
        }

        private static void Reg(string id, string name, string hinglish, SubstanceState state,
            SubstanceTag tags, Color color, float viscosity, float weightKg, float portion,
            float idealTempC, float decayPerMin, bool rainRuin, int priceInr)
        {
            if (SubstanceRegistry.Get(id) != null) return;
            var s = ScriptableObject.CreateInstance<SubstanceData>();
            s.name = $"Sub_{id}";
            s.Id = id;
            s.DisplayName = name;
            s.HinglishName = hinglish;
            s.State = state;
            s.Tags = tags;
            s.VisualColor = color;
            s.Viscosity = viscosity;
            s.WeightPerUnitKg = weightKg;
            s.StandardPortionUnits = portion;
            s.IdealServeTempC = idealTempC;
            s.RoomTempDecayPerMin = decayPerMin;
            s.RuinedByRainIfUncovered = rainRuin;
            s.BasePriceINR = priceInr;
            SubstanceRegistry.Register(s);
        }
    }
}
