using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Individual ingredient dabba (container) on the thela.
    /// Scoop with the Spoon OR tap directly when hands are free to take a measured pinch!
    /// </summary>
    public class IngredientDabba : MonoBehaviour, IInteractable
    {
        public IngredientId Ingredient;
        public string DisplayName = "Chai Patti";
        public ChaiPatila TargetPatila;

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
                var held = PlayerInteractor.Instance?.HeldItem;
                if (held != null && held.Kind == ToolKind.Spoon)
                    return held.HasLoadedScoop ? $"[E] Re-scoop {DisplayName}" : $"[E] Scoop {DisplayName}";
                return $"[E] Take Pinch & Add";
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (interactor.HeldItem != null && interactor.HeldItem.Kind == ToolKind.Spoon)
            {
                if (EconomyDomain.Instance != null && EconomyDomain.Instance.GetStock(Ingredient) <= 0)
                {
                    EconomyDomain.Instance.RaiseToast($"Empty! Order {DisplayName} on Phone [Tab]", GamePalette.UiVermilion);
                    return;
                }
                interactor.HeldItem.LoadedSpice = Ingredient;
                interactor.HeldItem.HasLoadedScoop = true;
                ProceduralAudioBank.Instance?.PlayClink();
                EconomyDomain.Instance?.RaiseToast($"Scooped {DisplayName} — click Patila to add!", GamePalette.UiBrass);
                return;
            }

            // Direct pinch convenience so testing feels snappy even if spoon is resting
            if (interactor.HeldItem == null && TargetPatila != null)
            {
                TargetPatila.TryAddIngredient(Ingredient);
                return;
            }

            EconomyDomain.Instance?.RaiseToast("Drop held item [Q] or use Spoon!", GamePalette.UiParchmentDark);
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }
}
