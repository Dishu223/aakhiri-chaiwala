using UnityEngine;
using UnityEngine.UI;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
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
        private Text _salesValText;
        private Text _tipsValText;
        private Text _expensesValText;
        private Text _rentValText;
        private Text _netValText;
        private Text _cashValText;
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

            _salesValText = CreateRow(card, "Sales", "Chai & Snacks Sales", 142f, GamePalette.UiEspresso);
            _tipsValText = CreateRow(card, "Tips", "Customer Tips", 108f, GamePalette.UiSage);
            _expensesValText = CreateRow(card, "Expenses", "Supplies & Expenses", 74f, GamePalette.UiVermilion);
            _rentValText = CreateRow(card, "Rent", "Daily Thela Rent", 40f, GamePalette.UiVermilion);

            UIThemeFactory.CreateDivider("MidDiv", card, GamePalette.UiBrass, new Vector2(0f, 10f), 360f, false);

            _netValText = CreateRow(card, "Net", "Net Profit Today", -22f, GamePalette.UiEspresso, true);
            _cashValText = CreateRow(card, "Cash", "Cash In Hand", -58f, GamePalette.UiEspresso, true);
            UIThemeFactory.CreateDivider("CashUnderline", card, GamePalette.UiBrass, new Vector2(0f, -76f), 350f, false);

            // Surgery savings progress bar toward ₹1,50,000
            _goalLabelText = UIThemeFactory.CreateFixedText("GoalLabel", card, "SURGERY FUND · ₹0 / ₹1,50,000", 13,
                GamePalette.UiEspressoSoft, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -112f), new Vector2(360f, 24f), TextAnchor.MiddleCenter, FontStyle.Bold);

            var track = UIThemeFactory.CreatePanel("ProgressTrack", card,
                GamePalette.UiParchmentDark,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -142f), new Vector2(350f, 20f), false, 9);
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

            var btn = UIThemeFactory.CreateStyledButton("StartNextDayBtn", card, "START NEXT DAY",
                GamePalette.UiSage, GamePalette.UiParchment, new Vector2(0f, -210f), new Vector2(260f, 48f), 16);
            btn.onClick.AddListener(HideAndContinue);
        }

        private Text CreateRow(RectTransform card, string name, string label, float yPos, Color col, bool bold = false)
        {
            int fontSize = bold ? 16 : 15;
            FontStyle style = bold ? FontStyle.Bold : FontStyle.Normal;

            UIThemeFactory.CreateFixedText($"{name}_Label", card, label, fontSize, col,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(-175f, yPos), new Vector2(220f, 28f), TextAnchor.MiddleLeft, style);

            return UIThemeFactory.CreateFixedText($"{name}_Value", card, "", fontSize, col,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(175f, yPos), new Vector2(130f, 28f), TextAnchor.MiddleRight, style);
        }

        public void ShowEndOfDayReceipt(int day, int sales, int tips, int expenses, int rent, int cash)
        {
            if (_root == null) BuildUI();
            int net = sales + tips - expenses - rent;

            _headerText.text = $"SHARMA CHAI THELA · DAY {day}";
            _salesValText.text = $"+₹{sales:N0}";
            _tipsValText.text = $"+₹{tips:N0}";
            _expensesValText.text = $"-₹{expenses:N0}";
            _rentValText.text = $"-₹{rent:N0}";
            _netValText.text = $"{(net >= 0 ? "+" : "-")}₹{Mathf.Abs(net):N0}";
            _cashValText.text = $"₹{cash:N0}";

            int goal = EconomyDomain.Instance != null ? EconomyDomain.Instance.SurgeryGoalINR : SurgeryGoalINR;
            float pct = Mathf.Clamp01((float)cash / Mathf.Max(1, goal));
            _goalLabelText.text = $"SURGERY FUND · ₹{cash:N0} / ₹{goal:N0} ({Mathf.RoundToInt(pct * 100)}%)";
            _progressFill.anchorMax = new Vector2(pct, 1f);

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

        public void HideAndContinue()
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
            OnStartNextDayClicked?.Invoke();
        }
    }
}
