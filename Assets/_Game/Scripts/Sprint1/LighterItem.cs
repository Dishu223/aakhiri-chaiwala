using UnityEngine;
using UnityEngine.InputSystem;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Audio;

namespace ChaiThela.Sprint1
{
    public enum LighterStyle
    {
        Matchbox,
        PiezoSpark,
        BrassWindproof,
        LongNozzle
    }

    /// <summary>
    /// #14 Lighter Item: ignites burners with style-specific fizzle chance.
    /// Matchbox: 25%, PiezoSpark: 5%, BrassWindproof: 0%, LongNozzle: 0%.
    /// </summary>
    public class LighterItem : GrabbableItem
    {
        [Header("Lighter Config")]
        public LighterStyle Style = LighterStyle.PiezoSpark;

        public float FizzleChance
        {
            get
            {
                return Style switch
                {
                    LighterStyle.Matchbox => 0.25f,
                    LighterStyle.PiezoSpark => 0.05f,
                    LighterStyle.BrassWindproof => 0f,
                    LighterStyle.LongNozzle => 0f,
                    _ => 0f
                };
            }
        }

        public override string PromptTitle
        {
            get
            {
                int pct = Mathf.RoundToInt(FizzleChance * 100f);
                return pct > 0 ? $"{DisplayName} ({Style} · {pct}% fizzle)" : $"{DisplayName} ({Style} · Reliable)";
            }
        }

        public override string PromptAction => "[E] Grab  ·  [LMB] Spark";

        protected override void Awake()
        {
            base.Awake();
            if (string.IsNullOrEmpty(DisplayName) || DisplayName == "Item")
                DisplayName = Style.ToString();
        }

        private void Update()
        {
            if (!IsHeld) return;
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                if (TrySpark() && PlayerInteractor.Instance?.CurrentTarget is GasKnob knob && !knob.IsGasOn)
                    knob.SetGas(true);
            }
        }

        /// <summary>
        /// Attempts to ignite a flame using the lighter's fizzle probability.
        /// </summary>
        public bool TrySpark()
        {
            bool fizzled = Random.value < FizzleChance;
            if (fizzled)
            {
                ProceduralAudioBank.Instance?.PlayClick();
                EconomyDomain.Instance?.RaiseToast($"*fzz* {Style} fizzled! Strike again.", GamePalette.UiVermilion);
                return false;
            }

            ProceduralAudioBank.Instance?.PlayPop();
            EconomyDomain.Instance?.RaiseToast($"*click-whoosh* {Style} lit!", GamePalette.Marigold);
            return true;
        }
    }
}
