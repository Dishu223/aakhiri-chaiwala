using UnityEngine;
using UnityEngine.UI;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.UI;
using ChaiThela.World;

namespace ChaiThela.Sprint1
{
    /// <summary>
    /// #76: End-of-day Thermal Hisab Receipt UI.
    /// Screen-Space Overlay receipt card (sortingOrder = 180) displaying itemized daily stats:
    /// Cups Served, Perfect Kadak Cups, Gross Sales, Tips, Restock Spend, Rent, Net Profit,
    /// Reputation Change, Surgery Fund progress bar, and "Start Day N+1 (Sleep to Dawn)" button.
    /// </summary>
    public class ThermalHisabUI : MonoBehaviour
    {
        public static ThermalHisabUI Instance { get; private set; }
        public const int SurgeryGoalINR = 150000;

        private Canvas _canvas;
        private GameObject _root;
        private Text _headerText;
        private Text _cupsValText;
        private Text _kadakValText;
        private Text _salesValText;
        private Text _tipsValText;
        private Text _restockValText;
        private Text _rentValText;
        private Text _netValText;
        private Text _repValText;
        private Text _cashValText;
        private Text _goalLabelText;
        private Text _nextDayBtnText;
        private RectTransform _progressFill;

        public System.Action OnStartNextDayClicked;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildUI();
            if (_root != null) _root.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void BuildUI()
        {
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 180;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1520f, 855f);
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();

            _root = new GameObject("ThermalHisabOverlay", typeof(RectTransform), typeof(Image));
            _root.transform.SetParent(transform, false);
            var rootRt = _root.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            _root.GetComponent<Image>().color = new Color(0.08f, 0.06f, 0.05f, 0.66f);

            // Receipt paper card (expanded cleanly for itemized Phase 3 stats)
            var card = UIThemeFactory.CreatePanel("ReceiptCard", _root.transform,
                GamePalette.UiParchment,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(440f, 640f), true, 14);
            UIThemeFactory.AddBrassBorder(card, GamePalette.UiBrass, 2.5f, 14);

            _headerText = UIThemeFactory.CreateFixedText("Header", card, "SHARMA CHAI THELA · DAY 1", 21,
                GamePalette.UiEspresso, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -26f), new Vector2(390f, 32f), TextAnchor.MiddleCenter, FontStyle.Bold);

