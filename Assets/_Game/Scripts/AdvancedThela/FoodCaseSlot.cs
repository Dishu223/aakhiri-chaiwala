using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Gameplay;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Advanced
{
    /// <summary>
    /// A named shelf slot on the Advanced Thela that highlights when aimed
    /// and snaps a purchased brass/glass food display case cleanly inside.
    /// Serialized cleanly so Edit-mode placed cases persist into Play mode!
    /// </summary>
    public class FoodCaseSlot : MonoBehaviour, IInteractable
    {
        public AdvancedThelaController Owner;
        public string SlotLabel = "Display Slot";
        public int TierIndex;
        public int SlotIndex;
        public Vector3 CaseDimensions = new Vector3(0.54f, 0.25f, 0.34f);

        [SerializeField] private GameObject _placedCase;
        [SerializeField] private bool _hasPlacedCase;
        [SerializeField] private DisplayCaseKind _placedKind;

        public GameObject PlacedCase => _placedCase;
        public DisplayCaseKind? PlacedKind => _hasPlacedCase ? (DisplayCaseKind?)_placedKind : null;
        public bool IsOccupied => _placedCase != null;

        [SerializeField] private GameObject _emptyGuideRoot;
        [SerializeField] private Renderer _highlightFrame;
        private Material _idleGuideMat;
        private Material _hoverGuideMat;
        private bool _isHovered;

        public string PromptTitle
        {
            get
            {
                if (IsOccupied && _hasPlacedCase)
                    return DisplayCaseCatalog.GetDisplayName(_placedKind);
                return $"{SlotLabel} (Open Shelf)";
            }
        }

        public string PromptAction
        {
            get
            {
                if (IsOccupied && _hasPlacedCase)
                    return $"[E] Inspect  ·  [RMB] Swap Unlocked";
                DisplayCaseKind next = GetSuggestedNextKind();
                bool unlocked = EconomyDomain.Instance == null || EconomyDomain.Instance.IsFoodCaseUnlocked((int)next);
                if (!unlocked)
                    return $"Order {DisplayCaseCatalog.GetShortName(next)} Case in Phone Shop [Tab]";
                int price = DisplayCaseCatalog.GetPriceINR(next);
                return $"[E] Place {DisplayCaseCatalog.GetShortName(next)} Case (₹{price})";
            }
        }

        private void Awake()
        {
            EnsureGuideVisual();
            RefreshGuideVisibility();
        }

        public void Initialize(AdvancedThelaController owner, string label, int tierIndex, int slotIndex, Vector3 caseSize)
        {
            Owner = owner;
            SlotLabel = label;
            TierIndex = tierIndex;
            SlotIndex = slotIndex;
            CaseDimensions = caseSize;
            EnsureGuideVisual();
            RefreshGuideVisibility();
        }

        private void EnsureGuideVisual()
        {
            if (_idleGuideMat == null)
                _idleGuideMat = GamePalette.MakeLitTransparent("Mat_SlotGuideIdle", new Color(0.81f, 0.64f, 0.35f, 0.16f));
            if (_hoverGuideMat == null)
                _hoverGuideMat = GamePalette.MakeLitTransparent("Mat_SlotGuideHover", new Color(1.00f, 0.80f, 0.30f, 0.38f));

            if (_emptyGuideRoot != null) return;

            _emptyGuideRoot = new GameObject("EmptySlotGuide");
            _emptyGuideRoot.transform.SetParent(transform, false);

            var pad = ProceduralMeshFactory.MakePrimitive(
                "GuideBase", PrimitiveType.Cube, _idleGuideMat, _emptyGuideRoot.transform,
                new Vector3(0f, 0.008f, 0f),
                Vector3.zero,
                new Vector3(CaseDimensions.x - 0.02f, 0.006f, CaseDimensions.z - 0.02f));
            _highlightFrame = pad.GetComponent<Renderer>();

            var brassMat = GamePalette.MakeToon("Mat_SlotCornerBrass", GamePalette.Brass, 0.25f, 0.36f, 0f);
            float hx = CaseDimensions.x * 0.5f - 0.01f;
            float hz = CaseDimensions.z * 0.5f - 0.01f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    ProceduralMeshFactory.MakePrimitive($"CornerA_{sx}_{sz}", PrimitiveType.Cube, brassMat, _emptyGuideRoot.transform,
                        new Vector3(sx * (hx - 0.022f), 0.009f, sz * hz), Vector3.zero, new Vector3(0.05f, 0.008f, 0.010f));
                    ProceduralMeshFactory.MakePrimitive($"CornerB_{sx}_{sz}", PrimitiveType.Cube, brassMat, _emptyGuideRoot.transform,
                        new Vector3(sx * hx, 0.009f, sz * (hz - 0.022f)), Vector3.zero, new Vector3(0.010f, 0.008f, 0.05f));
                }
            }

            var col = GetComponent<BoxCollider>();
            if (col == null) col = gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(CaseDimensions.x, CaseDimensions.y, CaseDimensions.z);
            col.center = new Vector3(0f, CaseDimensions.y * 0.5f, 0f);
        }

        private void RefreshGuideVisibility()
        {
            if (_emptyGuideRoot != null)
                _emptyGuideRoot.SetActive(!IsOccupied);
        }

        public void SnapCase(DisplayCaseKind kind)
        {
            ClearCase();
            _placedCase = FoodCaseFactory.BuildDisplayCase(
                kind, transform, Vector3.zero,
                CaseDimensions.x, CaseDimensions.z, CaseDimensions.y);
            _placedKind = kind;
            _hasPlacedCase = true;
            RefreshGuideVisibility();
        }

        public void ClearCase()
        {
            if (_placedCase != null)
            {
                if (Application.isPlaying) Destroy(_placedCase);
                else DestroyImmediate(_placedCase);
            }
            _placedCase = null;
            _hasPlacedCase = false;
            RefreshGuideVisibility();
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (!IsOccupied)
            {
                DisplayCaseKind kind = GetSuggestedNextKind();
                if (EconomyDomain.Instance != null && !EconomyDomain.Instance.IsFoodCaseUnlocked((int)kind))
                {
                    EconomyDomain.Instance.RaiseToast($"Unlock {DisplayCaseCatalog.GetShortName(kind)} Case via Phone Shop [Tab]!", GamePalette.UiVermilion);
                    return;
                }
                if (Owner != null)
                {
                    Owner.PlaceCaseInSlot(this, kind, chargeCash: true);
                }
                else
                {
                    SnapCase(kind);
                    if (Application.isPlaying) ProceduralAudioBank.Instance?.PlayBell();
                }
            }
            else if (_hasPlacedCase)
            {
                if (Application.isPlaying) ProceduralAudioBank.Instance?.PlayClink();
                EconomyDomain.Instance?.RaiseToast(
                    $"{DisplayCaseCatalog.GetDisplayName(_placedKind)} · Fresh & Ready (₹{DisplayCaseCatalog.GetPriceINR(_placedKind)})",
                    GamePalette.UiBrass);
            }
        }

        public void OnSecondaryInteract(PlayerInteractor interactor)
        {
            if (!IsOccupied || !_hasPlacedCase) return;
            // Only cycle through UNLOCKED display cases (never grant locked cases for free!)
            int start = (int)_placedKind;
            for (int step = 1; step <= 4; step++)
            {
                int cand = (start + step) % 4;
                if (cand == start) break;
                if (EconomyDomain.Instance == null || EconomyDomain.Instance.IsFoodCaseUnlocked(cand))
                {
                    DisplayCaseKind next = (DisplayCaseKind)cand;
                    SnapCase(next);
                    if (Application.isPlaying) ProceduralAudioBank.Instance?.PlayClick();
                    EconomyDomain.Instance?.RaiseToast(
                        $"Swapped {SlotLabel} → {DisplayCaseCatalog.GetShortName(next)} Case",
                        GamePalette.UiBrass);
                    return;
                }
            }
            EconomyDomain.Instance?.RaiseToast("Unlock more cases in Phone Shop [Tab]!", GamePalette.UiParchmentDark);
        }

        private DisplayCaseKind GetSuggestedNextKind()
        {
            return (DisplayCaseKind)(SlotIndex % 4);
        }

        private void Update()
        {
            if (IsOccupied || _highlightFrame == null) return;
            bool aimed = PlayerInteractor.Instance != null && ReferenceEquals(PlayerInteractor.Instance.CurrentTarget, this);
            if (aimed != _isHovered)
            {
                _isHovered = aimed;
                _highlightFrame.sharedMaterial = aimed ? _hoverGuideMat : _idleGuideMat;
            }
        }
    }
}
