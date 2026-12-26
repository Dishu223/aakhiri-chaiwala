using System;
using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;

namespace ChaiThela.Sprint1
{
    public enum MenuPriceItem
    {
        CuttingChai,
        KulhadChai,
        BunMaska,
        Samosa,
        NimbuPaani,
        Sharbat
    }

    [Serializable]
    public struct SafePriceRange
    {
        public int MinINR;
        public int MaxINR;

        public SafePriceRange(int min, int max)
        {
            MinINR = min;
            MaxINR = max;
        }
    }

    /// <summary>
    /// #75: Dynamic street pricing domain.
    /// Tracks prices for CuttingChai, KulhadChai, BunMaska, Samosa, NimbuPaani, and Sharbat,
    /// computes reputation/cleanliness-scaled safe ranges, and penalizes arrival rate on overpricing!
    /// </summary>
    public class DynamicPricingDomain : MonoBehaviour
    {
        public static DynamicPricingDomain Instance { get; private set; }

        private readonly Dictionary<MenuPriceItem, int> _prices = new Dictionary<MenuPriceItem, int>();
        private readonly Dictionary<MenuPriceItem, SafePriceRange> _baseRanges = new Dictionary<MenuPriceItem, SafePriceRange>();
        private float _lastShockToastTime = -10f;

        public event Action<MenuPriceItem, int> OnPriceChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializeDefaults();
        }

        private void InitializeDefaults()
        {
            _baseRanges[MenuPriceItem.CuttingChai] = new SafePriceRange(10, 20);
            _baseRanges[MenuPriceItem.KulhadChai] = new SafePriceRange(20, 35);
            _baseRanges[MenuPriceItem.BunMaska] = new SafePriceRange(25, 45);
            _baseRanges[MenuPriceItem.Samosa] = new SafePriceRange(15, 30);
            _baseRanges[MenuPriceItem.NimbuPaani] = new SafePriceRange(15, 28);
            _baseRanges[MenuPriceItem.Sharbat] = new SafePriceRange(20, 38);

            _prices[MenuPriceItem.CuttingChai] = 15;
            _prices[MenuPriceItem.KulhadChai] = 25;
            _prices[MenuPriceItem.BunMaska] = 35;
            _prices[MenuPriceItem.Samosa] = 20;
            _prices[MenuPriceItem.NimbuPaani] = 20;
            _prices[MenuPriceItem.Sharbat] = 30;
        }

        public int GetPrice(MenuPriceItem item)
        {
            return _prices.TryGetValue(item, out int price) ? price : 20;
        }

        public void SetPrice(MenuPriceItem item, int priceINR)
        {
            int clamped = Mathf.Max(1, priceINR);
            _prices[item] = clamped;
            OnPriceChanged?.Invoke(item, clamped);

            SafePriceRange safe = GetSafeRange(item);
            if (clamped > safe.MaxINR)
                TriggerPriceShock(item, clamped, safe.MaxINR);
        }

        /// <summary>
        /// Safe price range scales up with stall cleanliness and overall attractiveness/reputation.
        /// </summary>
        public SafePriceRange GetSafeRange(MenuPriceItem item)
        {
            SafePriceRange baseRange = _baseRanges.TryGetValue(item, out var r) ? r : new SafePriceRange(15, 25);
            float repFactor = 0.5f;
            float cleanFactor = 0.9f;
            if (EconomyDomain.Instance != null)
            {
                repFactor = EconomyDomain.Instance.GetAttractivenessNormalized();
                cleanFactor = EconomyDomain.Instance.CleanlinessPercent / 100f;
            }

            float scale = Mathf.Lerp(0.85f, 1.35f, (repFactor * 0.65f + cleanFactor * 0.35f));
            int min = Mathf.Max(5, Mathf.RoundToInt(baseRange.MinINR * Mathf.Lerp(0.95f, 1.1f, repFactor)));
            int max = Mathf.Max(min + 2, Mathf.RoundToInt(baseRange.MaxINR * scale));
            return new SafePriceRange(min, max);
        }

        /// <summary>
        /// Overpricing above safe max drops customer arrivals sharply and triggers a price_shock reaction!
        /// </summary>
        public float GetArrivalMultiplier()
        {
            float worstMultiplier = 1.0f;
            float avgBonus = 0f;
            int count = 0;

            foreach (var kv in _prices)
            {
                count++;
                SafePriceRange safe = GetSafeRange(kv.Key);
                int price = kv.Value;
                if (price > safe.MaxINR)
                {
                    float overRatio = (float)(price - safe.MaxINR) / Mathf.Max(1, safe.MaxINR);
                    float penalty = Mathf.Clamp(1.0f - overRatio * 1.45f, 0.15f, 0.95f);
                    if (penalty < worstMultiplier)
                    {
                        worstMultiplier = penalty;
                        TriggerPriceShock(kv.Key, price, safe.MaxINR);
                    }
                }
                else if (price < safe.MinINR)
                {
                    avgBonus += 0.08f;
                }
            }

            if (worstMultiplier < 1.0f) return worstMultiplier;
            return Mathf.Clamp(1.0f + (avgBonus / Mathf.Max(1, count)), 0.85f, 1.35f);
        }

        public bool IsOverpriced(MenuPriceItem item)
        {
            return GetPrice(item) > GetSafeRange(item).MaxINR;
        }

        private void TriggerPriceShock(MenuPriceItem item, int price, int safeMax)
        {
            if (Time.time - _lastShockToastTime < 5.0f) return;
            _lastShockToastTime = Time.time;

            string shockLine = DialogueDatabase.GetRandom("price_shock", "Itni mehengi chai?! Taj Mahal hai kya?");
            EconomyDomain.Instance?.RaiseToast($"{item} ₹{price} (> ₹{safeMax} safe)! \"{shockLine}\"", GamePalette.UiVermilion);
        }
    }
}
