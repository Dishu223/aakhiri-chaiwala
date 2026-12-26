using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Audio;

namespace ChaiThela.Sprint1
{
    /// <summary>
    /// #24 Nimbu Mixer: blends raw nimbu into cheap chilled Nimbu Paani (+4 servings)
    /// vs buying an expensive direct shop bottle.
    /// </summary>
    public class NimbuMixer : MonoBehaviour, IInteractable
    {
        public int RawNimbuCount = 4;
        public int NimbuPaaniServings = 0;
        public int ServingsPerBlend = 4;

        public string PromptTitle => $"Nimbu Mixer (Nimbu: {RawNimbuCount} · Ready: {NimbuPaaniServings})";

        public string PromptAction
        {
            get
            {
                var held = PlayerInteractor.Instance?.ActiveHeld;
                var cup = held != null ? held.GetComponent<CupItem>() : null;
                if (cup != null && !cup.IsFilled && NimbuPaaniServings > 0)
                    return "[E] Fill Cup with Chilled Nimbu Paani";
                if (RawNimbuCount > 0)
                    return $"[E] Blend Nimbu Paani (+{ServingsPerBlend})";
                if (NimbuPaaniServings > 0)
                    return "Hold Empty Cup/Glass to Fill!";
                return "Out of Raw Nimbu!";
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            var held = interactor != null ? interactor.ActiveHeld : null;
            var cup = held != null ? held.GetComponent<CupItem>() : null;

            // Fill held empty cup/glass with chilled Nimbu Paani!
            if (cup != null && !cup.IsFilled)
            {
                if (NimbuPaaniServings <= 0)
                {
                    ProceduralAudioBank.Instance?.PlayBad();
                    EconomyDomain.Instance?.RaiseToast("Blend raw nimbu first!", GamePalette.UiVermilion);
                    return;
                }
                NimbuPaaniServings--;
                var nimbuRecipe = new System.Collections.Generic.Dictionary<IngredientId, int> { { IngredientId.Water, 1 } };
                cup.Fill(nimbuRecipe, BrewQuality.Good);
                ProceduralAudioBank.Instance?.PlayPour();
                Effects.FluidPourStream.PlayPour(transform.position + Vector3.up * 0.22f, cup.transform.position + Vector3.up * 0.08f, Effects.FluidPourStream.NimbuColor, 0.5f);
                EconomyDomain.Instance?.RaiseToast($"Filled Nimbu Paani! ({NimbuPaaniServings} left)", GamePalette.ElaichiGreen);
                return;
            }

            if (RawNimbuCount > 0)
            {
                BlendNimbu();
                return;
            }

            ProceduralAudioBank.Instance?.PlayBad();
            if (NimbuPaaniServings > 0)
                EconomyDomain.Instance?.RaiseToast("Hold an empty cup or glass to fill Nimbu Paani!", GamePalette.UiVermilion);
            else
                EconomyDomain.Instance?.RaiseToast("No raw nimbu left! Restock lemons to blend cheaply.", GamePalette.UiVermilion);
        }

        public void OnSecondaryInteract(PlayerInteractor interactor)
        {
            if (NimbuPaaniServings > 0) ServeOne();
        }

        public void AddRawNimbu(int count)
        {
            if (count <= 0) return;
            RawNimbuCount += count;
            ProceduralAudioBank.Instance?.PlayClink();
            EconomyDomain.Instance?.RaiseToast($"Added +{count} raw nimbu (Total: {RawNimbuCount})", GamePalette.ElaichiGreen);
        }

        /// <summary>
        /// Blends 1 raw nimbu into +4 chilled Nimbu Paani servings (cheaper than bottled).
        /// </summary>
        public bool BlendNimbu()
        {
            if (RawNimbuCount <= 0)
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast("Out of raw nimbu!", GamePalette.UiVermilion);
                return false;
            }

            RawNimbuCount--;
            NimbuPaaniServings += ServingsPerBlend;
            ProceduralAudioBank.Instance?.PlayCrunch();
            ProceduralAudioBank.Instance?.PlayPour();
            EconomyDomain.Instance?.RaiseToast($"Blended +{ServingsPerBlend} chilled Nimbu Paani! (Ready: {NimbuPaaniServings})", GamePalette.ElaichiGreen);
            return true;
        }

        public bool ServeOne()
        {
            if (NimbuPaaniServings <= 0)
            {
                EconomyDomain.Instance?.RaiseToast("Blend more Nimbu Paani first!", GamePalette.UiVermilion);
                return false;
            }

            NimbuPaaniServings--;
            ProceduralAudioBank.Instance?.PlayPour();
            EconomyDomain.Instance?.RaiseToast($"Served chilled Nimbu Paani! ({NimbuPaaniServings} left)", GamePalette.UiSage);
            return true;
        }
    }
}
