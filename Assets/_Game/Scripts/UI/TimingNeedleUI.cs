using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;

namespace ChaiThela.UI
{
    /// <summary>
    /// Handcrafted "Chai Dusk" brewing timing bar with unmistakable juice:
    /// - Crisp ruler tick marks + bevelled brass end caps
    /// - Downward pointer triangle needle over a recessed slate track
    /// - Elastic scale-pop on open & subtle pulsing gold sweet spot
    /// - Crisp frozen needle + floating KADAK! / GOOD BREW / BURNT! badge feedback on stop
    /// </summary>
    public class TimingNeedleUI : MonoBehaviour
    {
        public static TimingNeedleUI Instance { get; private set; }

        public GameObject RootPanel;
        public RectTransform TrackRect;
        public RectTransform NeedleRect;
        public RectTransform GoodZoneRect;
        public RectTransform PerfectZoneRect;
        public Text HeaderText;

        [Header("Juicy Polish Refs (Optional - auto-wired by builder)")]
        public CanvasGroup RootGroup;
        public Image PerfectGlowImage;
        public Image TrackFlashOverlay;
        public GameObject ResultBadge;
        public Image ResultBadgeBg;
        public Text ResultBadgeText;
        public Image ResultBadgeIcon;

        private Action<BrewQuality> _callback;
        private bool _running;
        private bool _showingFeedback;
        private float _needleT; // 0..1
        private float _dir = 1f;
        private float _speed = 1.18f;
        private float _centerT = 0.52f;
        private float _openAnimT;
        private float _feedbackT;
        private float _feedbackDuration = 0.78f;
        private BrewQuality _lastQuality;
        private RectTransform _rootRt;
        private Vector2 _basePanelPos;

        private void Awake()
        {
            Instance = this;
            if (RootPanel != null)
            {
                _rootRt = RootPanel.GetComponent<RectTransform>();
                if (_rootRt != null) _basePanelPos = _rootRt.anchoredPosition;
                if (RootGroup == null)
                    RootGroup = RootPanel.GetComponent<CanvasGroup>() ?? RootPanel.AddComponent<CanvasGroup>();

                EnsureRuntimePolish();
                RootPanel.SetActive(false);
            }
        }

        private void EnsureRuntimePolish()
        {
            // Fallback runtime creation so even an older scene gets tick marks, pointer cap & feedback badge
            if (TrackRect != null && TrackRect.Find("TickMarks") == null)
            {
                var ticks = new GameObject("TickMarks", typeof(RectTransform));
                ticks.transform.SetParent(TrackRect, false);
                var trt = ticks.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;
                for (int i = 0; i <= 10; i++)
                {
                    float frac = i / 10f;
                    bool major = (i % 5 == 0) || (i == 2) || (i == 8);
                    var tk = new GameObject($"Tick_{i}", typeof(RectTransform), typeof(Image));
                    tk.transform.SetParent(ticks.transform, false);
                    var rt = tk.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(frac, major ? 0.08f : 0.22f);
                    rt.anchorMax = new Vector2(frac, major ? 0.92f : 0.78f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = new Vector2(major ? 2.5f : 1.5f, 0f);
                    rt.anchoredPosition = Vector2.zero;
                    var img = tk.GetComponent<Image>();
                    img.sprite = UIThemeFactory.GetWhiteSprite();
                    img.color = major
                        ? new Color(GamePalette.UiBrass.r, GamePalette.UiBrass.g, GamePalette.UiBrass.b, 0.65f)
                        : new Color(GamePalette.UiParchment.r, GamePalette.UiParchment.g, GamePalette.UiParchment.b, 0.28f);
                    img.raycastTarget = false;
                }
            }

            if (NeedleRect != null && NeedleRect.Find("PointerCap") == null)
            {
                UIThemeFactory.CreateIcon("PointerCap", NeedleRect, UIThemeFactory.GetPointerDownSprite(),
                    GamePalette.Marigold, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.15f),
                    new Vector2(0f, 3f), new Vector2(20f, 16f));
            }

            if (ResultBadge == null && _rootRt != null)
            {
                var badge = UIThemeFactory.CreatePanel("ResultBadge", _rootRt, GamePalette.UiBrass,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 18f), new Vector2(216f, 40f), true, 12);
                UIThemeFactory.AddBrassBorder(badge, GamePalette.UiParchment, 2f, 12);
                ResultBadgeBg = badge.GetComponent<Image>();
                ResultBadgeText = UIThemeFactory.CreateText("BadgeText", badge, "KADAK!", 16, GamePalette.UiEspresso, TextAnchor.MiddleCenter, FontStyle.Bold);
                ResultBadge = badge.gameObject;
                ResultBadge.SetActive(false);
            }
        }

