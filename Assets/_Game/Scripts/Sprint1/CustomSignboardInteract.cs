using UnityEngine;
using UnityEngine.UI;
using ChaiThela.Core;
using ChaiThela.Gameplay;
using ChaiThela.UI;

namespace ChaiThela.Sprint1
{
    /// <summary>
    /// Interactive editable signboard & dynamic EK CUP AUR Chalkboard Menu.
    /// Press [E] to type custom text or choose from preset templates, and
    /// auto-updates live chai/snack prices from DynamicPricingDomain!
    /// </summary>
    public class CustomSignboardInteract : MonoBehaviour, IInteractable
    {
        public bool IsPriceBoard = true;
        public string CustomTitle = "EK CUP AUR";
        public string PromptLabel = "Chalkboard Menu";

        private static readonly string[] Templates =
        {
            "EK CUP AUR",
            "SHAHI CHAI TAPRI",
            "BOMBAY CUTTING CORNER",
            "MASTI ADRAK CHAI",
            "RAILWAY PLATFORM CHAI"
        };

        private Text _worldTitleText;
        private Text _worldLinesText;

        private static GameObject _editorModal;
        private static InputField _editorInput;
        private static CustomSignboardInteract _editingTarget;

        public string PromptTitle => PromptLabel;
        public string PromptAction => "[E] Customize Text / Templates";

        public bool CanInteract(PlayerInteractor interactor) => true;

        private void Start()
        {
            EnsureWorldCanvas();
            RefreshWorldText();
            if (DynamicPricingDomain.Instance != null)
                DynamicPricingDomain.Instance.OnPriceChanged += HandlePriceChanged;
        }

        private void HandlePriceChanged(MenuPriceItem _, int __) => RefreshWorldText();

        private void OnDestroy()
        {
            if (DynamicPricingDomain.Instance != null)
                DynamicPricingDomain.Instance.OnPriceChanged -= HandlePriceChanged;
        }

