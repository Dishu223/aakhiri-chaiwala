using UnityEngine;
using UnityEngine.UI;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.UI;

namespace ChaiThela.Sprint1
{
    /// <summary>
    /// #76: End-of-day Thermal Hisab Receipt UI.
    /// Screen-Space Overlay receipt card (sortingOrder = 180) displaying itemized paper ledger,
    /// surgery savings progress bar toward ₹1,50,000, and START NEXT DAY button. Zero OnGUI!
    /// </summary>
    public class ThermalHisabUI : MonoBehaviour
    {
        public static ThermalHisabUI Instance { get; private set; }
        public const int SurgeryGoalINR = 150000;

        private Canvas _canvas;
        private GameObject _root;
        private Text _headerText;
        private Text _salesText;
        private Text _tipsText;
        private Text _expensesText;
        private Text _rentText;
        private Text _netText;
        private Text _cashText;
        private Text _goalLabelText;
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

        private void BuildUI()
        {
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 180;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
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

            // Receipt paper card
            var card = UIThemeFactory.CreatePanel("ReceiptCard", _root.transform,
                GamePalette.UiParchment,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(430f, 540f), true, 14);
            UIThemeFactory.AddBrassBorder(card, GamePalette.UiBrass, 2.5f, 14);

            _headerText = UIThemeFactory.CreateFixedText("Header", card, "SHARMA CHAI THELA · DAY 1", 21,
                GamePalette.UiEspresso, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -26f), new Vector2(380f, 32f), TextAnchor.MiddleCenter, FontStyle.Bold);

            UIThemeFactory.CreateFixedText("SubHeader", card, "THERMAL HISAB RECEIPT", 12,
                GamePalette.UiMutedText, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -56f), new Vector2(380f, 20f), TextAnchor.MiddleCenter, FontStyle.Bold);

            UIThemeFactory.CreateDivider("TopDiv", card, GamePalette.UiBrass, new Vector2(0f, 185f), 360f, true);

            _salesText = CreateRow(card, "Sales", 142f, GamePalette.UiEspresso);
            _tipsText = CreateRow(card, "Tips", 108f, GamePalette.UiSage);
            _expensesText = CreateRow(card, "Expenses", 74f, GamePalette.UiVermilion);
            _rentText = CreateRow(card, "Rent", 40f, GamePalette.UiVermilion);

            UIThemeFactory.CreateDivider("MidDiv", card, GamePalette.UiBrass, new Vector2(0f, 10f), 360f, false);

            _netText = CreateRow(card, "Net", -22f, GamePalette.UiEspresso, true);
            _cashText = CreateRow(card, "Cash", -58f, GamePalette.UiBrass, true);

            // Surgery savings progress bar toward ₹1,50,000
            _goalLabelText = UIThemeFactory.CreateFixedText("GoalLabel", card, "SURGERY FUND · ₹0 / ₹1,50,000", 13,
                GamePalette.UiEspressoSoft, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -112f), new Vector2(360f, 24f), TextAnchor.MiddleCenter, FontStyle.Bold);

            var track = UIThemeFactory.CreatePanel("ProgressTrack", card,
                GamePalette.UiParchmentDark,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -142f), new Vector2(350f, 20f), false, 9);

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

            var btn = UIThemeFactory.CreateStyledButton("StartNextDayBtn", card, "START NEXT DAY",
                GamePalette.UiSage, Color.white, new Vector2(0f, -210f), new Vector2(260f, 48f), 16);
            btn.onClick.AddListener(HideAndContinue);
        }

        private Text CreateRow(RectTransform card, string name, float yPos, Color col, bool bold = false)
        {
            return UIThemeFactory.CreateFixedText(name, card, "", bold ? 16 : 15, col,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, yPos), new Vector2(350f, 28f), TextAnchor.MiddleLeft,
                bold ? FontStyle.Bold : FontStyle.Normal);
        }

        public void ShowEndOfDayReceipt(int day, int sales, int tips, int expenses, int rent, int cash)
        {
            if (_root == null) BuildUI();
            int net = sales + tips - expenses - rent;

            _headerText.text = $"SHARMA CHAI THELA · DAY {day}";
            _salesText.text = $"Chai & Snacks Sales          +₹{sales:N0}";
            _tipsText.text = $"Customer Tips                +₹{tips:N0}";
            _expensesText.text = $"Supplies & Expenses          -₹{expenses:N0}";
            _rentText.text = $"Daily Thela Rent             -₹{rent:N0}";
            _netText.text = $"Net Profit Today             {(net >= 0 ? "+" : "-")}₹{Mathf.Abs(net):N0}";
            _cashText.text = $"Cash In Hand                 ₹{cash:N0}";

            int goal = EconomyDomain.Instance != null ? EconomyDomain.Instance.SurgeryGoalINR : SurgeryGoalINR;
            float pct = Mathf.Clamp01((float)cash / Mathf.Max(1, goal));
            _goalLabelText.text = $"SURGERY FUND · ₹{cash:N0} / ₹{goal:N0} ({Mathf.RoundToInt(pct * 100)}%)";
            _progressFill.anchorMax = new Vector2(pct, 1f);

            _root.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ProceduralAudioBank.Instance?.PlayCoin();
        }

        public void HideAndContinue()
        {
            if (_root != null) _root.SetActive(false);
            ProceduralAudioBank.Instance?.PlayClick();
            OnStartNextDayClicked?.Invoke();
        }
    }
}
