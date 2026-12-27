using UnityEngine;
using UnityEngine.UI;
using ChaiThela.Core;
using ChaiThela.Gameplay;

namespace ChaiThela.UI
{
    /// <summary>
    /// Apex Legends-inspired Item Inspection Card (#77) themed in "Chai Dusk" espresso/parchment/brass!
    /// Structure mirrors the uploaded reference:
    /// - Top action keycap bar ([E] INTERACT  ·  [R] HAND/TOOL  ·  [Q] PLACE)
    /// - Left icon badge + bold Category accent stripe + bold Item Name + status tags
    /// - Bottom "Active Hand / Replace" bar showing what is currently equipped!
    /// </summary>
    public class ApexItemPromptUI : MonoBehaviour
    {
        public static ApexItemPromptUI Instance { get; private set; }

        private Canvas _canvas;
        private RectTransform _card;
        private CanvasGroup _cg;
        private Image _accentBar;
        private Text _categoryText;
        private Text _titleText;
        private Text _actionText;
        private Text _chipAText;
        private Image _chipABg;
        private Text _chipBText;
        private Image _chipBBg;
        private Text _replaceText;
        private Image _iconImg;
        private bool _visible;
        private bool _suppressed;
        private bool _subscribed;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private bool _legacyPromptHidden;

        private void Start()
        {
            BuildCard();
            TrySubscribeInteractor();
            SuppressLegacyPromptCard();
        }

        private void SuppressLegacyPromptCard()
        {
            if (_legacyPromptHidden) return;
            var pui = PrototypeUIController.Instance;
            if (pui != null && pui.PromptCard != null)
            {
                pui.PromptCard.SetActive(false);
                pui.PromptCard = null;
                _legacyPromptHidden = true;
            }
        }

        private void TrySubscribeInteractor()
        {
            if (_subscribed || PlayerInteractor.Instance == null) return;
            PlayerInteractor.Instance.OnPromptChanged += HandlePrompt;
            _subscribed = true;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            if (PlayerInteractor.Instance != null)
                PlayerInteractor.Instance.OnPromptChanged -= HandlePrompt;
        }

        public void SetSuppressed(bool suppressed)
        {
            _suppressed = suppressed;
            if (_canvas != null)
                _canvas.enabled = !suppressed;
            if (suppressed && _card != null)
            {
                _visible = false;
                if (_cg != null) _cg.alpha = 0f;
                _card.gameObject.SetActive(false);
            }
        }

        private void BuildCard()
        {
            var cGo = new GameObject("ApexPromptCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cGo.transform.SetParent(transform, false);
            _canvas = cGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 120;
            var scaler = cGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1520f, 855f);
            scaler.matchWidthOrHeight = 0.5f;
            cGo.GetComponent<GraphicRaycaster>().enabled = false;

            _card = UIThemeFactory.CreatePanel("ApexItemCard", cGo.transform,
                new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.94f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -118f), new Vector2(364f, 118f), true, 10);
            UIThemeFactory.AddBrassBorder(_card, GamePalette.UiBrass, 1.8f, 10);
            _cg = _card.gameObject.AddComponent<CanvasGroup>();
            _cg.alpha = 0f;

            // Top dark action bar (mirrors Apex top ATTACH / PICK UP bar)
            var topBar = UIThemeFactory.CreatePanel("TopKeyBar", _card,
                new Color(0.08f, 0.05f, 0.04f, 0.95f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, 0f), new Vector2(0f, 24f), false, 8);
            _actionText = UIThemeFactory.CreateFixedText("Act", topBar, "[E] INTERACT", 11, GamePalette.Marigold,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-18f, 0f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            // Colored left accent stripe (mirrors Apex rarity vertical edge)
            var stripeGo = new GameObject("AccentStripe", typeof(RectTransform), typeof(Image));
            stripeGo.transform.SetParent(_card, false);
            var srt = stripeGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0f, 0f);
            srt.anchorMax = new Vector2(0f, 1f);
            srt.offsetMin = new Vector2(0f, 28f);
            srt.offsetMax = new Vector2(5f, -24f);
            _accentBar = stripeGo.GetComponent<Image>();
            _accentBar.color = GamePalette.UiBrass;

