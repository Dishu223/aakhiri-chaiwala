using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.World;

namespace ChaiThela.UI
{
    /// <summary>
    /// Complete handcrafted "Chai Dusk" UI controller:
    /// - Tactile Ledger HUD (tabular ₹ INR, Day/Clock, Cleanliness & Appeal progress bars)
    /// - Active Customer Order Tickets with LIVE patience bars & status pills
    /// - Dual-tone Brass Ring Reticle + Keycap Interaction Prompt Card
    /// - Smooth Slide-Up "CHAI OS" Smartphone ([Tab] / [P]): Ghadi, KiranaKart w/ live stock, Hisab Ledger
    /// - Live Modular Cosmetics Drawer ([C]) with unmistakable equipped ON/OFF & Paint highlights
    /// - Animated Toast Feed with colored left accent stripe + Two-Column Controls Card ([H])
    /// Zero OnGUI, zero default gray Unity boxes, zero AI-slop neon!
    /// </summary>
    public class PrototypeUIController : MonoBehaviour
    {
        public static PrototypeUIController Instance { get; private set; }

        [Header("HUD")]
        public Text CashText;
        public Text ClockText;
        public Text CleanText;
        public Text AppealText;
        public Image CleanBarFill;
        public Image AppealBarFill;
        public Text HeldItemText;
        public GameObject PromptCard;
        public Text PromptTitleText;
        public Text PromptActionText;
        public RectTransform OrdersContainer;
        public GameObject ControlsOverlay;
        public RectTransform ToastPanel;
        public Text ToastText;
        public Image ToastAccentBar;

        [Header("GTA-Style Phone")]
        public GameObject PhonePanel;
        public GameObject TabGhadi;
        public GameObject TabKirana;
        public GameObject TabHisab;
        public Text PhoneClockText;
        public Text PhoneHisabText;
        public Text PhoneStatusClockText;
        public Image[] PhoneTabButtonBgs;
        public Text[] PhoneTabButtonLabels;
        public Text[] KiranaIngredientStockTexts;
        public Text KiranaKulhadStockText;
        public Text KiranaPaperStockText;

        [Header("Cosmetics Drawer")]
        public GameObject CosmeticsPanel;
        public Text CosmeticsAppealText;
        public Image CosmeticsAppealBarFill;
        public Image[] CosmeticRowBgs;
        public Image[] CosmeticRowBorders;
        public Image[] CosmeticCheckIcons;
        public Text[] CosmeticStatusPills;
        public Image[] CosmeticStatusPillBgs;
        public Text[] CosmeticRowLabels;
        public Image[] PaintSelectionRings;
        public GameObject[] PaintCheckBadges;

        private struct OrderTicketBinding
        {
            public GameObject Root;
            public CustomerAgent Customer;
            public RectTransform PatienceFill;
            public Image PatienceImg;
            public Text StatusText;
            public Image StatusBg;
        }

        private bool _phoneOpen;
        private bool _cosmeticsOpen;
        private bool _controlsOpen;
        private int _activePhoneTab;
        private float _toastTimer;
        private const float ToastDuration = 3.2f;

        private readonly List<GameObject> _orderCards = new List<GameObject>();
        private readonly List<OrderTicketBinding> _orderBindings = new List<OrderTicketBinding>();

        // Smooth animation state
        private RectTransform _phoneRt;
        private CanvasGroup _phoneGroup;
        private Vector2 _phoneBasePos;
        private float _phoneAnim;

        private RectTransform _cosmeticsRt;
        private CanvasGroup _cosmeticsGroup;
        private Vector2 _cosmeticsBasePos;
        private float _cosmeticsAnim;

        private RectTransform _controlsRt;
        private CanvasGroup _controlsGroup;
        private float _controlsAnim;

        private CanvasGroup _toastGroup;
        private Vector2 _toastBasePos;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            CacheAnimRefs();

