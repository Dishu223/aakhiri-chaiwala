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

        private Text _worldTitleTextA;
        private Text _worldLinesTextA;
        private Text _worldTitleTextB;
        private Text _worldLinesTextB;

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

        [ContextMenu("Create / Refresh Editable Chalkboard UI")]
        public void EnsureWorldCanvas()
        {
            // Preserve user-aligned DynamicBoardCanvas_A / DynamicBoardCanvas_B if already placed in Scene view!
            var existingA = transform.Find("DynamicBoardCanvas_A");
            if (existingA != null)
            {
                BindExistingFace(existingA, out _worldTitleTextA, out _worldLinesTextA);
            }
            else
            {
                BuildFace("DynamicBoardCanvas_A",
                    IsPriceBoard ? new Vector3(0f, 0.54f, 0.168f) : new Vector3(0f, 0f, -0.05f),
                    IsPriceBoard ? Quaternion.Euler(11f, 180f, 0f) : Quaternion.identity,
                    out _worldTitleTextA, out _worldLinesTextA);
            }

            if (IsPriceBoard)
            {
                var existingB = transform.Find("DynamicBoardCanvas_B");
                if (existingB != null)
                {
                    BindExistingFace(existingB, out _worldTitleTextB, out _worldLinesTextB);
                }
                else
                {
                    BuildFace("DynamicBoardCanvas_B",
                        new Vector3(0f, 0.54f, -0.168f),
                        Quaternion.Euler(11f, 0f, 0f),
                        out _worldTitleTextB, out _worldLinesTextB);
                }
            }
        }

        [ContextMenu("Snap UI Flush to Chalkboard Surface")]
        public void SnapUIToBoardSurface()
        {
            EnsureWorldCanvas();
            Transform vis = transform.Find("VisualModel");
            if (vis == null) vis = transform;

            var mfs = vis.GetComponentsInChildren<MeshFilter>(false);
            bool hasBounds = false;
            Bounds localB = default;
            for (int i = 0; i < mfs.Length; i++)
            {
                var mf = mfs[i];
                if (mf == null || mf.sharedMesh == null) continue;
                // Skip any UI canvas meshes
                if (mf.GetComponentInParent<Canvas>() != null) continue;
                Bounds mb = mf.sharedMesh.bounds;
                Vector3 c = mb.center;
                Vector3 e = mb.extents;
                for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 wp = mf.transform.TransformPoint(new Vector3(c.x + e.x * sx, c.y + e.y * sy, c.z + e.z * sz));
                    Vector3 lp = transform.InverseTransformPoint(wp);
                    if (!hasBounds) { localB = new Bounds(lp, Vector3.zero); hasBounds = true; }
                    else localB.Encapsulate(lp);
                }
            }

            if (!hasBounds) return;

            // Compute slate center & inset size (78% of outer wooden frame width, 64% of height centered on upper slate)
            float boardW = Mathf.Max(0.32f, localB.size.x * 0.78f);
            float boardH = Mathf.Max(0.42f, localB.size.y * 0.62f);
            float centerY = localB.min.y + localB.size.y * 0.56f;
            float halfDepth = Mathf.Max(0.03f, localB.extents.z);
            // Slight A-frame tilt (~9 deg) with 0.005m surface clearance so zero Z-fighting
            float leanDeg = IsPriceBoard ? 9f : 0f;
            float surfaceZ = (IsPriceBoard ? halfDepth * 0.52f : halfDepth) + 0.005f;

            ApplySnappedFace(transform.Find("DynamicBoardCanvas_A"),
                new Vector3(localB.center.x, centerY, localB.center.z + surfaceZ),
                Quaternion.Euler(leanDeg, 180f, 0f), boardW, boardH);

            if (IsPriceBoard)
            {
                ApplySnappedFace(transform.Find("DynamicBoardCanvas_B"),
                    new Vector3(localB.center.x, centerY, localB.center.z - surfaceZ),
                    Quaternion.Euler(leanDeg, 0f, 0f), boardW, boardH);
            }
            RefreshWorldText();
        }

        private static void ApplySnappedFace(Transform face, Vector3 localPos, Quaternion localRot, float worldW, float worldH)
        {
            if (face == null) return;
            var rt = face.GetComponent<RectTransform>();
#if UNITY_EDITOR
            UnityEditor.Undo.RecordObject(face, "Snap Chalkboard UI Flush");
            if (rt != null) UnityEditor.Undo.RecordObject(rt, "Snap Chalkboard UI Flush");
#endif
            face.localPosition = localPos;
            face.localRotation = localRot;
            const float canvasScale = 0.0024f;
            face.localScale = Vector3.one * canvasScale;
            if (rt != null)
                rt.sizeDelta = new Vector2(worldW / canvasScale, worldH / canvasScale);
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(face);
            if (rt != null) UnityEditor.EditorUtility.SetDirty(rt);
#endif
        }

        private static void BindExistingFace(Transform faceRoot, out Text titleOut, out Text linesOut)
        {
            var tTr = faceRoot.Find("BoardTitle");
            var lTr = faceRoot.Find("BoardLines");
            titleOut = tTr != null ? tTr.GetComponent<Text>() : null;
            linesOut = lTr != null ? lTr.GetComponent<Text>() : null;
        }

        private void BuildFace(string faceName, Vector3 localPos, Quaternion localRot, out Text titleOut, out Text linesOut)
        {
            var cgo = new GameObject(faceName);
            cgo.transform.SetParent(transform, false);
            cgo.transform.localPosition = localPos;
            cgo.transform.localRotation = localRot;
            cgo.transform.localScale = Vector3.one * 0.0024f;

            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var crt = cgo.GetComponent<RectTransform>();
            crt.sizeDelta = new Vector2(210f, 250f);

            var bg = cgo.AddComponent<Image>();
            bg.color = IsPriceBoard ? new Color(0.11f, 0.14f, 0.13f, 0.96f) : new Color(0.48f, 0.14f, 0.10f, 0.96f);

            titleOut = UIThemeFactory.CreateText("BoardTitle", cgo.transform, CustomTitle, 22, GamePalette.Marigold, TextAnchor.MiddleCenter, FontStyle.Bold);
            var trt = titleOut.rectTransform;
            trt.anchorMin = new Vector2(0.05f, 0.72f);
            trt.anchorMax = new Vector2(0.95f, 0.95f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            linesOut = UIThemeFactory.CreateText("BoardLines", cgo.transform, "", 18, GamePalette.UiParchment, TextAnchor.MiddleCenter, FontStyle.Bold);
            var lrt = linesOut.rectTransform;
            lrt.anchorMin = new Vector2(0.08f, 0.08f);
            lrt.anchorMax = new Vector2(0.92f, 0.70f);
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
        }

        public void RefreshWorldText()
        {
            string lines;
            if (!IsPriceBoard)
            {
                lines = "GARAM CHAI\nFRESH NASTA";
            }
            else
            {
                var dp = DynamicPricingDomain.Instance;
                int pCutting = dp != null ? dp.GetPrice(MenuPriceItem.CuttingChai) : 10;
                int pKulhad = dp != null ? dp.GetPrice(MenuPriceItem.KulhadChai) : 15;
                int pBun = dp != null ? dp.GetPrice(MenuPriceItem.BunMaska) : 25;
                int pSamosa = dp != null ? dp.GetPrice(MenuPriceItem.Samosa) : 15;
                lines = $"CUTTING   ₹{pCutting}\nKULHAD    ₹{pKulhad}\nBUN MASKA ₹{pBun}\nSAMOSA    ₹{pSamosa}";
            }

            if (_worldTitleTextA != null) _worldTitleTextA.text = CustomTitle;
            if (_worldLinesTextA != null) _worldLinesTextA.text = lines;
            if (_worldTitleTextB != null) _worldTitleTextB.text = CustomTitle;
            if (_worldLinesTextB != null) _worldLinesTextB.text = lines;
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
