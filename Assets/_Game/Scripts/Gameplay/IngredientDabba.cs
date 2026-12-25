using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Tactile hands-on Ingredient Dabba:
    /// - Powder/dry spices (ChaiPatti, Sugar, KaliMirch) REQUIRE holding the Spoon to scoop!
    /// - Whole aromatics (Adrak, Elaichi) give a raw piece to crush in the Mortar & Pestle first!
    /// </summary>
    public class IngredientDabba : MonoBehaviour, IInteractable
    {
        public IngredientId Ingredient;
        public string DisplayName = "Chai Patti";
        public ChaiPatila TargetPatila;

        public bool NeedsMortar => Ingredient == IngredientId.Adrak || Ingredient == IngredientId.Elaichi;

        public string PromptTitle
        {
            get
            {
                int stock = EconomyDomain.Instance != null ? EconomyDomain.Instance.GetStock(Ingredient) : 0;
                return $"{DisplayName} ({stock} left)";
            }
        }

        public string PromptAction
        {
            get
            {
                var held = PlayerInteractor.Instance?.ActiveHeld;
                if (NeedsMortar)
                    return $"[E] Pick Raw {DisplayName} (for Mortar)";
                if (held != null && held.Kind == ToolKind.Spoon)
                    return held.HasLoadedScoop ? $"[E] Re-scoop {DisplayName}" : $"[E] Scoop {DisplayName} with Spoon";
                return "Hold Tea Spoon to Scoop!";
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (EconomyDomain.Instance != null && EconomyDomain.Instance.GetStock(Ingredient) <= 0)
            {
                EconomyDomain.Instance.RaiseToast($"Out of {DisplayName}! Order on Phone [Tab] or check Storage [I]", GamePalette.UiVermilion);
                return;
            }

            if (NeedsMortar)
            {
                if (interactor.FindFreeHand() == -1)
                {
                    EconomyDomain.Instance?.RaiseToast("Free a hand [Q] to pick raw spice!", GamePalette.UiVermilion);
                    return;
                }
                if (EconomyDomain.Instance != null && !EconomyDomain.Instance.ConsumeIngredient(Ingredient, 1))
                    return;
                var raw = MortarPestle.SpawnSpiceHandItem(Ingredient, crushed: false);
                interactor.Grab(raw);
                ProceduralAudioBank.Instance?.PlayClick();
                EconomyDomain.Instance?.RaiseToast($"Got raw {DisplayName} · Crush it in Mortar & Pestle!", GamePalette.UiBrass);
                return;
            }

            // Require Spoon for Chai Patti, Sugar, and Kali Mirch!
            var held = interactor.ActiveHeld;
            if (held != null && held.Kind == ToolKind.Spoon)
            {
                held.LoadedSpice = Ingredient;
                held.HasLoadedScoop = true;
                held.RefreshScoopVisual();
                ProceduralAudioBank.Instance?.PlayClink();
                EconomyDomain.Instance?.RaiseToast($"Scooped {DisplayName} — click Patila to add!", GamePalette.UiBrass);
            }
            else
            {
                EconomyDomain.Instance?.RaiseToast($"Grab the Tea Spoon first to scoop {DisplayName}!", GamePalette.UiVermilion);
            }
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }
}
