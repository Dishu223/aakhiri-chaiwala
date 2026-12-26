using UnityEngine;
using UnityEngine.InputSystem;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Audio;

namespace ChaiThela.Sprint1
{
    /// <summary>
    /// #13 Gamchha Cloth: wipe counter smears for +5% Cleanliness.
    /// UsesLeft resets when rinsed at a bucket or WaterPurifier.
    /// </summary>
    public class GamchhaCloth : GrabbableItem
    {
        [Header("Gamchha Settings")]
        public int MaxUses = 5;
        public float CleanlinessBoost = 5f;

        public int UsesLeft { get; private set; }
        public bool IsDirty => UsesLeft <= 0;

        public override string PromptTitle =>
            IsDirty ? $"{DisplayName} (Dirty — Rinse!)" : $"{DisplayName} ({UsesLeft}/{MaxUses} wipes)";

        public override string PromptAction =>
            IsDirty ? "[E] Grab  ·  Rinse at Bucket/Purifier" : "[E] Grab  ·  [LMB] Wipe Counter (+5%)";

        protected override void Awake()
        {
            base.Awake();
            if (string.IsNullOrEmpty(DisplayName) || DisplayName == "Item")
                DisplayName = "Gamchha Cloth";
            UsesLeft = MaxUses;
        }

        private void Update()
        {
            if (!IsHeld) return;
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;

            var interactor = PlayerInteractor.Instance;
            if (interactor != null && IsNearRinseSource(interactor))
            {
                Rinse();
                return;
            }
            TryWipe();
        }

        /// <summary>
        /// Wipes counter smears, boosting Cleanliness by +5%.
        /// </summary>
        public bool TryWipe()
        {
            if (IsDirty)
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast("Gamchha is dirty! Rinse at bucket or Water Purifier.", GamePalette.UiVermilion);
                return false;
            }

            UsesLeft--;
            if (EconomyDomain.Instance != null)
            {
                EconomyDomain.Instance.SetCleanliness(EconomyDomain.Instance.CleanlinessPercent + CleanlinessBoost);
            }
            ProceduralAudioBank.Instance?.PlaySweep();
            EconomyDomain.Instance?.RaiseToast($"Counter gleaming! (+{CleanlinessBoost:0}% Cleanliness · {UsesLeft} left)", GamePalette.UiSage);
            return true;
        }

        /// <summary>
        /// Resets UsesLeft to MaxUses after rinsing in bucket or WaterPurifier.
        /// </summary>
        public void Rinse()
        {
            UsesLeft = MaxUses;
            ProceduralAudioBank.Instance?.PlaySpray();
            EconomyDomain.Instance?.RaiseToast("Gamchha rinsed fresh!", GamePalette.UiBrass);
        }

        private bool IsNearRinseSource(PlayerInteractor interactor)
        {
            if (interactor.RayOrigin == null) return false;
            if (Physics.Raycast(interactor.RayOrigin.position, interactor.RayOrigin.forward, out RaycastHit hit, interactor.InteractRange))
            {
                if (hit.collider.GetComponentInParent<WaterPurifier>() != null) return true;
                string n = hit.collider.gameObject.name;
                if (n.Contains("Bucket") || n.Contains("WaterPurifier")) return true;
            }
            return false;
        }
    }
}
