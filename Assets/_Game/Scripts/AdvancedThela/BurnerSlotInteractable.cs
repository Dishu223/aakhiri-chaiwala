using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Gameplay;
using ChaiThela.Audio;

namespace ChaiThela.Advanced
{
    /// <summary>
    /// Individual burner knob & grate slot interactable so aiming at any burner
    /// toggles heat, snaps a held Patila, or cycles any cooking utensil ([RMB]).
    /// </summary>
    public class BurnerSlotInteractable : MonoBehaviour, IInteractable
    {
        public MultiBurnerStove Owner;
        public int BurnerIndex;

        public string PromptTitle
        {
            get
            {
                if (Owner == null) return $"Burner {BurnerIndex + 1}";
                var slot = Owner.GetBurner(BurnerIndex);
                string state = (slot != null && slot.IsOn) ? "ON" : "OFF";
                string pot = (slot != null && slot.HasPlacedCookware) ? $" · {slot.PlacedType}" : "";
                return $"Burner {BurnerIndex + 1} ({state}){pot}";
            }
        }

        public string PromptAction
        {
            get
            {
                if (Owner == null) return "[E] Toggle Burner";
                var held = PlayerInteractor.Instance?.ActiveHeld;
                if (held != null && held.Kind == ChaiThela.Domain.ToolKind.Patila)
                    return $"[E] Place Patila on Burner {BurnerIndex + 1}";
                var slot = Owner.GetBurner(BurnerIndex);
                string toggle = (slot != null && slot.IsOn) ? "[E] Turn OFF" : "[E] Ignite Burner";
                return $"{toggle}  ·  [RMB] Swap Cookware";
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => Owner != null;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (Owner == null) return;
            var held = interactor != null ? interactor.ActiveHeld : null;
            if (held != null && held.Kind == ChaiThela.Domain.ToolKind.Patila)
            {
                var anchor = Owner.GetCookwareAnchor(BurnerIndex);
                if (anchor != null)
                {
                    Owner.ClearCookware(BurnerIndex);
                    var placed = interactor.DetachActiveForPlacement();
                    if (placed != null)
                    {
                        placed.PlaceAt(anchor.position, anchor.rotation, anchor, true);
                        var patila = placed.GetComponent<ChaiPatila>();
                        var slot = Owner.GetBurner(BurnerIndex);
                        if (patila != null && slot != null) patila.SetHeat(slot.IsOn);
                        ProceduralAudioBank.Instance?.PlayClink();
                        ChaiThela.Domain.EconomyDomain.Instance?.RaiseToast($"Placed {placed.DisplayName} on Burner {BurnerIndex + 1}", GamePalette.UiSage);
                    }
                    return;
                }
            }
            Owner.ToggleBurner(BurnerIndex);
        }

        public void OnSecondaryInteract(PlayerInteractor interactor)
        {
            Owner?.CycleCookwareOnBurner(BurnerIndex);
        }
    }
}
