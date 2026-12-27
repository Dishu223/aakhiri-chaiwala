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
    /// - Powder/dry spices (ChaiPatti, Sugar) require Tea Spoon to scoop!
    /// - Whole aromatics/blocks (Adrak, Elaichi, KaliMirch, Gud) can be picked whole with empty hand
    ///   to crush in Mortar & Pestle (KaliMirch & Gud can also still be scooped with Spoon!).
    /// - Allows RETURNING ingredients back into their matching dabba from Spoon OR Hand!
    /// </summary>
    public class IngredientDabba : MonoBehaviour, IInteractable
    {
        public IngredientId Ingredient;
        public string DisplayName = "Chai Patti";
        public ChaiPatila TargetPatila;
        public Transform FillMound;
        public int MaxDisplayStock = 20;
        public bool HideWhenLocked;
        public const int WaterCapacityMl = 400;
        public int CurrentWaterMl { get; private set; }
        public bool HoldsWater => CurrentWaterMl > 0;

        public bool NeedsMortar => Ingredient == IngredientId.Adrak || Ingredient == IngredientId.Elaichi;
        public bool CanPickWholeForMortar => MortarPestle.SupportsWholeCrushing(Ingredient);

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
                EconomyDomain.Instance.OnIngredientUnlocked += HandleIngredientUnlocked;
            RefreshFillVisual();
        }

        private void OnDestroy()
        {
            if (EconomyDomain.Instance != null)
                EconomyDomain.Instance.OnEconomyChanged -= RefreshFillVisual;
                EconomyDomain.Instance.OnIngredientUnlocked -= HandleIngredientUnlocked;
        }

        private void HandleIngredientUnlocked(IngredientId id)
        {
            if (id == Ingredient)
                RefillPulse();
        }

        public void RefillPulse()
        {
            RefreshFillVisual();
            Effects.ProceduralAnimDirector.PlaySnapBounce(transform);
        }

        public void RefreshFillVisual()
        {
            if (EconomyDomain.Instance == null) return;
            bool unlocked = EconomyDomain.Instance.IsIngredientUnlocked(Ingredient);
            if (HideWhenLocked)
                gameObject.SetActive(unlocked);
            int stock = unlocked ? EconomyDomain.Instance.GetStock(Ingredient) : 0;

            if (FillMound != null)
            {
                if (stock <= 0)
                    FillMound.gameObject.SetActive(false);
                else
                {
                    FillMound.gameObject.SetActive(true);
                    float t = Mathf.Clamp01((float)stock / Mathf.Max(1, MaxDisplayStock));
                    FillMound.localPosition = new Vector3(FillMound.localPosition.x, Mathf.Lerp(0.025f, 0.082f, t), FillMound.localPosition.z);
                    FillMound.localScale = new Vector3(_baseMoundScale.x, _baseMoundScale.y * Mathf.Lerp(0.35f, 1.0f, t), _baseMoundScale.z);
                }
            }

            var vis = transform.Find(BlenderAssetIntegrator.VisualContainerName);
            if (vis != null)
            {
                if (NeedsMortar)
                {
                    float ratio = stock <= 0 ? 0f : Mathf.Clamp01((float)stock / Mathf.Max(1, MaxDisplayStock));
                    var rs = vis.GetComponentsInChildren<Renderer>(true);
                    if (rs.Length > 1)
                    {
                        int showCount = stock <= 0 ? 0 : Mathf.Max(1, Mathf.CeilToInt(rs.Length * ratio));
                        for (int i = 0; i < rs.Length; i++)
                            rs[i].enabled = i < showCount;
                    }
                    else
                    {
                        vis.gameObject.SetActive(stock > 0);
                        vis.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.0f, ratio);
                    }
                }
                else
                {
                    var rs = vis.GetComponentsInChildren<Renderer>(true);
                    for (int i = 0; i < rs.Length; i++)
                    {
                        string n = rs[i].gameObject.name.ToLowerInvariant();
                        bool isContents = n.Contains("fill") || n.Contains("mound") || n.Contains("powder") || n.Contains("leaf") || n.Contains("cube") || n.Contains("grain") || n.Contains("sugar") || n.Contains("gud") || n.Contains("pepper");
                        if (isContents)
                            rs[i].enabled = stock > 0;
                    }
                }
            }
        }

        public string PromptTitle
        {
            get
            {
                if (HoldsWater) return $"Dabba · Water ({CurrentWaterMl}/{WaterCapacityMl} ml)";
                if (EconomyDomain.Instance != null && !EconomyDomain.Instance.IsIngredientUnlocked(Ingredient))
                    return $"{DisplayName} (LOCKED)";
                int stock = EconomyDomain.Instance != null ? EconomyDomain.Instance.GetStock(Ingredient) : 0;
                return stock > 0 ? $"{DisplayName} ({stock} left)" : $"{DisplayName} (EMPTY)";
            }
        }

        public string PromptAction
        {
            get
            {
                var held = PlayerInteractor.Instance?.ActiveHeld;
                if (held != null && held.Kind == ToolKind.Spoon && held.HasLoadedScoop && held.LoadedSpice == Ingredient)
                    return $"[E] Return {DisplayName} to Dabba";
                if (held != null && (held.Kind == ToolKind.RawSpice || held.Kind == ToolKind.CrushedSpice) && held.LoadedSpice == Ingredient)
                    return $"[E] Put {DisplayName} Back in Dabba";

                if (NeedsMortar)
                    return $"[E] Pick Raw {DisplayName} (for Mortar)";
                if (held != null && held.Kind == ToolKind.Spoon)
                    return held.HasLoadedScoop ? $"[E] Swap Scoop to {DisplayName}" : $"[E] Scoop {DisplayName} with Spoon";
                if (CanPickWholeForMortar && held == null)
                    return $"[E] Pick Whole {DisplayName} (Mortar)  ·  or Hold Spoon";
                return "Hold Tea Spoon to Scoop!";
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnSecondaryInteract(PlayerInteractor interactor)
        {
            if (HoldsWater)
            {
                CurrentWaterMl = 0;
                ProceduralAudioBank.Instance?.PlayPour();
                EconomyDomain.Instance?.RaiseToast("Emptied water from dabba.", GamePalette.UiBrass);
                RefreshFillVisual();
            }
        }

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (EconomyDomain.Instance != null && !EconomyDomain.Instance.IsIngredientUnlocked(Ingredient))
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance.RaiseToast($"{DisplayName} locked! Buy in Phone Shop [Tab] -> Upgrades.", GamePalette.UiVermilion);
                return;
            }
            var held = interactor.ActiveHeld;
            if (held != null && held.Kind == ToolKind.WaterJug && (HoldsWater || (EconomyDomain.Instance != null && EconomyDomain.Instance.GetStock(Ingredient) <= 0)))
            {
                var jug = held.GetComponent<LiquidJugVisual>();
                int targetRemaining = WaterCapacityMl - CurrentWaterMl;
                float pouredMl = Mathf.Min(100, targetRemaining);
                if (jug != null && !jug.TryPour(100f, targetRemaining, out pouredMl))
                    return;

                int add = Mathf.RoundToInt(pouredMl);
                if (add > 0)
                {
                    CurrentWaterMl += add;
                    ProceduralAudioBank.Instance?.PlayPour();
                    Effects.FluidPourStream.PlayPour(held.transform.position + Vector3.up * 0.08f, transform.position + Vector3.up * 0.09f, Effects.FluidPourStream.WaterColor, 0.45f);
                    EconomyDomain.Instance?.RaiseToast($"Filled dabba with water ({CurrentWaterMl}/{WaterCapacityMl} ml) · [RMB] Empty", GamePalette.ChaiWater);
                    RefreshFillVisual();
                }
                else
                {
                    EconomyDomain.Instance?.RaiseToast("Dabba water full (400/400 ml)!", GamePalette.UiBrass);
                }
                return;
            }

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

            if (NeedsMortar || (CanPickWholeForMortar && held == null))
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
                GameJuiceFX.Instance?.SpawnFloatingText($"Whole {DisplayName}", GamePalette.Marigold, null, 18);
                return;
            }

            if (held != null && held.Kind == ToolKind.Spoon)
            {
                if (held.HasLoadedScoop && held.LoadedSpice != Ingredient)
                {
                    EconomyDomain.Instance?.AddStock(held.LoadedSpice, 1);
                }
                else if (held.HasLoadedScoop && held.LoadedSpice == Ingredient)
                {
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
    }
}