        private void EnsureWorldCanvas()
        {
            var existing = transform.Find("DynamicBoardCanvas");
            if (existing != null) return;

            var cgo = new GameObject("DynamicBoardCanvas");
            cgo.transform.SetParent(transform, false);
            cgo.transform.localPosition = IsPriceBoard ? new Vector3(0f, 0.56f, 0.25f) : new Vector3(0f, 0f, -0.05f);
            cgo.transform.localRotation = Quaternion.identity;
            cgo.transform.localScale = Vector3.one * 0.0028f;

            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var crt = cgo.GetComponent<RectTransform>();
            crt.sizeDelta = new Vector2(220f, 260f);

            var bg = cgo.AddComponent<Image>();
            bg.color = IsPriceBoard ? new Color(0.11f, 0.14f, 0.13f, 0.94f) : new Color(0.48f, 0.14f, 0.10f, 0.96f);

            _worldTitleText = UIThemeFactory.CreateText("BoardTitle", cgo.transform, CustomTitle, 24, GamePalette.Marigold, TextAnchor.MiddleCenter, FontStyle.Bold);
            var trt = _worldTitleText.rectTransform;
            trt.anchorMin = new Vector2(0.05f, 0.72f);
            trt.anchorMax = new Vector2(0.95f, 0.95f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            _worldLinesText = UIThemeFactory.CreateText("BoardLines", cgo.transform, "", 19, GamePalette.UiParchment, TextAnchor.MiddleCenter, FontStyle.Bold);
            var lrt = _worldLinesText.rectTransform;
            lrt.anchorMin = new Vector2(0.08f, 0.08f);
            lrt.anchorMax = new Vector2(0.92f, 0.70f);
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
        }

        public void RefreshWorldText()
        {
            if (_worldTitleText != null) _worldTitleText.text = CustomTitle;
            if (_worldLinesText == null) return;
            if (!IsPriceBoard)
            {
                _worldLinesText.text = "GARAM CHAI\nFRESH NASTA";
                return;
            }

            var dp = DynamicPricingDomain.Instance;
            int pCutting = dp != null ? dp.GetPrice(MenuPriceItem.CuttingChai) : 10;
            int pKulhad = dp != null ? dp.GetPrice(MenuPriceItem.KulhadChai) : 15;
            int pBun = dp != null ? dp.GetPrice(MenuPriceItem.BunMaska) : 25;
            int pSamosa = dp != null ? dp.GetPrice(MenuPriceItem.Samosa) : 15;
            _worldLinesText.text = $"CUTTING   ₹{pCutting}\nKULHAD    ₹{pKulhad}\nBUN MASKA ₹{pBun}\nSAMOSA    ₹{pSamosa}";
        }

        public void OnPrimaryInteract(PlayerInteractor interactor) => OpenEditor(this);
        public void OnSecondaryInteract(PlayerInteractor interactor) { }

        private static void OpenEditor(CustomSignboardInteract target)
        {
            _editingTarget = target;
            if (_editorModal == null) BuildEditorModal();
            _editorInput.text = target.CustomTitle;
            _editorModal.SetActive(true);
            if (PlayerController.Instance != null) PlayerController.Instance.ControlsLocked = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private static void CloseEditor()
        {
            if (_editorModal != null) _editorModal.SetActive(false);
            if (PlayerController.Instance != null) PlayerController.Instance.ControlsLocked = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private static void BuildEditorModal()
        {
            var cgo = new GameObject("SignboardEditorCanvas");
            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 160;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1520f, 855f);
            cgo.AddComponent<GraphicRaycaster>();
            _editorModal = cgo;

            var card = UIThemeFactory.CreatePanel("Card", cgo.transform, GamePalette.UiEspresso,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(420f, 290f), true, 14);
            var outline = card.gameObject.AddComponent<Outline>();
            outline.effectColor = GamePalette.UiBrass;
            outline.effectDistance = new Vector2(2f, -2f);

            UIThemeFactory.CreateText("Title", card, "CUSTOMIZE BOARD TEXT", 16, GamePalette.UiBrass, TextAnchor.MiddleCenter, FontStyle.Bold)
                .rectTransform.anchoredPosition = new Vector2(0f, 110f);

            var inpGo = new GameObject("Input", typeof(RectTransform), typeof(Image), typeof(InputField));
            inpGo.transform.SetParent(card, false);
            var irt = inpGo.GetComponent<RectTransform>();
            irt.sizeDelta = new Vector2(360f, 38f);
            irt.anchoredPosition = new Vector2(0f, 58f);
            inpGo.GetComponent<Image>().color = GamePalette.UiParchment;
            var inpText = UIThemeFactory.CreateText("Text", inpGo.transform, "", 15, GamePalette.UiEspresso, TextAnchor.MiddleLeft, FontStyle.Bold);
            inpText.rectTransform.offsetMin = new Vector2(10f, 2f);
            inpText.rectTransform.offsetMax = new Vector2(-10f, -2f);
            _editorInput = inpGo.GetComponent<InputField>();
            _editorInput.textComponent = inpText;
            _editorInput.characterLimit = 26;

            for (int i = 0; i < Templates.Length; i++)
            {
                string tpl = Templates[i];
                var bGo = new GameObject($"Tpl_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
                bGo.transform.SetParent(card, false);
                var brt = bGo.GetComponent<RectTransform>();
                brt.sizeDelta = new Vector2(174f, 28f);
                brt.anchoredPosition = new Vector2(i % 2 == 0 ? -92f : 92f, 10f - (i / 2) * 34f);
                bGo.GetComponent<Image>().color = new Color(0.28f, 0.20f, 0.16f, 1f);
                UIThemeFactory.CreateText("L", bGo.transform, tpl, 10, GamePalette.UiParchment, TextAnchor.MiddleCenter, FontStyle.Bold);
                bGo.GetComponent<Button>().onClick.AddListener(() => { _editorInput.text = tpl; });
            }

            var saveGo = new GameObject("SaveBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            saveGo.transform.SetParent(card, false);
            var srt = saveGo.GetComponent<RectTransform>();
            srt.sizeDelta = new Vector2(130f, 36f);
            srt.anchoredPosition = new Vector2(-74f, -104f);
            saveGo.GetComponent<Image>().color = GamePalette.UiSage;
            UIThemeFactory.CreateText("L", saveGo.transform, "APPLY", 13, GamePalette.UiParchment, TextAnchor.MiddleCenter, FontStyle.Bold);
            saveGo.GetComponent<Button>().onClick.AddListener(() =>
            {
                if (_editingTarget != null && !string.IsNullOrWhiteSpace(_editorInput.text))
                {
                    _editingTarget.CustomTitle = _editorInput.text.Trim().ToUpperInvariant();
                    _editingTarget.RefreshWorldText();
                }
                CloseEditor();
            });

            var cancelGo = new GameObject("CancelBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            cancelGo.transform.SetParent(card, false);
            var crt = cancelGo.GetComponent<RectTransform>();
            crt.sizeDelta = new Vector2(130f, 36f);
            crt.anchoredPosition = new Vector2(74f, -104f);
            cancelGo.GetComponent<Image>().color = GamePalette.UiVermilion;
            UIThemeFactory.CreateText("L", cancelGo.transform, "CANCEL", 13, GamePalette.UiParchment, TextAnchor.MiddleCenter, FontStyle.Bold);
            cancelGo.GetComponent<Button>().onClick.AddListener(CloseEditor);
        }
    }
}