            UIThemeFactory.CreateFixedText("SubHeader", card, "THERMAL HISAB RECEIPT", 12,
                GamePalette.UiMutedText, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -56f), new Vector2(390f, 20f), TextAnchor.MiddleCenter, FontStyle.Bold);

            UIThemeFactory.CreateDivider("TopDiv", card, GamePalette.UiBrass, new Vector2(0f, 232f), 370f, true);

            _cupsValText = CreateRow(card, "Cups", "Cups Served", 198f, GamePalette.UiEspresso);
            _kadakValText = CreateRow(card, "Kadak", "Perfect Kadak Cups", 168f, GamePalette.UiSage);
            _salesValText = CreateRow(card, "Sales", "Gross Sales", 132f, GamePalette.UiEspresso);
            _tipsValText = CreateRow(card, "Tips", "Customer Tips", 102f, GamePalette.UiSage);
            _restockValText = CreateRow(card, "Restock", "Restock Spend", 72f, GamePalette.UiVermilion);
            _rentValText = CreateRow(card, "Rent", "Daily Thela Rent", 42f, GamePalette.UiVermilion);

            UIThemeFactory.CreateDivider("MidDiv", card, GamePalette.UiBrass, new Vector2(0f, 12f), 370f, false);

            _netValText = CreateRow(card, "Net", "Net Profit Today", -20f, GamePalette.UiEspresso, true);
            _repValText = CreateRow(card, "Rep", "Reputation Change", -54f, GamePalette.UiEspresso, true);
            _cashValText = CreateRow(card, "Cash", "Cash In Hand", -88f, GamePalette.UiEspresso, true);
            UIThemeFactory.CreateDivider("CashUnderline", card, GamePalette.UiBrass, new Vector2(0f, -108f), 360f, false);

            // Surgery savings progress bar toward ₹1,50,000
            _goalLabelText = UIThemeFactory.CreateFixedText("GoalLabel", card, "SURGERY FUND · ₹0 / ₹1,50,000", 13,
                GamePalette.UiEspressoSoft, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -142f), new Vector2(370f, 24f), TextAnchor.MiddleCenter, FontStyle.Bold);

            var track = UIThemeFactory.CreatePanel("ProgressTrack", card,
                GamePalette.UiParchmentDark,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -172f), new Vector2(360f, 20f), false, 9);
            var trackImg = track.GetComponent<Image>();
            if (trackImg != null) trackImg.raycastTarget = false;

            var fillGo = new GameObject("ProgressFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(track, false);
            _progressFill = fillGo.GetComponent<RectTransform>();
            _progressFill.anchorMin = new Vector2(0f, 0f);
            _progressFill.anchorMax = new Vector2(0f, 1f);
            _progressFill.pivot = new Vector2(0f, 0.5f);
            _progressFill.offsetMin = new Vector2(2f, 2f);
            _progressFill.offsetMax = new Vector2(-2f, -2f);
            var fillImg = fillGo.GetComponent<Image>();
            fillImg.sprite = UIThemeFactory.GetRoundedCardSprite(7);
            fillImg.type = Image.Type.Sliced;
            fillImg.color = GamePalette.UiSage;
            fillImg.raycastTarget = false;

            var btn = UIThemeFactory.CreateStyledButton("StartNextDayBtn", card, "Start Day 2 (Sleep to Dawn)",
                GamePalette.UiSage, GamePalette.UiParchment, new Vector2(0f, -252f), new Vector2(320f, 52f), 15);
            _nextDayBtnText = btn.GetComponentInChildren<Text>();
            btn.onClick.AddListener(HideAndStartNextDay);
        }

        private Text CreateRow(RectTransform card, string name, string label, float yPos, Color col, bool bold = false)
        {
            int fontSize = bold ? 16 : 14;
            FontStyle style = bold ? FontStyle.Bold : FontStyle.Normal;

            UIThemeFactory.CreateFixedText($"{name}_Label", card, label, fontSize, col,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(-180f, yPos), new Vector2(220f, 26f), TextAnchor.MiddleLeft, style);

            return UIThemeFactory.CreateFixedText($"{name}_Value", card, "", fontSize, col,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(180f, yPos), new Vector2(140f, 26f), TextAnchor.MiddleRight, style);
        }

        /// <summary>
        /// Backward-compatible legacy overload.
        /// </summary>
        public void ShowEndOfDayReceipt(int day, int sales, int tips, int expenses, int rent, int cash)
        {
            var econ = EconomyDomain.Instance;
            var report = new DailyHisabReport
            {
                Day = day,
                CupsServed = econ != null ? econ.CupsServedToday : 0,
                PerfectKadakCups = econ != null ? econ.PerfectKadakCupsToday : 0,
                UnstrainedCups = econ != null ? econ.UnstrainedCupsToday : 0,
                AngryWalkouts = econ != null ? econ.AngryWalkoutsToday : 0,
                GrossSalesINR = sales,
                TipsINR = tips,
                RestockSpendINR = expenses,
                RentINR = rent,
                NetProfitINR = sales + tips - expenses - rent,
                ReputationDelta = econ != null ? econ.TodayReputationDelta : 0f,
                ReputationTotal = econ != null ? econ.Reputation : 50f,
                CashInHandINR = cash
            };
            ShowEndOfDayReceipt(report);
        }

        public void ShowEndOfDayReceipt(DailyHisabReport report)
        {
            if (_root == null) BuildUI();

            _headerText.text = $"SHARMA CHAI THELA · DAY {report.Day}";
            _cupsValText.text = $"{report.CupsServed}";
            _kadakValText.text = $"{report.PerfectKadakCups}";
            _salesValText.text = $"+₹{report.GrossSalesINR:N0}";
            _tipsValText.text = $"+₹{report.TipsINR:N0}";
            _restockValText.text = $"-₹{report.RestockSpendINR:N0}";
            _rentValText.text = $"-₹{report.RentINR:N0}";
            _netValText.text = $"{(report.NetProfitINR >= 0 ? "+" : "-")}₹{Mathf.Abs(report.NetProfitINR):N0}";
            _netValText.color = report.NetProfitINR >= 0 ? GamePalette.UiSage : GamePalette.UiVermilion;

            string repSign = report.ReputationDelta >= 0f ? "+" : "";
            _repValText.text = $"{repSign}{report.ReputationDelta:0.0} ({report.ReputationTotal:0})";
            _repValText.color = report.ReputationDelta >= 0f ? GamePalette.UiSage : GamePalette.UiVermilion;

            _cashValText.text = $"₹{report.CashInHandINR:N0}";

            int goal = EconomyDomain.Instance != null ? EconomyDomain.Instance.SurgeryGoalINR : SurgeryGoalINR;
            float pct = Mathf.Clamp01((float)report.CashInHandINR / Mathf.Max(1, goal));
            _goalLabelText.text = $"SURGERY FUND · ₹{report.CashInHandINR:N0} / ₹{goal:N0} ({Mathf.RoundToInt(pct * 100)}%)";
            _progressFill.anchorMax = new Vector2(pct, 1f);

            if (_nextDayBtnText != null)
                _nextDayBtnText.text = $"Start Day {report.Day + 1} (Sleep to Dawn)";

            _root.SetActive(true);
            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.ControlsLocked = true;
                PlayerController.Instance.SetCursorFree(true);
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            ProceduralAudioBank.Instance?.PlayCoin();
        }

        public void HideAndStartNextDay()
        {
            if (_root != null) _root.SetActive(false);
            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.ControlsLocked = false;
                PlayerController.Instance.SetCursorFree(false);
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            ProceduralAudioBank.Instance?.PlayClick();

            AmbientNpcSpawner.Instance?.ClearQueueGracefully();
            TimeCycleController.Instance?.StartNextDay();
            OnStartNextDayClicked?.Invoke();
        }

        public void HideAndContinue() => HideAndStartNextDay();
    }
}
