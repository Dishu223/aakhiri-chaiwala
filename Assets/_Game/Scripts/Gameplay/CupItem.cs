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

        public override string PromptAction => IsFilled ? "[E] Pick Up Chai (1/hand)" : "[E] Grab / Stack Cup";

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
        }

        public void Fill(Dictionary<IngredientId, int> ingredients, BrewQuality quality)
        {
            IsFilled = true;
            IsStackableEmptyCup = false;
            Quality = quality;
            BrewIngredients.Clear();
            foreach (var kv in ingredients)
                BrewIngredients[kv.Key] = kv.Value;

            if (LiquidFillVisual != null)
            {
                LiquidFillVisual.SetActive(true);
                var r = LiquidFillVisual.GetComponent<Renderer>();
                if (r != null && r.material != null && r.material.HasProperty("_BaseColor"))
                {
                    Color c = quality == BrewQuality.Perfect ? GamePalette.ChaiPerfect
                            : quality == BrewQuality.Bad ? GamePalette.DarkWood
                            : GamePalette.ChaiBrew;
                    r.material.SetColor("_BaseColor", c);
                }
            }
        }
    }
}
