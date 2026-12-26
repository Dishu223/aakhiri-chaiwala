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
                if (RawNimbuCount > 0) return $"[E] Blend Nimbu Paani (+{ServingsPerBlend})";
                if (NimbuPaaniServings > 0) return "[E] Serve Chilled Nimbu Paani";
                return "Out of Raw Nimbu!";
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (RawNimbuCount > 0)
            {
                BlendNimbu();
                return;
            }
            if (NimbuPaaniServings > 0)
            {
                ServeOne();
                return;
            }
            ProceduralAudioBank.Instance?.PlayBad();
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
