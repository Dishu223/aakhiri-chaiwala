using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Audio;

namespace ChaiThela.Sprint1
{
    /// <summary>
    /// #11 Water Purifier: filtered water tank (0..20).
    /// Refillable with bucket via Refill(int amount); [E] dispenses pure water fill
    /// or rinses a held GamchhaCloth!
    /// </summary>
    public class WaterPurifier : MonoBehaviour, IInteractable
    {
        public const int MaxWaterLevel = 20;

        [Range(0, MaxWaterLevel)]
        public int WaterLevel = 12;

        public string PromptTitle => $"Water Purifier ({WaterLevel}/{MaxWaterLevel})";

        public string PromptAction
        {
            get
            {
                var held = PlayerInteractor.Instance?.ActiveHeld;
                if (held != null && held.GetComponent<GamchhaCloth>() != null)
                    return "[E] Rinse Gamchha Cloth";
                return WaterLevel > 0 ? "[E] Dispense Pure Water" : "Empty — Refill with Bucket";
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            var held = interactor != null ? interactor.ActiveHeld : null;
            if (held == null)
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast("Hold a Water Bucket, Water Jug, or Gamchha to use Purifier!", GamePalette.UiVermilion);
                return;
            }

            var cloth = held.GetComponent<GamchhaCloth>();
            if (cloth != null)
            {
                if (Dispense(1))
                    cloth.Rinse();
                return;
            }

            bool isWaterContainer = held.Kind == ToolKind.WaterJug
                || (held.DisplayName != null && held.DisplayName.IndexOf("bucket", System.StringComparison.OrdinalIgnoreCase) >= 0);
            if (isWaterContainer)
            {
                Refill(10);
                return;
            }

            Dispense(1);
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }

        /// <summary>
        /// Refills filtered water level up to MaxWaterLevel (20).
        /// </summary>
        public void Refill(int amount)
        {
            if (amount <= 0) return;
            WaterLevel = Mathf.Clamp(WaterLevel + amount, 0, MaxWaterLevel);
            ProceduralAudioBank.Instance?.PlayPour();
            EconomyDomain.Instance?.RaiseToast($"Water Purifier refilled ({WaterLevel}/{MaxWaterLevel})", GamePalette.ChaiWater);
        }

        /// <summary>
        /// Dispenses pure filtered water if available.
        /// </summary>
        public bool Dispense(int amount = 1)
        {
            if (WaterLevel < amount)
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast("Water Purifier empty! Refill with a bucket.", GamePalette.UiVermilion);
                return false;
            }

            WaterLevel -= amount;
            ProceduralAudioBank.Instance?.PlayPour();
            EconomyDomain.Instance?.RaiseToast($"Pure water dispensed! ({WaterLevel}/{MaxWaterLevel} left)", GamePalette.UiSage);
            return true;
        }
    }
}
