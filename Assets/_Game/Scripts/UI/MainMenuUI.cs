using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;

namespace ChaiThela.UI
{
    /// <summary>
    /// Self-contained handcrafted "Chai Dusk" Main Menu & Settings modal for Ek Cup Aur.
    /// Renders on a dedicated Screen-Space Overlay Canvas (sortingOrder = 200, 1520x855),
    /// letting the live 3D Mumbai dusk crossroads breathe on the right while grounding
    /// a rich espresso & brass Title Card on the left.
    /// Single MonoBehaviour class matching filename (MainMenuUI.cs).
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        public static MainMenuUI Instance { get; private set; }

        [Header("Startup")]
        public bool ShowOnStart = true;

        public bool IsOpen { get; private set; }
        public bool IsSettingsOpen => _settingsOpen;

        // PlayerPrefs keys
        private const string PrefVolume = "ChaiDusk.MasterVolume";
        private const string PrefMouseSens = "ChaiDusk.MouseSensitivity";
        private const string PrefQuality = "ChaiDusk.GraphicsQuality";
        private const string PrefFreezeWait = "ChaiDusk.FreezeCustomerPatience";
        private const string PrefFreezeTime = "ChaiDusk.FreezeWorldTime";

        private const float DefaultBaseMouseSens = 0.14f;
        private const float MinSensMult = 0.4f;
        private const float MaxSensMult = 3.0f;

        // Cached canvas & panels
        private Canvas _canvas;
        private CanvasGroup _menuRootGroup;
        private RectTransform _titleCardRt;
        private GameObject _menuButtonsGroup;
        private GameObject _settingsBackdrop;
        private RectTransform _settingsCardRt;
        private CanvasGroup _settingsGroup;
        private Text _startButtonLabel;
        private Text _sceneBadgeLabel;
        private Image _emblemGlowImg;
        private RectTransform _emblemIconRt;

        // Settings widgets
        private Slider _volumeSlider;
        private Text _volumeValueText;
        private Slider _sensSlider;
        private Text _sensValueText;
        private readonly Image[] _qualitySegBgs = new Image[3];
        private readonly Text[] _qualitySegLabels = new Text[3];
        private readonly Image[] _qualitySegBorders = new Image[3];
        private ToggleVisual _freezeWaitToggle;
        private ToggleVisual _freezeTimeToggle;

        // State
        private bool _built;
        private bool _settingsOpen;
        private bool _hasStartedOnce;
        private bool _suppressAudio;
        private bool _pausedTimeScale;
        private float _previousTimeScale = 1f;
        private float _baseMouseSensitivity = DefaultBaseMouseSens;
        private bool _baseSensCaptured;

        private float _menuAnim;
        private float _settingsAnim;
        private Canvas _cachedHudCanvas;
        private bool _hidHudCanvas;

        // Current settings values
        private float _masterVolume = 0.85f;
        private float _mouseSensMult = 1.0f;
        private int _qualityTier = 2; // 0 = Low, 1 = Med, 2 = High
        private bool _freezeCustomerWait;
        private bool _freezeWorldTime;

        // Procedural textures owned by this component so they clean up cleanly
        private readonly List<Texture2D> _ownedTextures = new List<Texture2D>();
        private readonly List<Sprite> _ownedSprites = new List<Sprite>();
        private readonly List<HoverState> _hoverStates = new List<HoverState>();

        private sealed class HoverState
        {
            public RectTransform Rect;
            public Image Background;
            public Image Border;
            public Color BaseBg;
            public Color HoverBg;
            public Color PressBg;
            public Color BaseBorder;
            public Color HoverBorder;
            public float HoverScale;
            public bool Hovered;
            public bool Pressed;
            public float CurrentScale = 1f;
        }

        private sealed class ToggleVisual
        {
            public Image Track;
            public Image Border;
            public RectTransform Knob;
            public Text StateLabel;
            public bool Value;
            public float Anim;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            CaptureBaseMouseSensitivity();
            LoadSettings();
            BuildUI();
            SyncSettingsUI();
            ApplyAllSettings(savePrefs: false);
        }

        private void Start()
        {
            // Re-capture and re-apply in Start() in case PlayerController or EconomyDomain initialized after Awake
            CaptureBaseMouseSensitivity();
            ApplyAllSettings(savePrefs: false);

            if (ShowOnStart)
            {
                OpenMenu();
            }
            else
            {
                IsOpen = false;
                _settingsOpen = false;
                _menuAnim = 0f;
                _settingsAnim = 0f;
                SetCanvasVisible(false);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;

            if (_pausedTimeScale)
            {
                Time.timeScale = _previousTimeScale > 0.001f ? _previousTimeScale : 1f;
                _pausedTimeScale = false;
            }

            if (_hidHudCanvas && _cachedHudCanvas != null)
            {
                _cachedHudCanvas.enabled = true;
                _hidHudCanvas = false;
            }

            for (int i = 0; i < _ownedSprites.Count; i++)
            {
                if (_ownedSprites[i] != null) Destroy(_ownedSprites[i]);
            }
            _ownedSprites.Clear();

            for (int i = 0; i < _ownedTextures.Count; i++)
            {
                if (_ownedTextures[i] != null) Destroy(_ownedTextures[i]);
            }
            _ownedTextures.Clear();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (IsOpen)
            {
                var kb = Keyboard.current;
                if (kb != null && kb.escapeKey.wasPressedThisFrame)
                {
                    if (_settingsOpen) CloseSettings();
                    else if (_hasStartedOnce) StartGame();
                }

                // Gentle warm brass aura breathing on the chai kulhad crest
                if (_emblemGlowImg != null)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 1.45f);
                    Color c = GamePalette.Marigold;
                    c.a = Mathf.Lerp(0.14f, 0.28f, pulse);
                    _emblemGlowImg.color = c;
                }
                if (_emblemIconRt != null)
                {
                    float bob = Mathf.Sin(Time.unscaledTime * 1.8f) * 2.2f;
                    _emblemIconRt.anchoredPosition = new Vector2(0f, bob);
                }
            }

            // Smooth menu fade + gentle slide-in from left
            float targetMenu = IsOpen ? 1f : 0f;
            if (!Mathf.Approximately(_menuAnim, targetMenu))
            {
                _menuAnim = Mathf.MoveTowards(_menuAnim, targetMenu, dt * 5.2f);
                float ease = 1f - Mathf.Pow(1f - _menuAnim, 3f);
                if (_menuRootGroup != null)
                    _menuRootGroup.alpha = ease;
                if (_titleCardRt != null)
                    _titleCardRt.anchoredPosition = new Vector2(Mathf.Lerp(42f, 84f, ease), 0f);
                if (!IsOpen && _menuAnim <= 0.001f)
                    SetCanvasVisible(false);
            }

            // Smooth settings modal pop-in
            float targetSettings = (IsOpen && _settingsOpen) ? 1f : 0f;
            if (!Mathf.Approximately(_settingsAnim, targetSettings))
            {
                _settingsAnim = Mathf.MoveTowards(_settingsAnim, targetSettings, dt * 6.5f);
                float ease = 1f - Mathf.Pow(1f - _settingsAnim, 3f);
                if (_settingsGroup != null)
                    _settingsGroup.alpha = ease;
                if (_settingsCardRt != null)
                {
                    float sc = Mathf.Lerp(0.93f, 1.0f, ease);
                    _settingsCardRt.localScale = new Vector3(sc, sc, 1f);
                }
                if (!_settingsOpen && _settingsAnim <= 0.001f && _settingsBackdrop != null)
                    _settingsBackdrop.SetActive(false);
            }

