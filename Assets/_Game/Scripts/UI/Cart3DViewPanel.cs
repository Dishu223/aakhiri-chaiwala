using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using ChaiThela.Gameplay;

namespace ChaiThela.UI
{
    /// <summary>
    /// Dedicated Standalone 3D Cart View Menu Panel — completely separate from live gameplay!
    /// Accessible via top-right "3D Cart View [F9]" menu button or pressing [F9].
    /// Features interactive drag-to-orbit, scroll-to-zoom, Auto-Spin toggle, camera angle presets,
    /// and live Refresh Model button using Thela3DPreviewStudio's isolated off-screen stage.
    /// </summary>
    public class Cart3DViewPanel : MonoBehaviour
    {
        public static Cart3DViewPanel Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance._isOpen;

        private Canvas _canvas;
        private GameObject _menuButtonGo;
        private GameObject _modalRoot;
        private RawImage _viewportRaw;
        private Text _autoSpinBtnText;
        private bool _isOpen;
        private bool _prevControlsLocked;
        private bool _prevCursorFree;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var existing = FindFirstObjectByType<Cart3DViewPanel>();
            if (existing != null) { Instance = existing; return; }
            var go = new GameObject("[Cart3DViewPanel]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<Cart3DViewPanel>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureEventSystem();
            BuildUI();
        }

        private static bool IsMainMenuOpen()
        {
            return MainMenuUI.Instance != null && MainMenuUI.Instance.IsOpen;
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var existing = FindFirstObjectByType<EventSystem>();
            if (existing != null) return;
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }

        private void Update()
        {
            bool mainMenuOpen = IsMainMenuOpen();
            bool shouldShowButton = !mainMenuOpen && !_isOpen;
            if (_menuButtonGo != null && _menuButtonGo.activeSelf != shouldShowButton)
                _menuButtonGo.SetActive(shouldShowButton);

            var kb = Keyboard.current;
            if (kb == null) return;

            if (!mainMenuOpen && kb.f9Key.wasPressedThisFrame)
            {
                if (_isOpen) ClosePanel();
                else OpenPanel();
            }
            else if (_isOpen && kb.escapeKey.wasPressedThisFrame)
            {
                ClosePanel();
            }
        }

        public void OpenPanel()
        {
            if (_isOpen) return;
            _isOpen = true;
            EnsureEventSystem();

            if (PlayerController.Instance != null)
            {
                _prevControlsLocked = PlayerController.Instance.ControlsLocked;
                _prevCursorFree = PlayerController.Instance.IsCursorFree;
                PlayerController.Instance.ControlsLocked = true;
                PlayerController.Instance.SetCursorFree(true);
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            var studio = EnsureStudio();
            studio.EnsureInitialized(_viewportRaw);
            studio.SetActive(true);

            if (_menuButtonGo != null) _menuButtonGo.SetActive(false);
            if (_modalRoot != null) _modalRoot.SetActive(true);
            UpdateAutoSpinLabel();
        }

        public void ClosePanel()
        {
            if (!_isOpen) return;
            _isOpen = false;

            if (Thela3DPreviewStudio.Instance != null)
                Thela3DPreviewStudio.Instance.SetActive(false);

            if (_modalRoot != null) _modalRoot.SetActive(false);
            bool mainMenuOpen = IsMainMenuOpen();
            if (_menuButtonGo != null && !mainMenuOpen) _menuButtonGo.SetActive(true);

            if (!mainMenuOpen && PlayerController.Instance != null)
            {
                PlayerController.Instance.ControlsLocked = _prevControlsLocked;
                PlayerController.Instance.SetCursorFree(_prevCursorFree);
            }
        }

        private Thela3DPreviewStudio EnsureStudio()
        {
            if (Thela3DPreviewStudio.Instance != null) return Thela3DPreviewStudio.Instance;
            var go = new GameObject("Thela3DPreviewStudio");
            DontDestroyOnLoad(go);
            return go.AddComponent<Thela3DPreviewStudio>();
        }

        private void BuildUI()
        {
            var canvasGo = new GameObject("Cart3DViewCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 140;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // 1. Separate Top-Right Menu Setting Button: "3D Cart View [F9]"
            _menuButtonGo = CreateButton(canvasGo.transform, "3D Cart View [F9]", uiFont,
                new Color(0.14f, 0.18f, 0.26f, 0.92f), new Color(1f, 0.85f, 0.45f, 1f), 17, OpenPanel);
            var btnRt = _menuButtonGo.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.5f, 1f);
            btnRt.anchorMax = new Vector2(0.5f, 1f);
            btnRt.pivot = new Vector2(0.5f, 1f);
            btnRt.anchoredPosition = new Vector2(0f, -14f);
            btnRt.sizeDelta = new Vector2(205f, 40f);

            // 2. Full Dedicated Modal Panel (completely separate from live game)
            _modalRoot = new GameObject("Cart3DModalBackdrop");
            _modalRoot.transform.SetParent(canvasGo.transform, false);
            var backdropImg = _modalRoot.AddComponent<Image>();
            backdropImg.color = new Color(0.04f, 0.05f, 0.08f, 0.92f);
            StretchFull(_modalRoot.GetComponent<RectTransform>());

            var cardGo = new GameObject("Cart3DStudioCard");
            cardGo.transform.SetParent(_modalRoot.transform, false);
            var cardImg = cardGo.AddComponent<Image>();
            cardImg.color = new Color(0.11f, 0.12f, 0.16f, 0.98f);
            var cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(1140f, 800f);

            var titleGo = CreateLabel(cardGo.transform, "3D CART STUDIO  —  ISOLATED INSPECTION VIEW", uiFont, 24,
                new Color(1f, 0.86f, 0.48f, 1f), TextAnchor.MiddleLeft);
            var titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -14f);
            titleRt.sizeDelta = new Vector2(-48f, 38f);

            var hintGo = CreateLabel(cardGo.transform, "Drag viewport to orbit 360°  •  Scroll wheel to zoom  •  Press [F9] or [Esc] to return",
                uiFont, 15, new Color(0.75f, 0.78f, 0.85f, 1f), TextAnchor.MiddleLeft);
            var hintRt = hintGo.GetComponent<RectTransform>();
            hintRt.anchorMin = new Vector2(0f, 1f);
            hintRt.anchorMax = new Vector2(1f, 1f);
            hintRt.pivot = new Vector2(0.5f, 1f);
            hintRt.anchoredPosition = new Vector2(0f, -48f);
            hintRt.sizeDelta = new Vector2(-48f, 26f);

            var vpGo = new GameObject("StudioViewportRawImage");
            vpGo.transform.SetParent(cardGo.transform, false);
            _viewportRaw = vpGo.AddComponent<RawImage>();
            _viewportRaw.color = Color.white;
            var vpRt = vpGo.GetComponent<RectTransform>();
            vpRt.anchorMin = new Vector2(0.5f, 0.5f);
            vpRt.anchorMax = new Vector2(0.5f, 0.5f);
            vpRt.pivot = new Vector2(0.5f, 0.5f);
            vpRt.anchoredPosition = new Vector2(0f, 4f);
            vpRt.sizeDelta = new Vector2(1060f, 610f);
            vpGo.AddComponent<StudioViewportDragHandler>();

            var barGo = new GameObject("StudioToolbar", typeof(RectTransform));
            barGo.transform.SetParent(cardGo.transform, false);
            var barRt = barGo.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0.5f, 0f);
            barRt.anchorMax = new Vector2(0.5f, 0f);
            barRt.pivot = new Vector2(0.5f, 0f);
            barRt.anchoredPosition = new Vector2(0f, 20f);
            barRt.sizeDelta = new Vector2(1060f, 48f);

