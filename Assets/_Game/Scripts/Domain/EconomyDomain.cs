using System;
using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;

namespace ChaiThela.Domain
{
    /// <summary>
    /// Phase 4 Economy Domain — Real Indian street-chai starter economy (INR).
    /// - Starting cash: ₹800 (no debug ₹50,000)
    /// - Starter unlocks: Water, Milk, ChaiPatti, Sugar, Adrak, CuttingGlass, Kulhad
    /// - Locked until purchased: Elaichi, KaliMirch, Gud, ServingTray, ExtraStools, BrassBell
    /// - Exact daily ledger tracking for ThermalHisabUI & Phone Hisab tab
    /// </summary>
    public class EconomyDomain : MonoBehaviour
    {
        public static EconomyDomain Instance { get; private set; }

        public const int MlPerLiquidUnit = 100;

        [Header("Real Street-Chai Economy (INR)")]
        [SerializeField] private int startingCashINR = 800;
        [SerializeField] private int dailyRentINR = 150;
        [SerializeField] private int surgeryGoalINR = 150000;

        public int CashINR { get; private set; }
        public int DailyRentINR => dailyRentINR;
        public int SurgeryGoalINR => surgeryGoalINR;

        // Phase 4 exact daily ledger metrics (read by ThermalHisabUI & Phone Hisab)
        public int DailyRestockSpend { get; private set; }
        public int DailyGrossRevenue { get; private set; }
        public int DailyTips { get; private set; }
        public int DailyCupsServed { get; private set; }
        public int DailyPerfectCups { get; private set; }

        // Backwards-compatible aliases used across Phase 1-3 scripts
        public int TodayRevenueINR => DailyGrossRevenue;
        public int TodayTipsINR => DailyTips;
        public int TodayExpensesINR => DailyRestockSpend;
        public int CupsServedToday => DailyCupsServed;
        public int TotalCupsServed { get; private set; }
        public int TodayRestockSpendINR => DailyRestockSpend;
        public int PerfectKadakCupsToday => DailyPerfectCups;
        public int UnstrainedCupsToday { get; private set; }
        public int AngryWalkoutsToday { get; private set; }
        public float Reputation { get; private set; } = 50f;
        public float TodayReputationDelta { get; private set; }
        private int _lastSettledDay = -1;

        public float CleanlinessPercent { get; private set; } = 92f;
        public float CosmeticAppealScore { get; private set; } = 15f;
        public int SeatingCount { get; private set; } = 2;

        // Testing Toggles (kept compatible with F1 test drawer)
        public bool FreezeCustomerPatience { get; set; }
        public bool FreezeWorldTime { get; set; }

        private readonly Dictionary<IngredientId, int> _stock = new Dictionary<IngredientId, int>();
        private readonly Dictionary<CupType, int> _cupStock = new Dictionary<CupType, int>();
        private readonly Dictionary<IngredientId, int> _reserveStock = new Dictionary<IngredientId, int>();
        private readonly Dictionary<CupType, int> _reserveCupStock = new Dictionary<CupType, int>();

        private readonly HashSet<IngredientId> _unlockedIngredients = new HashSet<IngredientId>();
        private readonly HashSet<CupType> _unlockedCups = new HashSet<CupType>();
        private readonly HashSet<StallUpgradeId> _unlockedUpgrades = new HashSet<StallUpgradeId>();
        private readonly HashSet<int> _unlockedFoodCases = new HashSet<int>();

        private readonly List<IngredientCatalogEntry> _catalog = new List<IngredientCatalogEntry>();
        private readonly List<CupCatalogEntry> _cupCatalog = new List<CupCatalogEntry>();
        private readonly List<StallUpgradeEntry> _upgradeCatalog = new List<StallUpgradeEntry>();

        public IReadOnlyList<IngredientCatalogEntry> Catalog => _catalog;
        public IReadOnlyList<CupCatalogEntry> CupCatalog => _cupCatalog;
        public IReadOnlyList<StallUpgradeEntry> UpgradeCatalog => _upgradeCatalog;