            if (EconomyDomain.Instance != null)
            {
                EconomyDomain.Instance.OnEconomyChanged += RefreshHud;
                EconomyDomain.Instance.OnToast += ShowToast;
            }
            if (PlayerInteractor.Instance != null)
            {
                PlayerInteractor.Instance.OnPromptChanged += UpdatePrompt;
                PlayerInteractor.Instance.OnHeldChanged += UpdateHeld;
            }
            if (AmbientNpcSpawner.Instance != null)
            {
                AmbientNpcSpawner.Instance.OnOrdersUpdated += RebuildOrders;
            }
            if (ThelaController.Instance != null)
            {
                ThelaController.Instance.OnCosmeticsChanged += RefreshCosmeticsUI;
            }

            if (PhonePanel != null) PhonePanel.SetActive(false);
            if (CosmeticsPanel != null) CosmeticsPanel.SetActive(false);
            if (ControlsOverlay != null) ControlsOverlay.SetActive(false);
            if (PromptCard != null) PromptCard.SetActive(false);
            if (ToastPanel != null) ToastPanel.gameObject.SetActive(false);

            RefreshHud();
            RefreshCosmeticsUI();
            RefreshKiranaStock();
            RebuildOrders();
            ShowToast("Namaste! Check orders & brew Kadak Chai.", GamePalette.UiBrass);
        }

        private void CacheAnimRefs()
        {
            if (PhonePanel != null)
            {
                _phoneRt = PhonePanel.GetComponent<RectTransform>();
                if (_phoneRt != null) _phoneBasePos = _phoneRt.anchoredPosition;
                _phoneGroup = PhonePanel.GetComponent<CanvasGroup>() ?? PhonePanel.AddComponent<CanvasGroup>();
            }
            if (CosmeticsPanel != null)
            {
                _cosmeticsRt = CosmeticsPanel.GetComponent<RectTransform>();
                if (_cosmeticsRt != null) _cosmeticsBasePos = _cosmeticsRt.anchoredPosition;
                _cosmeticsGroup = CosmeticsPanel.GetComponent<CanvasGroup>() ?? CosmeticsPanel.AddComponent<CanvasGroup>();
            }
            if (ControlsOverlay != null)
            {
                _controlsRt = ControlsOverlay.GetComponent<RectTransform>();
                _controlsGroup = ControlsOverlay.GetComponent<CanvasGroup>() ?? ControlsOverlay.AddComponent<CanvasGroup>();
            }
            if (ToastPanel != null)
            {
                _toastBasePos = ToastPanel.anchoredPosition;
                _toastGroup = ToastPanel.GetComponent<CanvasGroup>() ?? ToastPanel.gameObject.AddComponent<CanvasGroup>();
            }
        }

