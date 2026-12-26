using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ChaiThela.Core;
using ChaiThela.UI;

namespace ChaiThela.Sprint1
{
    /// <summary>
    /// Toggleable/expandable bottom-right Chhotu Progress widget in "Chai Dusk" style.
    /// Shows Chhotu's active role, current chai order details, countdown timer & progress bar.
    /// Click header or press [J] to expand/collapse cleanly.
    /// </summary>
    public class ChhotuStatusUI : MonoBehaviour
    {
        public static ChhotuStatusUI Instance { get; private set; }

        private Canvas _canvas;
        private RectTransform _card;
        private GameObject _body;
        private Text _headerText;
        private Text _toggleText;
        private Text _orderText;
        private Text _timerText;
        private Image _progressFill;
        private bool _expanded = true;
        private ChhotuHelperAI _cachedChhotu;
        private float _nextFindTime;
        private float _nextUiRefresh;
        private string _lastHeader;
        private string _lastOrder;
        private string _lastTimer;
        private float _lastFill = -1f;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            BuildUI();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void BuildUI()
        {
            var cgo = new GameObject("ChhotuStatusCanvas");
            cgo.transform.SetParent(transform, false);
            _canvas = cgo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 95;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1520f, 855f);
            scaler.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<GraphicRaycaster>();

            _card = UIThemeFactory.CreatePanel(
                "ChhotuCard", _canvas.transform, GamePalette.UiEspresso,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-18f, 68f), new Vector2(286f, 114f), withShadow: true, radius: 12);
            var border = _card.gameObject.AddComponent<Outline>();
            border.effectColor = GamePalette.UiBrass;
            border.effectDistance = new Vector2(2f, -2f);