            // Left icon tile
            var iconTile = UIThemeFactory.CreatePanel("IconTile", _card,
                new Color(0.18f, 0.12f, 0.10f, 0.95f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(14f, 2f), new Vector2(50f, 50f), false, 8);
            _iconImg = UIThemeFactory.CreateIcon("Ico", iconTile, UIThemeFactory.GetCupIconSprite(), GamePalette.UiParchment,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f));

            // Category + Bold Title + Tag Chips
            _categoryText = UIThemeFactory.CreateFixedText("Cat", _card, "STALL ITEM", 9, GamePalette.UiParchmentDark,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(74f, 20f), new Vector2(-84f, 14f), TextAnchor.MiddleLeft, FontStyle.Bold);

            _titleText = UIThemeFactory.CreateFixedText("Title", _card, "Item Name", 16, GamePalette.UiParchment,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(74f, 2f), new Vector2(-84f, 24f), TextAnchor.MiddleLeft, FontStyle.Bold);
            _titleText.resizeTextForBestFit = true;
            _titleText.resizeTextMinSize = 11;
            _titleText.resizeTextMaxSize = 16;
            _titleText.verticalOverflow = VerticalWrapMode.Truncate;

            var chipA = UIThemeFactory.CreatePanel("ChipA", _card, GamePalette.UiSage,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(74f, -18f), new Vector2(82f, 17f), false, 5);
            _chipABg = chipA.GetComponent<Image>();
            _chipAText = UIThemeFactory.CreateText("T", chipA, "READY", 9, GamePalette.UiParchment, TextAnchor.MiddleCenter, FontStyle.Bold);

            var chipB = UIThemeFactory.CreatePanel("ChipB", _card, GamePalette.UiEspressoSoft,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(162f, -18f), new Vector2(104f, 17f), false, 5);
            _chipBBg = chipB.GetComponent<Image>();
            _chipBText = UIThemeFactory.CreateText("T", chipB, "INTERACT", 9, GamePalette.UiParchmentDark, TextAnchor.MiddleCenter, FontStyle.Bold);

            // Bottom "Active Hand / Replace" bar (mirrors Apex Replace: EMPTY slot strip!)
            var botBar = UIThemeFactory.CreatePanel("ReplaceBar", _card,
                new Color(0.10f, 0.07f, 0.05f, 0.94f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 0f), new Vector2(0f, 26f), false, 8);
            _replaceText = UIThemeFactory.CreateFixedText("Rep", botBar, "Active Hand: Empty", 10, GamePalette.UiParchmentDark,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-18f, 0f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            _card.gameObject.SetActive(false);
        }

