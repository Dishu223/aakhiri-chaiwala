using System;
using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Systemic
{
    /// <summary>
    /// Evaluates multi-ingredient mixtures inside any ContainerCompartment (up to 6 ingredients).
    /// Synthesizes authentic hot recipes (Kadak/Adrak/Elaichi/Gud/Gud-Adrak Chai, Black Tea, Pahadi Maggi),
    /// cold / no-heat mixes (Nimbu Paani, Cold Coffee), one-shot over-boil warnings, burnt over-boils (>105°C sustained),
    /// and hilarious comedy Cursed Concoctions!
    /// </summary>
    public static class ThermalRecipeEngine
    {
        public const int MaxMixtureIngredients = 6;
        public const float OverboilTempC = 105f;
        public const float OverboilBurnSeconds = 5.5f;

        /// <summary>
        /// Evaluates a compartment's Mixture + TemperatureC and updates its resolved substance/name/cursed state.
        /// Returns true if a recipe newly synthesized or transitioned state.
        /// </summary>
        public static bool Evaluate(ContainerCompartment comp, float dt = 0f)
        {
            if (comp == null || comp.IsEmpty) return false;
            SubstanceCatalogBootstrap.EnsureCatalogLoaded();

            float temp = comp.Quality.TemperatureC;
            comp.IsBoiling = temp >= 92f && (comp.CurrentSubstance == null || comp.CurrentSubstance.State == SubstanceState.Liquid);

            // 1. Over-boil pre-burn warning (45%) & burn check (>105°C sustained)
            if (dt > 0f && temp >= OverboilTempC && !comp.IsBurnt &&
                comp.CurrentSubstance != null &&
                (comp.CurrentSubstance.Tags.HasFlag(SubstanceTag.Dairy) ||
                 comp.CurrentSubstance.Tags.HasFlag(SubstanceTag.TeaBase) ||
                 comp.CurrentSubstance.State == SubstanceState.BulkFood))
            {
                comp.OverboilSeconds += dt;
                if (!comp.HasWarnedOverboil && comp.OverboilSeconds >= OverboilBurnSeconds * 0.45f)
                {
                    comp.HasWarnedOverboil = true;
                    ProceduralAudioBank.Instance?.PlayClick();
                    EconomyDomain.Instance?.RaiseToast("Careful! Vessel is boiling over — turn off gas or lift off!", GamePalette.Marigold);
                }

                if (comp.OverboilSeconds >= OverboilBurnSeconds)
                {
                    comp.IsBurnt = true;
                    comp.Quality.Freshness01 = 0f;
                    comp.Quality.CraftScore01 = 0.05f;
                    comp.ResolvedRecipeId = "burnt_mix";
                    comp.ResolvedRecipeName = "Boiled-Over Burnt Mix!";
                    comp.BlendedColor = new Color(0.16f, 0.11f, 0.08f, 1f);
                    comp.RefreshVisual();
                    ProceduralAudioBank.Instance?.PlayBad();
                    EconomyDomain.Instance?.RaiseToast("Arre! Vessel boiled over and burnt!", GamePalette.UiVermilion);
                    return true;
                }
            }
            else if (dt > 0f && temp < OverboilTempC - 3f)
            {
                comp.OverboilSeconds = Mathf.Max(0f, comp.OverboilSeconds - dt * 0.5f);
                if (comp.OverboilSeconds <= 0.1f)
                    comp.HasWarnedOverboil = false;
            }

            if (comp.IsBurnt || comp.Mixture == null || comp.Mixture.Count <= 1)
                return false;

            // Gather ingredient IDs
            bool hasWater = Has(comp, "water") || Has(comp, "filtered_water");
            bool hasMilk = Has(comp, "milk");
            bool hasPatti = Has(comp, "chai_patti");
            bool hasSugar = Has(comp, "sugar");
            bool hasGud = Has(comp, "gud");
            bool hasAdrak = Has(comp, "adrak");
            bool hasElaichi = Has(comp, "elaichi");
            bool hasKaliMirch = Has(comp, "kali_mirch");
            bool hasLemon = Has(comp, "lemon");
            bool hasSalt = Has(comp, "salt");
            bool hasCoffee = Has(comp, "coffee");
            bool hasMaggi = Has(comp, "maggi");

            // 2. Check Cursed Concoction triggers (incompatible mixes!)
            bool hasCursedTrigger = HasTag(comp, SubstanceTag.CursedTrigger);
            bool hasDrinkable = HasTag(comp, SubstanceTag.Drinkable) || hasWater || hasMilk || hasPatti;
            bool hasChutney = HasTag(comp, SubstanceTag.Chutney);
            bool hasSnack = HasTag(comp, SubstanceTag.FriedSnack);

            if ((hasCursedTrigger && hasDrinkable) ||
                (hasChutney && hasDrinkable) ||
                (hasMilk && hasLemon) ||
                (hasMaggi && hasMilk) ||
                (hasSnack && hasMilk))
            {
                if (!comp.Quality.IsCursedMix)
                {
                    comp.Quality.IsCursedMix = true;
                    string a = comp.Mixture[0].Substance != null ? comp.Mixture[0].Substance.HinglishName : "Mystery";
                    string b = comp.Mixture[comp.Mixture.Count - 1].Substance != null ? comp.Mixture[comp.Mixture.Count - 1].Substance.HinglishName : "Slop";
                    comp.Quality.CursedRecipeName = $"Radioactive {a}-{b} Kadha!";
                    comp.ResolvedRecipeId = "cursed_mix";
                    comp.ResolvedRecipeName = comp.Quality.CursedRecipeName;
                    comp.BlendedColor = new Color(0.42f, 0.78f, 0.22f, 0.96f);
                    comp.RefreshVisual();
                    ProceduralAudioBank.Instance?.PlayBad();
                    EconomyDomain.Instance?.RaiseToast($"CURSED CONCOCTION: {comp.Quality.CursedRecipeName}", GamePalette.UiVermilion);
                    return true;
                }
                return false;
            }

            // 3. Hot Boiled Chai Synthesis (Water + Chai Patti + Milk + Heat >= 92°C)
            if (hasWater && hasPatti && hasMilk && temp >= 92f)
            {
                string targetId = hasGud ? "gud_chai"
                    : hasAdrak ? "adrak_chai"
                    : hasElaichi ? "elaichi_chai"
                    : "masala_chai";

                var spices = new List<string>(3);
                if (hasAdrak) spices.Add("Adrak");
                if (hasElaichi) spices.Add("Elaichi");
                if (hasKaliMirch) spices.Add("Kali Mirch");

                string pretty;
                if (hasGud)
                {
                    pretty = spices.Count > 0
                        ? $"Gud-{string.Join("-", spices)} Chai"
                        : "Desi Gud Chai";
                }
                else if (spices.Count >= 2)
                {
                    pretty = $"{string.Join("-", spices)} Kadak Chai";
                }
                else if (hasAdrak)
                {
                    pretty = "Adrakwali Chai";
                }
                else if (hasElaichi)
                {
                    pretty = "Elaichiwali Chai";
                }
                else if (hasKaliMirch)
                {
                    pretty = "Kali Mirch Kadak Chai";
                }
                else
                {
                    pretty = "Kadak Masala Chai";
                }

                if (!hasSugar && !hasGud)
                {
                    pretty = spices.Count > 0
                        ? $"{pretty} (Bina Cheeni)"
                        : "Bina Cheeni Kadak Chai";
                }

                return PromoteRecipe(comp, targetId, pretty, 0.92f,
                    $"Brewed fresh {pretty}! Ready to strain & pour!");
            }

            // 4. Black / Sulaimani Tea (Water + Chai Patti + Heat >= 90°C, no milk)
            if (hasWater && hasPatti && !hasMilk && temp >= 90f)
            {
                return PromoteRecipe(comp, "black_tea", "Sulaimani Black Tea", 0.85f,
                    "Brewed aromatic Sulaimani Black Tea!");
            }

            // 5. Pahadi Maggi (Water + Maggi + Heat >= 95°C)
            if (hasWater && hasMaggi && temp >= 95f)
            {
                return PromoteRecipe(comp, "maggi", "Hot Pahadi Maggi", 0.94f,
                    "Steaming Pahadi Maggi is ready to plate!");
            }

            // 6. Cold / No-Heat Nimbu Paani (Water + Lemon + Sugar/Salt, no heat needed)
            if (hasWater && hasLemon && (hasSugar || hasSalt) && temp < 45f)
            {
                string label = hasSalt ? "Masala Shikanji (Nimbu Paani)" : "Fresh Nimbu Paani";
                return PromoteRecipe(comp, "nimbu_paani", label, 0.90f,
                    $"Mixed refreshing {label}!");
            }

            // 7. Cold Coffee (Milk + Coffee + Sugar, chilled <= 14°C)
            if (hasMilk && hasCoffee && hasSugar && temp <= 14f)
            {
                return PromoteRecipe(comp, "cold_coffee", "Chilled Street Cold Coffee", 0.92f,
                    "Blended chilled Cold Coffee!");
            }

            return false;
        }

        private static bool PromoteRecipe(ContainerCompartment comp, string recipeId, string recipeName,
            float craftFloor, string toast)
        {
            if (comp.ResolvedRecipeId == recipeId && comp.ResolvedRecipeName == recipeName)
                return false;

            var sub = SubstanceRegistry.Get(recipeId);
            if (sub != null)
            {
                comp.CurrentSubstance = sub;
                comp.BlendedColor = sub.VisualColor;
            }
            comp.ResolvedRecipeId = recipeId;
            comp.ResolvedRecipeName = recipeName;
            comp.Quality.IsCursedMix = false;
            comp.Quality.CraftScore01 = Mathf.Max(comp.Quality.CraftScore01, craftFloor);
            comp.RefreshVisual();

            ProceduralAudioBank.Instance?.PlayPerfect();
            EconomyDomain.Instance?.RaiseToast(toast, GamePalette.Marigold);
            return true;
        }

        private static bool Has(ContainerCompartment comp, string id)
        {
            for (int i = 0; i < comp.Mixture.Count; i++)
            {
                var s = comp.Mixture[i].Substance;
                if (s != null && string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static bool HasTag(ContainerCompartment comp, SubstanceTag tag)
        {
            for (int i = 0; i < comp.Mixture.Count; i++)
            {
                var s = comp.Mixture[i].Substance;
                if (s != null && s.Tags.HasFlag(tag))
                    return true;
            }
            return false;
        }
    }
}
