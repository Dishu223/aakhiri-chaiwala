using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Interactive roadside Dustbin — press [E] while holding waste cups, spoiled chai,
    /// or extra spice to dispose cleanly!
    /// </summary>
    public class DustbinInteract : MonoBehaviour, IInteractable
    {
        public string PromptTitle => "Roadside Dustbin";

        public string PromptAction
        {
            get
            {
                var held = PlayerInteractor.Instance?.ActiveHeld;
                if (held == null) return "Hold Cup / Waste to Toss";
                if (held.Kind == ToolKind.Cup || held.Kind == ToolKind.RawSpice || held.Kind == ToolKind.CrushedSpice)
                    return $"[E] Toss {held.DisplayName} into Bin";
                return "Only cups or loose spices can be tossed";
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            var held = interactor?.ActiveHeld;
            if (held == null)
            {
                EconomyDomain.Instance?.RaiseToast("Hold a used cup or spice to throw away.", GamePalette.UiParchmentDark);
                return;
            }
            if (held.Kind == ToolKind.Cup || held.Kind == ToolKind.RawSpice || held.Kind == ToolKind.CrushedSpice)
            {
                string nm = held.DisplayName;
                interactor.ConsumeActiveHeld();
                ProceduralAudioBank.Instance?.PlayPop();
                EconomyDomain.Instance?.RaiseToast($"Tossed {nm} in dustbin!", GamePalette.UiSage);
            }
            else
            {
                EconomyDomain.Instance?.RaiseToast($"Don't throw away your {held.DisplayName}!", GamePalette.UiVermilion);
            }
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }
}