            var hlg = barGo.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            var spinBtn = CreateButton(barGo.transform, "Auto-Spin: ON", uiFont,
                new Color(0.20f, 0.34f, 0.24f, 1f), Color.white, 16, () =>
                {
                    var s = EnsureStudio();
                    s.AutoSpin = !s.AutoSpin;
                    UpdateAutoSpinLabel();
                });
            _autoSpinBtnText = spinBtn.GetComponentInChildren<Text>();

            CreateButton(barGo.transform, "Iso View", uiFont, new Color(0.20f, 0.23f, 0.30f, 1f), Color.white, 16,
                () => { EnsureStudio().SetPreset(145f, 24f, 1.0f); UpdateAutoSpinLabel(); });
            CreateButton(barGo.transform, "Front", uiFont, new Color(0.20f, 0.23f, 0.30f, 1f), Color.white, 16,
                () => { EnsureStudio().SetPreset(180f, 14f, 0.95f); UpdateAutoSpinLabel(); });
            CreateButton(barGo.transform, "Side", uiFont, new Color(0.20f, 0.23f, 0.30f, 1f), Color.white, 16,
                () => { EnsureStudio().SetPreset(90f, 16f, 1.0f); UpdateAutoSpinLabel(); });
            CreateButton(barGo.transform, "Top", uiFont, new Color(0.20f, 0.23f, 0.30f, 1f), Color.white, 16,
                () => { EnsureStudio().SetPreset(145f, 68f, 1.15f); UpdateAutoSpinLabel(); });
            CreateButton(barGo.transform, "Refresh Cart", uiFont, new Color(0.28f, 0.24f, 0.16f, 1f), new Color(1f, 0.88f, 0.55f, 1f), 16,
                () => EnsureStudio().RebuildClonedCart());
            CreateButton(barGo.transform, "Close [Esc]", uiFont, new Color(0.52f, 0.18f, 0.18f, 1f), Color.white, 16,
                ClosePanel);

            _modalRoot.SetActive(false);
        }

        private void UpdateAutoSpinLabel()
        {
            if (_autoSpinBtnText == null) return;
            bool spinning = Thela3DPreviewStudio.Instance != null && Thela3DPreviewStudio.Instance.AutoSpin;
            _autoSpinBtnText.text = spinning ? "Auto-Spin: ON" : "Auto-Spin: OFF";
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static GameObject CreateLabel(Transform parent, string text, Font font, int size, Color color, TextAnchor align)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.text = text;
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = FontStyle.Bold;
            return go;
        }

        private static GameObject CreateButton(Transform parent, string label, Font font, Color bg, Color fg, int fontSize, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject("Btn_" + label);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bg;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            var txtGo = new GameObject("Text");
            txtGo.transform.SetParent(go.transform, false);
            var t = txtGo.AddComponent<Text>();
            t.text = label;
            t.font = font;
            t.fontSize = fontSize;
            t.color = fg;
            t.alignment = TextAnchor.MiddleCenter;
            t.fontStyle = FontStyle.Bold;
            StretchFull(txtGo.GetComponent<RectTransform>());
            return go;
        }

        private class StudioViewportDragHandler : MonoBehaviour, IDragHandler, IScrollHandler
        {
            public void OnDrag(PointerEventData eventData)
            {
                if (Thela3DPreviewStudio.Instance != null)
                    Thela3DPreviewStudio.Instance.DragOrbit(eventData.delta);
            }

            public void OnScroll(PointerEventData eventData)
            {
                if (Thela3DPreviewStudio.Instance != null)
                    Thela3DPreviewStudio.Instance.ZoomStep(eventData.scrollDelta.y);
            }
        }
    }
}