        private void HandlePrompt(string title, string action)
        {
            if (_suppressed) return;
            _visible = !string.IsNullOrEmpty(title);
            if (!_visible) return;

            if (_card != null && !_card.gameObject.activeSelf)
                _card.gameObject.SetActive(true);

            if (_titleText != null) _titleText.text = title.ToUpperInvariant();
            if (_actionText != null) _actionText.text = string.IsNullOrEmpty(action) ? "[E] INTERACT" : action.ToUpperInvariant();

            // Category & accent color coding
            string tLow = title.ToLowerInvariant();
            string cat = "STALL PROP";
            Color accent = GamePalette.UiBrass;
            string tagA = "READY";
            Color tagACol = GamePalette.UiSage;
            string tagB = "CHAI DUSK";
            Sprite iconSprite = UIThemeFactory.GetSparkleIconSprite();

            if (tLow.Contains("patila") || tLow.Contains("chai") || tLow.Contains("ketli") || tLow.Contains("burner"))
            { cat = "BREWING · HOT"; accent = GamePalette.Saffron; tagA = tLow.Contains("on") || tLow.Contains("ready") ? "HOT" : "STATION"; tagACol = GamePalette.UiVermilion; tagB = "COOKWARE"; iconSprite = UIThemeFactory.GetSteamIconSprite(); }
            else if (tLow.Contains("cup") || tLow.Contains("kulhad") || tLow.Contains("cutting") || tLow.Contains("tray"))
            { cat = "SERVING VESSEL"; accent = GamePalette.TerracottaCup; tagA = tLow.Contains("empty") ? "EMPTY" : "FILLED"; tagACol = tLow.Contains("empty") ? GamePalette.UiEspressoSoft : GamePalette.UiSage; tagB = "STACKABLE"; iconSprite = UIThemeFactory.GetCupIconSprite(); }
            else if (tLow.Contains("box") || tLow.Contains("crate") || tLow.Contains("case"))
            { cat = "SHOP / DISPLAY"; accent = GamePalette.RoyalTeal; tagA = tLow.Contains("open") ? "OPEN" : "CASE"; tagACol = GamePalette.RoyalTeal; tagB = "UPGRADE"; iconSprite = UIThemeFactory.GetCoinIconSprite(); }
            else if (tLow.Contains("patti") || tLow.Contains("sugar") || tLow.Contains("gud") || tLow.Contains("adrak") || tLow.Contains("elaichi") || tLow.Contains("mirch") || tLow.Contains("milk"))
            { cat = "INGREDIENT"; accent = GamePalette.Marigold; tagA = tLow.Contains("empty") ? "EMPTY" : "IN STOCK"; tagACol = tLow.Contains("empty") ? GamePalette.UiVermilion : GamePalette.UiSage; tagB = "RECIPE"; iconSprite = UIThemeFactory.GetSparkleIconSprite(); }
            else if (tLow.Contains("dog") || tLow.Contains("stray"))
            { cat = "STREET FRIEND"; accent = GamePalette.MintFresh; tagA = "GOOD BOY"; tagACol = GamePalette.UiSage; tagB = "FEEDABLE"; iconSprite = UIThemeFactory.GetSparkleIconSprite(); }
            else if (tLow.Contains("dishwasher") || tLow.Contains("purifier") || tLow.Contains("mixer") || tLow.Contains("chhotu"))
            { cat = "APPLIANCE / STAFF"; accent = GamePalette.MintFresh; tagA = "UPGRADE"; tagACol = GamePalette.RoyalTeal; tagB = "AUTOMATION"; iconSprite = UIThemeFactory.GetBroomIconSprite(); }

            if (_iconImg != null && iconSprite != null) _iconImg.sprite = iconSprite;
            if (_categoryText != null) _categoryText.text = cat;
            if (_accentBar != null) _accentBar.color = accent;
            if (_chipAText != null) _chipAText.text = tagA;
            if (_chipABg != null) _chipABg.color = tagACol;
            if (_chipBText != null) _chipBText.text = tagB;

            if (_replaceText != null && PlayerInteractor.Instance != null)
            {
                var h = PlayerInteractor.Instance.ActiveHeld;
                string mutedHex = ColorUtility.ToHtmlStringRGB(GamePalette.UiParchmentDark);
                _replaceText.text = h != null && !string.IsNullOrEmpty(h.PromptTitle)
                    ? $"ACTIVE HAND:  <color=#FFB830>{h.PromptTitle.ToUpperInvariant()}</color>"
                    : $"ACTIVE HAND:  <color=#{mutedHex}>EMPTY</color>";
            }
        }

        private void Update()
        {
            if (!_legacyPromptHidden) SuppressLegacyPromptCard();
            if (!_subscribed) TrySubscribeInteractor();
            if (_cg == null || _card == null) return;
            float target = _visible ? 1f : 0f;
            _cg.alpha = Mathf.MoveTowards(_cg.alpha, target, Time.unscaledDeltaTime * 11f);
            if (!_visible && _cg.alpha <= 0.01f && _card.gameObject.activeSelf)
                _card.gameObject.SetActive(false);
        }
    }
}
