using System;
using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;

namespace ChaiThela.Domain
{
    /// <summary>
    /// Pure C# domain model for tight real-world Indian street economy (INR),
    /// stock tracking, daily ledger, and attractiveness calculation.
    /// Designed with clean serializable state for easy future co-op multiplayer sync.
    /// </summary>
    public class EconomyDomain : MonoBehaviour
    {
        public static EconomyDomain Instance { get; private set; }

        [Header("Starting Tight Economy (INR)")]
        [SerializeField] private int startingCashINR = 450;
        [SerializeField] private int dailyRentINR = 150;
        [SerializeField] private int surgeryGoalINR = 150000;

        public int CashINR { get; private set; }
        public int TodayRevenueINR { get; private set; }
        public int TodayTipsINR { get; private set; }
        public int TodayExpensesINR { get; private set; }
        public int CupsServedToday { get; private set; }
        public int TotalCupsServed { get; private set; }
        public int DailyRentINR => dailyRentINR;
        public int SurgeryGoalINR => surgeryGoalINR;

        public float CleanlinessPercent { get; private set; } = 92f;
        public float CosmeticAppealScore { get; private set; } = 15f;
        public int SeatingCount { get; private set; } = 2;

        private readonly Dictionary<IngredientId, int> _stock = new Dictionary<IngredientId, int>();
        private readonly Dictionary<CupType, int> _cupStock = new Dictionary<CupType, int>();
        private readonly List<IngredientCatalogEntry> _catalog = new List<IngredientCatalogEntry>();

        public IReadOnlyList<IngredientCatalogEntry> Catalog => _catalog;

        public event Action OnEconomyChanged;
        public event Action<string, Color> OnToast;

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
            CashINR = startingCashINR;
            _catalog.Clear();
            _catalog.Add(new IngredientCatalogEntry(IngredientId.Milk, "Full-Cream Milk (1 L)", "Milk", 66, 6, GamePalette.ChaiMilk));
            _catalog.Add(new IngredientCatalogEntry(IngredientId.ChaiPatti, "Chai Patti (250 g)", "Patti", 140, 20, GamePalette.ChaiPattiDark));
            _catalog.Add(new IngredientCatalogEntry(IngredientId.Sugar, "Sugar (1 kg)", "Sugar", 45, 25, GamePalette.SugarCream));
            _catalog.Add(new IngredientCatalogEntry(IngredientId.Adrak, "Adrak / Ginger", "Adrak", 60, 14, GamePalette.AdrakTan));
            _catalog.Add(new IngredientCatalogEntry(IngredientId.Elaichi, "Green Elaichi", "Elaichi", 160, 12, GamePalette.ElaichiGreen));
            _catalog.Add(new IngredientCatalogEntry(IngredientId.KaliMirch, "Kali Mirch", "Mirch", 70, 16, GamePalette.PepperDark));

            _stock[IngredientId.Water] = 999;
            _stock[IngredientId.Milk] = 10;
            _stock[IngredientId.ChaiPatti] = 18;
            _stock[IngredientId.Sugar] = 20;
            _stock[IngredientId.Adrak] = 10;
            _stock[IngredientId.Elaichi] = 8;
            _stock[IngredientId.KaliMirch] = 10;

            _cupStock[CupType.Paper] = 18;
            _cupStock[CupType.CuttingGlass] = 8;
            _cupStock[CupType.Kulhad] = 8;
        }

        public int GetStock(IngredientId id)
        {
            if (id == IngredientId.Water) return 999;
            return _stock.TryGetValue(id, out int v) ? v : 0;
        }

        public bool ConsumeIngredient(IngredientId id, int amount = 1)
        {
            if (id == IngredientId.Water) return true;
            int have = GetStock(id);
            if (have < amount)
            {
                RaiseToast($"Out of {id}! Order via Phone [Tab]", GamePalette.UiVermilion);
                return false;
            }
            _stock[id] = have - amount;
            OnEconomyChanged?.Invoke();
            return true;
        }

        public void AddStock(IngredientId id, int amount)
        {
            _stock[id] = GetStock(id) + amount;
            OnEconomyChanged?.Invoke();
        }

        public int GetCupStock(CupType type) => _cupStock.TryGetValue(type, out int v) ? v : 0;

        public void AddCups(CupType type, int amount)
        {
            _cupStock[type] = GetCupStock(type) + amount;
            OnEconomyChanged?.Invoke();
        }

        public bool TrySpend(int costINR, string label)
        {
            if (CashINR < costINR)
            {
                RaiseToast($"Need ₹{costINR} for {label} (Have ₹{CashINR})", GamePalette.UiVermilion);
                return false;
            }
            CashINR -= costINR;
            TodayExpensesINR += costINR;
            OnEconomyChanged?.Invoke();
            return true;
        }

        public void RecordSale(int basePriceINR, int tipINR, string label)
        {
            CashINR += basePriceINR + tipINR;
            TodayRevenueINR += basePriceINR;
            TodayTipsINR += tipINR;
            CupsServedToday++;
            TotalCupsServed++;
            OnEconomyChanged?.Invoke();

            string tipText = tipINR > 0 ? $" (+₹{tipINR} tip)" : "";
            Color col = tipINR >= 8 ? GamePalette.UiBrass : GamePalette.UiSage;
            RaiseToast($"+₹{basePriceINR}{tipText} · {label}", col);
        }

        public void SetCleanliness(float percent)
        {
            CleanlinessPercent = Mathf.Clamp(percent, 0f, 100f);
            OnEconomyChanged?.Invoke();
        }

        public void SetCosmeticAppeal(float score)
        {
            CosmeticAppealScore = Mathf.Clamp(score, 0f, 100f);
            OnEconomyChanged?.Invoke();
        }

        public void SetSeatingCount(int count)
        {
            SeatingCount = Mathf.Max(0, count);
            OnEconomyChanged?.Invoke();
        }

        public float GetAttractivenessNormalized()
        {
            float c = CleanlinessPercent / 100f;
            float a = CosmeticAppealScore / 100f;
            float s = Mathf.Clamp01(SeatingCount / 4f);
            return Mathf.Clamp01(0.45f * c + 0.35f * a + 0.20f * s);
        }

        public void EndOfDaySettlement()
        {
            int paid = Mathf.Min(CashINR, dailyRentINR);
            CashINR -= paid;
            TodayExpensesINR += paid;
            RaiseToast($"Day ended · Rent paid ₹{paid} · Served {CupsServedToday} cups", GamePalette.UiBrass);
            TodayRevenueINR = 0;
            TodayTipsINR = 0;
            TodayExpensesINR = 0;
            CupsServedToday = 0;
            OnEconomyChanged?.Invoke();
        }

        public void RaiseToast(string message, Color color)
        {
            OnToast?.Invoke(message, color);
        }

        public IngredientCatalogEntry GetCatalogEntry(IngredientId id)
        {
            for (int i = 0; i < _catalog.Count; i++)
                if (_catalog[i].Id == id) return _catalog[i];
            return null;
        }
    }
}