        public event Action OnEconomyChanged;
        public event Action<string, Color> OnToast;
        public event Action<IngredientId> OnIngredientUnlocked;
        public event Action<StallUpgradeId> OnUpgradeUnlocked;
        public event Action<CupType> OnCupUnlocked;
        public event Action<int, int, PaymentMethod, string> OnPaymentReceived;
        public event Action<DailyHisabReport> OnDaySettled;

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
            DailyRestockSpend = 0;
            DailyGrossRevenue = 0;
            DailyTips = 0;
            DailyCupsServed = 0;
            DailyPerfectCups = 0;

            // === KIRANA / MANDI RESTOCK CATALOG (Phase 4 Balanced Costs) ===
            _catalog.Clear();
            _catalog.Add(new IngredientCatalogEntry(IngredientId.Milk, "Milk Can (+1000 ml)", "Milk Can", 65, 10, GamePalette.ChaiMilk, "ml", true));
            _catalog.Add(new IngredientCatalogEntry(IngredientId.Water, "Water Jar (+1000 ml)", "Water Jar", 20, 10, GamePalette.ChaiWater, "ml", true));
            _catalog.Add(new IngredientCatalogEntry(IngredientId.ChaiPatti, "Chai Patti Pack (+15)", "Patti", 80, 15, GamePalette.ChaiPattiDark, "scoops", false));
            _catalog.Add(new IngredientCatalogEntry(IngredientId.Sugar, "Sugar Pack (+20)", "Sugar", 50, 20, GamePalette.SugarCream, "scoops", false));
            _catalog.Add(new IngredientCatalogEntry(IngredientId.Adrak, "Fresh Adrak Bunch (+10)", "Adrak", 60, 10, GamePalette.AdrakTan, "roots", false));
            _catalog.Add(new IngredientCatalogEntry(IngredientId.Elaichi, "Green Elaichi Refill (+12)", "Elaichi", 110, 12, GamePalette.ElaichiGreen, "pods", false));
            _catalog.Add(new IngredientCatalogEntry(IngredientId.KaliMirch, "Kali Mirch Refill (+16)", "Mirch", 95, 16, GamePalette.PepperDark, "scoops", false));
            _catalog.Add(new IngredientCatalogEntry(IngredientId.Gud, "Gud / Jaggery Refill (+18)", "Gud", 75, 18, GamePalette.Saffron, "scoops", false));

            _cupCatalog.Clear();
            _cupCatalog.Add(new CupCatalogEntry(CupType.CuttingGlass, "Cutting Glass Sleeve (+10)", 70, 10));
            _cupCatalog.Add(new CupCatalogEntry(CupType.Kulhad, "Kulhad Stack (+12)", 85, 12));
            _cupCatalog.Add(new CupCatalogEntry(CupType.Paper, "Paper Cup Sleeve (+20)", 40, 20));

            // === TIER-1 STALL PROGRESSION UPGRADES ===
            _upgradeCatalog.Clear();
            _upgradeCatalog.Add(new StallUpgradeEntry(
                StallUpgradeId.ElaichiDabba,
                "Elaichi Dabba",
                "Elaichi",
                "Unlocks Elaichi orders (+₹10/cup) & spawns dabba",
                250, 10, true, IngredientId.Elaichi));
            _upgradeCatalog.Add(new StallUpgradeEntry(
                StallUpgradeId.KaliMirchDabba,
                "Kali Mirch Dabba",
                "Kali Mirch",
                "Unlocks Kali Mirch orders (+₹8/cup) & spawns dabba",
                220, 8, true, IngredientId.KaliMirch));
            _upgradeCatalog.Add(new StallUpgradeEntry(
                StallUpgradeId.GudDabba,
                "Gud (Jaggery) Dabba",
                "Gud",
                "Unlocks Gud Chai orders (+₹10/cup) & spawns dabba",
                200, 10, true, IngredientId.Gud));
            _upgradeCatalog.Add(new StallUpgradeEntry(
                StallUpgradeId.ServingTray,
                "Serving Tray",
                "Tray",
                "Spawns multi-cup Serving Tray on cart",
                350));
            _upgradeCatalog.Add(new StallUpgradeEntry(
                StallUpgradeId.ExtraStools,
                "Extra Customer Stools",
                "2× Stools",
                "Spawns 2 extra SeatSpot stools by cart",
                400));
            _upgradeCatalog.Add(new StallUpgradeEntry(
                StallUpgradeId.BrassBell,
                "Brass Counter Bell",
                "Bell",
                "Spawns BrassBellInteract to attract guests",
                180));