            // Header bar (clickable to toggle expand/collapse)
            var hdrBtnGo = new GameObject("HeaderButton");
            hdrBtnGo.transform.SetParent(_card, false);
            var hrt = hdrBtnGo.AddComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0f, 1f);
            hrt.anchorMax = new Vector2(1f, 1f);
            hrt.pivot = new Vector2(0.5f, 1f);
            hrt.anchoredPosition = Vector2.zero;
            hrt.sizeDelta = new Vector2(0f, 34f);
            var hImg = hdrBtnGo.AddComponent<Image>();
            hImg.color = new Color(0.18f, 0.12f, 0.10f, 0.9f);
            var hBtn = hdrBtnGo.AddComponent<Button>();
            hBtn.onClick.AddListener(ToggleExpanded);

            _headerText = UIThemeFactory.CreateText("HeaderLabel", hdrBtnGo.transform, "CHHOTU  ·  CLEANER", 12, GamePalette.UiBrass, TextAnchor.MiddleLeft, FontStyle.Bold);
            var hlrt = _headerText.rectTransform;
            hlrt.anchorMin = new Vector2(0f, 0f);
            hlrt.anchorMax = new Vector2(1f, 1f);
            hlrt.offsetMin = new Vector2(12f, 0f);
            hlrt.offsetMax = new Vector2(-46f, 0f);

            _toggleText = UIThemeFactory.CreateText("ToggleGlyph", hdrBtnGo.transform, "[J] −", 11, GamePalette.UiParchment, TextAnchor.MiddleRight, FontStyle.Bold);
            var trt = _toggleText.rectTransform;
            trt.anchorMin = new Vector2(1f, 0f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.offsetMin = new Vector2(-48f, 0f);
            trt.offsetMax = new Vector2(-10f, 0f);

            // Expandable body
            _body = new GameObject("Body");
            _body.transform.SetParent(_card, false);
            var brt = _body.AddComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 0f);
            brt.anchorMax = new Vector2(1f, 1f);
            brt.offsetMin = new Vector2(12f, 10f);
            brt.offsetMax = new Vector2(-12f, -38f);

            _orderText = UIThemeFactory.CreateText("OrderSummary", _body.transform, "Idle", 12, GamePalette.UiParchment, TextAnchor.UpperLeft, FontStyle.Bold);
            _orderText.resizeTextForBestFit = true;
            _orderText.resizeTextMinSize = 10;
            _orderText.resizeTextMaxSize = 12;
            _orderText.verticalOverflow = VerticalWrapMode.Truncate;
            var ort = _orderText.rectTransform;
            ort.anchorMin = new Vector2(0f, 0.48f);
            ort.anchorMax = new Vector2(1f, 1f);
            ort.offsetMin = Vector2.zero;
            ort.offsetMax = Vector2.zero;

            _timerText = UIThemeFactory.CreateText("TimerLabel", _body.transform, "Next tick: 30s", 11, GamePalette.UiParchmentDark, TextAnchor.LowerLeft, FontStyle.Normal);
            var tmrt = _timerText.rectTransform;
            tmrt.anchorMin = new Vector2(0f, 0.18f);
            tmrt.anchorMax = new Vector2(1f, 0.50f);
            tmrt.offsetMin = Vector2.zero;
            tmrt.offsetMax = Vector2.zero;

            var trackGo = new GameObject("ProgressTrack");
            trackGo.transform.SetParent(_body.transform, false);
            var tkrt = trackGo.AddComponent<RectTransform>();
            tkrt.anchorMin = new Vector2(0f, 0f);
            tkrt.anchorMax = new Vector2(1f, 0f);
            tkrt.pivot = new Vector2(0.5f, 0f);
            tkrt.anchoredPosition = Vector2.zero;
            tkrt.sizeDelta = new Vector2(0f, 8f);
            var tkImg = trackGo.AddComponent<Image>();
            tkImg.color = new Color(0.10f, 0.07f, 0.06f, 0.9f);
            tkImg.raycastTarget = false;

            var fillGo = new GameObject("ProgressFill");
            fillGo.transform.SetParent(trackGo.transform, false);
            var flrt = fillGo.AddComponent<RectTransform>();
            flrt.anchorMin = Vector2.zero;
            flrt.anchorMax = new Vector2(0f, 1f);
            flrt.offsetMin = Vector2.zero;
            flrt.offsetMax = Vector2.zero;
            _progressFill = fillGo.AddComponent<Image>();
            _progressFill.color = GamePalette.UiBrass;
            _progressFill.raycastTarget = false;
        }

        public void ToggleExpanded()
        {
            _expanded = !_expanded;
            if (_body != null) _body.SetActive(_expanded);
            if (_card != null) _card.sizeDelta = new Vector2(286f, _expanded ? 114f : 34f);
            if (_toggleText != null) _toggleText.text = _expanded ? "[J] −" : "[J] +";
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.jKey.wasPressedThisFrame)
                ToggleExpanded();

            // Hide during Main Menu
            bool hide = MainMenuUI.Instance != null && MainMenuUI.Instance.IsOpen;
            if (_canvas != null && _canvas.enabled == hide) _canvas.enabled = !hide;
            if (hide) return;

            if (Time.unscaledTime < _nextUiRefresh) return;
            _nextUiRefresh = Time.unscaledTime + 0.1f; // 10 Hz UI refresh (zero per-frame GC!)

            if (_cachedChhotu == null && Time.unscaledTime >= _nextFindTime)
            {
                _cachedChhotu = FindAnyObjectByType<ChhotuHelperAI>();
                _nextFindTime = Time.unscaledTime + 1.0f;
            }

            if (_cachedChhotu == null)
            {
                SetHeader("CHHOTU  ·  OFFLINE", GamePalette.UiBrass);
                return;
            }

            var ch = _cachedChhotu;
            string roleStr = ch.CurrentRole.ToString().ToUpperInvariant();
            string header = ch.CurrentRole == ChhotuRole.Pourer
                ? $"CHHOTU  ·  {roleStr} (ACTIVE)"
                : $"CHHOTU  ·  {roleStr}";
            SetHeader(header, ch.CurrentRole == ChhotuRole.Pourer ? GamePalette.Marigold : GamePalette.UiBrass);

            if (!_expanded) return;

            string order = ch.ActiveOrderSummary;
            if (_orderText != null && order != _lastOrder)
            {
                _lastOrder = order;
                _orderText.text = order;
            }

            if (ch.HasBulkOrder)
            {
                float p = Mathf.Clamp01(ch.BulkOrderProgress01);
                SetTimer($"Bulk progress: {Mathf.RoundToInt(p * 100f)}%");
                SetProgress(p, GamePalette.UiBrass);
            }
            else
            {
                float p = Mathf.Clamp01(ch.TaskProgress01);
                int secs = Mathf.CeilToInt(ch.TaskSecondsRemaining);
                string timer = ch.CurrentRole == ChhotuRole.Pourer
                    ? $"Pouring order · {secs}s left"
                    : $"Next {ch.CurrentRole} task · {secs}s";
                SetTimer(timer);
                SetProgress(p, ch.CurrentRole == ChhotuRole.Pourer ? GamePalette.UiSage : GamePalette.UiBrass);
            }
        }

        private void SetHeader(string text, Color col)
        {
            if (_headerText == null) return;
            if (text != _lastHeader)
            {
                _lastHeader = text;
                _headerText.text = text;
            }
            if (_headerText.color != col) _headerText.color = col;
        }

        private void SetTimer(string text)
        {
            if (_timerText != null && text != _lastTimer)
            {
                _lastTimer = text;
                _timerText.text = text;
            }
        }

        private void SetProgress(float p, Color col)
        {
            if (_progressFill == null) return;
            if (Mathf.Abs(p - _lastFill) > 0.005f)
            {
                _lastFill = p;
                _progressFill.rectTransform.anchorMax = new Vector2(p, 1f);
            }
            if (_progressFill.color != col) _progressFill.color = col;
        }
    }
}
