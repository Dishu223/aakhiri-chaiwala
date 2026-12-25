using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Brass-rimmed Serving Tray that can be placed anywhere on the thela or tables,
    /// holds up to 4 cups neatly in snap slots, and can be carried with ALL cups at once!
    /// </summary>
    public class ServingTray : GrabbableItem
    {
        public Transform[] CupSlots;
        public readonly List<CupItem> PlacedCups = new List<CupItem>();

        public override string PromptTitle => PlacedCups.Count > 0 ? $"Serving Tray ({PlacedCups.Count}/4 cups)" : "Serving Tray (Empty)";

        public override string PromptAction
        {
            get
            {
                var held = PlayerInteractor.Instance?.ActiveHeld;
                if (held is CupItem && PlacedCups.Count < 4)
                    return "[E] Set Cup on Tray";
                if (PlacedCups.Count > 0)
                    return "[E] Carry Tray  ·  [RMB] Take Cup";
                return "[E] Pick Up Tray  ·  [Q] Place";
            }
        }

        protected override void Awake()
        {
            base.Awake();
            Kind = ToolKind.Tray;
            EnsureSlots();
        }

        private void EnsureSlots()
        {
            if (CupSlots != null && CupSlots.Length == 4) return;
            CupSlots = new Transform[4];
            Vector3[] offs =
            {
                new(-0.10f, 0.025f, -0.07f),
                new( 0.10f, 0.025f, -0.07f),
                new(-0.10f, 0.025f,  0.07f),
                new( 0.10f, 0.025f,  0.07f)
            };
            for (int i = 0; i < 4; i++)
            {
                var s = new GameObject($"TraySlot_{i}").transform;
                s.SetParent(transform, false);
                s.localPosition = offs[i];
                CupSlots[i] = s;
            }
        }

        public override bool CanInteract(PlayerInteractor interactor)
        {
            if (IsHeld) return false;
            return true; // Always interactable to place cups onto it OR pick up tray!
        }

        public override void OnPrimaryInteract(PlayerInteractor interactor)
        {
            // Holding a filled Patila? Pour chai into an empty cup sitting on this tray!
            var heldPatila = interactor.ActiveHeld != null ? interactor.ActiveHeld.GetComponent<ChaiPatila>() : null;
            if (heldPatila != null && heldPatila.IsBrewComplete && heldPatila.ServingsRemaining > 0)
            {
                for (int i = 0; i < PlacedCups.Count; i++)
                {
                    if (PlacedCups[i] != null && !PlacedCups[i].IsFilled)
                    {
                        heldPatila.PourIntoCup(PlacedCups[i]);
                        return;
                    }
                }
                EconomyDomain.Instance?.RaiseToast("All cups on tray are already filled!", GamePalette.UiParchmentDark);
                return;
            }

            // Holding a cup? Snap ONE single cup right onto the tray (split stack safely so extra cups are NEVER destroyed)!
            if (interactor.ActiveHeld is CupItem cup && PlacedCups.Count < 4)
            {
                EnsureSlots();
                int idx = PlacedCups.Count;
                CupItem singleCup;
                if (!cup.IsFilled && cup.StackCount > 1)
                {
                    singleCup = cup.PopOneFromStack();
                }
                else
                {
                    interactor.DetachActiveForPlacement();
                    singleCup = cup;
                }
                singleCup.PlaceAt(CupSlots[idx].position, CupSlots[idx].rotation, CupSlots[idx], true);
                singleCup.transform.localPosition = Vector3.zero;
                singleCup.transform.localRotation = Quaternion.identity;
                singleCup.SetCollidersEnabled(false); // keep raycasts clean onto tray
                PlacedCups.Add(singleCup);
                ProceduralAudioBank.Instance?.PlayClink();
                EconomyDomain.Instance?.RaiseToast($"Placed cup on tray ({PlacedCups.Count}/4)", GamePalette.UiSage);
                return;
            }

            if (interactor.CanGrabItem(this))
                interactor.Grab(this);
        }

        public override void OnSecondaryInteract(PlayerInteractor interactor)
        {
            // Right-click takes the last cup off the tray!
            if (PlacedCups.Count == 0) return;
            if (interactor.FindFreeHand() == -1)
            {
                EconomyDomain.Instance?.RaiseToast("Both hands full! Place an item [Q] first.", GamePalette.UiVermilion);
                return;
            }
            var cup = PlacedCups[PlacedCups.Count - 1];
            PlacedCups.RemoveAt(PlacedCups.Count - 1);
            cup.transform.SetParent(null, true);
            interactor.Grab(cup);
            ProceduralAudioBank.Instance?.PlayClink();
        }

        public CupItem PopFilledCup()
        {
            for (int i = PlacedCups.Count - 1; i >= 0; i--)
            {
                if (PlacedCups[i] != null && PlacedCups[i].IsFilled)
                {
                    var c = PlacedCups[i];
                    PlacedCups.RemoveAt(i);
                    c.SetCollidersEnabled(true);
                    return c;
                }
            }
            return null;
        }
    }
}
