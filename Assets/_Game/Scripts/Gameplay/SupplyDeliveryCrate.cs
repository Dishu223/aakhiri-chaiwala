using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.UI;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Phase 4 Interactive Supply Delivery Crate.
    /// Dropped by DeliveryRider (or delayed fallback timer if no rider is in the scene).
    /// Pressing [E] unpacks ALL ordered items directly into Milk Jug, Water Jug, Dabbas,
    /// Cup Stacks, Food Cases, and Tier-1 Stall Upgrades with toast + VFX pulse feedback.
    /// </summary>
    public class SupplyDeliveryCrate : MonoBehaviour, IInteractable
    {
        public readonly List<DeliveryBoxOrder> Orders = new List<DeliveryBoxOrder>();
        public string CrateLabel = "Kirana / Mandi Supply Crate";

        private bool _unpacked;

        public string PromptTitle
        {
            get
            {
                if (Orders.Count == 1)
                {
                    var o = Orders[0];
                    if (o.Kind == DeliveryBoxKind.StallUpgrade)
                        return $"Upgrade Crate ({o.Label})";
                    if (o.Kind == DeliveryBoxKind.FoodCase)
                        return $"Food Case Crate ({o.Label})";
                    if (o.Kind == DeliveryBoxKind.Cup)
                        return $"Supply Crate ({o.Quantity} {o.Cup} Cups)";
                    return $"Supply Crate ({o.Label})";
                }
                return $"{CrateLabel} ({Orders.Count} items)";
            }
        }

        public string PromptAction => "[E] Unpack All to Stall";

        public void SetOrders(IEnumerable<DeliveryBoxOrder> orders, string label = null)
        {
            Orders.Clear();
            if (orders != null)
                Orders.AddRange(orders);
            if (!string.IsNullOrEmpty(label))
                CrateLabel = label;
        }

        public bool CanInteract(PlayerInteractor interactor) => !_unpacked;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            Unpack();
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }

        public void Unpack()
        {
            if (_unpacked) return;
            _unpacked = true;

            var eco = EconomyDomain.Instance;
            int unpackedCount = 0;
            var touchedIngredients = new HashSet<IngredientId>();
            var touchedCups = new HashSet<CupType>();

            for (int i = 0; i < Orders.Count; i++)
            {
                var ord = Orders[i];
                switch (ord.Kind)
                {
                    case DeliveryBoxKind.Ingredient:
                        eco?.AddStock(ord.Ingredient, ord.Quantity);
                        touchedIngredients.Add(ord.Ingredient);
                        unpackedCount++;
                        break;

                    case DeliveryBoxKind.Cup:
                        eco?.AddCups(ord.Cup, ord.Quantity);
                        touchedCups.Add(ord.Cup);
                        unpackedCount++;
                        break;

                    case DeliveryBoxKind.FoodCase:
                        if (ord.FoodCaseKindIndex >= 0)
                        {
                            eco?.UnlockFoodCase(ord.FoodCaseKindIndex);
                            var adv = Object.FindAnyObjectByType<ChaiThela.Advanced.AdvancedThelaController>();
                            if (adv != null)
                                adv.BuyAndPlaceCase((ChaiThela.Advanced.DisplayCaseKind)ord.FoodCaseKindIndex, chargeCash: false);
                        }
                        unpackedCount++;
                        break;

                    case DeliveryBoxKind.StallUpgrade:
                        eco?.UnlockUpgrade(ord.UpgradeId);
                        DeliveryRider.SpawnStallUpgradeOnCart(ord.UpgradeId);
                        unpackedCount++;
                        break;
                }
            }

            PulseMatchingStallVisuals(touchedIngredients, touchedCups);

            ProceduralAudioBank.Instance?.PlayPop();
            ProceduralAudioBank.Instance?.PlayClink();
            GameJuiceFX.Instance?.SpawnFloatingText($"Unpacked {unpackedCount} item{(unpackedCount == 1 ? "" : "s")}!", GamePalette.UiSage, null, 20);
            eco?.RaiseToast($"Unpacked {unpackedCount} supply item{(unpackedCount == 1 ? "" : "s")} into stall stock!", GamePalette.UiSage);

            DeliveryRider.NotifySupplyCrateUnpacked(this, unpackedCount);
            Destroy(gameObject);
        }

        private void PulseMatchingStallVisuals(HashSet<IngredientId> ingredients, HashSet<CupType> cups)
        {
            if (ingredients.Count > 0)
            {
#if UNITY_6000_4_OR_NEWER
                var jugs = Object.FindObjectsByType<LiquidJugVisual>();
                var dabbas = Object.FindObjectsByType<IngredientDabba>();
#else
                var jugs = Object.FindObjectsByType<LiquidJugVisual>(FindObjectsSortMode.None);
                var dabbas = Object.FindObjectsByType<IngredientDabba>(FindObjectsSortMode.None);
#endif
                for (int i = 0; i < jugs.Length; i++)
                {
                    if (jugs[i] != null && ingredients.Contains(jugs[i].Ingredient))
                        jugs[i].RefillPulse();
                }
                for (int i = 0; i < dabbas.Length; i++)
                {
                    if (dabbas[i] != null && ingredients.Contains(dabbas[i].Ingredient))
                        dabbas[i].RefillPulse();
                }
            }

            if (cups.Count > 0)
            {
#if UNITY_6000_4_OR_NEWER
                var dispensers = Object.FindObjectsByType<CupStackDispenser>();
#else
                var dispensers = Object.FindObjectsByType<CupStackDispenser>(FindObjectsSortMode.None);
#endif
                for (int i = 0; i < dispensers.Length; i++)
                {
                    if (dispensers[i] != null && cups.Contains(dispensers[i].Type))
                        dispensers[i].RefillPulse();
                }
            }
        }
    }
}