        public void Begin(Action<BrewQuality> onResult)
        {
            _callback = onResult;
            _running = true;
            _showingFeedback = false;
            _needleT = 0.08f;
            _dir = 1f;
            _openAnimT = 0f;
            _feedbackT = 0f;
            _centerT = UnityEngine.Random.Range(0.36f, 0.68f);

            if (GoodZoneRect != null)
            {
                GoodZoneRect.anchorMin = new Vector2(_centerT - 0.14f, 0.08f);
                GoodZoneRect.anchorMax = new Vector2(_centerT + 0.14f, 0.92f);
                GoodZoneRect.offsetMin = Vector2.zero;
                GoodZoneRect.offsetMax = Vector2.zero;
            }
            if (PerfectZoneRect != null)
            {
                PerfectZoneRect.anchorMin = new Vector2(_centerT - 0.055f, 0.04f);
                PerfectZoneRect.anchorMax = new Vector2(_centerT + 0.055f, 0.96f);
                PerfectZoneRect.offsetMin = Vector2.zero;
                PerfectZoneRect.offsetMax = Vector2.zero;
            }
            if (NeedleRect != null)
            {
                NeedleRect.anchorMin = new Vector2(_needleT, 0f);
                NeedleRect.anchorMax = new Vector2(_needleT, 1f);
                NeedleRect.anchoredPosition = Vector2.zero;
            }

            if (HeaderText != null)
            {
                HeaderText.text = "STOP IN GOLD FOR KADAK CHAI!";
                HeaderText.color = GamePalette.Marigold;
            }
            if (ResultBadge != null) ResultBadge.SetActive(false);
            if (TrackFlashOverlay != null)
            {
                var c = TrackFlashOverlay.color;
                c.a = 0f;
                TrackFlashOverlay.color = c;
            }
            if (_rootRt != null)
            {
                _rootRt.anchoredPosition = _basePanelPos;
                _rootRt.localScale = Vector3.one * 0.84f;
            }
            if (RootGroup != null) RootGroup.alpha = 0f;

            if (RootPanel != null) RootPanel.SetActive(true);
            if (PlayerInteractor.Instance != null) PlayerInteractor.Instance.IsUsingTimingNeedle = true;
        }

        private void Update()
        {
            if (!_running && !_showingFeedback) return;

            float dt = Time.unscaledDeltaTime;

            if (_running)
            {
                // Elastic pop-in
                if (_openAnimT < 1f)
                {
                    _openAnimT = Mathf.Min(1f, _openAnimT + dt / 0.16f);
                    float s = EaseOutBack(_openAnimT);
                    if (_rootRt != null) _rootRt.localScale = Vector3.one * Mathf.LerpUnclamped(0.84f, 1f, s);
                    if (RootGroup != null) RootGroup.alpha = Mathf.Clamp01(_openAnimT * 1.4f);
                }

                // Pulse gold sweet spot gently for crisp glanceability
                if (PerfectGlowImage != null)
                {
                    float pulse = 0.25f + Mathf.Sin(Time.unscaledTime * 8.5f) * 0.18f;
                    PerfectGlowImage.color = new Color(1f, 0.96f, 0.72f, pulse);
                }

                // Move needle using gameplay deltaTime so speed matches frame pacing
                _needleT += _dir * _speed * Time.deltaTime;
                if (_needleT >= 1f) { _needleT = 1f; _dir = -1f; }
                else if (_needleT <= 0f) { _needleT = 0f; _dir = 1f; }

                if (NeedleRect != null)
                {
                    NeedleRect.anchorMin = new Vector2(_needleT, 0f);
                    NeedleRect.anchorMax = new Vector2(_needleT, 1f);
                    NeedleRect.anchoredPosition = Vector2.zero;
                }

                var kb = Keyboard.current;
                var mouse = Mouse.current;
                bool hit = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame))
                        || (mouse != null && mouse.leftButton.wasPressedThisFrame);

