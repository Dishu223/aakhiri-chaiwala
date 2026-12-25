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

        public override string PromptTitle
        {
            get
            {
                string label = Type == CupType.Kulhad ? "Kulhad" : Type == CupType.CuttingGlass ? "Cutting Glass" : "Paper Cup";
                return IsFilled ? $"{label} ({Quality} Chai)" : $"Empty {label}";
            }
        }

        public override string PromptAction => IsFilled ? "[E] Pick Up Chai" : "[E] Grab Cup";

        protected override void Awake()
        {
            base.Awake();
            Kind = ToolKind.Cup;
            if (LiquidFillVisual != null)
                LiquidFillVisual.SetActive(false);
        }

        public void Fill(Dictionary<IngredientId, int> ingredients, BrewQuality quality)
        {
            IsFilled = true;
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