            // === STARTER UNLOCKS (Phase 4 Spec) ===
            _unlockedIngredients.Clear();
            _unlockedIngredients.Add(IngredientId.Water);
            _unlockedIngredients.Add(IngredientId.Milk);
            _unlockedIngredients.Add(IngredientId.ChaiPatti);
            _unlockedIngredients.Add(IngredientId.Sugar);
            _unlockedIngredients.Add(IngredientId.Adrak);
            _unlockedCups.Add(CupType.CuttingGlass);
            _unlockedCups.Add(CupType.Kulhad);

            _unlockedCups.Clear();
            _unlockedCups.Add(CupType.CuttingGlass);
            _unlockedCups.Add(CupType.Kulhad);
            _unlockedCups.Add(CupType.Paper);

            _unlockedUpgrades.Clear();

            // === DAY-1 STARTER STOCK (forces restocking as the player grows!) ===
            _stock.Clear();
            _stock[IngredientId.Water] = 10;      // 1000 ml (10 pours @ 100 ml)
            _stock[IngredientId.Milk] = 10;       // 1000 ml (10 pours @ 100 ml)
            _stock[IngredientId.ChaiPatti] = 15;  // 15 scoops
            _stock[IngredientId.Sugar] = 20;      // 20 scoops
            _stock[IngredientId.Adrak] = 8;       // 8 roots
            _stock[IngredientId.Elaichi] = 0;     // Locked until Elaichi Dabba bought
            _stock[IngredientId.KaliMirch] = 0;   // Locked until Kali Mirch Dabba bought
            _stock[IngredientId.Gud] = 0;         // Locked until Gud Dabba bought

            _cupStock.Clear();
            _cupStock[CupType.CuttingGlass] = 8;
            _cupStock[CupType.Kulhad] = 8;
            _cupStock[CupType.Paper] = 6;

            // Underside Compartment Reserve Inventory (modest Day-1 backup)
            _reserveStock.Clear();
            _reserveStock[IngredientId.Water] = 5;
            _reserveStock[IngredientId.Milk] = 5;
            _reserveStock[IngredientId.ChaiPatti] = 5;
            _reserveStock[IngredientId.Sugar] = 5;
            _reserveStock[IngredientId.Adrak] = 4;
            _reserveStock[IngredientId.Elaichi] = 0;
            _reserveStock[IngredientId.KaliMirch] = 0;
            _reserveStock[IngredientId.Gud] = 0;

            _reserveCupStock.Clear();
            _reserveCupStock[CupType.CuttingGlass] = 4;
            _reserveCupStock[CupType.Kulhad] = 4;
            _reserveCupStock[CupType.Paper] = 6;

            // Starter unlocked food display cases: Samosa (0) & Poha (1)
            _unlockedFoodCases.Clear();
            _unlockedFoodCases.Add(0);
            _unlockedFoodCases.Add(1);
        }

        // === UNLOCK / PROGRESSION APIS ===
        public bool IsIngredientUnlocked(IngredientId id) => _unlockedIngredients.Contains(id);

        public bool IsIngredientUnlocked(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (Enum.TryParse<IngredientId>(id, true, out var ing))
                return _unlockedIngredients.Contains(ing);
            if (Enum.TryParse<CupType>(id, true, out var cup))
                return _unlockedCups.Contains(cup);
            if (Enum.TryParse<StallUpgradeId>(id, true, out var upg))
                return _unlockedUpgrades.Contains(upg);
            return false;
        }