        private void OnDestroy()
        {
            if (EconomyDomain.Instance != null)
            {
                EconomyDomain.Instance.OnEconomyChanged -= RefreshHud;
                EconomyDomain.Instance.OnToast -= ShowToast;
            }
            if (PlayerInteractor.Instance != null)
            {
                PlayerInteractor.Instance.OnPromptChanged -= UpdatePrompt;
                PlayerInteractor.Instance.OnHeldChanged -= UpdateHeld;
            }
            if (AmbientNpcSpawner.Instance != null)
            {
                AmbientNpcSpawner.Instance.OnOrdersUpdated -= RebuildOrders;
            }
            if (ThelaController.Instance != null)
            {
                ThelaController.Instance.OnCosmeticsChanged -= RefreshCosmeticsUI;
            }
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.tabKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)
                    TogglePhone();
                else if (kb.cKey.wasPressedThisFrame)
                    ToggleCosmetics();
                else if (kb.hKey.wasPressedThisFrame)
                    ToggleControls();
                else if (kb.escapeKey.wasPressedThisFrame)
                {
                    if (_phoneOpen) TogglePhone();
                    else if (_cosmeticsOpen) ToggleCosmetics();
                    else if (_controlsOpen) ToggleControls();
                }
            }

            if (TimeCycleController.Instance != null)
            {
                string timeStr = TimeCycleController.Instance.GetFormattedTime();
                string phase = TimeCycleController.Instance.GetPhaseLabel();
                int day = TimeCycleController.Instance.CurrentDay;
                if (ClockText != null)
                    ClockText.text = $"Day {day}  ·  {timeStr}  ·  {phase}";
                if (PhoneStatusClockText != null && _phoneOpen)
                    PhoneStatusClockText.text = timeStr;
                if (PhoneClockText != null && _phoneOpen)
                    PhoneClockText.text = $"{timeStr}\n<size=14>Day {day}  ·  {phase}</size>";
            }

            UpdateOrderPatienceBars();
            UpdatePanelAnimations(Time.unscaledDeltaTime);
            UpdateToastAnimation(Time.unscaledDeltaTime);
        }

        private void UpdateOrderPatienceBars()
        {
            for (int i = 0; i < _orderBindings.Count; i++)
            {
                var b = _orderBindings[i];
                if (b.Customer == null || b.Customer.Order == null) continue;

                float maxSec = Mathf.Max(1f, b.Customer.Order.PatienceSeconds);
                float ratio = Mathf.Clamp01(b.Customer.Order.RemainingSeconds / maxSec);

                if (b.PatienceFill != null)
                    b.PatienceFill.anchorMax = new Vector2(ratio, 1f);

                if (b.PatienceImg != null)
                {
                    if (ratio > 0.55f)
                        b.PatienceImg.color = GamePalette.UiSage;
                    else if (ratio > 0.25f)
                        b.PatienceImg.color = GamePalette.Marigold;
                    else
                    {
                        float pulse = 0.78f + Mathf.Sin(Time.unscaledTime * 10f) * 0.22f;
                        b.PatienceImg.color = Color.Lerp(GamePalette.UiVermilion, GamePalette.Marigold, (1f - pulse) * 0.3f);
                    }
                }

                if (b.StatusText != null)
                {
                    bool waiting = b.Customer.State == CustomerState.WaitingOrder;
                    b.StatusText.text = waiting ? "WAITING" : "COMING";
                    if (b.StatusBg != null)
                        b.StatusBg.color = waiting
                            ? (ratio <= 0.25f ? GamePalette.UiVermilion : GamePalette.UiSage)
                            : GamePalette.UiEspressoSoft;
                }
            }
        }

        private void UpdatePanelAnimations(float dt)
        {
            // Phone slide-up from bottom
            AnimateDrawer(PhonePanel, _phoneRt, _phoneGroup, _phoneOpen, ref _phoneAnim,
                _phoneBasePos, new Vector2(0f, -54f), dt, 6.2f);

            // Cosmetics slide-in from left
            AnimateDrawer(CosmeticsPanel, _cosmeticsRt, _cosmeticsGroup, _cosmeticsOpen, ref _cosmeticsAnim,
                _cosmeticsBasePos, new Vector2(-48f, 0f), dt, 6.5f);

            // Controls crisp scale-fade
            float targetCtrl = _controlsOpen ? 1f : 0f;
            if (!Mathf.Approximately(_controlsAnim, targetCtrl))
            {
                _controlsAnim = Mathf.MoveTowards(_controlsAnim, targetCtrl, dt * 7f);
                float eased = 1f - Mathf.Pow(1f - _controlsAnim, 3f);
                if (_controlsGroup != null) _controlsGroup.alpha = eased;
                if (_controlsRt != null) _controlsRt.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, eased);
                if (!_controlsOpen && _controlsAnim <= 0.001f && ControlsOverlay != null)
                    ControlsOverlay.SetActive(false);
            }
        }

        private static void AnimateDrawer(GameObject go, RectTransform rt, CanvasGroup cg, bool open, ref float t, Vector2 basePos, Vector2 hiddenOffset, float dt, float speed)
        {
            if (go == null) return;
            float target = open ? 1f : 0f;
            if (Mathf.Approximately(t, target)) return;

            t = Mathf.MoveTowards(t, target, dt * speed);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            if (cg != null) cg.alpha = eased;
            if (rt != null) rt.anchoredPosition = Vector2.Lerp(basePos + hiddenOffset, basePos, eased);
            if (!open && t <= 0.001f)
                go.SetActive(false);
        }

        private void UpdateToastAnimation(float dt)
        {
            if (_toastTimer <= 0f || ToastPanel == null) return;
            _toastTimer -= dt;
            float elapsed = ToastDuration - _toastTimer;

            float alpha = 1f;
            float slideY = 0f;
            if (elapsed < 0.16f)
            {
                float k = elapsed / 0.16f;
                float e = 1f - Mathf.Pow(1f - k, 3f);
                alpha = e;
                slideY = Mathf.Lerp(18f, 0f, e);
            }
            else if (_toastTimer < 0.35f)
            {
                float k = Mathf.Clamp01(_toastTimer / 0.35f);
                alpha = k;
                slideY = Mathf.Lerp(12f, 0f, k);
            }

            if (_toastGroup != null) _toastGroup.alpha = alpha;
            ToastPanel.anchoredPosition = _toastBasePos + new Vector2(0f, slideY);

            if (_toastTimer <= 0f)
                ToastPanel.gameObject.SetActive(false);
        }

        public void TogglePhone()
        {
            _phoneOpen = !_phoneOpen;
            if (_phoneOpen)
            {
                _cosmeticsOpen = false;
                if (CosmeticsPanel != null) CosmeticsPanel.SetActive(false);
                _cosmeticsAnim = 0f;
                if (PhonePanel != null) PhonePanel.SetActive(true);
                ShowPhoneTab(_activePhoneTab);
                RefreshKiranaStock();
            }
            RefreshCursor();
        }

        public void ToggleCosmetics()
        {
            _cosmeticsOpen = !_cosmeticsOpen;
            if (_cosmeticsOpen)
            {
                _phoneOpen = false;
                if (PhonePanel != null) PhonePanel.SetActive(false);
                _phoneAnim = 0f;
                if (CosmeticsPanel != null) CosmeticsPanel.SetActive(true);
                RefreshCosmeticsUI();
            }
            RefreshCursor();
        }

        public void ToggleControls()
        {
            _controlsOpen = !_controlsOpen;
            if (_controlsOpen && ControlsOverlay != null)
            {
                ControlsOverlay.SetActive(true);
            }
        }

        public void ShowPhoneTab(int tabIdx)
        {
            _activePhoneTab = Mathf.Clamp(tabIdx, 0, 2);
            if (TabGhadi != null) TabGhadi.SetActive(_activePhoneTab == 0);
            if (TabKirana != null) TabKirana.SetActive(_activePhoneTab == 1);
            if (TabHisab != null) TabHisab.SetActive(_activePhoneTab == 2);

            Color[] activeColors = { GamePalette.UiEspresso, GamePalette.UiVermilion, GamePalette.UiSage };
            for (int i = 0; i < 3; i++)
            {
                bool active = (i == _activePhoneTab);
                if (PhoneTabButtonBgs != null && i < PhoneTabButtonBgs.Length && PhoneTabButtonBgs[i] != null)
                {
                    PhoneTabButtonBgs[i].color = active ? activeColors[i] : GamePalette.UiParchmentDark;
                }
                if (PhoneTabButtonLabels != null && i < PhoneTabButtonLabels.Length && PhoneTabButtonLabels[i] != null)
                {
                    PhoneTabButtonLabels[i].color = active ? GamePalette.UiParchment : GamePalette.UiEspressoSoft;
                }
            }

            RefreshKiranaStock();
            RefreshHisab();
        }

        private void RefreshCursor()
        {
            bool free = _phoneOpen || _cosmeticsOpen;
            if (PlayerController.Instance != null)
                PlayerController.Instance.SetCursorFree(free);
        }

        public void RefreshHud()
        {
            var eco = EconomyDomain.Instance;
            if (eco == null) return;

            if (CashText != null) CashText.text = $"₹ {eco.CashINR:N0}";

            int cleanPct = Mathf.RoundToInt(eco.CleanlinessPercent);
            int appealPct = Mathf.RoundToInt(eco.CosmeticAppealScore);

            if (CleanText != null)
            {
                // If dedicated bar exists, keep compact crisp percentage label; otherwise preserve original format
                CleanText.text = (CleanBarFill != null)
                    ? $"{cleanPct}%"
                    : $"Clean {cleanPct}%  ·  Appeal {appealPct}%";
            }
            if (AppealText != null) AppealText.text = $"{appealPct}%";

            if (CleanBarFill != null)
            {
                CleanBarFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(eco.CleanlinessPercent / 100f), 1f);
                CleanBarFill.color = cleanPct >= 70 ? GamePalette.MintFresh : cleanPct >= 40 ? GamePalette.Marigold : GamePalette.UiVermilion;
            }
            if (AppealBarFill != null)
            {
                AppealBarFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(eco.CosmeticAppealScore / 100f), 1f);
            }
            if (CosmeticsAppealText != null)
                CosmeticsAppealText.text = $"{appealPct}%";
            if (CosmeticsAppealBarFill != null)
                CosmeticsAppealBarFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(eco.CosmeticAppealScore / 100f), 1f);

            RefreshKiranaStock();
            RefreshHisab();
        }

        private void RefreshKiranaStock()
        {
            var eco = EconomyDomain.Instance;
            if (eco == null) return;

            IngredientId[] order =
            {
                IngredientId.Milk, IngredientId.ChaiPatti, IngredientId.Sugar,
                IngredientId.Adrak, IngredientId.Elaichi, IngredientId.KaliMirch
            };

            if (KiranaIngredientStockTexts != null)
            {
                for (int i = 0; i < KiranaIngredientStockTexts.Length && i < order.Length; i++)
                {
                    if (KiranaIngredientStockTexts[i] == null) continue;
                    int qty = eco.GetStock(order[i]);
                    KiranaIngredientStockTexts[i].text = $"×{qty}";
                    KiranaIngredientStockTexts[i].color = qty <= 2 ? GamePalette.UiVermilion : GamePalette.UiMutedText;
                }
            }
            if (KiranaKulhadStockText != null)
                KiranaKulhadStockText.text = $"×{eco.GetCupStock(CupType.Kulhad)}";
            if (KiranaPaperStockText != null)
                KiranaPaperStockText.text = $"×{eco.GetCupStock(CupType.Paper)}";
        }

        public void RefreshCosmeticsUI()
        {
            var tc = ThelaController.Instance;
            if (tc == null) return;

            for (int i = 0; i < 7; i++)
            {
                bool on = tc.IsCosmeticOn((CosmeticToggle)i);

                if (CosmeticRowBgs != null && i < CosmeticRowBgs.Length && CosmeticRowBgs[i] != null)
                {
                    CosmeticRowBgs[i].color = on
                        ? Color.Lerp(GamePalette.UiParchment, GamePalette.Marigold, 0.14f)
                        : new Color(GamePalette.UiEspressoSoft.r, GamePalette.UiEspressoSoft.g, GamePalette.UiEspressoSoft.b, 0.72f);
                }
                if (CosmeticRowBorders != null && i < CosmeticRowBorders.Length && CosmeticRowBorders[i] != null)
                {
                    CosmeticRowBorders[i].color = on
                        ? GamePalette.UiBrass
                        : new Color(GamePalette.UiParchmentDark.r, GamePalette.UiParchmentDark.g, GamePalette.UiParchmentDark.b, 0.28f);
                }
                if (CosmeticRowLabels != null && i < CosmeticRowLabels.Length && CosmeticRowLabels[i] != null)
                {
                    CosmeticRowLabels[i].color = on ? GamePalette.UiEspresso : GamePalette.UiParchmentDark;
                }
                if (CosmeticCheckIcons != null && i < CosmeticCheckIcons.Length && CosmeticCheckIcons[i] != null)
                {
                    CosmeticCheckIcons[i].enabled = on;
                    CosmeticCheckIcons[i].color = GamePalette.UiSage;
                }
                if (CosmeticStatusPills != null && i < CosmeticStatusPills.Length && CosmeticStatusPills[i] != null)
                {
                    CosmeticStatusPills[i].text = on ? "ON" : "OFF";
                    CosmeticStatusPills[i].color = on ? GamePalette.UiParchment : GamePalette.UiParchmentDark;
                }
                if (CosmeticStatusPillBgs != null && i < CosmeticStatusPillBgs.Length && CosmeticStatusPillBgs[i] != null)
                {
                    CosmeticStatusPillBgs[i].color = on ? GamePalette.UiSage : new Color(0.14f, 0.11f, 0.10f, 0.7f);
                }
            }

            int activePaint = (int)tc.CurrentPaint;
            if (PaintSelectionRings != null)
            {
                for (int i = 0; i < PaintSelectionRings.Length; i++)
                {
                    if (PaintSelectionRings[i] == null) continue;
                    bool sel = (i == activePaint);
                    PaintSelectionRings[i].color = sel
                        ? GamePalette.Marigold
                        : new Color(GamePalette.UiParchment.r, GamePalette.UiParchment.g, GamePalette.UiParchment.b, 0.22f);
                }
            }
            if (PaintCheckBadges != null)
            {
                for (int i = 0; i < PaintCheckBadges.Length; i++)
                {
                    if (PaintCheckBadges[i] != null)
                        PaintCheckBadges[i].SetActive(i == activePaint);
                }
            }

            RefreshHud();
        }

        private void RefreshHisab()
        {
            var eco = EconomyDomain.Instance;
            if (eco == null || PhoneHisabText == null) return;
            int day = TimeCycleController.Instance?.CurrentDay ?? 1;
            int net = eco.TodayRevenueINR + eco.TodayTipsINR - eco.TodayExpensesINR;
            string netSign = net >= 0 ? "+" : "";

            PhoneHisabText.text =
                $"<color=#735E52>DAY {day} SUMMARY</color>\n\n" +
                $"Sales Revenue      <b>₹ {eco.TodayRevenueINR:N0}</b>\n" +
                $"Tips Earned        <b>₹ {eco.TodayTipsINR:N0}</b>\n" +
                $"Stock & Rent       <b><color=#D0492E>-₹ {eco.TodayExpensesINR:N0}</color></b>\n" +
                $"Daily Rent Due     <b>₹ {eco.DailyRentINR:N0}</b>\n" +
                $"──────────────────────\n" +
                $"Today's Net        <b>{netSign}₹ {net:N0}</b>\n" +
                $"Cups Served        <b>{eco.CupsServedToday}</b>  <color=#735E52>({eco.TotalCupsServed} all-time)</color>\n\n" +
                $"<color=#735E52>IN CASH BOX</color>\n" +
                $"<size=20><b>₹ {eco.CashINR:N0}</b></size>";
        }

        private void UpdatePrompt(string title, string action)
        {
            if (PromptCard == null) return;
            bool show = !string.IsNullOrEmpty(title);
            PromptCard.SetActive(show);
            if (show)
            {
                if (PromptTitleText != null) PromptTitleText.text = title;
                if (PromptActionText != null) PromptActionText.text = action;
            }
        }

        private void UpdateHeld(GrabbableItem item)
        {
            if (HeldItemText == null) return;
            HeldItemText.text = item == null ? "Hands Free" : item.PromptTitle;
        }

        private void ShowToast(string message, Color accent)
        {
            if (ToastPanel == null || ToastText == null) return;
            ToastText.text = message;
            var img = ToastPanel.GetComponent<Image>();
            if (img != null)
                img.color = new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.95f);

            Color stripeCol = (accent == GamePalette.UiEspresso) ? GamePalette.UiBrass : accent;
            if (ToastAccentBar != null) ToastAccentBar.color = stripeCol;

            ToastText.color = (accent == GamePalette.UiEspresso)
                ? GamePalette.UiParchment
                : Color.Lerp(GamePalette.UiParchment, stripeCol, 0.35f);

            ToastPanel.gameObject.SetActive(true);
            _toastTimer = ToastDuration;
        }

        public void RebuildOrders()
        {
            if (OrdersContainer == null) return;
            for (int i = 0; i < _orderCards.Count; i++)
                if (_orderCards[i] != null) Destroy(_orderCards[i]);
            _orderCards.Clear();
            _orderBindings.Clear();

            var spawner = AmbientNpcSpawner.Instance;
            if (spawner == null) return;

            for (int i = 0; i < spawner.ActiveCustomers.Count; i++)
            {
                var cust = spawner.ActiveCustomers[i];
                if (cust == null || cust.Order == null) continue;

                var card = UIThemeFactory.CreatePanel($"OrderTicket_{i}", OrdersContainer,
                    new Color(GamePalette.UiParchment.r, GamePalette.UiParchment.g, GamePalette.UiParchment.b, 0.96f),
                    new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1),
                    new Vector2(0, -i * 88f), new Vector2(288, 78), true, 12);
                UIThemeFactory.AddBrassBorder(card, GamePalette.UiBrass, 1.6f, 12);

                // Left terracotta accent notch for instant chai-ticket identity
                var notch = new GameObject("TicketNotch", typeof(RectTransform), typeof(Image));
                notch.transform.SetParent(card, false);
                var nrt = notch.GetComponent<RectTransform>();
                nrt.anchorMin = new Vector2(0f, 0f);
                nrt.anchorMax = new Vector2(0f, 1f);
                nrt.pivot = new Vector2(0f, 0.5f);
                nrt.offsetMin = new Vector2(0f, 10f);
                nrt.offsetMax = new Vector2(4.5f, -10f);
                var nimg = notch.GetComponent<Image>();
                nimg.sprite = UIThemeFactory.GetWhiteSprite();
                nimg.color = GamePalette.UiVermilion;
                nimg.raycastTarget = false;

                // Row 1: Customer name (left) + INR price pill (right)
                var nameTxt = UIThemeFactory.CreateFixedText("Name", card, cust.Order.CustomerName, 15, GamePalette.UiEspresso,
                    new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -9), new Vector2(146, 22),
                    TextAnchor.MiddleLeft, FontStyle.Bold);
                nameTxt.verticalOverflow = VerticalWrapMode.Truncate;

                var statusPill = UIThemeFactory.CreatePanel("StatusPill", card,
                    cust.State == CustomerState.WaitingOrder ? GamePalette.UiSage : GamePalette.UiEspressoSoft,
                    new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1),
                    new Vector2(-62, -9), new Vector2(62, 19), false, 8);
                var statusTxt = UIThemeFactory.CreateText("St", statusPill,
                    cust.State == CustomerState.WaitingOrder ? "WAITING" : "COMING",
                    9, GamePalette.UiParchment, TextAnchor.MiddleCenter, FontStyle.Bold);

                var pricePill = UIThemeFactory.CreatePanel("PricePill", card, GamePalette.UiEspresso,
                    new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1),
                    new Vector2(-10, -8), new Vector2(46, 22), false, 8);
                UIThemeFactory.CreateText("Price", pricePill, $"₹{cust.Order.BasePriceINR}",
                    12, GamePalette.Marigold, TextAnchor.MiddleCenter, FontStyle.Bold);

                // Row 2: Order tags (cleanly bounded so ZERO overlap)
                var tagTxt = UIThemeFactory.CreateFixedText("Tags", card, cust.Order.GetCompactTags(), 12, GamePalette.UiVermilion,
                    new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(1, -34), new Vector2(-26, 19),
                    TextAnchor.MiddleLeft, FontStyle.Bold);
                tagTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
                tagTxt.verticalOverflow = VerticalWrapMode.Truncate;

                // Row 3: Live Patience Progress Bar
                var barTrack = new GameObject("PatienceTrack", typeof(RectTransform), typeof(Image));
                barTrack.transform.SetParent(card, false);
                var btRt = barTrack.GetComponent<RectTransform>();
                btRt.anchorMin = new Vector2(0f, 0f);
                btRt.anchorMax = new Vector2(1f, 0f);
                btRt.pivot = new Vector2(0.5f, 0f);
                btRt.offsetMin = new Vector2(14f, 10f);
                btRt.offsetMax = new Vector2(-12f, 18f);
                var btImg = barTrack.GetComponent<Image>();
                btImg.sprite = UIThemeFactory.GetTrackSprite();
                btImg.type = Image.Type.Sliced;
                btImg.color = new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.22f);
                btImg.raycastTarget = false;

                float initRatio = Mathf.Clamp01(cust.Order.RemainingSeconds / Mathf.Max(1f, cust.Order.PatienceSeconds));
                var fillGo = new GameObject("PatienceFill", typeof(RectTransform), typeof(Image));
                fillGo.transform.SetParent(barTrack.transform, false);
                var fRt = fillGo.GetComponent<RectTransform>();
                fRt.anchorMin = new Vector2(0f, 0f);
                fRt.anchorMax = new Vector2(initRatio, 1f);
                fRt.offsetMin = Vector2.zero;
                fRt.offsetMax = Vector2.zero;
                var fImg = fillGo.GetComponent<Image>();
                fImg.sprite = UIThemeFactory.GetRoundedCardSprite(4);
                fImg.type = Image.Type.Sliced;
                fImg.color = initRatio > 0.55f ? GamePalette.UiSage : initRatio > 0.25f ? GamePalette.Marigold : GamePalette.UiVermilion;
                fImg.raycastTarget = false;

                _orderCards.Add(card.gameObject);
                _orderBindings.Add(new OrderTicketBinding
                {
                    Root = card.gameObject,
                    Customer = cust,
                    PatienceFill = fRt,
                    PatienceImg = fImg,
                    StatusText = statusTxt,
                    StatusBg = statusPill.GetComponent<Image>()
                });
            }
        }

        // Phone Button Callbacks
        public void OrderIngredient(int ingredientIndex)
        {
            var id = (IngredientId)ingredientIndex;
            var entry = EconomyDomain.Instance?.GetCatalogEntry(id);
            if (entry == null) return;
            if (EconomyDomain.Instance.TrySpend(entry.PackCostINR, entry.DisplayName))
            {
                DeliveryRider.Instance?.DispatchOrder(id, entry.UnitsPerPack);
                RefreshKiranaStock();
            }
        }

        public void OrderCups(int cupTypeIdx)
        {
            var ct = (CupType)cupTypeIdx;
            int cost = ct == CupType.Kulhad ? 100 : 40;
            int qty = ct == CupType.Kulhad ? 12 : 20;
            if (EconomyDomain.Instance != null && EconomyDomain.Instance.TrySpend(cost, $"{ct} Cups"))
            {
                DeliveryRider.Instance?.DispatchCupOrder(ct, qty);
                RefreshKiranaStock();
            }
        }

        public void SleepNow()
        {
            TimeCycleController.Instance?.SleepToDawn();
            if (_phoneOpen) TogglePhone();
        }

        public void SetGoldenHour() => TimeCycleController.Instance?.JumpToGoldenHour();
        public void SetNight() => TimeCycleController.Instance?.JumpToNight();

        // Cosmetic Switcher Callbacks
        public void ToggleCosmeticSlot(int slotIdx)
        {
            ThelaController.Instance?.ToggleCosmetic((CosmeticToggle)slotIdx);
            RefreshCosmeticsUI();
        }

        public void ApplyPaint(int paintIdx)
        {
            ThelaController.Instance?.SetPaintScheme((ThelaPaintScheme)paintIdx);
            RefreshCosmeticsUI();
        }
    }
}
