using System;
using UnityEngine;
using ChaiThela.Domain;
using ChaiThela.Core;

namespace ChaiThela.Systemic
{
    public enum FrameBayMode
    {
        Empty = 0,
        SingleBigShelf = 1,       // Holds 1 Large item (glass display case, XL dabba, big snack tray)
        MultiTierSmallShelf = 2   // Holds 2 tiers of Small/Tiny items (dabbe, jugs, kulhad stacks, glasses)
    }

    /// <summary>
    /// Modular Cart Frame Bay (Aakhiri Chai signature mechanic!).
    /// Each Frame Bay on a Thela's upper frame accepts EITHER:
    ///   - Single Big Shelf (for glass cases / XL dabbe)
    ///   - Multi-Tier Small Shelf Unit (for multiple dabbe, jugs, and glasses)
    ///   - Empty (lightest weight, unobstructed deck access)
    /// Refuses swapping if any slot in the currently active shelf holds an item so nothing is ever lost!
    /// </summary>
    public class ThelaFrameBay : MonoBehaviour
    {
        [Header("Bay Identity")]
        public string BayId = "bay_left";
        public string BayDisplayName = "Left Frame Bay";
        public FrameBayMode CurrentMode = FrameBayMode.SingleBigShelf;

        [Header("Shelf Variant Roots (AttachableShelf)")]
        public AttachableShelf SingleBigShelfRoot;
        public AttachableShelf MultiTierSmallShelfRoot;

        [Header("Shelf Weights (kg)")]
        public float SingleBigShelfWeightKg = 4.2f;
        public float MultiTierSmallShelfWeightKg = 5.0f;

        public event Action<ThelaFrameBay, FrameBayMode> OnBayModeChanged;

        private void Awake()
        {
            ApplyModeInternal(CurrentMode, notify: false);
        }

        public AttachableShelf ActiveShelf => CurrentMode switch
        {
            FrameBayMode.SingleBigShelf      => SingleBigShelfRoot,
            FrameBayMode.MultiTierSmallShelf => MultiTierSmallShelfRoot,
            _                                => null
        };

        public bool IsOccupied()
        {
            var active = ActiveShelf;
            return active != null && active.HasAnyOccupiedSlots();
        }

        public bool TrySetMode(FrameBayMode newMode, out string reason)
        {
            if (newMode == CurrentMode)
            {
                reason = "Already set to this shelf type.";
                return true;
            }

            if (IsOccupied())
            {
                reason = $"Clear items from {BayDisplayName} before swapping shelves!";
                EconomyDomain.Instance?.RaiseToast(reason, GamePalette.Marigold);
                return false;
            }

            ApplyModeInternal(newMode, notify: true);
            reason = $"{BayDisplayName} -> {GetModeLabel(newMode)}";
            return true;
        }

        /// <summary>Forces a mode (used by Save/Load restore before items are re-snapped).</summary>
        public void ForceSetMode(FrameBayMode newMode)
        {
            ApplyModeInternal(newMode, notify: true);
        }

        public bool CycleMode(out string reason)
        {
            int next = ((int)CurrentMode + 1) % 3;
            return TrySetMode((FrameBayMode)next, out reason);
        }

        private void ApplyModeInternal(FrameBayMode mode, bool notify)
        {
            CurrentMode = mode;

            bool bigOn = mode == FrameBayMode.SingleBigShelf;
            bool multiOn = mode == FrameBayMode.MultiTierSmallShelf;

            if (SingleBigShelfRoot != null)
            {
                SingleBigShelfRoot.gameObject.SetActive(bigOn);
                // Keep inactive shelf weight 0 so ThelaLoadAndWobbleController counts only active shelves!
                SingleBigShelfRoot.ShelfWeightKg = bigOn ? SingleBigShelfWeightKg : 0f;
            }

            if (MultiTierSmallShelfRoot != null)
            {
                MultiTierSmallShelfRoot.gameObject.SetActive(multiOn);
                MultiTierSmallShelfRoot.ShelfWeightKg = multiOn ? MultiTierSmallShelfWeightKg : 0f;
            }

            var wobble = GetComponentInParent<ThelaLoadAndWobbleController>();
            if (wobble != null) wobble.RecalculateLoad();

            if (notify) OnBayModeChanged?.Invoke(this, CurrentMode);
        }

        public SnapShelfSlot FindSlotByLabel(string slotLabel)
        {
            var active = ActiveShelf;
            if (active == null || active.Slots == null) return null;
            for (int i = 0; i < active.Slots.Length; i++)
            {
                if (active.Slots[i] != null && active.Slots[i].SlotLabel == slotLabel)
                    return active.Slots[i];
            }
            return null;
        }

        public static string GetModeLabel(FrameBayMode mode)
        {
            return mode switch
            {
                FrameBayMode.Empty               => "Empty Bay",
                FrameBayMode.SingleBigShelf      => "Single Big Shelf (Cases / XL)",
                FrameBayMode.MultiTierSmallShelf => "Multi-Tier Small Shelf (Dabbe / Jugs)",
                _                                => mode.ToString()
            };
        }
    }
}