            if (IsOpen)
            {
                UpdateHoverStates(dt);
                UpdateToggleAnimations(dt);
            }
        }

        // ==================== PUBLIC API ====================

        public void OpenMenu()
        {
            if (!_built) BuildUI();
            EnsureEventSystem();

            CaptureBaseMouseSensitivity();
            SyncFromLiveSystems();
            SyncSettingsUI();

            IsOpen = true;
            _settingsOpen = false;
            _settingsAnim = 0f;
            if (_settingsBackdrop != null) _settingsBackdrop.SetActive(false);
            if (_menuButtonsGroup != null) _menuButtonsGroup.SetActive(true);
            if (_startButtonLabel != null)
                _startButtonLabel.text = _hasStartedOnce ? "RESUME GAME" : "START GAME";
            if (_sceneBadgeLabel != null)
            {
                string phase = ChaiThela.World.TimeCycleController.Instance != null
                    ? ChaiThela.World.TimeCycleController.Instance.GetPhaseLabel().ToUpperInvariant()
                    : "DUSK";
                _sceneBadgeLabel.text = $"DADAR CROSSROADS  ·  {phase}";
            }

            SetCanvasVisible(true);
            if (_menuRootGroup != null)
            {
                _menuRootGroup.blocksRaycasts = true;
                _menuRootGroup.interactable = true;
            }
            if (_menuAnim <= 0.01f)
                _menuAnim = 0.01f;

            // Pause simulation safely while menu is open
            if (!_pausedTimeScale)
            {
                _previousTimeScale = Time.timeScale > 0.001f ? Time.timeScale : 1f;
                Time.timeScale = 0f;
                _pausedTimeScale = true;
            }

            // Hide HUD canvas cleanly so menu feels calm and uncluttered
            HideGameplayHud(true);

            // Unlock cursor and pause player controls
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
        }

        public void StartGame()
        {
            PlayClick();
            _hasStartedOnce = true;
            IsOpen = false;
            _settingsOpen = false;

            if (_menuRootGroup != null)
            {
                _menuRootGroup.blocksRaycasts = false;
                _menuRootGroup.interactable = false;
            }
            if (_settingsBackdrop != null)
                _settingsBackdrop.SetActive(false);

            // Restore simulation speed
            if (_pausedTimeScale)
            {
                Time.timeScale = _previousTimeScale > 0.001f ? _previousTimeScale : 1f;
                _pausedTimeScale = false;
            }
            else if (Time.timeScale <= 0.001f)
            {
                Time.timeScale = 1f;
            }

            // Re-enable gameplay HUD
            HideGameplayHud(false);

            // Re-apply latest settings in case gameplay systems spun up late
            ApplyAllSettings(savePrefs: true);

            // Return control & lock cursor for first-person play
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
        }

        public void OpenSettings()
        {
            if (!IsOpen) return;
            PlayClick();

            SyncFromLiveSystems();
            SyncSettingsUI();

            _settingsOpen = true;
            if (_settingsBackdrop != null)
            {
                _settingsBackdrop.SetActive(true);
                _settingsBackdrop.transform.SetAsLastSibling();
            }
            if (_settingsGroup != null)
            {
                _settingsGroup.blocksRaycasts = true;
                _settingsGroup.interactable = true;
            }
        }

        public void CloseSettings()
        {
            if (!_settingsOpen) return;
            PlayClick();
            _settingsOpen = false;
            if (_settingsGroup != null)
            {
                _settingsGroup.blocksRaycasts = false;
                _settingsGroup.interactable = false;
            }
            SaveSettings();
        }

        public void ExitGame()
        {
            PlayClick();
            SaveSettings();
            if (_pausedTimeScale)
            {
                Time.timeScale = _previousTimeScale > 0.001f ? _previousTimeScale : 1f;
                _pausedTimeScale = false;
            }
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ==================== SETTINGS PERSISTENCE ====================

        private void CaptureBaseMouseSensitivity()
        {
            if (_baseSensCaptured) return;
            if (PlayerController.Instance != null)
            {
                _baseMouseSensitivity = Mathf.Max(0.01f, PlayerController.Instance.MouseSensitivity);
                _baseSensCaptured = true;
            }
        }

        private void LoadSettings()
        {
            _masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefVolume, 0.85f));
            _mouseSensMult = Mathf.Clamp(PlayerPrefs.GetFloat(PrefMouseSens, 1.0f), MinSensMult, MaxSensMult);

            int defaultTier = InferTierFromCurrentQuality();
            _qualityTier = Mathf.Clamp(PlayerPrefs.GetInt(PrefQuality, defaultTier), 0, 2);

            _freezeCustomerWait = PlayerPrefs.GetInt(PrefFreezeWait, 0) == 1;
            _freezeWorldTime = PlayerPrefs.GetInt(PrefFreezeTime, 0) == 1;
        }

        private void SaveSettings()
        {
            PlayerPrefs.SetFloat(PrefVolume, _masterVolume);
            PlayerPrefs.SetFloat(PrefMouseSens, _mouseSensMult);
            PlayerPrefs.SetInt(PrefQuality, _qualityTier);
            PlayerPrefs.SetInt(PrefFreezeWait, _freezeCustomerWait ? 1 : 0);
            PlayerPrefs.SetInt(PrefFreezeTime, _freezeWorldTime ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void SyncFromLiveSystems()
        {
            if (EconomyDomain.Instance != null)
            {
                _freezeCustomerWait = EconomyDomain.Instance.FreezeCustomerPatience;
                _freezeWorldTime = EconomyDomain.Instance.FreezeWorldTime;
            }
        }

        private void ApplyAllSettings(bool savePrefs)
        {
            AudioListener.volume = _masterVolume;

            if (PlayerController.Instance != null)
                PlayerController.Instance.MouseSensitivity = _baseMouseSensitivity * _mouseSensMult;

            ApplyQualityTier(_qualityTier);

            if (EconomyDomain.Instance != null)
            {
                EconomyDomain.Instance.FreezeCustomerPatience = _freezeCustomerWait;
                EconomyDomain.Instance.FreezeWorldTime = _freezeWorldTime;
            }

            if (savePrefs) SaveSettings();
        }

        private static int InferTierFromCurrentQuality()
        {
            string[] names = QualitySettings.names;
            if (names == null || names.Length <= 1) return 2;
            int cur = QualitySettings.GetQualityLevel();
            if (names.Length == 2) return cur <= 0 ? 0 : 2;
            float norm = cur / (float)(names.Length - 1);
            if (norm < 0.34f) return 0;
            if (norm < 0.72f) return 1;
            return 2;
        }

        private static void ApplyQualityTier(int tier)
        {
            string[] names = QualitySettings.names;
            int count = names != null ? names.Length : 0;
            if (count <= 0) return;

            int idx;
            if (count == 1) idx = 0;
            else if (count == 2) idx = tier <= 0 ? 0 : 1;
            else if (tier <= 0) idx = 0;
            else if (tier == 1) idx = count / 2;
            else idx = count - 1;

            idx = Mathf.Clamp(idx, 0, count - 1);
            if (QualitySettings.GetQualityLevel() != idx)
                QualitySettings.SetQualityLevel(idx, true);
        }

        private void SyncSettingsUI()
        {
            _suppressAudio = true;

            if (_volumeSlider != null)
                _volumeSlider.SetValueWithoutNotify(_masterVolume);
            if (_volumeValueText != null)
                _volumeValueText.text = $"{Mathf.RoundToInt(_masterVolume * 100f)}%";

            if (_sensSlider != null)
                _sensSlider.SetValueWithoutNotify(_mouseSensMult);
            if (_sensValueText != null)
                _sensValueText.text = $"{_mouseSensMult:0.0}×";

            RefreshQualitySelectorUI();

            SetToggleVisualInstant(_freezeWaitToggle, _freezeCustomerWait);
            SetToggleVisualInstant(_freezeTimeToggle, _freezeWorldTime);

            _suppressAudio = false;
        }

        private void RefreshQualitySelectorUI()
        {
            for (int i = 0; i < 3; i++)
            {
                bool active = (i == _qualityTier);
                if (_qualitySegBgs[i] != null)
                    _qualitySegBgs[i].color = active ? GamePalette.Marigold : new Color(0f, 0f, 0f, 0f);
                if (_qualitySegBorders[i] != null)
                    _qualitySegBorders[i].color = active ? GamePalette.UiBrass : new Color(0f, 0f, 0f, 0f);
                if (_qualitySegLabels[i] != null)
                    _qualitySegLabels[i].color = active ? GamePalette.UiEspresso : GamePalette.UiParchmentDark;
            }
        }

        private void OnVolumeChanged(float v)
        {
            _masterVolume = Mathf.Clamp01(v);
            AudioListener.volume = _masterVolume;
            if (_volumeValueText != null)
                _volumeValueText.text = $"{Mathf.RoundToInt(_masterVolume * 100f)}%";
        }

        private void OnSensitivityChanged(float v)
        {
            _mouseSensMult = Mathf.Clamp(v, MinSensMult, MaxSensMult);
            if (PlayerController.Instance != null)
                PlayerController.Instance.MouseSensitivity = _baseMouseSensitivity * _mouseSensMult;
            if (_sensValueText != null)
                _sensValueText.text = $"{_mouseSensMult:0.0}×";
        }

        private void OnSelectQuality(int tier)
        {
            tier = Mathf.Clamp(tier, 0, 2);
            if (!_suppressAudio) PlayClick();
            _qualityTier = tier;
            ApplyQualityTier(_qualityTier);
            RefreshQualitySelectorUI();
            SaveSettings();
        }

        private void OnToggleFreezeWait()
        {
            PlayClick();
            _freezeCustomerWait = !_freezeCustomerWait;
            if (EconomyDomain.Instance != null)
                EconomyDomain.Instance.FreezeCustomerPatience = _freezeCustomerWait;
            if (_freezeWaitToggle != null)
                _freezeWaitToggle.Value = _freezeCustomerWait;
            SaveSettings();
        }

        private void OnToggleFreezeTime()
        {
            PlayClick();
            _freezeWorldTime = !_freezeWorldTime;
            if (EconomyDomain.Instance != null)
                EconomyDomain.Instance.FreezeWorldTime = _freezeWorldTime;
            if (_freezeTimeToggle != null)
                _freezeTimeToggle.Value = _freezeWorldTime;
            SaveSettings();
        }

        // ==================== UI HELPERS ====================

        private void SetCanvasVisible(bool visible)
        {
            if (_canvas != null)
                _canvas.enabled = visible;
        }

        private void HideGameplayHud(bool hide)
        {
            if (ApexItemPromptUI.Instance != null)
                ApexItemPromptUI.Instance.SetSuppressed(hide);

            if (hide)
            {
                if (PrototypeUIController.Instance != null)
                {
                    var hud = PrototypeUIController.Instance.GetComponentInParent<Canvas>();
                    if (hud != null && hud != _canvas && hud.enabled)
                    {
                        _cachedHudCanvas = hud;
                        _cachedHudCanvas.enabled = false;
                        _hidHudCanvas = true;
                    }
                }
            }
            else
            {
                if (_hidHudCanvas && _cachedHudCanvas != null)
                {
                    _cachedHudCanvas.enabled = true;
                    _hidHudCanvas = false;
                }
                else if (PrototypeUIController.Instance != null)
                {
                    var hud = PrototypeUIController.Instance.GetComponentInParent<Canvas>();
                    if (hud != null && hud != _canvas)
                        hud.enabled = true;
                }
            }
        }

        private void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var existing = FindAnyObjectByType<EventSystem>();
            if (existing != null) return;

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }

        private void PlayClick()
        {
            if (_suppressAudio) return;
            ProceduralAudioBank.Instance?.PlayClick();
        }

        // ==================== PROCEDURAL UI CONSTRUCTION ====================

        private void BuildUI()
        {
            if (_built) return;
            _built = true;

            _canvas = GetComponent<Canvas>();
            if (_canvas == null) _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 200;

            var scaler = GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1520f, 855f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            if (GetComponent<GraphicRaycaster>() == null)
                gameObject.AddComponent<GraphicRaycaster>();

            _menuRootGroup = GetComponent<CanvasGroup>();
            if (_menuRootGroup == null) _menuRootGroup = gameObject.AddComponent<CanvasGroup>();

            // 1. Subtle warm espresso gradient veil on left side letting the live 3D dusk crossroads breathe on the right!
            BuildAtmosphereBackdrop(transform);

            // 2. Handcrafted Espresso & Brass Title Card (left-anchored editorial composition)
            BuildTitleCard(transform);

            // 3. Minimal right-bottom corner ambient credit badge (whisper-quiet, frames the live scene)
            BuildCornerSceneBadge(transform);

            // 4. Sleek centered Parchment/Espresso Settings Modal
            BuildSettingsModal(transform);
        }

        private void BuildAtmosphereBackdrop(Transform parent)
        {
            // Left-to-right warm espresso scrim
            var veilGo = new GameObject("DuskEspressoVeil", typeof(RectTransform), typeof(Image));
            veilGo.transform.SetParent(parent, false);
            var vrt = veilGo.GetComponent<RectTransform>();
            vrt.anchorMin = Vector2.zero;
            vrt.anchorMax = Vector2.one;
            vrt.offsetMin = Vector2.zero;
            vrt.offsetMax = Vector2.zero;
            var vimg = veilGo.GetComponent<Image>();
            vimg.sprite = CreateLeftVeilSprite();
            vimg.color = Color.white;
            vimg.raycastTarget = true; // Absorbs stray clicks on background so world isn't poked behind menu

            // Subtle top & bottom cinema edge dusk tint
            var vigGo = new GameObject("DuskEdgeVignette", typeof(RectTransform), typeof(Image));
            vigGo.transform.SetParent(parent, false);
            var vigRt = vigGo.GetComponent<RectTransform>();
            vigRt.anchorMin = Vector2.zero;
            vigRt.anchorMax = Vector2.one;
            vigRt.offsetMin = Vector2.zero;
            vigRt.offsetMax = Vector2.zero;
            var vigImg = vigGo.GetComponent<Image>();
            vigImg.sprite = CreateVerticalVignetteSprite();
            vigImg.color = Color.white;
            vigImg.raycastTarget = false;
        }

        private void BuildTitleCard(Transform parent)
        {
            Color cardBg = new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.94f);
            _titleCardRt = UIThemeFactory.CreatePanel(
                "TitleCard", parent, cardBg,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(84f, 0f), new Vector2(468f, 688f),
                withShadow: true, radius: 22);
            UIThemeFactory.AddBrassBorder(_titleCardRt, GamePalette.UiBrass, 2.4f, 22);

            // Soft inner hairline brass frame for handcrafted ledger feel
            var innerFrame = new GameObject("InnerLedgerFrame", typeof(RectTransform), typeof(Image));
            innerFrame.transform.SetParent(_titleCardRt, false);
            var ifRt = innerFrame.GetComponent<RectTransform>();
            ifRt.anchorMin = Vector2.zero;
            ifRt.anchorMax = Vector2.one;
            ifRt.offsetMin = new Vector2(12f, 12f);
            ifRt.offsetMax = new Vector2(-12f, -12f);
            var ifImg = innerFrame.GetComponent<Image>();
            ifImg.sprite = UIThemeFactory.GetBorderFrameSprite(14, 1);
            ifImg.type = Image.Type.Sliced;
            ifImg.color = new Color(GamePalette.UiBrass.r, GamePalette.UiBrass.g, GamePalette.UiBrass.b, 0.28f);
            ifImg.raycastTarget = false;

            // Subtle marigold corner top accent ribbon
            var topAccent = new GameObject("TopMarigoldAccent", typeof(RectTransform), typeof(Image));
            topAccent.transform.SetParent(_titleCardRt, false);
            var taRt = topAccent.GetComponent<RectTransform>();
            taRt.anchorMin = new Vector2(0.5f, 1f);
            taRt.anchorMax = new Vector2(0.5f, 1f);
            taRt.pivot = new Vector2(0.5f, 1f);
            taRt.anchoredPosition = new Vector2(0f, -1f);
            taRt.sizeDelta = new Vector2(148f, 4f);
            var taImg = topAccent.GetComponent<Image>();
            taImg.sprite = UIThemeFactory.GetPillSprite();
            taImg.type = Image.Type.Sliced;
            taImg.color = GamePalette.Marigold;
            taImg.raycastTarget = false;

            // Kulhad Chai Medallion Crest
            var crestRoot = new GameObject("ChaiCrest", typeof(RectTransform));
            crestRoot.transform.SetParent(_titleCardRt, false);
            var crestRt = crestRoot.GetComponent<RectTransform>();
            crestRt.anchorMin = crestRt.anchorMax = crestRt.pivot = new Vector2(0.5f, 1f);
            crestRt.anchoredPosition = new Vector2(0f, -34f);
            crestRt.sizeDelta = new Vector2(100f, 100f);

            var glowGo = new GameObject("AuraGlow", typeof(RectTransform), typeof(Image));
            glowGo.transform.SetParent(crestRt, false);
            var glowRt = glowGo.GetComponent<RectTransform>();
            glowRt.anchorMin = glowRt.anchorMax = glowRt.pivot = new Vector2(0.5f, 0.5f);
            glowRt.sizeDelta = new Vector2(138f, 138f);
            _emblemGlowImg = glowGo.GetComponent<Image>();
            _emblemGlowImg.sprite = CreateRadialGlowSprite();
            _emblemGlowImg.color = new Color(GamePalette.Marigold.r, GamePalette.Marigold.g, GamePalette.Marigold.b, 0.22f);
            _emblemGlowImg.raycastTarget = false;

            var discGo = new GameObject("MedallionDisc", typeof(RectTransform), typeof(Image));
            discGo.transform.SetParent(crestRt, false);
            var discRt = discGo.GetComponent<RectTransform>();
            discRt.anchorMin = discRt.anchorMax = discRt.pivot = new Vector2(0.5f, 0.5f);
            discRt.sizeDelta = new Vector2(86f, 86f);
            var discImg = discGo.GetComponent<Image>();
            discImg.sprite = UIThemeFactory.GetCircleSprite();
            discImg.color = GamePalette.TerracottaCup;
            discImg.raycastTarget = false;

            var discRingGo = new GameObject("MedallionRing", typeof(RectTransform), typeof(Image));
            discRingGo.transform.SetParent(crestRt, false);
            var drRt = discRingGo.GetComponent<RectTransform>();
            drRt.anchorMin = drRt.anchorMax = drRt.pivot = new Vector2(0.5f, 0.5f);
            drRt.sizeDelta = new Vector2(94f, 94f);
            var drImg = discRingGo.GetComponent<Image>();
            drImg.sprite = UIThemeFactory.GetBorderFrameSprite(32, 3);
            drImg.type = Image.Type.Sliced;
            drImg.color = GamePalette.UiBrass;
            drImg.raycastTarget = false;

            var cupIcon = UIThemeFactory.CreateIcon(
                "KulhadIcon", crestRt, UIThemeFactory.GetCupIconSprite(), GamePalette.UiParchment,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(54f, 54f));
            _emblemIconRt = cupIcon.rectTransform;

            // Small Marigold Tagline
            UIThemeFactory.CreateFixedText(
                "Tagline", _titleCardRt,
                "MUMBAI CROSSROADS  ·  STREET SIMULATOR",
                12, GamePalette.Marigold,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -148f), new Vector2(410f, 24f),
                TextAnchor.MiddleCenter, FontStyle.Bold);

            // Bold Warm Title with crisp espresso drop shadow
            var titleText = UIThemeFactory.CreateFixedText(
                "Title", _titleCardRt,
                "EK CUP AUR",
                52, GamePalette.UiParchment,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -176f), new Vector2(420f, 66f),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            var titleShadow = titleText.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0.05f, 0.03f, 0.02f, 0.72f);
            titleShadow.effectDistance = new Vector2(0f, -3f);

            // Subtle Brass Divider Line with centered diamond
            var div = UIThemeFactory.CreateDivider("TitleDivider", _titleCardRt, GamePalette.UiBrass, Vector2.zero, 344f, true);
            div.anchorMin = div.anchorMax = div.pivot = new Vector2(0.5f, 1f);
            div.anchoredPosition = new Vector2(0f, -254f);

            // Warm flavor tagline
            UIThemeFactory.CreateFixedText(
                "FlavorLine", _titleCardRt,
                "Hot kadak chai, warm dusk lanterns & honest street hustle.",
                14, GamePalette.UiParchmentDark,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -274f), new Vector2(368f, 42f),
                TextAnchor.MiddleCenter, FontStyle.Italic);

            // Button Stack
            _menuButtonsGroup = new GameObject("ButtonsStack", typeof(RectTransform));
            _menuButtonsGroup.transform.SetParent(_titleCardRt, false);
            var bsRt = _menuButtonsGroup.GetComponent<RectTransform>();
            bsRt.anchorMin = bsRt.anchorMax = bsRt.pivot = new Vector2(0.5f, 1f);
            bsRt.anchoredPosition = new Vector2(0f, -344f);
            bsRt.sizeDelta = new Vector2(364f, 224f);

            // Primary CTA: START GAME (Marigold / Brass)
            var startBtn = CreateMenuButton(
                "StartGameButton", _menuButtonsGroup.transform, "START GAME",
                baseBg: GamePalette.Marigold,
                hoverBg: GamePalette.Hex("#FFCA54"),
                pressBg: GamePalette.Saffron,
                baseBorder: GamePalette.Hex("#FFE08F"),
                hoverBorder: GamePalette.UiParchment,
                textColor: GamePalette.UiEspresso,
                pos: new Vector2(0f, 70f),
                size: new Vector2(356f, 62f),
                fontSize: 21,
                borderThickness: 2.2f,
                hoverScale: 1.032f,
                withShadow: true,
                out _startButtonLabel);
            startBtn.onClick.AddListener(StartGame);

            // Secondary Button: SETTINGS
            var settingsBtn = CreateMenuButton(
                "SettingsButton", _menuButtonsGroup.transform, "SETTINGS",
                baseBg: GamePalette.UiEspressoSoft,
                hoverBg: GamePalette.Hex("#5B4237"),
                pressBg: GamePalette.UiEspresso,
                baseBorder: GamePalette.UiBrass,
                hoverBorder: GamePalette.Marigold,
                textColor: GamePalette.UiParchment,
                pos: new Vector2(0f, -6f),
                size: new Vector2(356f, 54f),
                fontSize: 17,
                borderThickness: 1.9f,
                hoverScale: 1.024f,
                withShadow: false,
                out _);
            settingsBtn.onClick.AddListener(OpenSettings);

            // Tertiary Button: EXIT
            var exitBtn = CreateMenuButton(
                "ExitButton", _menuButtonsGroup.transform, "EXIT",
                baseBg: GamePalette.Hex("#382521"),
                hoverBg: GamePalette.UiVermilion,
                pressBg: GamePalette.Hex("#A53823"),
                baseBorder: new Color(GamePalette.UiParchmentDark.r, GamePalette.UiParchmentDark.g, GamePalette.UiParchmentDark.b, 0.35f),
                hoverBorder: GamePalette.UiParchment,
                textColor: GamePalette.UiParchmentDark,
                pos: new Vector2(0f, -74f),
                size: new Vector2(356f, 48f),
                fontSize: 15,
                borderThickness: 1.5f,
                hoverScale: 1.02f,
                withShadow: false,
                out _);
            exitBtn.onClick.AddListener(ExitGame);

            // Footer Brass Hairline + Version Tag
            var footDiv = UIThemeFactory.CreateDivider("FooterDivider", _titleCardRt, new Color(GamePalette.UiBrass.r, GamePalette.UiBrass.g, GamePalette.UiBrass.b, 0.65f), Vector2.zero, 344f, false);
            footDiv.anchorMin = footDiv.anchorMax = footDiv.pivot = new Vector2(0.5f, 0f);
            footDiv.anchoredPosition = new Vector2(0f, 66f);

            UIThemeFactory.CreateFixedText(
                "VersionTag", _titleCardRt,
                "PLAYABLE PROTOTYPE  ·  v0.4",
                11, new Color(GamePalette.UiParchmentDark.r, GamePalette.UiParchmentDark.g, GamePalette.UiParchmentDark.b, 0.72f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 34f), new Vector2(340f, 22f),
                TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        private void BuildCornerSceneBadge(Transform parent)
        {
            var badge = UIThemeFactory.CreatePanel(
                "SceneAmbientBadge", parent,
                new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.72f),
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-36f, 30f), new Vector2(268f, 42f),
                withShadow: true, radius: 21);
            badge.GetComponent<Image>().raycastTarget = false;
            UIThemeFactory.AddBrassBorder(badge, new Color(GamePalette.UiBrass.r, GamePalette.UiBrass.g, GamePalette.UiBrass.b, 0.55f), 1.4f, 21);

            var dot = new GameObject("LiveDot", typeof(RectTransform), typeof(Image));
            dot.transform.SetParent(badge, false);
            var drt = dot.GetComponent<RectTransform>();
            drt.anchorMin = drt.anchorMax = drt.pivot = new Vector2(0f, 0.5f);
            drt.anchoredPosition = new Vector2(18f, 0f);
            drt.sizeDelta = new Vector2(9f, 9f);
            var dimg = dot.GetComponent<Image>();
            dimg.sprite = UIThemeFactory.GetCircleSprite();
            dimg.color = GamePalette.Marigold;
            dimg.raycastTarget = false;

            _sceneBadgeLabel = UIThemeFactory.CreateFixedText(
                "BadgeLabel", badge,
                "DADAR CROSSROADS  ·  DUSK",
                11, GamePalette.UiParchment,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(36f, 0f), new Vector2(-46f, 24f),
                TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        private void BuildSettingsModal(Transform parent)
        {
            // Fullscreen soft espresso dimmer behind Settings card
            _settingsBackdrop = new GameObject("SettingsBackdrop", typeof(RectTransform), typeof(Image));
            _settingsBackdrop.transform.SetParent(parent, false);
            var bdRt = _settingsBackdrop.GetComponent<RectTransform>();
            bdRt.anchorMin = Vector2.zero;
            bdRt.anchorMax = Vector2.one;
            bdRt.offsetMin = Vector2.zero;
            bdRt.offsetMax = Vector2.zero;
            var bdImg = _settingsBackdrop.GetComponent<Image>();
            bdImg.sprite = UIThemeFactory.GetWhiteSprite();
            bdImg.color = new Color(GamePalette.UiEspresso.r * 0.55f, GamePalette.UiEspresso.g * 0.5f, GamePalette.UiEspresso.b * 0.5f, 0.72f);
            bdImg.raycastTarget = true;

            _settingsGroup = _settingsBackdrop.AddComponent<CanvasGroup>();
            _settingsGroup.alpha = 0f;
            _settingsGroup.blocksRaycasts = false;
            _settingsGroup.interactable = false;

            // Main Espresso Frame
            _settingsCardRt = UIThemeFactory.CreatePanel(
                "SettingsModalCard", _settingsBackdrop.transform,
                new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.98f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(616f, 594f),
                withShadow: true, radius: 22);
            UIThemeFactory.AddBrassBorder(_settingsCardRt, GamePalette.UiBrass, 2.5f, 22);

            // Header Title
            UIThemeFactory.CreateFixedText(
                "SettingsTitle", _settingsCardRt,
                "SETTINGS",
                28, GamePalette.Marigold,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(36f, -24f), new Vector2(-120f, 38f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            UIThemeFactory.CreateFixedText(
                "SettingsSubtitle", _settingsCardRt,
                "AUDIO, CONTROLS & PROTOTYPE OPTIONS",
                11, GamePalette.UiParchmentDark,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(36f, -58f), new Vector2(-120f, 18f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            // Close 'X' button
            var closeBtn = UIThemeFactory.CreatePanel(
                "CloseSettingsX", _settingsCardRt,
                GamePalette.UiEspressoSoft,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -28f), new Vector2(40f, 40f),
                withShadow: false, radius: 12);
            var closeBorder = UIThemeFactory.AddBrassBorder(closeBtn, new Color(GamePalette.UiBrass.r, GamePalette.UiBrass.g, GamePalette.UiBrass.b, 0.55f), 1.5f, 12);
            UIThemeFactory.CreateIcon("XIcon", closeBtn, UIThemeFactory.GetCloseIconSprite(), GamePalette.UiParchment,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(18f, 18f));
            var cBtnComp = closeBtn.gameObject.AddComponent<Button>();
            cBtnComp.navigation = new Navigation { mode = Navigation.Mode.None };
            cBtnComp.targetGraphic = closeBtn.GetComponent<Image>();
            cBtnComp.transition = Selectable.Transition.None;
            cBtnComp.onClick.AddListener(CloseSettings);
            RegisterHover(closeBtn, closeBtn.GetComponent<Image>(), closeBorder,
                GamePalette.UiEspressoSoft, GamePalette.UiVermilion, GamePalette.Hex("#A53823"),
                new Color(GamePalette.UiBrass.r, GamePalette.UiBrass.g, GamePalette.UiBrass.b, 0.55f), GamePalette.UiParchment, 1.07f);

            // Warm Parchment Inner Content Sheet
            var sheet = UIThemeFactory.CreatePanel(
                "SettingsParchmentSheet", _settingsCardRt,
                GamePalette.UiParchment,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -92f), new Vector2(548f, 406f),
                withShadow: false, radius: 16);
            UIThemeFactory.AddBrassBorder(sheet, new Color(GamePalette.UiBrass.r, GamePalette.UiBrass.g, GamePalette.UiBrass.b, 0.72f), 1.6f, 16);

            // Section 1 Eyebrow
            UIThemeFactory.CreateFixedText(
                "SecGeneral", sheet,
                "GENERAL & CONTROLS",
                11, GamePalette.UiMutedText,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(26f, -18f), new Vector2(-52f, 20f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            // Row 1: Master Volume Slider (0% - 100%)
            _volumeSlider = BuildSliderRow(
                "VolumeRow", sheet,
                "Master Volume",
                yPos: -44f,
                min: 0f, max: 1f, initialValue: _masterVolume,
                out _volumeValueText);
            _volumeSlider.onValueChanged.AddListener(OnVolumeChanged);

            // Row 2: Mouse Sensitivity Slider (0.4x - 3.0x)
            _sensSlider = BuildSliderRow(
                "SensitivityRow", sheet,
                "Mouse Sensitivity",
                yPos: -108f,
                min: MinSensMult, max: MaxSensMult, initialValue: _mouseSensMult,
                out _sensValueText);
            _sensSlider.onValueChanged.AddListener(OnSensitivityChanged);

            // Row 3: Graphics Quality Segmented Selector (Low / Med / High)
            BuildQualityRow(sheet, yPos: -174f);

            // Subtle divider inside parchment card
            var midDiv = UIThemeFactory.CreateDivider("SheetDivider", sheet, new Color(GamePalette.UiBrass.r, GamePalette.UiBrass.g, GamePalette.UiBrass.b, 0.7f), Vector2.zero, 494f, true);
            midDiv.anchorMin = midDiv.anchorMax = midDiv.pivot = new Vector2(0.5f, 1f);
            midDiv.anchoredPosition = new Vector2(0f, -242f);

            // Section 2: PROTOTYPE TESTING pill badge
            var testPill = UIThemeFactory.CreatePanel(
                "PrototypeTestingBadge", sheet,
                GamePalette.UiEspresso,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(26f, -260f), new Vector2(168f, 24f),
                withShadow: false, radius: 12);
            testPill.GetComponent<Image>().raycastTarget = false;
            UIThemeFactory.AddBrassBorder(testPill, GamePalette.Saffron, 1.2f, 12);
            UIThemeFactory.CreateText("Txt", testPill, "PROTOTYPE TESTING", 10, GamePalette.Marigold, TextAnchor.MiddleCenter, FontStyle.Bold);

            // Testing Toggle 1: Freeze Customer Wait
            _freezeWaitToggle = BuildToggleRow(
                "FreezeWaitRow", sheet,
                "Freeze Customer Wait",
                "Keeps customer patience bars paused while testing.",
                yPos: -292f,
                onClick: OnToggleFreezeWait);

            // Testing Toggle 2: Freeze World Time
            _freezeTimeToggle = BuildToggleRow(
                "FreezeTimeRow", sheet,
                "Freeze World Time",
                "Holds the dusk clock steady for lighting & stall tests.",
                yPos: -346f,
                onClick: OnToggleFreezeTime);

            // Footer: ESC keycap hint + BACK button
            var escBadge = UIThemeFactory.CreateKeycapBadge(
                "EscHintKeycap", _settingsCardRt, "ESC",
                GamePalette.UiParchment, GamePalette.UiEspresso,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0.5f),
                new Vector2(36f, 48f), new Vector2(44f, 26f), fontSize: 10);
            escBadge.GetComponent<Image>().raycastTarget = false;
            UIThemeFactory.CreateFixedText(
                "EscHintText", _settingsCardRt,
                "Return to menu  ·  Auto-saved",
                12, GamePalette.UiParchmentDark,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0.5f),
                new Vector2(90f, 48f), new Vector2(280f, 24f),
                TextAnchor.MiddleLeft, FontStyle.Normal);

            var backBtn = CreateMenuButton(
                "BackButton", _settingsCardRt, "BACK",
                baseBg: GamePalette.Marigold,
                hoverBg: GamePalette.Hex("#FFCA54"),
                pressBg: GamePalette.Saffron,
                baseBorder: GamePalette.Hex("#FFE08F"),
                hoverBorder: GamePalette.UiParchment,
                textColor: GamePalette.UiEspresso,
                pos: new Vector2(0f, 0f),
                size: new Vector2(168f, 46f),
                fontSize: 16,
                borderThickness: 2f,
                hoverScale: 1.035f,
                withShadow: false,
                out _);
            var backRt = backBtn.GetComponent<RectTransform>();
            backRt.anchorMin = backRt.anchorMax = new Vector2(1f, 0f);
            backRt.pivot = new Vector2(1f, 0.5f);
            backRt.anchoredPosition = new Vector2(-34f, 48f);
            backBtn.onClick.AddListener(CloseSettings);

            _settingsBackdrop.SetActive(false);
        }

        private Slider BuildSliderRow(string name, Transform parent, string label, float yPos, float min, float max, float initialValue, out Text valueText)
        {
            var row = new GameObject(name, typeof(RectTransform));
            row.transform.SetParent(parent, false);
            var rrt = row.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0f, 1f);
            rrt.anchorMax = new Vector2(1f, 1f);
            rrt.pivot = new Vector2(0.5f, 1f);
            rrt.anchoredPosition = new Vector2(0f, yPos);
            rrt.sizeDelta = new Vector2(-52f, 54f);

            UIThemeFactory.CreateFixedText(
                "Label", rrt, label, 15, GamePalette.UiEspresso,
                new Vector2(0f, 1f), new Vector2(0.65f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 0f), new Vector2(0f, 24f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            // Numeric readout pill
            var valPill = UIThemeFactory.CreatePanel(
                "ValuePill", rrt,
                GamePalette.UiEspressoSoft,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, 0f), new Vector2(72f, 24f),
                withShadow: false, radius: 10);
            valPill.GetComponent<Image>().raycastTarget = false;
            valueText = UIThemeFactory.CreateText("Val", valPill, "", 13, GamePalette.Marigold, TextAnchor.MiddleCenter, FontStyle.Bold);

            // Slider Root
            var sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(rrt, false);
            var sRt = sliderGo.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0f);
            sRt.anchorMax = new Vector2(1f, 0f);
            sRt.pivot = new Vector2(0.5f, 0.5f);
            sRt.anchoredPosition = new Vector2(0f, 14f);
            sRt.sizeDelta = new Vector2(0f, 26f);

            // Recessed track
            var trackGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
            trackGo.transform.SetParent(sRt, false);
            var trRt = trackGo.GetComponent<RectTransform>();
            trRt.anchorMin = new Vector2(0f, 0.5f);
            trRt.anchorMax = new Vector2(1f, 0.5f);
            trRt.pivot = new Vector2(0.5f, 0.5f);
            trRt.sizeDelta = new Vector2(0f, 12f);
            var trImg = trackGo.GetComponent<Image>();
            trImg.sprite = UIThemeFactory.GetTrackSprite();
            trImg.type = Image.Type.Sliced;
            trImg.color = GamePalette.UiParchmentDark;

            // Fill Area
            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(sRt, false);
            var faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.5f);
            faRt.anchorMax = new Vector2(1f, 0.5f);
            faRt.pivot = new Vector2(0.5f, 0.5f);
            faRt.offsetMin = new Vector2(2f, -5f);
            faRt.offsetMax = new Vector2(-2f, 5f);

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(fillArea.transform, false);
            var fRt = fillGo.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.sizeDelta = Vector2.zero;
            var fImg = fillGo.GetComponent<Image>();
            fImg.sprite = UIThemeFactory.GetPillSprite();
            fImg.type = Image.Type.Sliced;
            fImg.color = GamePalette.UiBrass;

            // Handle Area
            var handleArea = new GameObject("HandleSlideArea", typeof(RectTransform));
            handleArea.transform.SetParent(sRt, false);
            var haRt = handleArea.GetComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(11f, 0f);
            haRt.offsetMax = new Vector2(-11f, 0f);

            var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleGo.transform.SetParent(handleArea.transform, false);
            var hRt = handleGo.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(22f, 0f);
            var hImg = handleGo.GetComponent<Image>();
            hImg.sprite = UIThemeFactory.GetCircleSprite();
            hImg.preserveAspect = true;
            hImg.color = GamePalette.UiEspresso;
            UIThemeFactory.AddSoftDropShadow(hRt, -2f, 0.35f);

            var handleDot = new GameObject("HandleBrassCenter", typeof(RectTransform), typeof(Image));
            handleDot.transform.SetParent(hRt, false);
            var hdRt = handleDot.GetComponent<RectTransform>();
            hdRt.anchorMin = hdRt.anchorMax = hdRt.pivot = new Vector2(0.5f, 0.5f);
            hdRt.sizeDelta = new Vector2(12f, 12f);
            var hdImg = handleDot.GetComponent<Image>();
            hdImg.sprite = UIThemeFactory.GetCircleSprite();
            hdImg.color = GamePalette.Marigold;
            hdImg.raycastTarget = false;

            var slider = sliderGo.GetComponent<Slider>();
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = false;
            slider.fillRect = fRt;
            slider.handleRect = hRt;
            slider.targetGraphic = hImg;
            slider.SetValueWithoutNotify(initialValue);

            var colors = slider.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.06f, 0.94f, 1f);
            colors.pressedColor = GamePalette.UiEspressoSoft;
            slider.colors = colors;

            return slider;
        }

        private void BuildQualityRow(Transform parent, float yPos)
        {
            var row = new GameObject("GraphicsQualityRow", typeof(RectTransform));
            row.transform.SetParent(parent, false);
            var rrt = row.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0f, 1f);
            rrt.anchorMax = new Vector2(1f, 1f);
            rrt.pivot = new Vector2(0.5f, 1f);
            rrt.anchoredPosition = new Vector2(0f, yPos);
            rrt.sizeDelta = new Vector2(-52f, 50f);

            UIThemeFactory.CreateFixedText(
                "Label", rrt, "Graphics Quality", 15, GamePalette.UiEspresso,
                new Vector2(0f, 0.5f), new Vector2(0.45f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(0f, 28f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            // Recessed segmented selector shell
            var shell = new GameObject("QualityTrack", typeof(RectTransform), typeof(Image));
            shell.transform.SetParent(rrt, false);
            var shRt = shell.GetComponent<RectTransform>();
            shRt.anchorMin = new Vector2(1f, 0.5f);
            shRt.anchorMax = new Vector2(1f, 0.5f);
            shRt.pivot = new Vector2(1f, 0.5f);
            shRt.anchoredPosition = Vector2.zero;
            shRt.sizeDelta = new Vector2(264f, 40f);
            var shImg = shell.GetComponent<Image>();
            shImg.sprite = UIThemeFactory.GetTrackSprite();
            shImg.type = Image.Type.Sliced;
            shImg.color = GamePalette.UiEspresso;
            UIThemeFactory.AddBrassBorder(shRt, new Color(GamePalette.UiBrass.r, GamePalette.UiBrass.g, GamePalette.UiBrass.b, 0.45f), 1.3f, 12);

            string[] labels = { "LOW", "MED", "HIGH" };
            float segW = 84f;
            float startX = -segW;
            for (int i = 0; i < 3; i++)
            {
                int capturedTier = i;
                var segRt = UIThemeFactory.CreatePanel(
                    $"Quality_{labels[i]}", shRt,
                    new Color(0f, 0f, 0f, 0f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(startX + i * segW, 0f), new Vector2(segW - 4f, 32f),
                    withShadow: false, radius: 9);
                var segImg = segRt.GetComponent<Image>();
                var segBorder = UIThemeFactory.AddBrassBorder(segRt, new Color(0f, 0f, 0f, 0f), 1.2f, 9);
                var segLbl = UIThemeFactory.CreateText("Lbl", segRt, labels[i], 13, GamePalette.UiParchmentDark, TextAnchor.MiddleCenter, FontStyle.Bold);

                var btn = segRt.gameObject.AddComponent<Button>();
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                btn.targetGraphic = segImg;
                btn.transition = Selectable.Transition.ColorTint;
                var cols = btn.colors;
                cols.normalColor = Color.white;
                cols.highlightedColor = new Color(1.08f, 1.05f, 0.96f, 1f);
                cols.pressedColor = new Color(0.88f, 0.82f, 0.72f, 1f);
                btn.colors = cols;
                btn.onClick.AddListener(() => OnSelectQuality(capturedTier));

                _qualitySegBgs[i] = segImg;
                _qualitySegBorders[i] = segBorder;
                _qualitySegLabels[i] = segLbl;
            }
        }

        private ToggleVisual BuildToggleRow(string name, Transform parent, string title, string subtitle, float yPos, UnityEngine.Events.UnityAction onClick)
        {
            var row = new GameObject(name, typeof(RectTransform));
            row.transform.SetParent(parent, false);
            var rrt = row.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0f, 1f);
            rrt.anchorMax = new Vector2(1f, 1f);
            rrt.pivot = new Vector2(0.5f, 1f);
            rrt.anchoredPosition = new Vector2(0f, yPos);
            rrt.sizeDelta = new Vector2(-52f, 48f);

            UIThemeFactory.CreateFixedText(
                "Title", rrt, title, 14, GamePalette.UiEspresso,
                new Vector2(0f, 1f), new Vector2(0.76f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, -2f), new Vector2(0f, 22f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            UIThemeFactory.CreateFixedText(
                "Sub", rrt, subtitle, 11, GamePalette.UiMutedText,
                new Vector2(0f, 0f), new Vector2(0.76f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 4f), new Vector2(0f, 18f),
                TextAnchor.MiddleLeft, FontStyle.Normal);

            // Tactile pill switch button
            var swRt = UIThemeFactory.CreatePanel(
                "Switch", rrt,
                GamePalette.UiEspressoSoft,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                Vector2.zero, new Vector2(78f, 32f),
                withShadow: false, radius: 16);
            var swImg = swRt.GetComponent<Image>();
            swImg.sprite = UIThemeFactory.GetPillSprite();
            swImg.type = Image.Type.Sliced;
            var swBorder = UIThemeFactory.AddBrassBorder(swRt, new Color(GamePalette.UiBrass.r, GamePalette.UiBrass.g, GamePalette.UiBrass.b, 0.45f), 1.3f, 16);

            var stateLbl = UIThemeFactory.CreateFixedText(
                "State", swRt, "OFF", 11, GamePalette.UiParchment,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(10f, 0f), new Vector2(-24f, 0f),
                TextAnchor.MiddleCenter, FontStyle.Bold);

            var knobGo = new GameObject("Knob", typeof(RectTransform), typeof(Image));
            knobGo.transform.SetParent(swRt, false);
            var kRt = knobGo.GetComponent<RectTransform>();
            kRt.anchorMin = kRt.anchorMax = kRt.pivot = new Vector2(0.5f, 0.5f);
            kRt.anchoredPosition = new Vector2(-22f, 0f);
            kRt.sizeDelta = new Vector2(24f, 24f);
            var kImg = knobGo.GetComponent<Image>();
            kImg.sprite = UIThemeFactory.GetCircleSprite();
            kImg.color = GamePalette.UiParchment;
            kImg.raycastTarget = false;
            UIThemeFactory.AddSoftDropShadow(kRt, -1.5f, 0.35f);

            var btn = swRt.gameObject.AddComponent<Button>();
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.targetGraphic = swImg;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(onClick);

            return new ToggleVisual
            {
                Track = swImg,
                Border = swBorder,
                Knob = kRt,
                StateLabel = stateLbl,
                Value = false,
                Anim = 0f
            };
        }

        private void SetToggleVisualInstant(ToggleVisual t, bool on)
        {
            if (t == null) return;
            t.Value = on;
            t.Anim = on ? 1f : 0f;
            ApplyToggleVisual(t);
        }

        private void ApplyToggleVisual(ToggleVisual t)
        {
            if (t == null) return;
            float a = t.Anim;
            if (t.Track != null)
            {
                Color sageDark = Color.Lerp(GamePalette.UiSage, GamePalette.UiEspresso, 0.22f);
                t.Track.color = Color.Lerp(GamePalette.UiEspressoSoft, sageDark, a);
            }
            if (t.Border != null)
                t.Border.color = Color.Lerp(new Color(GamePalette.UiBrass.r, GamePalette.UiBrass.g, GamePalette.UiBrass.b, 0.45f), GamePalette.UiParchment, a * 0.6f);
            if (t.Knob != null)
                t.Knob.anchoredPosition = new Vector2(Mathf.Lerp(-22f, 22f, a), 0f);
            if (t.StateLabel != null)
            {
                t.StateLabel.text = t.Value ? "ON" : "OFF";
                t.StateLabel.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(10f, -12f, a), 0f);
                t.StateLabel.color = t.Value ? GamePalette.UiParchment : GamePalette.UiParchmentDark;
            }
        }

        private void UpdateToggleAnimations(float dt)
        {
            AnimateToggle(_freezeWaitToggle, dt);
            AnimateToggle(_freezeTimeToggle, dt);
        }

        private void AnimateToggle(ToggleVisual t, float dt)
        {
            if (t == null) return;
            float target = t.Value ? 1f : 0f;
            if (Mathf.Approximately(t.Anim, target)) return;
            t.Anim = Mathf.MoveTowards(t.Anim, target, dt * 8.5f);
            ApplyToggleVisual(t);
        }

        private Button CreateMenuButton(
            string name, Transform parent, string label,
            Color baseBg, Color hoverBg, Color pressBg,
            Color baseBorder, Color hoverBorder, Color textColor,
            Vector2 pos, Vector2 size, int fontSize,
            float borderThickness, float hoverScale, bool withShadow,
            out Text labelText)
        {
            int radius = Mathf.Clamp(Mathf.RoundToInt(size.y * 0.25f), 10, 16);
            var rt = UIThemeFactory.CreatePanel(
                name, parent, baseBg,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                pos, size, withShadow, radius);
            var bgImg = rt.GetComponent<Image>();
            var borderImg = UIThemeFactory.AddBrassBorder(rt, baseBorder, borderThickness, radius);

            labelText = UIThemeFactory.CreateText("Label", rt, label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            labelText.rectTransform.offsetMin = new Vector2(14f, 2f);
            labelText.rectTransform.offsetMax = new Vector2(-14f, -2f);

            var btn = rt.gameObject.AddComponent<Button>();
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.targetGraphic = bgImg;
            btn.transition = Selectable.Transition.None;

            RegisterHover(rt, bgImg, borderImg, baseBg, hoverBg, pressBg, baseBorder, hoverBorder, hoverScale);
            return btn;
        }

        private void RegisterHover(
            RectTransform rt, Image bg, Image border,
            Color baseBg, Color hoverBg, Color pressBg,
            Color baseBorder, Color hoverBorder, float hoverScale)
        {
            var state = new HoverState
            {
                Rect = rt,
                Background = bg,
                Border = border,
                BaseBg = baseBg,
                HoverBg = hoverBg,
                PressBg = pressBg,
                BaseBorder = baseBorder,
                HoverBorder = hoverBorder,
                HoverScale = hoverScale
            };
            _hoverStates.Add(state);

            var trigger = rt.gameObject.GetComponent<EventTrigger>();
            if (trigger == null) trigger = rt.gameObject.AddComponent<EventTrigger>();

            AddTrigger(trigger, EventTriggerType.PointerEnter, _ => state.Hovered = true);
            AddTrigger(trigger, EventTriggerType.PointerExit, _ => { state.Hovered = false; state.Pressed = false; });
            AddTrigger(trigger, EventTriggerType.PointerDown, _ => state.Pressed = true);
            AddTrigger(trigger, EventTriggerType.PointerUp, _ => state.Pressed = false);
        }

        private static void AddTrigger(EventTrigger trigger, EventTriggerType type, UnityEngine.Events.UnityAction<BaseEventData> cb)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(cb);
            trigger.triggers.Add(entry);
        }

        private void UpdateHoverStates(float dt)
        {
            float speed = dt * 13f;
            for (int i = 0; i < _hoverStates.Count; i++)
            {
                var s = _hoverStates[i];
                if (s.Rect == null) continue;

                float targetScale = s.Pressed ? 0.975f : (s.Hovered ? s.HoverScale : 1f);
                s.CurrentScale = Mathf.Lerp(s.CurrentScale, targetScale, speed);
                s.Rect.localScale = new Vector3(s.CurrentScale, s.CurrentScale, 1f);

                Color targetBg = s.Pressed ? s.PressBg : (s.Hovered ? s.HoverBg : s.BaseBg);
                if (s.Background != null)
                    s.Background.color = Color.Lerp(s.Background.color, targetBg, speed);

                Color targetBorder = (s.Hovered || s.Pressed) ? s.HoverBorder : s.BaseBorder;
                if (s.Border != null)
                    s.Border.color = Color.Lerp(s.Border.color, targetBorder, speed);
            }
        }

        // ==================== PROCEDURAL ATMOSPHERE SPRITES ====================

        private Sprite CreateLeftVeilSprite()
        {
            int w = 256, h = 4;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color deepEspresso = new Color(0.09f, 0.06f, 0.05f, 1f);
            Color warmUmber = new Color(0.16f, 0.11f, 0.08f, 1f);

            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                // Smooth editorial fade: solid warm dusk espresso on left, completely open past ~66% width
                float alpha;
                if (u < 0.28f)
                    alpha = Mathf.Lerp(0.84f, 0.62f, u / 0.28f);
                else if (u < 0.66f)
                {
                    float t = (u - 0.28f) / 0.38f;
                    alpha = 0.62f * Mathf.Pow(1f - t, 1.85f);
                }
                else
                {
                    alpha = 0f;
                }

                Color col = Color.Lerp(deepEspresso, warmUmber, Mathf.Clamp01(u * 1.4f));
                col.a = alpha;
                for (int y = 0; y < h; y++)
                    tex.SetPixel(x, y, col);
            }
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            _ownedTextures.Add(tex);
            _ownedSprites.Add(sp);
            return sp;
        }

        private Sprite CreateVerticalVignetteSprite()
        {
            int w = 4, h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color ink = new Color(0.08f, 0.05f, 0.04f, 1f);

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                float edge = Mathf.Max(Mathf.Clamp01(1f - v / 0.20f), Mathf.Clamp01((v - 0.80f) / 0.20f));
                float a = edge * edge * 0.42f;
                Color c = new Color(ink.r, ink.g, ink.b, a);
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, c);
            }
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            _ownedTextures.Add(tex);
            _ownedSprites.Add(sp);
            return sp;
        }

        private Sprite CreateRadialGlowSprite()
        {
            int s = 96;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            float r = s * 0.5f;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c) / r;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * a;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
            _ownedTextures.Add(tex);
            _ownedSprites.Add(sp);
            return sp;
        }
    }
}
