using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Audio;

namespace ChaiThela.Sprint1
{
    /// <summary>
    /// #12 Ketli Thermos: insulated brass/steel flask holding up to 6 hot cups
    /// of ONE locked recipe (e.g. "Adrak-Gud Ketli (5/6)").
    /// Pour from a brewed ChaiPatila to fill; pour into empty CupItem to serve hot!
    /// </summary>
    public class KetliThermos : GrabbableItem
    {
        public const int MaxServings = 6;

        public string StoredRecipeName { get; private set; } = "";
        public int ServingsRemaining { get; private set; }
        public BrewQuality StoredQuality { get; private set; } = BrewQuality.None;

        private readonly Dictionary<IngredientId, int> _storedIngredients = new Dictionary<IngredientId, int>();

        public bool IsEmpty => ServingsRemaining <= 0;
        public bool IsFull => ServingsRemaining >= MaxServings;

        public override string PromptTitle
        {
            get
            {
                if (IsEmpty) return "Ketli Thermos (0/6)";
                return $"{StoredRecipeName} Ketli ({ServingsRemaining}/{MaxServings})";
            }
        }

        public override string PromptAction
        {
            get
            {
                if (IsEmpty) return "[E] Grab  ·  Fill from Brewed Patila";
                return "[E] Grab  ·  Pour Hot Cup";
            }
        }

        protected override void Awake()
        {
            base.Awake();
            if (string.IsNullOrEmpty(DisplayName) || DisplayName == "Item")
                DisplayName = "Ketli Thermos";
        }

        public override void OnPrimaryInteract(PlayerInteractor interactor)
        {
            var held = interactor.ActiveHeld;
            if (held != null)
            {
                var patila = held.GetComponent<ChaiPatila>();
                if (patila != null && patila.IsBrewComplete && patila.ServingsRemaining > 0)
                {
                    FillFromPatila(patila);
                    return;
                }

                var cup = held.GetComponent<CupItem>();
                if (cup != null && !cup.IsFilled && !IsEmpty)
                {
                    PourIntoCup(cup);
                    return;
                }
            }

            base.OnPrimaryInteract(interactor);
        }

        /// <summary>
        /// Transfers servings from a brewed ChaiPatila, locking to its recipe name.
        /// </summary>
        public int FillFromPatila(ChaiPatila patila)
        {
            if (patila == null || !patila.IsBrewComplete || patila.ServingsRemaining <= 0)
            {
                EconomyDomain.Instance?.RaiseToast("Patila has no ready chai to pour!", GamePalette.UiVermilion);
                return 0;
            }

            string recipe = BuildRecipeLabel(patila.AddedIngredients);
            int added = TryFillRecipe(recipe, patila.AddedIngredients, patila.FinalQuality, patila.ServingsRemaining);
            if (added > 0)
                patila.ConsumeServings(added);
            return added;
        }

        /// <summary>
        /// Fills thermos with a specific locked recipe up to MaxServings (6).
        /// </summary>
        public int TryFillRecipe(string recipeName, Dictionary<IngredientId, int> ingredients, BrewQuality quality, int count)
        {
            if (count <= 0 || IsFull)
            {
                EconomyDomain.Instance?.RaiseToast("Ketli is already full (6/6)!", GamePalette.UiBrass);
                return 0;
            }

            if (!IsEmpty && !string.Equals(StoredRecipeName, recipeName, System.StringComparison.OrdinalIgnoreCase))
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast($"Ketli locked to {StoredRecipeName}! Empty first.", GamePalette.UiVermilion);
                return 0;
            }

            if (IsEmpty)
            {
                StoredRecipeName = recipeName;
                StoredQuality = quality;
                _storedIngredients.Clear();
                if (ingredients != null)
                {
                    foreach (var kv in ingredients)
                        _storedIngredients[kv.Key] = kv.Value;
                }
            }

            int room = MaxServings - ServingsRemaining;
            int added = Mathf.Min(room, count);
            ServingsRemaining += added;
            ProceduralAudioBank.Instance?.PlayPour();
            EconomyDomain.Instance?.RaiseToast($"Filled {StoredRecipeName} Ketli ({ServingsRemaining}/{MaxServings})", GamePalette.UiBrass);
            return added;
        }

        /// <summary>
        /// Pours 1 hot cup of the locked recipe into an empty CupItem.
        /// </summary>
        public bool PourIntoCup(CupItem cup)
        {
            if (IsEmpty || cup == null || cup.IsFilled)
            {
                if (IsEmpty)
                    EconomyDomain.Instance?.RaiseToast("Ketli is empty! Refill from a brewed Patila.", GamePalette.UiVermilion);
                return false;
            }

            cup.Fill(_storedIngredients, StoredQuality);
            ServingsRemaining--;
            ProceduralAudioBank.Instance?.PlayPour();
            EconomyDomain.Instance?.RaiseToast($"Poured hot {StoredRecipeName} ({ServingsRemaining}/{MaxServings} left)", GamePalette.UiSage);

            if (ServingsRemaining <= 0)
            {
                EmptyThermos();
            }
            return true;
        }

        public void EmptyThermos()
        {
            ServingsRemaining = 0;
            StoredRecipeName = "";
            StoredQuality = BrewQuality.None;
            _storedIngredients.Clear();
        }

        public static string BuildRecipeLabel(Dictionary<IngredientId, int> ingredients)
        {
            if (ingredients == null || ingredients.Count == 0) return "Classic";
            var parts = new List<string>();
            if (ingredients.ContainsKey(IngredientId.Adrak)) parts.Add("Adrak");
            if (ingredients.ContainsKey(IngredientId.Elaichi)) parts.Add("Elaichi");
            if (ingredients.ContainsKey(IngredientId.KaliMirch)) parts.Add("Mirch");
            if (ingredients.ContainsKey(IngredientId.Gud)) parts.Add("Gud");
            if (parts.Count == 0) return "Masala";
            return string.Join("-", parts);
        }
    }
}
