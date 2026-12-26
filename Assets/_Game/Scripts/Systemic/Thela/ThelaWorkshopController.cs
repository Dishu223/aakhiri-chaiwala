using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.UI;

namespace ChaiThela.Systemic
{
    public enum ThelaChassisTier
    {
        WoodenCrate = 0,     // 65 kg base
        SteelWorkhorse = 1,  // 105 kg base
        BrassFlagship = 2    // 155 kg base
    }

    /// <summary>
    /// Juicy 3D Orbit "Thela Workshop" Mode with native Chai Dusk UIThemeFactory Canvas HUD!
    /// Press [B] when near your Thela to buy/switch 4-Tier Carts, upgrade wheels, unlock modular
    /// Frame Bay shelves (Big Shelf vs Multi-Tier Small Shelf), and customize awning cloth!
    /// </summary>
    public class ThelaWorkshopController : MonoBehaviour
    {
        [Header("Activation")]
        public float InteractDistance = 5.5f;
        public Vector3 OrbitFocusOffset = new Vector3(0f, 1.15f, 0f);
        public float OrbitDistance = 3.7f;
        public float MinOrbitDistance = 2.2f;
        public float MaxOrbitDistance = 5.6f;

        [Header("Cart State")]
        public ThelaChassisTier ChassisTier = ThelaChassisTier.WoodenCrate;
        public int ClothColorIndex = 0;

        [Header("Upgrade Pricing (INR)")]
        public int CycleWheelCostINR = 150;
        public int AutoWheelCostINR = 350;
        public int BigShelfCostINR = 120;
        public int MultiShelfCostINR = 180;

        [Header("Visual Hooks (Auto-discovered if left empty)")]
        public ThelaLoadAndWobbleController LoadController;
        public List<ThelaFrameBay> FrameBays = new List<ThelaFrameBay>();
        public List<Renderer> ClothRenderers = new List<Renderer>();
        public List<Renderer> ChassisRenderers = new List<Renderer>();
        public List<Transform> WheelTransforms = new List<Transform>();

        public bool IsOpen { get; private set; }

        private readonly HashSet<WheelTier> _ownedWheels = new HashSet<WheelTier> { WheelTier.WoodenSpoked };
        private readonly HashSet<string> _ownedBayModes = new HashSet<string>();

        private Camera _cam;
        private Transform _savedCamParent;
        private Vector3 _savedCamLocalPos;
        private Quaternion _savedCamLocalRot;
        private float _orbitYaw = 35f;
        private float _orbitPitch = 16f;
        private float _popBounceTimer;
        private Vector3 _baseScale;
        private Vector3[] _wheelBaseScales;
        private MaterialPropertyBlock _mpb;

        // Native Chai Dusk UI references
        private Canvas _canvas;
        private GameObject _panelRoot;
        private GameObject _hintPill;
        private Text _cashLabel;
        private Text _loadLabel;
        private Image _loadFill;
        private Text _clothLabel;
        private readonly List<Text> _bayStatusLabels = new List<Text>();
        private readonly List<(FleetCartId id, Text label)> _fleetBtnLabels = new List<(FleetCartId, Text)>();

        private static readonly int IdBaseColor = Shader.PropertyToID("_BaseColor");

        private static readonly Color[] ClothPalette =
        {
            new Color(0.92f, 0.52f, 0.12f, 1f), // Saffron Marigold
            new Color(0.58f, 0.14f, 0.16f, 1f), // Royal Chai Maroon
            new Color(0.14f, 0.45f, 0.48f, 1f), // Dhaba Teal
            new Color(0.76f, 0.66f, 0.48f, 1f), // Classic Khaki
        };

        private static readonly string[] ClothNames =
        {
            "Saffron Marigold", "Royal Maroon", "Dhaba Teal", "Classic Khaki"
        };