        public bool IsCupUnlocked(CupType type) => _unlockedCups.Contains(type);

        public void UnlockCup(CupType type, int starterStock = 0)
        {
            bool newlyUnlocked = _unlockedCups.Add(type);
            if (starterStock > 0) AddCups(type, starterStock);
            if (newlyUnlocked)
            {
                OnCupUnlocked?.Invoke(type);
                OnEconomyChanged?.Invoke();
            }
        }

        public void UnlockIngredient(IngredientId id, int starterStock = 0)
        {
            if (starterStock > 0) AddStock(id, starterStock);
            if (_unlockedIngredients.Add(id))
            {
                OnIngredientUnlocked?.Invoke(id);
                OnEconomyChanged?.Invoke();
            }
        }

        public void UnlockIngredient(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (Enum.TryParse<IngredientId>(id, true, out var ing))
            {
                UnlockIngredient(ing);
            }
            else if (Enum.TryParse<CupType>(id, true, out var cup))
            {
                if (_unlockedCups.Add(cup))
                    OnEconomyChanged?.Invoke();
            }
            else if (Enum.TryParse<StallUpgradeId>(id, true, out var upg))
            {
                UnlockUpgrade(upg);
            }
        }

        public bool IsUpgradeUnlocked(StallUpgradeId id) => _unlockedUpgrades.Contains(id);

        public void UnlockUpgrade(StallUpgradeId id)
        {
            bool changed = _unlockedUpgrades.Add(id);
            var entry = GetUpgradeEntry(id);
            if (entry != null && entry.UnlocksIngredient)
            {
                bool ingAdded = _unlockedIngredients.Add(entry.UnlockedIngredient);
                if (ingAdded)
                    OnIngredientUnlocked?.Invoke(entry.UnlockedIngredient);

                // Starter pinch inside newly bought dabba so player can immediately brew!
                if (GetStock(entry.UnlockedIngredient) <= 0)
                    _stock[entry.UnlockedIngredient] = 4;
            }

            if (changed)
            {
                if (id == StallUpgradeId.BrassBell)
                    SetCosmeticAppeal(CosmeticAppealScore + 12f);
                else if (id == StallUpgradeId.ServingTray)
                    SetCosmeticAppeal(CosmeticAppealScore + 6f);

                OnUpgradeUnlocked?.Invoke(id);
                OnEconomyChanged?.Invoke();
            }
        }

        public List<StallUpgradeId> GetUnlockedUpgrades()
        {
            return new List<StallUpgradeId>(_unlockedUpgrades);
        }

        public StallUpgradeEntry GetUpgradeEntry(StallUpgradeId id)
        {
            for (int i = 0; i < _upgradeCatalog.Count; i++)
                if (_upgradeCatalog[i].Id == id) return _upgradeCatalog[i];
            return null;
        }

        public CupCatalogEntry GetCupCatalogEntry(CupType type)
        {
            for (int i = 0; i < _cupCatalog.Count; i++)
                if (_cupCatalog[i].Type == type) return _cupCatalog[i];
            return null;
        }

        public bool TryPurchaseUpgrade(StallUpgradeId id)
        {
            if (IsUpgradeUnlocked(id))
            {
                RaiseToast($"{id} already owned!", GamePalette.UiParchmentDark);
                return false;
            }
            var entry = GetUpgradeEntry(id);
            if (entry == null) return false;
            if (!TrySpend(entry.CostINR, entry.DisplayName))
                return false;

            UnlockUpgrade(id);
            RaiseToast($"Unlocked {entry.DisplayName}! Delivered to stall.", GamePalette.UiBrass);
            return true;
        }

        public bool IsFoodCaseUnlocked(int kindIndex) => _unlockedFoodCases.Contains(kindIndex);

        public void UnlockFoodCase(int kindIndex)
        {
            if (_unlockedFoodCases.Add(kindIndex))
                OnEconomyChanged?.Invoke();
        }

