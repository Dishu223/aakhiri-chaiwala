using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;
using ChaiThela.UI;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Hands-on Ingredient Dabba:
    /// - Visually shrinks/lowers fill mound live as stock decreases (0 = visibly EMPTY!)
    /// - Powder/dry spices (ChaiPatti, Sugar, Gud, KaliMirch) require Tea Spoon to scoop!
    /// - Whole aromatics (Adrak, Elaichi) give raw pieces to crush in Mortar & Pestle!
    /// - Allows RETURNING ingredients back into their matching dabba from Spoon OR Hand!
    /// </summary>
    public class IngredientDabba : MonoBehaviour, IInteractable
    {
        public IngredientId Ingredient;
        public string DisplayName = "Chai Patti";
        public ChaiPatila TargetPatila;
        public Transform FillMound;
        public int MaxDisplayStock = 20;

        public bool NeedsMortar => Ingredient == IngredientId.Adrak || Ingredient == IngredientId.Elaichi;

        private Vector3 _baseMoundScale;
        private float _baseMoundY;

        private void Awake()
        {
            if (FillMound == null) FillMound = transform.Find("FillMound");
            if (FillMound != null)
            {
                _baseMoundScale = FillMound.localScale;
                _baseMoundY = FillMound.localPosition.y;
            }
        }

        private void Start()
        {
            if (EconomyDomain.Instance != null)
                EconomyDomain.Instance.OnEconomyChanged += RefreshFillVisual;
            RefreshFillVisual();
        }

        private void OnDestroy()
        {
            if (EconomyDomain.Instance != null)
                EconomyDomain.Instance.OnEconomyChanged -= RefreshFillVisual;
        }

        public void RefreshFillVisual()
        {
            if (FillMound == null || EconomyDomain.Instance == null) return;
            int stock = EconomyDomain.Instance.GetStock(Ingredient);
            if (stock <= 0)
            {
                FillMound.gameObject.SetActive(false);
                return;
            }
            FillMound.gameObject.SetActive(true);
            float t = Mathf.Clamp01((float)stock / Mathf.Max(1, MaxDisplayStock));
            FillMound.localPosition = new Vector3(FillMound.localPosition.x, Mathf.Lerp(0.032f, _baseMoundY, t), FillMound.localPosition.z);
            FillMound.localScale = new Vector3(_baseMoundScale.x, _baseMoundScale.y * Mathf.Lerp(0.35f, 1.0f, t), _baseMoundScale.z);
        }

        public string PromptTitle
        {
            get
            {
                int stock = EconomyDomain.Instance != null ? EconomyDomain.Instance.GetStock(Ingredient) : 0;
                return stock > 0 ? $"{DisplayName} ({stock} left)" : $"{DisplayName} (EMPTY)";
            }
        }

        public string PromptAction
        {
            get
            {
                var held = PlayerInteractor.Instance?.ActiveHeld;
                // Returning matching spice back into its dabba!
                if (held != null && held.Kind == ToolKind.Spoon && held.HasLoadedScoop && held.LoadedSpice == Ingredient)
                    return $"[E] Return {DisplayName} to Dabba";
                if (held != null && (held.Kind == ToolKind.RawSpice || held.Kind == ToolKind.CrushedSpice) && held.LoadedSpice == Ingredient)
                    return $"[E] Put {DisplayName} Back in Dabba";

                if (NeedsMortar)
                    return $"[E] Pick Raw {DisplayName} (for Mortar)";
                if (held != null && held.Kind == ToolKind.Spoon)
                    return held.HasLoadedScoop ? $"[E] Swap Scoop to {DisplayName}" : $"[E] Scoop {DisplayName} with Spoon";
                return "Hold Tea Spoon to Scoop!";
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            var held = interactor.ActiveHeld;

            // === RETURN SPICE BACK INTO DABBA (Spoon OR Hand!) ===
            if (held != null && held.Kind == ToolKind.Spoon && held.HasLoadedScoop && held.LoadedSpice == Ingredient)
            {
                held.HasLoadedScoop = false;
                held.RefreshScoopVisual();
                EconomyDomain.Instance?.AddStock(Ingredient, 1);
                ProceduralAudioBank.Instance?.PlayPop();
                GameJuiceFX.Instance?.SpawnFloatingText($"Returned {DisplayName}", GamePalette.UiParchment, null, 18);
                return;
            }
            if (held != null && (held.Kind == ToolKind.RawSpice || held.Kind == ToolKind.CrushedSpice) && held.LoadedSpice == Ingredient)
            {
                interactor.ConsumeActiveHeld();
                EconomyDomain.Instance?.AddStock(Ingredient, 1);
                ProceduralAudioBank.Instance?.PlayPop();
                GameJuiceFX.Instance?.SpawnFloatingText($"Returned {DisplayName}", GamePalette.UiParchment, null, 18);
                return;
            }

            if (EconomyDomain.Instance != null && EconomyDomain.Instance.GetStock(Ingredient) <= 0)
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance.RaiseToast($"Out of {DisplayName}! Restock from Underside [E] or Order [Tab]", GamePalette.UiVermilion);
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
                ProceduralAudioBank.Instance?.PlayPop();
                GameJuiceFX.Instance?.SpawnFloatingText($"Raw {DisplayName}", GamePalette.Marigold, null, 18);
                return;
            }

            if (held != null && held.Kind == ToolKind.Spoon)
            {
                // Refund previous spice if swapping a loaded spoon directly into another dabba!
                if (held.HasLoadedScoop && held.LoadedSpice != Ingredient)
                {
                    EconomyDomain.Instance?.AddStock(held.LoadedSpice, 1);
                }
                else if (held.HasLoadedScoop && held.LoadedSpice == Ingredient)
                {
                    // handled above by return block
                    return;
                }
                if (EconomyDomain.Instance != null && !EconomyDomain.Instance.ConsumeIngredient(Ingredient, 1))
                    return;
                held.LoadedSpice = Ingredient;
                held.HasLoadedScoop = true;
                held.RefreshScoopVisual();
                ProceduralAudioBank.Instance?.PlayClink();
                GameJuiceFX.Instance?.SpawnFloatingText($"Scooped {DisplayName}", GamePalette.UiBrass, null, 18);
            }
            else
            {
                EconomyDomain.Instance?.RaiseToast($"Grab the Tea Spoon first to scoop {DisplayName}!", GamePalette.UiVermilion);
            }
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }
}
