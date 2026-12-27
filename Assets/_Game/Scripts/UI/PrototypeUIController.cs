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

        [Header("Customer Aim Focus Panel")]
        public GameObject CustomerFocusPanel;
        public Text CustomerFocusNameText;
        public Text CustomerFocusQuoteText;
        public Text CustomerFocusSpecsText;
        public Text CustomerFocusPriceText;

        [Header("Thela Storage Inventory (Minecraft-Style)")]
        public GameObject StoragePanel;
        public Transform StorageGridRoot;

        private bool _storageOpen;
        private GameObject _stackPickerPanel;
        private CupStackDispenser _pickerDisp;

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
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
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
                PlayerInteractor.Instance.OnHandsChanged += UpdateHandsHud;
                PlayerInteractor.Instance.OnAimedCustomerChanged += UpdateAimedCustomerUI;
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
            if (CustomerFocusPanel != null) CustomerFocusPanel.SetActive(false);
            if (StoragePanel != null) StoragePanel.SetActive(false);
            if (PromptCard != null) PromptCard.SetActive(false);
            if (ToastPanel != null) ToastPanel.gameObject.SetActive(false);

            UpdateHandsHud();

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
            if (Instance == this)
                Instance = null;

            if (EconomyDomain.Instance != null)
            {
                EconomyDomain.Instance.OnEconomyChanged -= RefreshHud;
                EconomyDomain.Instance.OnToast -= ShowToast;
            }
            if (PlayerInteractor.Instance != null)
            {
                PlayerInteractor.Instance.OnPromptChanged -= UpdatePrompt;
                PlayerInteractor.Instance.OnHeldChanged -= UpdateHeld;
                PlayerInteractor.Instance.OnHandsChanged -= UpdateHandsHud;
                PlayerInteractor.Instance.OnAimedCustomerChanged -= UpdateAimedCustomerUI;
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
            if (MainMenuUI.Instance != null && MainMenuUI.Instance.IsOpen)
                return;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.tabKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)
                    TogglePhone();
                else if (kb.cKey.wasPressedThisFrame)
                    ToggleCosmetics();
                else if (kb.iKey.wasPressedThisFrame)
                    ToggleStorageInventory();
                else if (kb.hKey.wasPressedThisFrame)
                    ToggleControls();
                else if (kb.f1Key.wasPressedThisFrame)
                    ToggleTestPanel();
                else if (kb.escapeKey.wasPressedThisFrame)
                {
                    if (_phoneOpen) TogglePhone();
                    else if (_cosmeticsOpen) ToggleCosmetics();
                    else if (_storageOpen) ToggleStorageInventory();
                    else if (_reserveOpen) CloseReserveInventory();
                    else if (_testOpen) ToggleTestPanel();
                    else if (_controlsOpen) ToggleControls();
                    else if (_confirmPanel != null && _confirmPanel.activeSelf) { _confirmPanel.SetActive(false); RefreshCursor(); }
                    else if (_stackPickerPanel != null && _stackPickerPanel.activeSelf) { _stackPickerPanel.SetActive(false); RefreshCursor(); }
                    else MainMenuUI.Instance?.OpenMenu();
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

        public void CloseAllModals()
        {
            _phoneOpen = false;
            _cosmeticsOpen = false;
            _storageOpen = false;
            _reserveOpen = false;
            _testOpen = false;
            _phoneAnim = 0f;
            _cosmeticsAnim = 0f;

            if (PhonePanel != null) PhonePanel.SetActive(false);
            if (CosmeticsPanel != null) CosmeticsPanel.SetActive(false);
            if (_previewCard != null) _previewCard.SetActive(false);
            if (Thela3DPreviewStudio.Instance != null) Thela3DPreviewStudio.Instance.SetActive(false);
            if (StoragePanel != null) StoragePanel.SetActive(false);
            if (_reservePanel != null) _reservePanel.SetActive(false);
            if (_testPanel != null) _testPanel.SetActive(false);
            if (_stackPickerPanel != null) _stackPickerPanel.SetActive(false);
            if (_confirmPanel != null) _confirmPanel.SetActive(false);
        }

        public void TogglePhone()
        {
            bool willOpen = !_phoneOpen;
            if (willOpen)
            {
                CloseAllModals();
                _phoneOpen = true;
                if (PhonePanel != null) PhonePanel.SetActive(true);
                ShowPhoneTab(_activePhoneTab);
                RefreshKiranaStock();
            }
            else
            {
                _phoneOpen = false;
            }
            RefreshCursor();
        }

        public void ToggleCosmetics()
        {
            bool willOpen = !_cosmeticsOpen;
            if (willOpen)
            {
                CloseAllModals();
                _cosmeticsOpen = true;
                if (CosmeticsPanel != null) CosmeticsPanel.SetActive(true);
                Ensure3DPreviewAttached();
                RefreshCosmeticsUI();
                if (_previewCard != null) _previewCard.SetActive(true);
                if (Thela3DPreviewStudio.Instance != null)
                    Thela3DPreviewStudio.Instance.SetActive(true);
            }
            else
            {
                _cosmeticsOpen = false;
                if (_previewCard != null) _previewCard.SetActive(false);
                if (Thela3DPreviewStudio.Instance != null)
                    Thela3DPreviewStudio.Instance.SetActive(false);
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
            if (TabKirana != null)
            {
                TabKirana.SetActive(_activePhoneTab == 1);
                if (_activePhoneTab == 1) EnsureCartShopUI();
            }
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

        private bool _reserveOpen;
        private bool _testOpen;
        private GameObject _reservePanel;
        private Transform _reserveGrid;
        private GameObject _confirmPanel;
        private GameObject _testPanel;
        private GameObject _previewCard;
        private ChaiPatila _pendingEmptyPatila;
        private CupItem _pickerWorldStack;

        private void RefreshCursor()
        {
            if (MainMenuUI.Instance != null && MainMenuUI.Instance.IsOpen)
                return;

            bool free = _phoneOpen || _cosmeticsOpen || _storageOpen || _reserveOpen || _testOpen
                || (_stackPickerPanel != null && _stackPickerPanel.activeSelf)
                || (_confirmPanel != null && _confirmPanel.activeSelf);
            if (PlayerController.Instance != null)
                PlayerController.Instance.SetCursorFree(free);
        }

        private void Ensure3DPreviewAttached()
        {
            if (_previewCard != null) { _previewCard.SetActive(true); return; }
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            var card = UIThemeFactory.CreatePanel("Thela3DStudioCard", canvas.transform,
                new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.96f),
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(364, 100), new Vector2(348, 258), true, 14);
            UIThemeFactory.AddBrassBorder(card, GamePalette.UiBrass, 2.2f, 14);
            UIThemeFactory.CreateFixedText("Hdr", card, "3D THELA STUDIO PREVIEW", 12, GamePalette.Marigold,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(-24, 20),
                TextAnchor.MiddleCenter, FontStyle.Bold);

            var imgGo = new GameObject("LiveRender", typeof(RectTransform), typeof(RawImage));
            imgGo.transform.SetParent(card, false);
            var irt = imgGo.GetComponent<RectTransform>();
            irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f);
            irt.anchoredPosition = new Vector2(0, 2);
            irt.sizeDelta = new Vector2(320, 186);
            var raw = imgGo.GetComponent<RawImage>();

            var studio = Thela3DPreviewStudio.Instance;
            if (studio == null)
                studio = new GameObject("Thela3DPreviewStudio").AddComponent<Thela3DPreviewStudio>();
            studio.EnsureInitialized(raw);

            var rotL = UIThemeFactory.CreateStyledButton("RotL", card, "< Rotate", GamePalette.UiEspressoSoft, GamePalette.UiParchment, new Vector2(-92, -108), new Vector2(96, 26), 11);
            var spin = UIThemeFactory.CreateStyledButton("Spin", card, "Auto", GamePalette.Marigold, GamePalette.UiEspresso, new Vector2(0, -108), new Vector2(72, 26), 11);
            var rotR = UIThemeFactory.CreateStyledButton("RotR", card, "Rotate >", GamePalette.UiEspressoSoft, GamePalette.UiParchment, new Vector2(92, -108), new Vector2(96, 26), 11);
            rotL.onClick.AddListener(() => studio.RotateStep(-25f));
            rotR.onClick.AddListener(() => studio.RotateStep(25f));
            spin.onClick.AddListener(() => studio.AutoSpin = !studio.AutoSpin);

            _previewCard = card.gameObject;
        }

        public void OpenWorldCupStackPicker(CupItem stack)
        {
            if (stack == null || stack.IsFilled || PlayerInteractor.Instance == null) return;
            CloseAllModals();
            _pickerWorldStack = stack;
            _pickerDisp = null;
            int maxTake = Mathf.Min(stack.StackCount, 6);
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            if (_stackPickerPanel == null)
            {
                var p = UIThemeFactory.CreatePanel("StackPickerPanel", canvas.transform,
                    new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.96f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(390, 148), true, 14);
                UIThemeFactory.AddBrassBorder(p, GamePalette.UiBrass, 2.2f, 14);
                UIThemeFactory.CreateFixedText("Title", p, "PICK HOW MANY CUPS?", 15, GamePalette.Marigold,
                    new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(-30, 26),
                    TextAnchor.MiddleCenter, FontStyle.Bold);
                _stackPickerPanel = p.gameObject;
            }
            for (int i = _stackPickerPanel.transform.childCount - 1; i >= 0; i--)
            {
                var ch = _stackPickerPanel.transform.GetChild(i);
                if (ch.name.StartsWith("AmtBtn_") && ch.name != "AmtBtn_Close")
                    Destroy(ch.gameObject);
            }

            float step = 54f;
            float startX = -((maxTake - 1) * step) * 0.5f;
            for (int n = 1; n <= maxTake; n++)
            {
                int amt = n;
                var btn = UIThemeFactory.CreateStyledButton($"AmtBtn_{n}", _stackPickerPanel.transform, $"{n}",
                    GamePalette.UiParchment, GamePalette.UiEspresso, new Vector2(startX + (n - 1) * step, -14), new Vector2(44, 44), 18);
                btn.onClick.AddListener(() =>
                {
                    if (_pickerWorldStack != null && PlayerInteractor.Instance != null)
                    {
                        var taken = _pickerWorldStack.PopMultipleFromStack(amt);
                        PlayerInteractor.Instance.Grab(taken);
                    }
                    _stackPickerPanel.SetActive(false);
                    RefreshCursor();
                });
            }
            var closeBtn = _stackPickerPanel.transform.Find("AmtBtn_Close");
            if (closeBtn == null)
            {
                var cb = UIThemeFactory.CreateStyledButton("AmtBtn_Close", _stackPickerPanel.transform, "Cancel",
                    GamePalette.UiEspressoSoft, GamePalette.UiParchmentDark, new Vector2(0, -54), new Vector2(100, 26), 11);
                cb.onClick.AddListener(() => { _stackPickerPanel.SetActive(false); RefreshCursor(); });
            }
            _stackPickerPanel.SetActive(true);
            RefreshCursor();
        }

        public void RequestConfirmEmptyPatila(ChaiPatila patila)
        {
            _pendingEmptyPatila = patila;
            if (_confirmPanel == null)
            {
                var canvas = GetComponentInParent<Canvas>();
                if (canvas == null) return;
                var p = UIThemeFactory.CreatePanel("ConfirmEmptyPanel", canvas.transform,
                    new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.97f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(360, 148), true, 14);
                UIThemeFactory.AddBrassBorder(p, GamePalette.UiVermilion, 2.2f, 14);
                UIThemeFactory.CreateFixedText("Q", p, "Empty & Rinse Patila?\nCurrent brew will be discarded.", 14, GamePalette.UiParchment,
                    new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(-30, 56),
                    TextAnchor.MiddleCenter, FontStyle.Bold);
                var yes = UIThemeFactory.CreateStyledButton("YesBtn", p, "Yes, Empty", GamePalette.UiVermilion, GamePalette.UiParchment, new Vector2(-74, -36), new Vector2(124, 34), 12);
                var no = UIThemeFactory.CreateStyledButton("NoBtn", p, "Keep Brew", GamePalette.UiSage, GamePalette.UiParchment, new Vector2(74, -36), new Vector2(124, 34), 12);
                yes.onClick.AddListener(() =>
                {
                    if (_pendingEmptyPatila != null) _pendingEmptyPatila.ResetPatila();
                    Audio.ProceduralAudioBank.Instance?.PlayPour();
                    EconomyDomain.Instance?.RaiseToast("Patila emptied & rinsed.", GamePalette.UiParchmentDark);
                    _confirmPanel.SetActive(false);
                    RefreshCursor();
                });
                no.onClick.AddListener(() => { _confirmPanel.SetActive(false); RefreshCursor(); });
                _confirmPanel = p.gameObject;
            }
            _confirmPanel.SetActive(true);
            RefreshCursor();
        }

        public void OpenUndersideReserveInventory()
        {
            CloseAllModals();
            _reserveOpen = true;

            if (_reservePanel == null)
            {
                var canvas = GetComponentInParent<Canvas>();
                if (canvas == null) return;
                var panel = UIThemeFactory.CreatePanel("ReserveInventory_Underside", canvas.transform,
                    new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.97f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(620, 420), true, 16);
                UIThemeFactory.AddBrassBorder(panel, GamePalette.Saffron, 2.5f, 16);
                UIThemeFactory.CreateFixedText("Hdr", panel, "UNDERSIDE RESERVE INVENTORY", 17, GamePalette.Saffron,
                    new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(-80, 28),
                    TextAnchor.MiddleLeft, FontStyle.Bold);
                var closeBtn = UIThemeFactory.CreateStyledButton("Close", panel, "×", GamePalette.UiEspressoSoft, GamePalette.UiParchment,
                    Vector2.zero, new Vector2(36, 32), 18);
                var closeRt = closeBtn.GetComponent<RectTransform>();
                closeRt.anchorMin = closeRt.anchorMax = closeRt.pivot = new Vector2(1f, 1f);
                closeRt.anchoredPosition = new Vector2(-16f, -16f);
                closeBtn.onClick.AddListener(CloseReserveInventory);
                UIThemeFactory.CreateFixedText("Sub", panel, "Separate from [I] Deck Stock · Click any crate to move +2 units up to Thela!", 12, GamePalette.UiParchmentDark,
                    new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -42), new Vector2(-48, 22),
                    TextAnchor.MiddleLeft);

                var gridGo = new GameObject("ReserveGrid", typeof(RectTransform), typeof(GridLayoutGroup));
                gridGo.transform.SetParent(panel, false);
                var grt = gridGo.GetComponent<RectTransform>();
                grt.anchorMin = grt.anchorMax = new Vector2(0.5f, 0.5f);
                grt.anchoredPosition = new Vector2(0, -24);
                grt.sizeDelta = new Vector2(560, 290);
                var grid = gridGo.GetComponent<GridLayoutGroup>();
                grid.cellSize = new Vector2(130, 86);
                grid.spacing = new Vector2(12, 12);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 4;

                _reservePanel = panel.gameObject;
                _reserveGrid = gridGo.transform;
            }

            var advDoors = Object.FindAnyObjectByType<ChaiThela.Advanced.AdvancedThelaController>();
            if (advDoors != null && Vector3.Distance(advDoors.transform.position, PlayerController.Instance != null ? PlayerController.Instance.transform.position : advDoors.transform.position) < 6f)
                advDoors.SetDoorsOpen(true);

            PopulateReserveGrid();
            _reservePanel.SetActive(true);
            RefreshCursor();
        }

        public void CloseReserveInventory()
        {
            _reserveOpen = false;
            if (_reservePanel != null) _reservePanel.SetActive(false);
            var advDoors = Object.FindAnyObjectByType<ChaiThela.Advanced.AdvancedThelaController>();
            if (advDoors != null) advDoors.SetDoorsOpen(false);
            RefreshCursor();
        }

        private void PopulateReserveGrid()
        {
            if (_reserveGrid == null || EconomyDomain.Instance == null) return;
            for (int i = _reserveGrid.childCount - 1; i >= 0; i--) Destroy(_reserveGrid.GetChild(i).gameObject);
            var eco = EconomyDomain.Instance;

            (string label, string icon, int count, System.Action act)[] items =
            {
                ("Milk Res.", "Milk", eco.GetReserveStock(IngredientId.Milk), () => eco.TransferReserveToDeck(IngredientId.Milk, 2)),
                ("Patti Res.", "ChaiPatti", eco.GetReserveStock(IngredientId.ChaiPatti), () => eco.TransferReserveToDeck(IngredientId.ChaiPatti, 2)),
                ("Sugar Res.", "Sugar", eco.GetReserveStock(IngredientId.Sugar), () => eco.TransferReserveToDeck(IngredientId.Sugar, 2)),
                ("Gud Res.", "Gud", eco.GetReserveStock(IngredientId.Gud), () => eco.TransferReserveToDeck(IngredientId.Gud, 2)),
                ("Adrak Res.", "Adrak", eco.GetReserveStock(IngredientId.Adrak), () => eco.TransferReserveToDeck(IngredientId.Adrak, 2)),
                ("Elaichi Res.", "Elaichi", eco.GetReserveStock(IngredientId.Elaichi), () => eco.TransferReserveToDeck(IngredientId.Elaichi, 2)),
                ("Mirch Res.", "KaliMirch", eco.GetReserveStock(IngredientId.KaliMirch), () => eco.TransferReserveToDeck(IngredientId.KaliMirch, 2)),
                ("Kulhads", "Kulhad", eco.GetReserveCupStock(CupType.Kulhad), () => eco.TransferReserveCupsToDeck(CupType.Kulhad, 4)),
                ("Cutting", "CuttingGlass", eco.GetReserveCupStock(CupType.CuttingGlass), () => eco.TransferReserveCupsToDeck(CupType.CuttingGlass, 4)),
                ("Paper Cups", "Paper", eco.GetReserveCupStock(CupType.Paper), () => eco.TransferReserveCupsToDeck(CupType.Paper, 6))
            };

            for (int i = 0; i < items.Length; i++)
            {
                var s = items[i];
                var slot = UIThemeFactory.CreatePanel($"RSlot_{i}", _reserveGrid, GamePalette.UiParchmentDark,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130, 86), false, 10);
                UIThemeFactory.AddBrassBorder(slot, GamePalette.Saffron, 1.5f, 10);
                var btn = slot.gameObject.AddComponent<Button>();
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                var c = s.act;
                btn.onClick.AddListener(() => { c(); Audio.ProceduralAudioBank.Instance?.PlayPop(); PopulateReserveGrid(); });
                UIThemeFactory.CreateIcon("Ico", slot, ItemIconFactory.GetIcon(s.icon), Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-30, 6), new Vector2(40, 40));
                UIThemeFactory.CreateFixedText("Cnt", slot, $"×{s.count}", 17, GamePalette.UiEspresso,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(28, 6), new Vector2(54, 28),
                    TextAnchor.MiddleCenter, FontStyle.Bold);
                UIThemeFactory.CreateFixedText("Nm", slot, s.label, 11, GamePalette.UiEspressoSoft,
                    new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(-8, 18),
                    TextAnchor.MiddleCenter, FontStyle.Bold);
            }
        }

        public void ToggleTestPanel()
        {
            bool willOpen = !_testOpen;
            if (willOpen)
            {
                CloseAllModals();
                _testOpen = true;
            }
            else
            {
                _testOpen = false;
            }
            if (_testOpen && _testPanel == null)
            {
                var canvas = GetComponentInParent<Canvas>();
                if (canvas == null) return;
                var p = UIThemeFactory.CreatePanel("TestingSettingsPanel", canvas.transform,
                    new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.96f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(440, 390), true, 16);
                UIThemeFactory.AddBrassBorder(p, GamePalette.Marigold, 2.2f, 16);
                UIThemeFactory.CreateFixedText("Hdr", p, "TESTING & ADVANCED THELA  [F1]", 15, GamePalette.Marigold,
                    new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(-60, 26),
                    TextAnchor.MiddleLeft, FontStyle.Bold);
                var xBtn = UIThemeFactory.CreateStyledButton("Close", p, "×", GamePalette.UiEspressoSoft, GamePalette.UiParchment, Vector2.zero, new Vector2(34, 30), 18);
                var xRt = xBtn.GetComponent<RectTransform>();
                xRt.anchorMin = xRt.anchorMax = xRt.pivot = new Vector2(1f, 1f);
                xRt.anchoredPosition = new Vector2(-16f, -16f);
                xBtn.onClick.AddListener(ToggleTestPanel);

                var frCust = UIThemeFactory.CreateStyledButton("FrCust", p, "Toggle: Freeze Customer Wait", GamePalette.UiParchment, GamePalette.UiEspresso, new Vector2(0, 114), new Vector2(380, 36), 13);
                frCust.onClick.AddListener(() => { var e = EconomyDomain.Instance; if (e != null) { e.FreezeCustomerPatience = !e.FreezeCustomerPatience; e.RaiseToast($"Customer Wait Frozen: {e.FreezeCustomerPatience}", GamePalette.Marigold); } });
                var frTime = UIThemeFactory.CreateStyledButton("FrTime", p, "Toggle: Freeze World Time", GamePalette.UiParchment, GamePalette.UiEspresso, new Vector2(0, 70), new Vector2(380, 36), 13);
                frTime.onClick.AddListener(() => { var e = EconomyDomain.Instance; if (e != null) { e.FreezeWorldTime = !e.FreezeWorldTime; e.RaiseToast($"World Time Frozen: {e.FreezeWorldTime}", GamePalette.Marigold); } });
                var cashBtn = UIThemeFactory.CreateStyledButton("Cash", p, "+₹5,000 Test Cash (Buy Stoves / Cases)", GamePalette.UiSage, GamePalette.UiParchment, new Vector2(0, 26), new Vector2(380, 36), 13);
                cashBtn.onClick.AddListener(() => EconomyDomain.Instance?.AddTestCash(5000));

                // Advanced Thela Stove Tier Buttons (1..5 Burners!)
                UIThemeFactory.CreateFixedText("SLbl", p, "ADVANCED THELA: UPGRADE STOVE (BURNERS)", 11, GamePalette.UiParchmentDark,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -18), new Vector2(380, 20), TextAnchor.MiddleCenter, FontStyle.Bold);
                for (int b = 1; b <= 5; b++)
                {
                    int tier = b;
                    var sb = UIThemeFactory.CreateStyledButton($"Stv_{b}", p, $"{b}B", GamePalette.Saffron, GamePalette.UiEspresso, new Vector2(-152 + (b - 1) * 76, -52), new Vector2(66, 36), 14);
                    sb.onClick.AddListener(() => { var adv = Object.FindAnyObjectByType<ChaiThela.Advanced.AdvancedThelaController>(); adv?.UpgradeStove((ChaiThela.Advanced.BuyableStoveTier)tier); });
                }

                // Buyable Display Cases (Samosa, Poha, Bread Pakoda, Jalebi!)
                UIThemeFactory.CreateFixedText("CLbl", p, "ADVANCED THELA: BUY SHELF DISPLAY CASE", 11, GamePalette.UiParchmentDark,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(380, 20), TextAnchor.MiddleCenter, FontStyle.Bold);
                string[] cn = { "Samosa", "Poha", "Pakoda", "Jalebi" };
                for (int i = 0; i < 4; i++)
                {
                    int ci = i;
                    var cb = UIThemeFactory.CreateStyledButton($"Case_{i}", p, $"+{cn[i]}", GamePalette.RoyalTeal, GamePalette.UiParchment, new Vector2(-144 + i * 96, -124), new Vector2(88, 36), 12);
                    cb.onClick.AddListener(() => { var adv = Object.FindAnyObjectByType<ChaiThela.Advanced.AdvancedThelaController>(); adv?.BuyAndPlaceCase((ChaiThela.Advanced.DisplayCaseKind)ci); });
                }
                _testPanel = p.gameObject;
            }
            if (_testPanel != null) _testPanel.SetActive(_testOpen);
            RefreshCursor();
        }

        public void OpenStackPicker(CupStackDispenser disp)
        {
            if (disp == null || PlayerInteractor.Instance == null) return;
            CloseAllModals();
            int maxTake = disp.GetMaxTakeable(PlayerInteractor.Instance);
            if (maxTake <= 0)
            {
                EconomyDomain.Instance?.RaiseToast("No room in hands or stack empty!", GamePalette.UiVermilion);
                return;
            }
            _pickerDisp = disp;
            if (_stackPickerPanel == null)
            {
                var canvas = GetComponentInParent<Canvas>();
                if (canvas == null) return;
                var p = UIThemeFactory.CreatePanel("StackPickerPanel", canvas.transform,
                    new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.96f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(390, 148), true, 14);
                UIThemeFactory.AddBrassBorder(p, GamePalette.UiBrass, 2.2f, 14);
                UIThemeFactory.CreateFixedText("Title", p, "PICK HOW MANY CUPS?", 15, GamePalette.Marigold,
                    new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(-30, 26),
                    TextAnchor.MiddleCenter, FontStyle.Bold);
                _stackPickerPanel = p.gameObject;
            }

            // Rebuild count buttons 1..maxTake
            for (int i = _stackPickerPanel.transform.childCount - 1; i >= 0; i--)
            {
                var ch = _stackPickerPanel.transform.GetChild(i);
                if (ch.name.StartsWith("AmtBtn_") && ch.name != "AmtBtn_Close")
                    Destroy(ch.gameObject);
            }

            float step = 54f;
            float startX = -((maxTake - 1) * step) * 0.5f;
            for (int n = 1; n <= maxTake; n++)
            {
                int amt = n;
                var btn = UIThemeFactory.CreateStyledButton($"AmtBtn_{n}", _stackPickerPanel.transform, $"{n}",
                    GamePalette.UiParchment, GamePalette.UiEspresso, new Vector2(startX + (n - 1) * step, -14), new Vector2(44, 44), 18);
                btn.onClick.AddListener(() =>
                {
                    if (_pickerDisp != null && PlayerInteractor.Instance != null)
                        _pickerDisp.TakeAmount(PlayerInteractor.Instance, amt);
                    _stackPickerPanel.SetActive(false);
                    RefreshCursor();
                });
            }

            var closeBtn = _stackPickerPanel.transform.Find("AmtBtn_Close");
            if (closeBtn == null)
            {
                var cb = UIThemeFactory.CreateStyledButton("AmtBtn_Close", _stackPickerPanel.transform, "Cancel",
                    GamePalette.UiEspressoSoft, GamePalette.UiParchmentDark, new Vector2(0, -54), new Vector2(100, 26), 11);
                cb.onClick.AddListener(() => { _stackPickerPanel.SetActive(false); RefreshCursor(); });
            }

            _stackPickerPanel.SetActive(true);
            RefreshCursor();
        }

        public void BuyFurniturePiece(int kind)
        {
            if (ThelaController.Instance == null || EconomyDomain.Instance == null) return;
            int cost = kind == 0 ? 250 : 550;
            string name = kind == 0 ? "Plastic Stool" : "Folding Chair";
            if (!EconomyDomain.Instance.TrySpend(cost, name)) return;

            Vector3 spawn = ThelaController.Instance.transform.position
                + ThelaController.Instance.transform.forward * 2.1f
                + ThelaController.Instance.transform.right * Random.Range(-1.8f, 1.8f);
            spawn.y = 0.16f;

            GameObject go;
            if (kind == 0)
            {
                go = new GameObject("Furn_PlasticStool_Bought");
                go.transform.position = spawn;
                var mat = GamePalette.MakeToon("Mat_StoolBought", GamePalette.Vermilion, 0.22f, 0.25f, 0.003f);
                ProceduralMeshFactory.MakePart("Seat", ProceduralMeshFactory.CreateStoolTopMesh(), mat, go.transform, new Vector3(0, 0.38f, 0), Vector3.zero, Vector3.one);
                Vector3[] legs = { new(-0.11f, 0.19f, -0.11f), new(0.11f, 0.19f, -0.11f), new(-0.11f, 0.19f, 0.11f), new(0.11f, 0.19f, 0.11f) };
                for (int i = 0; i < 4; i++)
                    ProceduralMeshFactory.MakePrimitive($"Leg_{i}", PrimitiveType.Cube, mat, go.transform, legs[i], Vector3.zero, new Vector3(0.045f, 0.38f, 0.045f));
                var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(0.35f, 0.43f, 0.35f); bc.center = new Vector3(0, 0.215f, 0);
                go.AddComponent<Rigidbody>().isKinematic = true;
                var g = go.AddComponent<GrabbableItem>(); g.Kind = ToolKind.Furniture; g.DisplayName = "Plastic Stool"; g.PlaceableOnFloor = true;
                go.AddComponent<SeatSpot>().SeatHeight = 0.42f;
            }
            else
            {
                go = ExpandedFurnitureLights.BuildFoldingChair(null, spawn);
                var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(0.46f, 0.84f, 0.46f); bc.center = new Vector3(0, 0.42f, 0);
                go.AddComponent<Rigidbody>().isKinematic = true;
                var g = go.AddComponent<GrabbableItem>(); g.Kind = ToolKind.Furniture; g.DisplayName = "Folding Chair"; g.PlaceableOnFloor = true;
                go.AddComponent<SeatSpot>().SeatHeight = 0.46f;
            }

            EconomyDomain.Instance.RaiseToast($"Bought {name}! Pick up & place with [E]/[Q].", GamePalette.UiSage);
        }

        public void ApplyClothColor(int idx)
        {
            Color c = idx == 0 ? GamePalette.Vermilion
                    : idx == 1 ? GamePalette.RoyalTeal
                    : idx == 2 ? GamePalette.Marigold
                    : GamePalette.MintFresh;
            var cloth = GameObject.Find("Cloth_CounterRunner");
            if (cloth != null)
            {
                var r = cloth.GetComponent<Renderer>();
                if (r != null && r.material != null && r.material.HasProperty("_BaseColor"))
                    r.material.SetColor("_BaseColor", c);
            }
            EconomyDomain.Instance?.RaiseToast("Updated Thela Cloth Color!", GamePalette.UiBrass);
        }

        public void ToggleStorageInventory()
        {
            bool willOpen = !_storageOpen;
            if (willOpen)
            {
                CloseAllModals();
                _storageOpen = true;
                EnsureStoragePanelAndPopulate();
                if (StoragePanel != null) StoragePanel.SetActive(true);
            }
            else
            {
                _storageOpen = false;
                if (StoragePanel != null) StoragePanel.SetActive(false);
            }
            RefreshCursor();
        }

        public void ToggleMasterLights()
        {
            if (ThelaController.Instance == null) return;
            bool next = !ThelaController.Instance.MasterLightsOn;
            ThelaController.Instance.SetMasterLights(next);
            EconomyDomain.Instance?.RaiseToast(next ? "Thela Lights ON" : "Thela Lights OFF", GamePalette.UiBrass);
        }

        private void EnsureStoragePanelAndPopulate()
        {
            if (StoragePanel == null)
            {
                var canvas = GetComponentInParent<Canvas>();
                if (canvas == null) return;
                var panel = UIThemeFactory.CreatePanel("StorageInventory_Minecraft", canvas.transform,
                    new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.96f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(610, 405), true, 16);
                UIThemeFactory.AddBrassBorder(panel, GamePalette.UiBrass, 2.5f, 16);

                UIThemeFactory.CreateFixedText("Hdr", panel, "THELA UNDERSIDE STORAGE  [I]", 17, GamePalette.Marigold,
                    new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(-80, 28),
                    TextAnchor.MiddleLeft, FontStyle.Bold);

                var closeBtn = UIThemeFactory.CreateStyledButton("Close", panel, "×", GamePalette.UiEspressoSoft, GamePalette.UiParchment,
                    Vector2.zero, new Vector2(36, 32), 18);
                var closeRt = closeBtn.GetComponent<RectTransform>();
                closeRt.anchorMin = closeRt.anchorMax = closeRt.pivot = new Vector2(1f, 1f);
                closeRt.anchoredPosition = new Vector2(-16f, -16f);
                closeBtn.onClick.AddListener(ToggleStorageInventory);

                var sub = UIThemeFactory.CreateFixedText("Sub", panel, "Click a slot to grab spare stock directly into your hand!", 12, GamePalette.UiParchmentDark,
                    new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -42), new Vector2(-48, 22),
                    TextAnchor.MiddleLeft);

                var gridGo = new GameObject("Grid", typeof(RectTransform), typeof(GridLayoutGroup));
                gridGo.transform.SetParent(panel, false);
                var grt = gridGo.GetComponent<RectTransform>();
                grt.anchorMin = new Vector2(0.5f, 0.5f);
                grt.anchorMax = new Vector2(0.5f, 0.5f);
                grt.anchoredPosition = new Vector2(0, -24);
                grt.sizeDelta = new Vector2(548, 290);
                var grid = gridGo.GetComponent<GridLayoutGroup>();
                grid.cellSize = new Vector2(126, 86);
                grid.spacing = new Vector2(12, 12);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 4;

                StoragePanel = panel.gameObject;
                StorageGridRoot = gridGo.transform;
            }

            for (int i = StorageGridRoot.childCount - 1; i >= 0; i--)
                Destroy(StorageGridRoot.GetChild(i).gameObject);

            var eco = EconomyDomain.Instance;
            if (eco == null) return;

            (string label, string iconKey, int count, System.Action onClick)[] slots =
            {
                ("Milk (1L)", "Milk", eco.GetStock(IngredientId.Milk), () => TakeFromStorageToast("Milk ready on deck Milk Jug!")),
                ("Chai Patti", "ChaiPatti", eco.GetStock(IngredientId.ChaiPatti), () => TakeFromStorageToast("Scoop Chai Patti with Spoon!")),
                ("Sugar", "Sugar", eco.GetStock(IngredientId.Sugar), () => TakeFromStorageToast("Scoop Sugar with Spoon!")),
                ("Gud (Jaggery)", "Gud", eco.GetStock(IngredientId.Gud), () => TakeFromStorageToast("Scoop Gud with Spoon!")),
                ("Adrak", "Adrak", eco.GetStock(IngredientId.Adrak), () => GrabRawFromStorage(IngredientId.Adrak)),
                ("Elaichi", "Elaichi", eco.GetStock(IngredientId.Elaichi), () => GrabRawFromStorage(IngredientId.Elaichi)),
                ("Kali Mirch", "KaliMirch", eco.GetStock(IngredientId.KaliMirch), () => TakeFromStorageToast("Scoop Kali Mirch with Spoon!")),
                ("Kulhad Cups", "Kulhad", eco.GetCupStock(CupType.Kulhad), () => GrabCupFromStorage(CupType.Kulhad)),
                ("Cutting Glass", "CuttingGlass", eco.GetCupStock(CupType.CuttingGlass), () => GrabCupFromStorage(CupType.CuttingGlass)),
                ("Paper Cups", "Paper", eco.GetCupStock(CupType.Paper), () => GrabCupFromStorage(CupType.Paper)),
                ("Order +Gud", "Gud", 55, () => OrderIngredient((int)IngredientId.Gud)),
                ("Order +Milk", "Milk", 66, () => OrderIngredient((int)IngredientId.Milk))
            };

            for (int i = 0; i < slots.Length; i++)
            {
                var s = slots[i];
                bool isOrder = i >= 10;
                Color bg = isOrder ? GamePalette.UiEspressoSoft : GamePalette.UiParchment;
                Color tc = isOrder ? GamePalette.Marigold : GamePalette.UiEspresso;
                var slotRt = UIThemeFactory.CreatePanel($"Slot_{i}", StorageGridRoot, bg,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(126, 86), false, 10);
                UIThemeFactory.AddBrassBorder(slotRt, isOrder ? GamePalette.UiVermilion : GamePalette.UiBrass, 1.5f, 10);
                var btn = slotRt.gameObject.AddComponent<Button>();
                var cb = btn.colors; cb.highlightedColor = new Color(1.08f, 1.04f, 0.94f, 1f); btn.colors = cb;
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                var captured = s.onClick;
                btn.onClick.AddListener(() => { captured?.Invoke(); EnsureStoragePanelAndPopulate(); });

                // Crisp Item Photo/Icon right inside each storage slot!
                UIThemeFactory.CreateIcon("Icon", slotRt, ItemIconFactory.GetIcon(s.iconKey), Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-28, 6), new Vector2(44, 44));

                string countStr = isOrder ? $"₹{s.count}" : $"×{s.count}";
                UIThemeFactory.CreateFixedText("Count", slotRt, countStr, 17, isOrder ? GamePalette.UiParchment : (s.count <= 2 ? GamePalette.UiVermilion : GamePalette.UiSage),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(28, 6), new Vector2(54, 28),
                    TextAnchor.MiddleCenter, FontStyle.Bold);

                UIThemeFactory.CreateFixedText("Name", slotRt, s.label, 11, tc,
                    new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(-8, 20),
                    TextAnchor.MiddleCenter, FontStyle.Bold);
            }
        }

        private void TakeFromStorageToast(string msg) => EconomyDomain.Instance?.RaiseToast(msg, GamePalette.UiBrass);

        private void GrabRawFromStorage(IngredientId id)
        {
            if (PlayerInteractor.Instance == null || EconomyDomain.Instance == null) return;
            if (PlayerInteractor.Instance.FindFreeHand() == -1)
            {
                EconomyDomain.Instance.RaiseToast("Free a hand [Q] first!", GamePalette.UiVermilion);
                return;
            }
            if (!EconomyDomain.Instance.ConsumeIngredient(id, 1)) return;
            PlayerInteractor.Instance.Grab(MortarPestle.SpawnSpiceHandItem(id, false));
            ToggleStorageInventory();
        }

        private void GrabCupFromStorage(CupType type)
        {
            if (PlayerInteractor.Instance == null || EconomyDomain.Instance == null) return;
            if (EconomyDomain.Instance.GetCupStock(type) <= 0) return;
            var cup = CupStackDispenser.SpawnSingleCup(type);
            if (!PlayerInteractor.Instance.CanGrabItem(cup)) { Destroy(cup.gameObject); EconomyDomain.Instance.RaiseToast("Hands full!", GamePalette.UiVermilion); return; }
            EconomyDomain.Instance.AddCups(type, -1);
            PlayerInteractor.Instance.Grab(cup);
            ToggleStorageInventory();
        }

        private void UpdateAimedCustomerUI(CustomerAgent cust)
        {
            if (CustomerFocusPanel == null) return;
            bool show = cust != null && cust.Order != null && cust.State == CustomerState.WaitingOrder;
            CustomerFocusPanel.SetActive(show);
            if (!show) return;

            if (CustomerFocusNameText != null) CustomerFocusNameText.text = cust.Order.CustomerName;
            if (CustomerFocusQuoteText != null) CustomerFocusQuoteText.text = $"\"{cust.Order.RequestLine}\"";
            if (CustomerFocusSpecsText != null) CustomerFocusSpecsText.text = cust.Order.GetCompactTags();
            if (CustomerFocusPriceText != null) CustomerFocusPriceText.text = $"₹{cust.Order.BasePriceINR}";
        }

        private void UpdateHandsHud()
        {
            if (HeldItemText == null || PlayerInteractor.Instance == null) return;
            var pi = PlayerInteractor.Instance;
            string rName = pi.GetHand(0) != null ? pi.GetHand(0).PromptTitle : "Empty";
            string lName = pi.GetHand(1) != null ? pi.GetHand(1).PromptTitle : "Empty";
            string rTag = pi.ActiveHand == 0 ? $"<color=#FFB830>[R] {rName}</color>" : $"R: {rName}";
            string lTag = pi.ActiveHand == 1 ? $"<color=#FFB830>[L] {lName}</color>" : $"L: {lName}";
            HeldItemText.text = $"{rTag}   |   {lTag}";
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
                IngredientId.Gud, IngredientId.Adrak, IngredientId.Elaichi, IngredientId.KaliMirch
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
            if (_cartShopBuilt) RefreshCartShopUI();
        }

        // === PHASE 4 PHONE SHOP APP: KIRANA/MANDI RESTOCK + TIER-1 UPGRADES + FOOD CASES ===
        private struct CartEntry
        {
            public DeliveryBoxOrder Order;
            public int PriceINR;
        }
        private readonly List<CartEntry> _cart = new List<CartEntry>();
        private bool _cartShopBuilt;
        private int _shopCategory; // 0=Kirana/Mandi, 1=Upgrades, 2=Cases
        private Transform _shopListRoot;
        private Text _cartSummaryText;
        private Image[] _shopCatBgs;

        private void EnsureCartShopUI()
        {
            if (TabKirana == null) return;
            if (!_cartShopBuilt)
            {
                _cartShopBuilt = true;
                for (int i = TabKirana.transform.childCount - 1; i >= 0; i--)
                    TabKirana.transform.GetChild(i).gameObject.SetActive(false);

                UIThemeFactory.CreateFixedText("ShopHdr", TabKirana.transform, "KIRANA / MANDI  ·  PHONE SHOP", 10, GamePalette.UiMutedText,
                    new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(-12, 16),
                    TextAnchor.MiddleCenter, FontStyle.Bold);

                // Category tabs: Kirana | Upgrades | Cases
                string[] cats = { "Kirana", "Upgrades", "Cases" };
                _shopCatBgs = new Image[3];
                for (int c = 0; c < 3; c++)
                {
                    int ci = c;
                    var cb = UIThemeFactory.CreateStyledButton($"ShopCat_{c}", TabKirana.transform, cats[c],
                        GamePalette.UiParchmentDark, GamePalette.UiEspresso,
                        new Vector2(-88 + c * 88, 134), new Vector2(82, 26), 11);
                    _shopCatBgs[c] = cb.GetComponent<Image>();
                    cb.onClick.AddListener(() => { _shopCategory = ci; RefreshCartShopUI(); });
                }

                // Item list container (scrollable for full Kirana/Mandi catalog)
                var scrollGo = new GameObject("ShopScroll", typeof(RectTransform), typeof(ScrollRect), typeof(RectMask2D));
                scrollGo.transform.SetParent(TabKirana.transform, false);
                var srt = scrollGo.GetComponent<RectTransform>();
                srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
                srt.anchoredPosition = new Vector2(0, 2);
                srt.sizeDelta = new Vector2(268, 224);

                var listGo = new GameObject("ShopList", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
                listGo.transform.SetParent(scrollGo.transform, false);
                var lrt = listGo.GetComponent<RectTransform>();
                lrt.anchorMin = new Vector2(0f, 1f);
                lrt.anchorMax = new Vector2(1f, 1f);
                lrt.pivot = new Vector2(0.5f, 1f);
                lrt.anchoredPosition = Vector2.zero;
                lrt.sizeDelta = new Vector2(0f, 0f);
                var vlg = listGo.GetComponent<VerticalLayoutGroup>();
                vlg.spacing = 3f;
                vlg.padding = new RectOffset(2, 2, 2, 2);
                vlg.childControlWidth = true;
                vlg.childControlHeight = false;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;
                var csf = listGo.GetComponent<ContentSizeFitter>();
                csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                var sr = scrollGo.GetComponent<ScrollRect>();
                sr.content = lrt;
                sr.horizontal = false;
                sr.vertical = true;
                sr.scrollSensitivity = 22f;
                _shopListRoot = listGo.transform;

                // Persistent Cart Checkout Bar at bottom of phone tab
                var bar = UIThemeFactory.CreatePanel("CartBar", TabKirana.transform, GamePalette.UiEspresso,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0, 6), new Vector2(266, 56), false, 10);
                UIThemeFactory.AddBrassBorder(bar, GamePalette.UiBrass, 1.4f, 10);

                _cartSummaryText = UIThemeFactory.CreateFixedText("CartSum", bar, "Cart: 0 items · ₹0", 11, GamePalette.UiParchment,
                    new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -5), new Vector2(-16, 18),
                    TextAnchor.MiddleLeft, FontStyle.Bold);

                var clrBtn = UIThemeFactory.CreateStyledButton("ClearCart", bar, "Clear",
                    GamePalette.UiEspressoSoft, GamePalette.UiParchmentDark, new Vector2(-78, -11), new Vector2(84, 24), 11);
                clrBtn.onClick.AddListener(() => { _cart.Clear(); RefreshCartShopUI(); });

                var ordBtn = UIThemeFactory.CreateStyledButton("OrderCart", bar, "ORDER NOW",
                    GamePalette.UiSage, GamePalette.UiParchment, new Vector2(46, -11), new Vector2(146, 26), 11);
                ordBtn.onClick.AddListener(CheckoutCart);
            }
            RefreshCartShopUI();
        }

        private void RefreshCartShopUI()
        {
            if (!_cartShopBuilt || _shopListRoot == null) return;

            for (int c = 0; c < 3; c++)
            {
                if (_shopCatBgs != null && _shopCatBgs[c] != null)
                    _shopCatBgs[c].color = (c == _shopCategory) ? GamePalette.UiBrass : GamePalette.UiParchmentDark;
            }

            for (int i = _shopListRoot.childCount - 1; i >= 0; i--)
                Destroy(_shopListRoot.GetChild(i).gameObject);

            var eco = EconomyDomain.Instance;
            if (eco == null) return;

            if (_shopCategory == 0)
            {
                // Restockable Kirana & Mandi items (liquids in ml, spices, cups)
                IngredientId[] ids =
                {
                    IngredientId.Milk, IngredientId.Water, IngredientId.ChaiPatti,
                    IngredientId.Sugar, IngredientId.Adrak,
                    IngredientId.Elaichi, IngredientId.KaliMirch, IngredientId.Gud
                };
                for (int i = 0; i < ids.Length; i++)
                {
                    var entry = eco.GetCatalogEntry(ids[i]);
                    if (entry == null) continue;
                    bool unlocked = eco.IsIngredientUnlocked(ids[i]);
                    string stockLabel = entry.IsLiquidMl
                        ? $"{eco.GetStockMl(ids[i])} ml"
                        : $"Have {eco.GetStock(ids[i])}";
                    string titleLabel = entry.IsLiquidMl
                        ? entry.DisplayName
                        : $"{entry.ShortLabel} (+{entry.UnitsPerPack})";
                    var ord = new DeliveryBoxOrder
                    {
                        Kind = DeliveryBoxKind.Ingredient,
                        Ingredient = ids[i],
                        Quantity = entry.UnitsPerPack,
                        Label = entry.DisplayName
                    };
                    AddShopRow(titleLabel, unlocked ? stockLabel : "LOCKED", entry.PackCostINR, false, ord, !unlocked);
                }

                // Restockable Cup Sleeves & Stacks
                CupType[] cupTypes = { CupType.CuttingGlass, CupType.Kulhad, CupType.Paper };
                for (int i = 0; i < cupTypes.Length; i++)
                {
                    var cupEntry = eco.GetCupCatalogEntry(cupTypes[i]);
                    if (cupEntry == null) continue;
                    var ord = new DeliveryBoxOrder
                    {
                        Kind = DeliveryBoxKind.Cup,
                        Cup = cupEntry.Type,
                        Quantity = cupEntry.UnitsPerPack,
                        Label = cupEntry.DisplayName
                    };
                    AddShopRow(cupEntry.DisplayName, $"Have {eco.GetCupStock(cupEntry.Type)}", cupEntry.PackCostINR, false, ord, false);
                }
            }
            else if (_shopCategory == 1)
            {
                // Tier-1 Stall Upgrades
                var upgrades = eco.UpgradeCatalog;
                for (int i = 0; i < upgrades.Count; i++)
                {
                    var upg = upgrades[i];
                    bool owned = eco.IsUpgradeUnlocked(upg.Id);
                    var ord = new DeliveryBoxOrder
                    {
                        Kind = DeliveryBoxKind.StallUpgrade,
                        UpgradeId = upg.Id,
                        Quantity = 1,
                        Label = upg.DisplayName
                    };
                    string sub = owned ? "OWNED" : (upg.OrderBonusINR > 0 ? $"+₹{upg.OrderBonusINR}/cup" : "Upgrade");
                    AddShopRow(upg.DisplayName, sub, upg.CostINR, owned, ord, false);
                }
            }
            else
            {
                // Unlockable Food Cases (preserved from earlier sprint)
                for (int k = 0; k < 4; k++)
                {
                    var kind = (ChaiThela.Advanced.DisplayCaseKind)k;
                    bool unlocked = eco.IsFoodCaseUnlocked(k);
                    int price = ChaiThela.Advanced.DisplayCaseCatalog.GetPriceINR(kind);
                    string shortN = ChaiThela.Advanced.DisplayCaseCatalog.GetShortName(kind);
                    var ord = new DeliveryBoxOrder { Kind = DeliveryBoxKind.FoodCase, FoodCaseKindIndex = k, Quantity = 1, Label = $"{shortN} Case" };
                    AddShopRow($"{shortN} Case", unlocked ? "UNLOCKED" : "LOCKED", price, unlocked, ord, false);
                }
            }

            int total = 0;
            for (int i = 0; i < _cart.Count; i++) total += _cart[i].PriceINR;
            if (_cartSummaryText != null)
            {
                bool canAfford = eco.CashINR >= total;
                string cashCol = canAfford ? "#A6D9A1" : "#FF7D6B";
                _cartSummaryText.text = $"Cart: {_cart.Count} · ₹{total:N0}  <color={cashCol}>(Have ₹{eco.CashINR:N0})</color>";
            }
        }

        private void AddShopRow(string title, string sub, int price, bool alreadyOwned, DeliveryBoxOrder ord, bool lockedRefill)
        {
            var row = UIThemeFactory.CreatePanel($"Row_{title}", _shopListRoot, GamePalette.UiParchment,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(258, 29), false, 6);
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 29f;
            UIThemeFactory.AddBrassBorder(row, lockedRefill ? GamePalette.UiEspressoSoft : GamePalette.UiBrass, 1.0f, 6);

            UIThemeFactory.CreateFixedText("T", row, title, 10, lockedRefill ? GamePalette.UiMutedText : GamePalette.UiEspresso,
                new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(120, -2),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UIThemeFactory.CreateFixedText("S", row, sub, 9, alreadyOwned ? GamePalette.UiSage : (lockedRefill ? GamePalette.UiVermilion : GamePalette.UiMutedText),
                new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(130, 0), new Vector2(54, -2),
                TextAnchor.MiddleCenter, FontStyle.Bold);

            string btnLbl = alreadyOwned ? "Owned" : lockedRefill ? "Locked" : $"+ ₹{price}";
            Color btnCol = (alreadyOwned || lockedRefill) ? GamePalette.UiEspressoSoft : GamePalette.UiVermilion;
            var addBtn = UIThemeFactory.CreateStyledButton("Add", row, btnLbl, btnCol, GamePalette.UiParchment,
                new Vector2(93, 0), new Vector2(62, 22), 10);
            if (!alreadyOwned && !lockedRefill)
            {
                addBtn.onClick.AddListener(() =>
                {
                    if (ord.Kind == DeliveryBoxKind.StallUpgrade)
                    {
                        // Prevent duplicate upgrade entries in the same cart
                        for (int i = 0; i < _cart.Count; i++)
                        {
                            if (_cart[i].Order.Kind == DeliveryBoxKind.StallUpgrade && _cart[i].Order.UpgradeId == ord.UpgradeId)
                            {
                                EconomyDomain.Instance?.RaiseToast($"{ord.Label} already in cart!", GamePalette.UiParchmentDark);
                                return;
                            }
                        }
                    }
                    _cart.Add(new CartEntry { Order = ord, PriceINR = price });
                    Audio.ProceduralAudioBank.Instance?.PlayPop();
                    RefreshCartShopUI();
                });
            }
            else
            {
                addBtn.interactable = false;
            }
        }

        private void CheckoutCart()
        {
            if (_cart.Count == 0)
            {
                EconomyDomain.Instance?.RaiseToast("Cart is empty! Add items first.", GamePalette.UiParchmentDark);
                return;
            }
            int total = 0;
            for (int i = 0; i < _cart.Count; i++) total += _cart[i].PriceINR;
            if (EconomyDomain.Instance == null || !EconomyDomain.Instance.TrySpend(total, $"Kirana/Mandi ({_cart.Count} item{(_cart.Count == 1 ? "" : "s")})"))
                return;

            var batch = new List<DeliveryBoxOrder>(_cart.Count);
            for (int i = 0; i < _cart.Count; i++) batch.Add(_cart[i].Order);
            _cart.Clear();

            DeliveryRider.DispatchOrFallback(batch, 5.0f);
            Audio.ProceduralAudioBank.Instance?.PlayBell();
            RefreshCartShopUI();
            RefreshHud();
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
            int net = eco.DailyGrossRevenue + eco.DailyTips - eco.DailyRestockSpend;
            string netSign = net >= 0 ? "+" : "";

            PhoneHisabText.text =
                $"<color=#735E52>DAY {day} SUMMARY</color>\n\n" +
                $"Gross Revenue      <b>₹ {eco.DailyGrossRevenue:N0}</b>\n" +
                $"Tips Earned        <b>₹ {eco.DailyTips:N0}</b>\n" +
                $"Restock & Upgrades <b><color=#D0492E>-₹ {eco.DailyRestockSpend:N0}</color></b>\n" +
                $"Daily Rent Due     <b>₹ {eco.DailyRentINR:N0}</b>\n" +
                $"──────────────────────\n" +
                $"Today's Net        <b>{netSign}₹ {net:N0}</b>\n" +
                $"Cups Served        <b>{eco.DailyCupsServed}</b>  <color=#735E52>({eco.DailyPerfectCups} perfect)</color>\n" +
                $"All-Time Served    <b>{eco.TotalCupsServed}</b>\n\n" +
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
            UpdateHandsHud();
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

            ToastText.color = GamePalette.UiParchment;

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

            const int maxVisibleTickets = 5;
            int validCount = 0;
            int shownCount = 0;

            for (int i = 0; i < spawner.ActiveCustomers.Count; i++)
            {
                var cust = spawner.ActiveCustomers[i];
                if (cust == null || cust.Order == null) continue;
                validCount++;
                if (shownCount >= maxVisibleTickets) continue;

                var card = UIThemeFactory.CreatePanel($"OrderTicket_{shownCount}", OrdersContainer,
                    new Color(GamePalette.UiParchment.r, GamePalette.UiParchment.g, GamePalette.UiParchment.b, 0.96f),
                    new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1),
                    new Vector2(0, -shownCount * 88f), new Vector2(304, 78), true, 12);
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
                    new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -9), new Vector2(136, 22),
                    TextAnchor.MiddleLeft, FontStyle.Bold);
                nameTxt.resizeTextForBestFit = true;
                nameTxt.resizeTextMinSize = 11;
                nameTxt.resizeTextMaxSize = 15;
                nameTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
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
                shownCount++;
            }

            int extraCount = validCount - shownCount;
            if (extraCount > 0)
            {
                var morePill = UIThemeFactory.CreatePanel("OrderOverflowPill", OrdersContainer,
                    new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.92f),
                    new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1),
                    new Vector2(0, -shownCount * 88f), new Vector2(156, 26), true, 12);
                morePill.GetComponent<Image>().raycastTarget = false;
                UIThemeFactory.AddBrassBorder(morePill, GamePalette.UiBrass, 1.2f, 12);
                UIThemeFactory.CreateText("Txt", morePill, $"+{extraCount} more waiting",
                    11, GamePalette.Marigold, TextAnchor.MiddleCenter, FontStyle.Bold);
                _orderCards.Add(morePill.gameObject);
            }
        }

        // Phone Button Callbacks
        public void OrderIngredient(int ingredientIndex)
        {
            var id = (IngredientId)ingredientIndex;
            var eco = EconomyDomain.Instance;
            var entry = eco?.GetCatalogEntry(id);
            if (eco == null || entry == null) return;
            if (!eco.IsIngredientUnlocked(id))
            {
                eco.RaiseToast($"{entry.DisplayName} is locked! Buy Dabba in Upgrades tab.", GamePalette.UiVermilion);
                return;
            }
            if (eco.TrySpend(entry.PackCostINR, entry.DisplayName))
            {
                DeliveryRider.DispatchOrFallback(new List<DeliveryBoxOrder>
                {
                    new DeliveryBoxOrder
                    {
                        Kind = DeliveryBoxKind.Ingredient,
                        Ingredient = id,
                        Quantity = entry.UnitsPerPack,
                        Label = entry.DisplayName
                    }
                }, 5.0f);
                RefreshKiranaStock();
            }
        }

        public void OrderCups(int cupTypeIdx)
        {
            var ct = (CupType)cupTypeIdx;
            var eco = EconomyDomain.Instance;
            var entry = eco?.GetCupCatalogEntry(ct);
            int cost = entry != null ? entry.PackCostINR : (ct == CupType.Kulhad ? 85 : ct == CupType.CuttingGlass ? 70 : 40);
            int qty = entry != null ? entry.UnitsPerPack : (ct == CupType.Kulhad ? 12 : ct == CupType.CuttingGlass ? 10 : 20);
            string label = entry != null ? entry.DisplayName : $"{ct} Cups ×{qty}";
            if (eco != null && eco.TrySpend(cost, label))
            {
                DeliveryRider.DispatchOrFallback(new List<DeliveryBoxOrder>
                {
                    new DeliveryBoxOrder
                    {
                        Kind = DeliveryBoxKind.Cup,
                        Cup = ct,
                        Quantity = qty,
                        Label = label
                    }
                }, 5.0f);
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




        /// <summary>
        /// Ensures the bottom-right KeyBar shows ONLY real, active controls even on preserved
        /// legacy ChaiHUD_Canvas instances (e.g. AakhiriChai_MainClean.unity).
        /// </summary>
        public void RebuildCleanKeyBar()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            Transform keyBar = canvas.transform.Find("KeyBar");
            if (keyBar == null) return;

            var rt = keyBar.GetComponent<RectTransform>();
            if (rt != null)
                rt.sizeDelta = new Vector2(674f, 48f);

            for (int i = keyBar.childCount - 1; i >= 0; i--)
            {
                Transform child = keyBar.GetChild(i);
                if (child.name.StartsWith("K_") || child.name.StartsWith("L_"))
                    Destroy(child.gameObject);
            }

            (string key, string label, float xOffset)[] barKeys =
            {
                ("E", "Interact", 14f),
                ("LMB", "Pour/Use", 118f),
                ("R", "Hand/Tool", 246f),
                ("Q", "Place", 364f),
                ("Tab", "Phone", 456f),
                ("H", "Help", 574f)
            };

            for (int i = 0; i < barKeys.Length; i++)
            {
                float kw = barKeys[i].key.Length > 1 ? 42f : 26f;
                UIThemeFactory.CreateKeycapBadge($"K_{barKeys[i].key}", keyBar, barKeys[i].key, GamePalette.UiParchment, GamePalette.UiEspresso,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(barKeys[i].xOffset, 0f), new Vector2(kw, 26f), 11);
                UIThemeFactory.CreateFixedText($"L_{barKeys[i].key}", keyBar, barKeys[i].label, 12, GamePalette.UiParchmentDark,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(barKeys[i].xOffset + kw + 7f, 0f), new Vector2(72f, 24f),
                    TextAnchor.MiddleLeft, FontStyle.Bold);
            }
        }
    }
}