        // === STOCK APIS (units + ml helpers) ===
        public int GetStock(IngredientId id)
        {
            return _stock.TryGetValue(id, out int v) ? v : 0;
        }

        public int GetStockMl(IngredientId id)
        {
            return GetStock(id) * MlPerLiquidUnit;
        }

        public bool ConsumeIngredient(IngredientId id, int amount = 1)
        {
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
            _stock[id] = Mathf.Max(0, GetStock(id) + amount);
            OnEconomyChanged?.Invoke();
        }

        public void AddStockMl(IngredientId id, int ml)
        {
            int units = Mathf.RoundToInt((float)ml / MlPerLiquidUnit);
            if (units != 0)
                AddStock(id, units);
        }

        public int GetCupStock(CupType type) => _cupStock.TryGetValue(type, out int v) ? v : 0;

        public void AddCups(CupType type, int amount)
        {
            _cupStock[type] = Mathf.Max(0, GetCupStock(type) + amount);
            OnEconomyChanged?.Invoke();
        }

        // === SEPARATE UNDERSIDE RESERVE INVENTORY ===
        public int GetReserveStock(IngredientId id) => _reserveStock.TryGetValue(id, out int v) ? v : 0;
        public int GetReserveCupStock(CupType t) => _reserveCupStock.TryGetValue(t, out int v) ? v : 0;

        public void AddReserveStock(IngredientId id, int qty)
        {
            _reserveStock[id] = Mathf.Max(0, GetReserveStock(id) + qty);
            OnEconomyChanged?.Invoke();
        }

        public void TransferReserveToDeck(IngredientId id, int qty)
        {
            int take = Mathf.Min(qty, GetReserveStock(id));
            if (take <= 0) { RaiseToast($"No {id} left in underside reserve!", GamePalette.UiVermilion); return; }
            _reserveStock[id] -= take;
            _stock[id] = GetStock(id) + take;
            RaiseToast($"Restocked +{take} {id} to Thela!", GamePalette.UiSage);
            OnEconomyChanged?.Invoke();
        }

        public void TransferReserveCupsToDeck(CupType type, int qty)
        {
            int take = Mathf.Min(qty, GetReserveCupStock(type));
            if (take <= 0) { RaiseToast($"No {type} cups in reserve!", GamePalette.UiVermilion); return; }
            _reserveCupStock[type] -= take;
            _cupStock[type] = GetCupStock(type) + take;
            RaiseToast($"Restocked +{take} {type} cups to Thela!", GamePalette.UiSage);
            OnEconomyChanged?.Invoke();
        }

        public void AddTestCash(int amount)
        {
            CashINR += amount;
            RaiseToast($"Test Cash +₹{amount:N0}", GamePalette.Marigold);
            OnEconomyChanged?.Invoke();
        }

        public bool TrySpend(int costINR, string label)
        {
            if (CashINR < costINR)
            {
                RaiseToast($"Insufficient funds! Need ₹{costINR} for {label} (Have ₹{CashINR})", GamePalette.UiVermilion);
                return false;
            }
            CashINR -= costINR;
            DailyRestockSpend += costINR;
            OnEconomyChanged?.Invoke();
            return true;
        }

        public void RecordRestockSpend(int costINR, string label = null)
        {
            if (costINR <= 0) return;
            DailyRestockSpend += costINR;
            OnEconomyChanged?.Invoke();
        }

        public void AddReputation(float delta, string reason = null)
        {
            if (Mathf.Approximately(delta, 0f)) return;
            Reputation = Mathf.Clamp(Reputation + delta, 0f, 100f);
            TodayReputationDelta += delta;
            OnEconomyChanged?.Invoke();
        }

        public void RecordAngryWalkout(string customerName)
        {
            AngryWalkoutsToday++;
            AddReputation(-3.5f, $"{customerName} left angry");
            RaiseToast($"{customerName} lost patience and walked away! (-3.5 Rep)", GamePalette.UiVermilion);
        }