                if (hit)
                {
                    float d = Mathf.Abs(_needleT - _centerT);
                    BrewQuality q = d <= 0.055f ? BrewQuality.Perfect
                                  : d <= 0.14f ? BrewQuality.Good
                                  : BrewQuality.Bad;
                    Finish(q);
                }
            }
            else if (_showingFeedback)
            {
                _feedbackT += dt;
                float u = Mathf.Clamp01(_feedbackT / _feedbackDuration);

                // Punch & settle
                if (_rootRt != null)
                {
                    if (_lastQuality == BrewQuality.Bad)
                    {
                        float decay = Mathf.Clamp01(1f - u * 2.2f);
                        float shake = Mathf.Sin(_feedbackT * 58f) * 9f * decay;
                        _rootRt.anchoredPosition = _basePanelPos + new Vector2(shake, 0f);
                        _rootRt.localScale = Vector3.one * Mathf.Lerp(0.97f, 1.0f, Mathf.Clamp01(u * 3f));
                    }
                    else
                    {
                        float punch = u < 0.18f
                            ? Mathf.Lerp(1.0f, _lastQuality == BrewQuality.Perfect ? 1.07f : 1.035f, u / 0.18f)
                            : Mathf.Lerp(_lastQuality == BrewQuality.Perfect ? 1.07f : 1.035f, 1.0f, Mathf.Clamp01((u - 0.18f) / 0.22f));
                        _rootRt.anchoredPosition = _basePanelPos;
                        _rootRt.localScale = Vector3.one * punch;
                    }
                }

                // Pop feedback badge above bar
                if (ResultBadge != null)
                {
                    float bp = Mathf.Clamp01(_feedbackT / 0.14f);
                    ResultBadge.transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.65f, 1.0f, EaseOutBack(bp));
                }

                // Track color flash fade
                if (TrackFlashOverlay != null)
                {
                    Color fc = TrackFlashOverlay.color;
                    fc.a = Mathf.Lerp(0.65f, 0f, Mathf.Clamp01(u * 1.9f));
                    TrackFlashOverlay.color = fc;
                }

                // Smooth fade out in final 35%
                if (RootGroup != null && u > 0.62f)
                {
                    RootGroup.alpha = Mathf.Clamp01(1f - (u - 0.62f) / 0.38f);
                }

                if (u >= 1f)
                {
                    _showingFeedback = false;
                    if (RootPanel != null) RootPanel.SetActive(false);
                    if (_rootRt != null)
                    {
                        _rootRt.anchoredPosition = _basePanelPos;
                        _rootRt.localScale = Vector3.one;
                    }
                }
            }
        }

        private void Finish(BrewQuality quality)
        {
            _running = false;
            _showingFeedback = true;
            _feedbackT = 0f;
            _lastQuality = quality;

            if (PlayerInteractor.Instance != null) PlayerInteractor.Instance.IsUsingTimingNeedle = false;

            // Configure juicy feedback badge!
            Color badgeBg, badgeText, flashCol;
            string label, header;
            switch (quality)
            {
                case BrewQuality.Perfect:
                    badgeBg = GamePalette.Marigold;
                    badgeText = GamePalette.UiEspresso;
                    flashCol = GamePalette.Marigold;
                    label = "KADAK!";
                    header = "PERFECT BREW  ·  GOLDEN BOIL";
                    break;
                case BrewQuality.Good:
                    badgeBg = GamePalette.UiSage;
                    badgeText = GamePalette.UiParchment;
                    flashCol = GamePalette.MintFresh;
                    label = "GOOD!";
                    header = "NICE & WARM  ·  READY TO POUR";
                    break;
                default:
                    badgeBg = GamePalette.UiVermilion;
                    badgeText = GamePalette.UiParchment;
                    flashCol = GamePalette.UiVermilion;
                    label = "BURNT!";
                    header = "TIMING MISSED  ·  WEAK / BURNT";
                    break;
            }

            if (HeaderText != null)
            {
                HeaderText.text = header;
                HeaderText.color = quality == BrewQuality.Perfect ? GamePalette.Marigold
                                 : quality == BrewQuality.Good ? GamePalette.MintFresh
                                 : GamePalette.UiVermilion;
            }
            if (ResultBadge != null)
            {
                ResultBadge.SetActive(true);
                ResultBadge.transform.localScale = Vector3.one * 0.65f;
            }
            if (ResultBadgeBg != null) ResultBadgeBg.color = badgeBg;
            if (ResultBadgeText != null)
            {
                ResultBadgeText.text = label;
                ResultBadgeText.color = badgeText;
            }
            if (ResultBadgeIcon != null)
            {
                ResultBadgeIcon.color = badgeText;
                ResultBadgeIcon.gameObject.SetActive(quality == BrewQuality.Perfect);
            }
            if (TrackFlashOverlay != null)
            {
                TrackFlashOverlay.color = new Color(flashCol.r, flashCol.g, flashCol.b, 0.65f);
            }

            // Trigger screen-edge vignette, hitstop, and FOV punch for unmistakable brew feel!
            if (quality == BrewQuality.Perfect)
            {
                GameJuiceFX.Instance?.PulseEdgeFlash(GamePalette.Marigold, 0.28f, 0.32f);
                GameJuiceFX.Instance?.Hitstop(0.032f, 0.10f);
                PlayerController.Instance?.PunchFov(2.8f);
                GameJuiceFX.Instance?.Shake(0.025f, 0.12f);
            }
            else if (quality == BrewQuality.Good)
            {
                GameJuiceFX.Instance?.PulseEdgeFlash(GamePalette.UiSage, 0.16f, 0.24f);
            }
            else
            {
                GameJuiceFX.Instance?.PulseEdgeFlash(GamePalette.UiVermilion, 0.32f, 0.34f);
                GameJuiceFX.Instance?.Shake(0.035f, 0.16f);
            }

            // Fire gameplay callback immediately so brewing stays snappy & zero-latency
            var cb = _callback;
            _callback = null;
            cb?.Invoke(quality);
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float xm1 = x - 1f;
            return 1f + c3 * xm1 * xm1 * xm1 + c1 * xm1 * xm1;
        }
    }
}
