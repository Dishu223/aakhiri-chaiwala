using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;

namespace ChaiThela.Gameplay
{
    public class CupItem : GrabbableItem
    {
        public CupType Type = CupType.Kulhad;
        public bool IsFilled { get; private set; }
        public BrewQuality Quality { get; private set; } = BrewQuality.None;
        public GameObject LiquidFillVisual;

        public readonly Dictionary<IngredientId, int> BrewIngredients = new Dictionary<IngredientId, int>();
        private readonly List<GameObject> _extraStackVisuals = new List<GameObject>();

        public override string PromptTitle
        {
            get
            {
                string label = Type == CupType.Kulhad ? "Kulhad" : Type == CupType.CuttingGlass ? "Cutting Glass" : "Paper Cup";
                if (IsFilled) return $"{label} ({Quality} Chai)";
                return StackCount > 1 ? $"Empty {label} ×{StackCount}" : $"Empty {label}";
            }
        }

        public override string PromptAction
        {
            get
            {
                if (IsFilled) return "[E] Pick Up Chai (1/hand)";
                if (!IsHeld && PlayerInteractor.Instance != null &&
                    PlayerInteractor.Instance.ActiveHeld is CupItem heldCup &&
                    heldCup != this && !heldCup.IsFilled && heldCup.Type == Type)
                {
                    if (StackCount < 6)
                        return heldCup.StackCount > 1
                            ? $"[E] Return 1 Cup to Stack ({StackCount}/6)"
                            : $"[E] Return Cup to Stack ({StackCount}/6)";
                    return "Stack Full (6/6)  ·  [E] Take 1";
                }
                if (!IsHeld && StackCount > 1) return "[E] Take 1  ·  [R] Stack (Hold [R]: Pick #)";
                return "[E] Grab / Stack Cup";
            }
        }

        protected override void Awake()
        {
            base.Awake();
            Kind = ToolKind.Cup;
            IsStackableEmptyCup = !IsFilled;
            if (LiquidFillVisual != null)
                LiquidFillVisual.SetActive(false);
        }

        public void AddToStack(int delta)
        {
            if (IsFilled) return;
            StackCount = Mathf.Clamp(StackCount + delta, 1, 6);
            RebuildStackVisuals();
        }

        public void RemoveFromStack(int delta)
        {
            if (IsFilled || delta <= 0) return;
            StackCount = Mathf.Clamp(StackCount - delta, 1, 6);
            RebuildStackVisuals();
        }

        public CupItem PopOneFromStack()
        {
            if (StackCount <= 1) return this;
            StackCount--;
            RebuildStackVisuals();
            return CupStackDispenser.SpawnSingleCup(Type);
        }

        private void RebuildStackVisuals()
        {
            for (int i = 0; i < _extraStackVisuals.Count; i++)
                if (_extraStackVisuals[i] != null) Destroy(_extraStackVisuals[i]);
            _extraStackVisuals.Clear();

            var srcMesh = GetComponentInChildren<MeshFilter>()?.sharedMesh;
            var srcMat = GetComponentInChildren<MeshRenderer>()?.sharedMaterial;
            if (srcMesh == null || srcMat == null) return;

            for (int i = 1; i < StackCount; i++)
            {
                var g = ProceduralMeshFactory.MakePart($"StackCup_{i}", srcMesh, srcMat, transform,
                    new Vector3(0, i * 0.036f, 0), Vector3.zero, Vector3.one);
                _extraStackVisuals.Add(g);
            }

            // Resize BoxCollider to match FULL visual stack height so aiming anywhere on the stack hits!
            var bc = GetComponent<BoxCollider>();
            if (bc != null)
            {
                float h = 0.10f + (StackCount - 1) * 0.036f;
                bc.size = new Vector3(0.11f, h, 0.11f);
                bc.center = new Vector3(0f, h * 0.5f, 0f);
            }
        }

        public override void OnPrimaryInteract(PlayerInteractor interactor)
        {
            // If held player item is a brewed Patila, pour directly into this cup!
            var heldPatila = interactor.ActiveHeld != null ? interactor.ActiveHeld.GetComponent<ChaiPatila>() : null;
            if (heldPatila != null && !IsFilled && heldPatila.IsBrewComplete && heldPatila.ServingsRemaining > 0)
            {
                heldPatila.PourIntoCup(this);
                return;
            }

            // If holding a matching empty cup, return/stack it back on top of this world cup stack!
            if (!IsHeld && !IsFilled && interactor.ActiveHeld is CupItem heldCup &&
                heldCup != this && !heldCup.IsFilled && heldCup.Type == Type && StackCount < 6)
            {
                AddToStack(1);
                if (heldCup.StackCount <= 1)
                    interactor.ConsumeActiveHeld();
                else
                    heldCup.RemoveFromStack(1);
                Audio.ProceduralAudioBank.Instance?.PlayClink();
                EconomyDomain.Instance?.RaiseToast($"Stacked {Type} cup ({StackCount}/6)", GamePalette.UiSage);
                return;
            }

            // If this is a placed empty stack (> 1 cup), [E] takes just 1 cup!
            if (!IsFilled && StackCount > 1 && !IsHeld)
            {
                if (interactor.FindFreeHand() == -1 && !interactor.CanGrabItem(this))
                {
                    EconomyDomain.Instance?.RaiseToast("Hands full!", Core.GamePalette.UiVermilion);
                    return;
                }
                var one = PopOneFromStack();
                interactor.Grab(one);
                Audio.ProceduralAudioBank.Instance?.PlayClink();
                return;
            }
            base.OnPrimaryInteract(interactor);
        }

        public CupItem PopMultipleFromStack(int count)
        {
            int take = Mathf.Clamp(count, 1, StackCount);
            if (take >= StackCount) return this;
            StackCount -= take;
            RebuildStackVisuals();
            var bundle = CupStackDispenser.SpawnSingleCup(Type);
            if (take > 1) bundle.AddToStack(take - 1);
            return bundle;
        }

        public void Fill(Dictionary<IngredientId, int> ingredients, BrewQuality quality)
        {
            IsFilled = true;
            IsStackableEmptyCup = false;
            Quality = quality;
            BrewIngredients.Clear();
            foreach (var kv in ingredients)
                BrewIngredients[kv.Key] = kv.Value;

            bool isNimbu = ingredients.ContainsKey(IngredientId.Water)
                        && !ingredients.ContainsKey(IngredientId.ChaiPatti)
                        && !ingredients.ContainsKey(IngredientId.Milk);
            if (isNimbu)
                DisplayName = "Chilled Nimbu Paani";

            if (LiquidFillVisual != null)
            {
                LiquidFillVisual.SetActive(true);
                var r = LiquidFillVisual.GetComponent<Renderer>();
                if (r != null && r.material != null && r.material.HasProperty("_BaseColor"))
                {
                    Color c = isNimbu ? Effects.FluidPourStream.NimbuColor
                            : quality == BrewQuality.Perfect ? GamePalette.ChaiPerfect
                            : quality == BrewQuality.Bad ? GamePalette.DarkWood
                            : GamePalette.ChaiBrew;
                    r.material.SetColor("_BaseColor", c);
                }
            }
        }
    }
}