        public void RecordSale(int basePriceINR, int tipINR, string label, bool isPerfect = false)
        {
            RecordSale(basePriceINR, tipINR, label, PaymentMethod.UPI, isPerfect ? BrewQuality.Perfect : BrewQuality.Good, true, 0f);
        }

        public void RecordSale(
            int basePriceINR,
            int tipINR,
            string label,
            PaymentMethod method,
            BrewQuality quality = BrewQuality.Good,
            bool isStrained = true,
            float reputationDelta = 0f)
        {
            int total = basePriceINR + tipINR;
            CashINR += total;
            DailyGrossRevenue += basePriceINR;
            DailyTips += tipINR;
            DailyCupsServed++;
            TotalCupsServed++;
            if (quality == BrewQuality.Perfect) DailyPerfectCups++;
            if (!isStrained) UnstrainedCupsToday++;
            if (!Mathf.Approximately(reputationDelta, 0f))
            {
                Reputation = Mathf.Clamp(Reputation + reputationDelta, 0f, 100f);
                TodayReputationDelta += reputationDelta;
            }
            OnEconomyChanged?.Invoke();
            OnPaymentReceived?.Invoke(basePriceINR, tipINR, method, label);

            string methodTag = method == PaymentMethod.UPI ? "UPI" : "Cash";
            string tipText = tipINR > 0 ? $" (+₹{tipINR} tip)" : "";
            Color col = tipINR >= 8 ? GamePalette.UiBrass : GamePalette.UiSage;
            RaiseToast($"+₹{basePriceINR}{tipText} [{methodTag}] · {label}", col);

            if (total > 0)
            {
                if (method == PaymentMethod.UPI)
                {
                    var qr = FindAnyObjectByType<ChaiThela.Sprint1.UpiSoundbox>();
                    qr?.NotifyPayment(total);
                }
                else
                {
                    var jar = FindAnyObjectByType<ChaiThela.Sprint1.CashNoteJar>();
                    jar?.NotifyCashPayment(total);
                }
            }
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

        public DailyHisabReport EndOfDaySettlement()
        {
            int day = World.TimeCycleController.Instance != null ? World.TimeCycleController.Instance.CurrentDay : 1;
            if (_lastSettledDay == day)
                return BuildCurrentReport(day, 0);
            _lastSettledDay = day;

            int paidRent = Mathf.Min(CashINR, dailyRentINR);
            CashINR -= paidRent;

            var report = BuildCurrentReport(day, paidRent);

            RaiseToast($"Day {day} closed · Rent paid ₹{paidRent} · Served {report.CupsServed} cups", GamePalette.UiBrass);
            ChaiThela.Sprint1.ThermalHisabUI.Instance?.ShowEndOfDayReceipt(report);
            OnDaySettled?.Invoke(report);

            DailyGrossRevenue = 0;
            DailyTips = 0;
            DailyRestockSpend = 0;
            DailyCupsServed = 0;
            DailyPerfectCups = 0;
            UnstrainedCupsToday = 0;
            AngryWalkoutsToday = 0;
            TodayReputationDelta = 0f;

            OnEconomyChanged?.Invoke();
            return report;
        }

        private DailyHisabReport BuildCurrentReport(int day, int paidRent)
        {
            int net = DailyGrossRevenue + DailyTips - DailyRestockSpend - paidRent;
            return new DailyHisabReport
            {
                Day = day,
                CupsServed = DailyCupsServed,
                PerfectKadakCups = DailyPerfectCups,
                UnstrainedCups = UnstrainedCupsToday,
                AngryWalkouts = AngryWalkoutsToday,
                GrossSalesINR = DailyGrossRevenue,
                TipsINR = DailyTips,
                RestockSpendINR = DailyRestockSpend,
                RentINR = paidRent,
                NetProfitINR = net,
                ReputationDelta = TodayReputationDelta,
                ReputationTotal = Reputation,
                CashInHandINR = CashINR
            };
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