        private void Awake()
        {
            _baseScale = transform.localScale;
            _mpb = new MaterialPropertyBlock();
            if (LoadController == null) LoadController = GetComponent<ThelaLoadAndWobbleController>();
            if (FrameBays.Count == 0) GetComponentsInChildren(true, FrameBays);

            // Mark each bay's starting shelf mode as already owned so player never pays for starter shelves!
            for (int i = 0; i < FrameBays.Count; i++)
            {
                var b = FrameBays[i];
                if (b != null && b.CurrentMode != FrameBayMode.Empty)
                    _ownedBayModes.Add($"{b.BayId}_{b.CurrentMode}");
            }
            if (LoadController != null)
                _ownedWheels.Add(LoadController.InstalledWheels);

            CaptureWheelBaseScales();
            ApplyVisuals();
        }

        private void Start()
        {
            BuildChaiDuskUI();
            RefreshUI();
        }

        private void CaptureWheelBaseScales()
        {
            _wheelBaseScales = new Vector3[WheelTransforms.Count];
            for (int i = 0; i < WheelTransforms.Count; i++)
                _wheelBaseScales[i] = WheelTransforms[i] != null ? WheelTransforms[i].localScale : Vector3.one;
        }

        private void OnDisable()
        {
            if (IsOpen) CloseWorkshop();
            if (_hintPill != null) _hintPill.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_canvas != null) Destroy(_canvas.gameObject);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.bKey.wasPressedThisFrame)
                {
                    if (IsOpen) CloseWorkshop();
                    else if (IsPlayerNearby()) OpenWorkshop();
                }
                else if (IsOpen && kb.escapeKey.wasPressedThisFrame)
                {
                    CloseWorkshop();
                }
            }

            if (_hintPill != null)
            {
                bool showHint = !IsOpen && IsPlayerNearby();
                if (_hintPill.activeSelf != showHint) _hintPill.SetActive(showHint);
            }

            if (_popBounceTimer > 0f)
            {
                _popBounceTimer = Mathf.Max(0f, _popBounceTimer - Time.unscaledDeltaTime * 5.5f);
                float bounce = 1f + Mathf.Sin(_popBounceTimer * Mathf.PI) * 0.03f;
                transform.localScale = new Vector3(_baseScale.x * bounce, _baseScale.y / bounce, _baseScale.z * bounce);
            }
            else if (transform.localScale != _baseScale)
            {
                transform.localScale = _baseScale;
            }

            if (IsOpen) UpdateOrbitCamera();
        }

        private bool IsPlayerNearby()
        {
            if (PlayerController.Instance != null)
                return Vector3.Distance(PlayerController.Instance.transform.position, transform.position) <= InteractDistance;
            if (Camera.main != null)
                return Vector3.Distance(Camera.main.transform.position, transform.position) <= InteractDistance + 2f;
            return true;
        }

        public void OpenWorkshop()
        {
            if (IsOpen) return;
            _cam = Camera.main;
            if (_cam == null) return;

            IsOpen = true;
            _savedCamParent = _cam.transform.parent;
            _savedCamLocalPos = _cam.transform.localPosition;
            _savedCamLocalRot = _cam.transform.localRotation;

            Vector3 dir = (_cam.transform.position - (transform.position + OrbitFocusOffset)).normalized;
            _orbitYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            _orbitPitch = 16f;

            _cam.transform.SetParent(null, true);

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

            if (_panelRoot != null) _panelRoot.SetActive(true);
            RefreshUI();
            ProceduralAudioBank.Instance?.PlayClick();
            EconomyDomain.Instance?.RaiseToast("Thela Workshop Open · Right-Drag to Orbit · [B] Exit", GamePalette.UiBrass);
        }

        public void CloseWorkshop()
        {
            if (!IsOpen) return;
            IsOpen = false;

            if (_panelRoot != null) _panelRoot.SetActive(false);

            if (_cam != null)
            {
                _cam.transform.SetParent(_savedCamParent, false);
                _cam.transform.localPosition = _savedCamLocalPos;
                _cam.transform.localRotation = _savedCamLocalRot;
            }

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
        }

        private void UpdateOrbitCamera()
        {
            if (_cam == null) return;
            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed || mouse.middleButton.isPressed)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    _orbitYaw += d.x * 0.35f;
                    _orbitPitch = Mathf.Clamp(_orbitPitch - d.y * 0.25f, 4f, 62f);
                }
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                    OrbitDistance = Mathf.Clamp(OrbitDistance - scroll * 0.003f, MinOrbitDistance, MaxOrbitDistance);
            }

            Vector3 focus = transform.position + OrbitFocusOffset;
            Quaternion rot = Quaternion.Euler(_orbitPitch, _orbitYaw, 0f);
            Vector3 desiredPos = focus - (rot * Vector3.forward) * OrbitDistance;
            _cam.transform.position = Vector3.Lerp(_cam.transform.position, desiredPos, Time.unscaledDeltaTime * 12f);
            _cam.transform.LookAt(focus);
        }

        public void SetChassisTier(ThelaChassisTier tier)
        {
            ChassisTier = tier;
            if (LoadController != null)
            {
                LoadController.BaseChassisMaxWeightKg = tier switch
                {
                    ThelaChassisTier.SteelWorkhorse => 105f,
                    ThelaChassisTier.BrassFlagship  => 155f,
                    _                               => 65f
                };
                LoadController.RecalculateLoad();
            }
            ApplyVisuals();
            RefreshUI();
            TriggerPop();
        }

        public void SetWheelTier(WheelTier tier)
        {
            if (!_ownedWheels.Contains(tier))
            {
                int cost = tier == WheelTier.HeavyAuto ? AutoWheelCostINR
                         : tier == WheelTier.RubberCycle ? CycleWheelCostINR : 0;
                if (cost > 0 && EconomyDomain.Instance != null && !EconomyDomain.Instance.TrySpend(cost, $"{tier} Wheels"))
                {
                    ProceduralAudioBank.Instance?.PlayBad();
                    GameJuiceFX.Instance?.PulseEdgeFlash(GamePalette.UiVermilion, 0.22f, 0.25f);
                    return;
                }
                _ownedWheels.Add(tier);
                GameJuiceFX.Instance?.BurstGoldAt(transform.position + Vector3.up * 0.5f);
            }

            if (LoadController != null) LoadController.SetWheelTier(tier);
            ApplyVisuals();
            RefreshUI();
            TriggerPop();
        }

        private void TryPurchaseAndSetBayMode(ThelaFrameBay bay, FrameBayMode mode)
        {
            if (bay == null) return;
            if (bay.CurrentMode == mode) return;

            string key = $"{bay.BayId}_{mode}";
            if (mode != FrameBayMode.Empty && !_ownedBayModes.Contains(key))
            {
                int cost = mode == FrameBayMode.SingleBigShelf ? BigShelfCostINR : MultiShelfCostINR;
                if (EconomyDomain.Instance != null && !EconomyDomain.Instance.TrySpend(cost, ThelaFrameBay.GetModeLabel(mode)))
                {
                    ProceduralAudioBank.Instance?.PlayBad();
                    GameJuiceFX.Instance?.PulseEdgeFlash(GamePalette.UiVermilion, 0.22f, 0.25f);
                    return;
                }
                _ownedBayModes.Add(key);
                GameJuiceFX.Instance?.BurstGoldAt(bay.transform.position + Vector3.up * 0.3f);
            }

            if (bay.TrySetMode(mode, out _))
            {
                TriggerPop();
                RefreshUI();
            }
        }

        public void SetClothColor(int index)
        {
            ClothColorIndex = ((index % ClothPalette.Length) + ClothPalette.Length) % ClothPalette.Length;
            ApplyVisuals();
            RefreshUI();
            TriggerPop();
        }

        public void ApplyVisuals()
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            if (_wheelBaseScales == null || _wheelBaseScales.Length != WheelTransforms.Count)
                CaptureWheelBaseScales();

            Color clothCol = ClothPalette[Mathf.Clamp(ClothColorIndex, 0, ClothPalette.Length - 1)];
            for (int i = 0; i < ClothRenderers.Count; i++)
            {
                var r = ClothRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(IdBaseColor, clothCol);
                r.SetPropertyBlock(_mpb);
            }

            // Preserve original non-uniform wheel proportions
            float wheelMult = LoadController != null ? LoadController.InstalledWheels switch
            {
                WheelTier.RubberCycle => 1.08f,
                WheelTier.HeavyAuto   => 1.18f,
                _                     => 1.00f
            } : 1.0f;

            for (int i = 0; i < WheelTransforms.Count; i++)
            {
                if (WheelTransforms[i] != null)
                    WheelTransforms[i].localScale = _wheelBaseScales[i] * wheelMult;
            }
        }

        private void TriggerPop()
        {
            _popBounceTimer = 1f;
            ProceduralAudioBank.Instance?.PlayClink();
        }

        // =====================================================================
        // NATIVE CHAI DUSK CANVAS UI (Docked cleanly below top-left Cash HUD!)
        // =====================================================================
        private void BuildChaiDuskUI()
        {
            var cgo = new GameObject("ThelaWorkshopCanvas");
            _canvas = cgo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 105;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1520f, 855f);
            scaler.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<GraphicRaycaster>();

            // Bottom-center subtle interaction pill (above hotbar)
            var pill = UIThemeFactory.CreatePanel(
                "WorkshopHintPill", _canvas.transform, GamePalette.UiEspresso,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 76f), new Vector2(430f, 34f), withShadow: true, radius: 12);
            UIThemeFactory.AddBrassBorder(pill, GamePalette.UiBrass, 2f, 12);
            UIThemeFactory.CreateText("HintText", pill, "[B]  WORKSHOP & CART SHOP   ·   [R] MOVE ITEM   ·   [M] PUSH", 11, GamePalette.UiParchment, TextAnchor.MiddleCenter, FontStyle.Bold);
            _hintPill = pill.gameObject;
            _hintPill.SetActive(false);

            bool hasFleet = ThelaFleetProgressionManager.Instance != null && ThelaFleetProgressionManager.Instance.Fleet.Count > 0;
            float fleetHeight = hasFleet ? 94f : 0f;
            float cardH = 345f + fleetHeight + FrameBays.Count * 68f;
            var card = UIThemeFactory.CreatePanel(
                "WorkshopCard", _canvas.transform, GamePalette.UiEspresso,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -150f), new Vector2(348f, cardH), withShadow: true, radius: 14);
            UIThemeFactory.AddBrassBorder(card, GamePalette.UiBrass, 2.2f, 14);
            _panelRoot = card.gameObject;

            float y = -18f;
            var title = UIThemeFactory.CreateText("Title", card, "THELA WORKSHOP", 16, GamePalette.UiBrass, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetTopRect(title.rectTransform, 16f, y, 185f, 24f);

            _cashLabel = UIThemeFactory.CreateText("CashLbl", card, "₹350", 14, GamePalette.Marigold, TextAnchor.MiddleRight, FontStyle.Bold);
            SetTopRect(_cashLabel.rectTransform, 200f, y, 132f, 24f);

            y -= 26f;
            UIThemeFactory.CreateDivider("Div1", card, GamePalette.UiBrass, new Vector2(174f, y), 314f, true);

            // Live Load Gauge
            y -= 20f;
            _loadLabel = UIThemeFactory.CreateText("LoadLabel", card, "Load: 0.0 / 65.0 kg [LIGHT]", 12, GamePalette.UiParchment, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetTopRect(_loadLabel.rectTransform, 16f, y, 316f, 18f);

            y -= 16f;
            var track = UIThemeFactory.CreatePanel("LoadTrack", card, GamePalette.UiEspressoSoft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, y), new Vector2(316f, 10f), withShadow: false, radius: 5);
            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(track, false);
            var frt = fillGo.AddComponent<RectTransform>();
            frt.anchorMin = Vector2.zero; frt.anchorMax = new Vector2(0.2f, 1f);
            frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
            _loadFill = fillGo.AddComponent<Image>();
            _loadFill.color = GamePalette.UiSage;

            // Section 0: 4-Tier Cart Fleet Shop & Switcher
            _fleetBtnLabels.Clear();
            if (hasFleet)
            {
                y -= 24f;
                var sf = UIThemeFactory.CreateText("SF", card, "BUY & SWITCH CART FLEET", 11, GamePalette.Marigold, TextAnchor.MiddleLeft, FontStyle.Bold);
                SetTopRect(sf.rectTransform, 16f, y, 316f, 18f);

                y -= 30f;
                AddFleetBtn(card, FleetCartId.Tier1_WoodenCrate,  16f,  y, 154f);
                AddFleetBtn(card, FleetCartId.Tier2_Workhorse,   178f,  y, 154f);
                y -= 32f;
                AddFleetBtn(card, FleetCartId.Tier4_CycleExpress, 16f,  y, 154f);
                AddFleetBtn(card, FleetCartId.Tier3_BrassFlagship,178f, y, 154f);
            }

            // Section 1: Wheels
            y -= 28f;
            var s2 = UIThemeFactory.CreateText("S2", card, "WHEELS & AXLES", 11, GamePalette.UiBrass, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetTopRect(s2.rectTransform, 16f, y, 316f, 18f);
            y -= 30f;
            MakeRowButton(card, "Wood +0", 16f, y, 100f, () => SetWheelTier(WheelTier.WoodenSpoked));
            MakeRowButton(card, $"Cycle ₹{CycleWheelCostINR}", 124f, y, 100f, () => SetWheelTier(WheelTier.RubberCycle));
            MakeRowButton(card, $"Auto ₹{AutoWheelCostINR}", 232f, y, 100f, () => SetWheelTier(WheelTier.HeavyAuto));

            // Section 2: Modular Frame Bays
            y -= 30f;
            var s3 = UIThemeFactory.CreateText("S3", card, $"MODULAR FRAME BAYS (Big ₹{BigShelfCostINR} · Multi ₹{MultiShelfCostINR})", 10, GamePalette.UiBrass, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetTopRect(s3.rectTransform, 16f, y, 316f, 18f);

            _bayStatusLabels.Clear();
            for (int i = 0; i < FrameBays.Count; i++)
            {
                var bay = FrameBays[i];
                if (bay == null) continue;
                y -= 22f;
                var bl = UIThemeFactory.CreateText($"BayLbl_{i}", card, bay.BayDisplayName, 11, GamePalette.UiParchment, TextAnchor.MiddleLeft, FontStyle.Bold);
                SetTopRect(bl.rectTransform, 16f, y, 316f, 18f);
                _bayStatusLabels.Add(bl);

                y -= 30f;
                MakeRowButton(card, "Empty", 16f, y, 100f, () => TryPurchaseAndSetBayMode(bay, FrameBayMode.Empty));
                MakeRowButton(card, "Big Shelf", 124f, y, 100f, () => TryPurchaseAndSetBayMode(bay, FrameBayMode.SingleBigShelf));
                MakeRowButton(card, "Multi Small", 232f, y, 100f, () => TryPurchaseAndSetBayMode(bay, FrameBayMode.MultiTierSmallShelf));
            }

            // Section 3: Awning / Cloth Trim
            y -= 28f;
            _clothLabel = UIThemeFactory.CreateText("ClothLbl", card, "AWNING CLOTH: Saffron Marigold", 11, GamePalette.UiBrass, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetTopRect(_clothLabel.rectTransform, 16f, y, 316f, 18f);
            y -= 32f;
            MakeRowButton(card, "Cycle Awning & Skirt Color (Free)", 16f, y, 316f, () => SetClothColor(ClothColorIndex + 1));

            // Footer: Save / Load / Done
            y -= 38f;
            MakeRowButton(card, "Save [F5]", 16f, y, 100f, () => SystemicSaveManager.Instance?.SaveGame(), GamePalette.UiSage);
            MakeRowButton(card, "Load [F9]", 124f, y, 100f, () => { SystemicSaveManager.Instance?.LoadGame(); RefreshUI(); }, GamePalette.RoyalTeal);
            MakeRowButton(card, "Done [B]", 232f, y, 100f, CloseWorkshop, GamePalette.UiBrass);

            _panelRoot.SetActive(false);
        }

        private void AddFleetBtn(Transform card, FleetCartId id, float x, float y, float w)
        {
            var btn = MakeRowButton(card, id.ToString(), x, y, w, () =>
            {
                if (ThelaFleetProgressionManager.Instance != null && ThelaFleetProgressionManager.Instance.TryBuyOrEquipCart(id))
                    RefreshUI();
            });
            var txt = btn.GetComponentInChildren<Text>();
            if (txt != null) _fleetBtnLabels.Add((id, txt));
        }

        private void SetTopRect(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private Button MakeRowButton(Transform parent, string label, float x, float y, float w, UnityEngine.Events.UnityAction onClick, Color? bgColor = null)
        {
            var btn = UIThemeFactory.CreateStyledButton(
                "Btn_" + label, parent, label,
                bgColor ?? GamePalette.UiEspressoSoft,
                bgColor.HasValue ? GamePalette.UiEspresso : GamePalette.UiParchment,
                new Vector2(x + w * 0.5f, y - 13f), new Vector2(w, 26f), 11);
            var rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x + w * 0.5f, y - 13f);
            btn.onClick.AddListener(onClick);
            return btn;
        }

        private void RefreshUI()
        {
            if (_cashLabel != null && EconomyDomain.Instance != null)
                _cashLabel.text = $"₹{EconomyDomain.Instance.CashINR:N0}";

            if (LoadController != null && _loadLabel != null)
            {
                string tag = LoadController.LoadState.ToString().ToUpperInvariant();
                _loadLabel.text = $"Load: {LoadController.CurrentWeightKg:0.0} / {LoadController.MaxWeightKg:0.0} kg  [{tag}]";
                if (_loadFill != null)
                {
                    _loadFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(LoadController.LoadRatio), 1f);
                    _loadFill.color = LoadController.LoadState == ThelaLoadState.Overloaded ? GamePalette.UiVermilion
                                    : LoadController.LoadState == ThelaLoadState.Heavy ? GamePalette.Marigold
                                    : GamePalette.UiSage;
                }
            }

            var mgr = ThelaFleetProgressionManager.Instance;
            if (mgr != null)
            {
                for (int i = 0; i < _fleetBtnLabels.Count; i++)
                {
                    var (id, txt) = _fleetBtnLabels[i];
                    var e = mgr.GetEntry(id);
                    if (e == null || txt == null) continue;
                    string shortName = id switch
                    {
                        FleetCartId.Tier1_WoodenCrate   => "T1 Crate",
                        FleetCartId.Tier2_Workhorse     => "T2 Steel",
                        FleetCartId.Tier4_CycleExpress  => "T4 Cycle",
                        FleetCartId.Tier3_BrassFlagship => "T3 Brass",
                        _ => e.DisplayName
                    };
                    if (mgr.ActiveCartId == id) txt.text = $"★ {shortName} (ACTIVE)";
                    else if (e.IsOwned)         txt.text = $"{shortName} (Equip)";
                    else                        txt.text = $"{shortName} · ₹{e.PriceINR}";
                }
            }

            if (_clothLabel != null)
                _clothLabel.text = $"AWNING CLOTH: {ClothNames[Mathf.Clamp(ClothColorIndex, 0, ClothNames.Length - 1)]}";

            for (int i = 0; i < FrameBays.Count && i < _bayStatusLabels.Count; i++)
            {
                var bay = FrameBays[i];
                if (bay == null) continue;
                string occ = bay.IsOccupied() ? " · OCCUPIED" : "";
                _bayStatusLabels[i].text = $"{bay.BayDisplayName}: {ThelaFrameBay.GetModeLabel(bay.CurrentMode)}{occ}";
            }
        }
    }
}
