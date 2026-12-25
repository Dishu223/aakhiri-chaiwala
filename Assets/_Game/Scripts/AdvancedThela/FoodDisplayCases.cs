using System;
using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Gameplay;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Advanced
{
    public enum DisplayCaseKind
    {
        Samosa,
        Poha,
        BreadPakoda,
        Jalebi
    }

    public static class DisplayCaseCatalog
    {
        public static int GetPriceINR(DisplayCaseKind kind)
        {
            switch (kind)
            {
                case DisplayCaseKind.Samosa:      return 1800;
                case DisplayCaseKind.Poha:        return 2100;
                case DisplayCaseKind.BreadPakoda: return 2200;
                case DisplayCaseKind.Jalebi:      return 2400;
                default:                          return 1800;
            }
        }

        public static string GetDisplayName(DisplayCaseKind kind)
        {
            switch (kind)
            {
                case DisplayCaseKind.Samosa:      return "Samosa Display Case";
                case DisplayCaseKind.Poha:        return "Poha Display Case";
                case DisplayCaseKind.BreadPakoda: return "Bread Pakoda Case";
                case DisplayCaseKind.Jalebi:      return "Jalebi Display Case";
                default:                          return "Food Display Case";
            }
        }

        public static string GetShortName(DisplayCaseKind kind)
        {
            switch (kind)
            {
                case DisplayCaseKind.Samosa:      return "Samosa";
                case DisplayCaseKind.Poha:        return "Poha";
                case DisplayCaseKind.BreadPakoda: return "Bread Pakoda";
                case DisplayCaseKind.Jalebi:      return "Jalebi";
                default:                          return "Snack";
            }
        }

        public static Color GetAccentColor(DisplayCaseKind kind)
        {
            switch (kind)
            {
                case DisplayCaseKind.Samosa:      return GamePalette.Hex("#D98C2B");
                case DisplayCaseKind.Poha:        return GamePalette.Hex("#E8C431");
                case DisplayCaseKind.BreadPakoda: return GamePalette.Hex("#C9752C");
                case DisplayCaseKind.Jalebi:      return GamePalette.Hex("#F26419");
                default:                          return GamePalette.Brass;
            }
        }
    }

    /// <summary>
    /// A named shelf slot on the Advanced Thela that highlights when aimed
    /// and snaps a purchased brass/glass food display case cleanly inside.
    /// </summary>
    public class FoodCaseSlot : MonoBehaviour, IInteractable
    {
        public AdvancedThelaController Owner;
        public string SlotLabel = "Display Slot";
        public int TierIndex;
        public int SlotIndex;
        public Vector3 CaseDimensions = new Vector3(0.54f, 0.25f, 0.34f);

        public GameObject PlacedCase { get; private set; }
        public DisplayCaseKind? PlacedKind { get; private set; }
        public bool IsOccupied => PlacedCase != null;

        private GameObject _emptyGuideRoot;
        private Renderer _highlightFrame;
        private Material _idleGuideMat;
        private Material _hoverGuideMat;
        private bool _isHovered;

        public string PromptTitle
        {
            get
            {
                if (IsOccupied && PlacedKind.HasValue)
                    return DisplayCaseCatalog.GetDisplayName(PlacedKind.Value);
                return $"{SlotLabel} (Open Shelf)";
            }
        }

        public string PromptAction
        {
            get
            {
                if (IsOccupied && PlacedKind.HasValue)
                    return $"[E] Inspect  ·  [RMB] Swap Next ({DisplayCaseCatalog.GetShortName(PlacedKind.Value)})";
                DisplayCaseKind next = GetSuggestedNextKind();
                int price = DisplayCaseCatalog.GetPriceINR(next);
                return $"[E] Place {DisplayCaseCatalog.GetShortName(next)} Case (₹{price})";
            }
        }

        private void Awake()
        {
            EnsureGuideVisual();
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
            if (_emptyGuideRoot != null) return;

            _idleGuideMat = GamePalette.MakeLitTransparent("Mat_SlotGuideIdle", new Color(0.81f, 0.64f, 0.35f, 0.16f));
            _hoverGuideMat = GamePalette.MakeLitTransparent("Mat_SlotGuideHover", new Color(1.00f, 0.80f, 0.30f, 0.38f));

            _emptyGuideRoot = new GameObject("EmptySlotGuide");
            _emptyGuideRoot.transform.SetParent(transform, false);

            var pad = ProceduralMeshFactory.MakePrimitive(
                "GuideBase", PrimitiveType.Cube, _idleGuideMat, _emptyGuideRoot.transform,
                new Vector3(0f, 0.008f, 0f),
                Vector3.zero,
                new Vector3(CaseDimensions.x - 0.02f, 0.006f, CaseDimensions.z - 0.02f));
            _highlightFrame = pad.GetComponent<Renderer>();

            // Subtle brass corner brackets showing exact snap footprint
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

            // Ensure generous aiming BoxCollider right on the slot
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
            PlacedCase = FoodCaseFactory.BuildDisplayCase(
                kind, transform, Vector3.zero,
                CaseDimensions.x, CaseDimensions.z, CaseDimensions.y);
            PlacedKind = kind;
            RefreshGuideVisibility();
        }

        public void ClearCase()
        {
            if (PlacedCase != null)
            {
                if (Application.isPlaying) Destroy(PlacedCase);
                else DestroyImmediate(PlacedCase);
            }
            PlacedCase = null;
            PlacedKind = null;
            RefreshGuideVisibility();
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (!IsOccupied)
            {
                DisplayCaseKind kind = GetSuggestedNextKind();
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
            else if (PlacedKind.HasValue)
            {
                if (Application.isPlaying) ProceduralAudioBank.Instance?.PlayClink();
                EconomyDomain.Instance?.RaiseToast(
                    $"{DisplayCaseCatalog.GetDisplayName(PlacedKind.Value)} · Fresh & Ready (₹{DisplayCaseCatalog.GetPriceINR(PlacedKind.Value)})",
                    GamePalette.UiBrass);
            }
        }

        public void OnSecondaryInteract(PlayerInteractor interactor)
        {
            if (!IsOccupied || !PlacedKind.HasValue) return;
            DisplayCaseKind next = (DisplayCaseKind)(((int)PlacedKind.Value + 1) % 4);
            SnapCase(next);
            if (Application.isPlaying) ProceduralAudioBank.Instance?.PlayClick();
            EconomyDomain.Instance?.RaiseToast(
                $"Swapped {SlotLabel} → {DisplayCaseCatalog.GetShortName(next)} Case",
                GamePalette.UiBrass);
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

    /// <summary>
    /// Builds brass-framed slanted transparent glass display cases filled with stylized
    /// Indian street-food props (Samosas, Poha, Bread Pakoda, coiled Jalebis).
    /// All glass uses transparent URP Lit with ZERO outline width to prevent z-fighting artifacts.
    /// </summary>
    public static class FoodCaseFactory
    {
        public static GameObject BuildDisplayCase(
            DisplayCaseKind kind,
            Transform parent,
            Vector3 localPos,
            float width = 0.54f,
            float depth = 0.34f,
            float height = 0.25f)
        {
            var root = new GameObject($"DisplayCase_{kind}");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            float baseHeight = 0.030f;
            float topDepth = depth * 0.68f; // Slanted customer-facing glass!
            float halfW = width * 0.5f;
            float halfD = depth * 0.5f;
            float backZ = -halfD; // Vendor rear (-Z)
            float frontBottomZ = halfD; // Customer front (+Z)
            float frontTopZ = backZ + topDepth; // Slanted backward toward top
            float topY = height;
            float deckY = baseHeight + 0.008f;

            // Materials (glass has ZERO outline width via URP Lit transparent!)
            var brassMat = GamePalette.MakeToon("Mat_CaseBrass", GamePalette.Brass, 0.34f, 0.48f, 0.002f);
            var woodBaseMat = GamePalette.MakeToon("Mat_CaseTeakBase", GamePalette.DarkWood, 0.16f, 0.10f, 0.0024f);
            var steelTrayMat = GamePalette.MakeToon("Mat_CaseInnerSteel", GamePalette.Steel, 0.26f, 0.36f, 0.0018f);
            var glassMat = MakeVitrineGlassMaterial("Mat_VitrineGlass", new Color(0.76f, 0.90f, 0.94f, 0.24f));
            var plaqueMat = GamePalette.MakeToon($"Mat_Plaque_{kind}", DisplayCaseCatalog.GetAccentColor(kind), 0.16f, 0.18f, 0f);
            var ledMat = GamePalette.MakeToon("Mat_CaseLedStrip", GamePalette.WarmBulbGlow, 0.1f, 0.1f, 0f, GamePalette.WarmBulbGlow * 1.4f);

            // 1. Beveled dark-teak base plinth seated at y = 0
            ProceduralMeshFactory.MakePrimitive("BasePlinth", PrimitiveType.Cube, woodBaseMat, root.transform,
                new Vector3(0f, baseHeight * 0.5f, 0f), Vector3.zero, new Vector3(width, baseHeight, depth));

            // Brass lower trim belt hugging base plinth
            ProceduralMeshFactory.MakePrimitive("BaseBrassTrim", PrimitiveType.Cube, brassMat, root.transform,
                new Vector3(0f, baseHeight - 0.003f, 0f), Vector3.zero, new Vector3(width + 0.006f, 0.008f, depth + 0.006f));

            // Inner brushed-steel serving floor
            ProceduralMeshFactory.MakePrimitive("InnerDeck", PrimitiveType.Cube, steelTrayMat, root.transform,
                new Vector3(0f, deckY - 0.003f, 0f), Vector3.zero, new Vector3(width - 0.026f, 0.008f, depth - 0.026f));

            // Front colorful brass-framed badge plaque facing customers (+Z)
            ProceduralMeshFactory.MakePrimitive("FrontPlaqueFrame", PrimitiveType.Cube, brassMat, root.transform,
                new Vector3(0f, baseHeight * 0.52f, frontBottomZ + 0.004f), Vector3.zero, new Vector3(0.165f, 0.020f, 0.006f));
            ProceduralMeshFactory.MakePrimitive("FrontPlaque", PrimitiveType.Cube, plaqueMat, root.transform,
                new Vector3(0f, baseHeight * 0.52f, frontBottomZ + 0.007f), Vector3.zero, new Vector3(0.150f, 0.013f, 0.004f));

            // 2. Brass corner stanchions & top cornice rails
            float rail = 0.011f;
            float postH = topY - baseHeight;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float px = sx * (halfW - rail * 0.5f);

                // Rear vertical brass post (-Z)
                ProceduralMeshFactory.MakePrimitive($"PostRear_{sx}", PrimitiveType.Cube, brassMat, root.transform,
                    new Vector3(px, baseHeight + postH * 0.5f, backZ + rail * 0.5f),
                    Vector3.zero, new Vector3(rail, postH, rail));

                // Front slanted brass stanchion (+Z bottom → slanted back at top)
                Vector3 fb = new Vector3(px, baseHeight, frontBottomZ - rail * 0.5f);
                Vector3 ft = new Vector3(px, topY, frontTopZ - rail * 0.5f);
                CreateBeamBetween($"PostFront_{sx}", root.transform, fb, ft, rail, brassMat);

                // Top side horizontal brass rail
                ProceduralMeshFactory.MakePrimitive($"TopSideRail_{sx}", PrimitiveType.Cube, brassMat, root.transform,
                    new Vector3(px, topY - rail * 0.5f, (backZ + frontTopZ) * 0.5f),
                    Vector3.zero, new Vector3(rail, rail, topDepth));
            }

            // Top front & rear brass cross rails
            ProceduralMeshFactory.MakePrimitive("TopFrontRail", PrimitiveType.Cube, brassMat, root.transform,
                new Vector3(0f, topY - rail * 0.5f, frontTopZ - rail * 0.5f),
                Vector3.zero, new Vector3(width, rail, rail));
            ProceduralMeshFactory.MakePrimitive("TopRearRail", PrimitiveType.Cube, brassMat, root.transform,
                new Vector3(0f, topY - rail * 0.5f, backZ + rail * 0.5f),
                Vector3.zero, new Vector3(width, rail, rail));

            // Mini warm LED strip tucked beneath front top rail to make food glow!
            ProceduralMeshFactory.MakePrimitive("InnerLedStrip", PrimitiveType.Cube, ledMat, root.transform,
                new Vector3(0f, topY - rail - 0.005f, frontTopZ - 0.018f),
                Vector3.zero, new Vector3(width - 0.06f, 0.006f, 0.012f));

            // 3. Single crisp transparent glass panes (no overlapping double outlines!)
            float glassThick = 0.004f;
            float glassInnerW = width - rail * 2.1f;

            // Top horizontal glass pane
            ProceduralMeshFactory.MakePrimitive("GlassTop", PrimitiveType.Cube, glassMat, root.transform,
                new Vector3(0f, topY - 0.004f, (backZ + frontTopZ) * 0.5f),
                Vector3.zero, new Vector3(glassInnerW, glassThick, topDepth - rail * 1.8f));

            // Slanted front glass pane matched exactly to front stanchions
            Vector3 midBottom = new Vector3(0f, baseHeight + 0.004f, frontBottomZ - rail * 0.6f);
            Vector3 midTop = new Vector3(0f, topY - 0.004f, frontTopZ - rail * 0.6f);
            float slantLen = Vector3.Distance(midBottom, midTop);
            float slantAngleDeg = Mathf.Atan2(midBottom.z - midTop.z, midTop.y - midBottom.y) * Mathf.Rad2Deg;
            ProceduralMeshFactory.MakePrimitive("GlassFrontSlant", PrimitiveType.Cube, glassMat, root.transform,
                (midBottom + midTop) * 0.5f,
                new Vector3(-slantAngleDeg, 0f, 0f),
                new Vector3(glassInnerW, slantLen, glassThick));

            // Exact trapezoidal side glass panes (custom thin quad meshes matching slant!)
            Mesh sideGlassMesh = CreateTrapezoidGlassMesh(backZ + rail, frontBottomZ - rail * 0.6f, frontTopZ - rail * 0.6f, baseHeight + 0.004f, topY - 0.004f);
            ProceduralMeshFactory.MakePart("GlassSide_L", sideGlassMesh, glassMat, root.transform, new Vector3(-halfW + rail * 0.5f, 0f, 0f), Vector3.zero, Vector3.one);
            ProceduralMeshFactory.MakePart("GlassSide_R", sideGlassMesh, glassMat, root.transform, new Vector3(halfW - rail * 0.5f, 0f, 0f), Vector3.zero, Vector3.one);

            // Rear vendor-side sliding door framing handle strip (kept open/crystal clear for easy viewing!)
            ProceduralMeshFactory.MakePrimitive("RearSlideGrip", PrimitiveType.Cube, brassMat, root.transform,
                new Vector3(0f, baseHeight + postH * 0.48f, backZ + rail * 0.4f),
                Vector3.zero, new Vector3(0.065f, 0.012f, 0.008f));

            // 4. Populate inside with recognizable stylized Indian food props!
            var contentRoot = new GameObject($"FoodContents_{kind}").transform;
            contentRoot.SetParent(root.transform, false);
            contentRoot.localPosition = new Vector3(0f, deckY + 0.001f, 0f);

            switch (kind)
            {
                case DisplayCaseKind.Samosa:
                    PopulateSamosas(contentRoot, width, depth, steelTrayMat, brassMat);
                    break;
                case DisplayCaseKind.Poha:
                    PopulatePoha(contentRoot, width, depth, steelTrayMat, brassMat);
                    break;
                case DisplayCaseKind.BreadPakoda:
                    PopulateBreadPakodas(contentRoot, width, depth, steelTrayMat, brassMat);
                    break;
                case DisplayCaseKind.Jalebi:
                    PopulateJalebis(contentRoot, width, depth, brassMat);
                    break;
            }

            return root;
        }

        private static void PopulateSamosas(Transform parent, float caseW, float caseD, Material steelMat, Material brassMat)
        {
            var samosaMat = GamePalette.MakeToon("Mat_SamosaGold", GamePalette.Hex("#D98C2B"), 0.22f, 0.14f, 0.002f);
            var samosaCrustMat = GamePalette.MakeToon("Mat_SamosaEdge", GamePalette.Hex("#B86B1D"), 0.18f, 0.10f, 0f);
            var paperMat = GamePalette.MakeToon("Mat_ButterPaper", GamePalette.SugarCream, 0.12f, 0.04f, 0f);
            var mintMat = GamePalette.MakeToon("Mat_MintChutney", GamePalette.Hex("#3E8F47"), 0.20f, 0.26f, 0f);
            var tamarindMat = GamePalette.MakeToon("Mat_ImliChutney", GamePalette.Hex("#6B2D1E"), 0.20f, 0.34f, 0f);

            // Stainless steel serving tray lined with parchment butter paper
            float trayW = caseW * 0.68f;
            float trayD = caseD * 0.72f;
            ProceduralMeshFactory.MakePrimitive("SamosaTray", PrimitiveType.Cube, steelMat, parent,
                new Vector3(-0.052f, 0.007f, 0f), Vector3.zero, new Vector3(trayW, 0.014f, trayD));
            ProceduralMeshFactory.MakePrimitive("PaperLiner", PrimitiveType.Cube, paperMat, parent,
                new Vector3(-0.052f, 0.015f, 0f), new Vector3(0f, 2f, 0f), new Vector3(trayW - 0.020f, 0.003f, trayD - 0.020f));

            // 9 crisp golden triangular samosas arranged in appetizing staggered stack!
            Mesh samosaMesh = ProceduralMeshFactory.CreateSamosaMesh();
            Vector3[] positions =
            {
                new Vector3(-0.155f, 0.016f,  0.042f),
                new Vector3(-0.088f, 0.016f,  0.045f),
                new Vector3(-0.020f, 0.016f,  0.040f),
                new Vector3(-0.152f, 0.016f, -0.036f),
                new Vector3(-0.084f, 0.016f, -0.038f),
                new Vector3(-0.016f, 0.016f, -0.034f),
                // Upper pyramid row
                new Vector3(-0.122f, 0.048f,  0.004f),
                new Vector3(-0.054f, 0.048f,  0.006f),
                new Vector3(-0.088f, 0.072f, -0.002f)
            };
            for (int i = 0; i < positions.Length; i++)
            {
                float yaw = (i % 3) * 34f - 18f;
                Vector3 rot = i >= 6 ? new Vector3(12f, yaw + 25f, -8f) : new Vector3(0f, yaw, 0f);
                var go = ProceduralMeshFactory.MakePart($"Samosa_{i}", samosaMesh, samosaMat, parent,
                    positions[i], rot, new Vector3(0.88f, 0.92f, 0.88f));
                // Subtle toasted crimped ridge stripe
                ProceduralMeshFactory.MakePrimitive("Seam", PrimitiveType.Cube, samosaCrustMat, go.transform,
                    new Vector3(0f, 0.026f, -0.022f), new Vector3(24f, 0f, 0f), new Vector3(0.052f, 0.006f, 0.008f));
            }

            // Two miniature brass chutney bowls (pudina mint green + imli tamarind)
            Vector3[] bowlPos = { new Vector3(0.165f, 0.002f, 0.048f), new Vector3(0.165f, 0.002f, -0.048f) };
            Material[] chutneyMats = { mintMat, tamarindMat };
            for (int b = 0; b < 2; b++)
            {
                var bowl = ProceduralMeshFactory.MakePrimitive($"ChutneyBowl_{b}", PrimitiveType.Cylinder, brassMat, parent,
                    bowlPos[b] + Vector3.up * 0.015f, Vector3.zero, new Vector3(0.074f, 0.015f, 0.074f));
                ProceduralMeshFactory.MakePrimitive($"Chutney_{b}", PrimitiveType.Cylinder, chutneyMats[b], parent,
                    bowlPos[b] + Vector3.up * 0.028f, Vector3.zero, new Vector3(0.064f, 0.004f, 0.064f));
                // Mini brass serving spoon handle resting on rim
                ProceduralMeshFactory.MakePrimitive($"Spoon_{b}", PrimitiveType.Cube, steelMat, bowl.transform,
                    new Vector3(0.28f, 0.65f, 0f), new Vector3(0f, 0f, -34f), new Vector3(0.10f, 1.4f, 0.08f));
            }
        }

        private static void PopulatePoha(Transform parent, float caseW, float caseD, Material steelMat, Material brassMat)
        {
            var pohaMat = GamePalette.MakeToon("Mat_PohaYellow", GamePalette.Hex("#F0C838"), 0.22f, 0.08f, 0.0018f);
            var sevMat = GamePalette.MakeToon("Mat_CrispySev", GamePalette.Hex("#E3A127"), 0.20f, 0.06f, 0f);
            var peanutMat = GamePalette.MakeToon("Mat_Peanut", GamePalette.Hex("#8B5A2B"), 0.14f, 0.10f, 0f);
            var herbMat = GamePalette.MakeToon("Mat_Coriander", GamePalette.Hex("#3E8E41"), 0.18f, 0.05f, 0f);
            var lemonMat = GamePalette.MakeToon("Mat_Lemon", GamePalette.Hex("#FFF04A"), 0.24f, 0.20f, 0.0012f);

            // Wide stainless steel parat tray
            float trayW = caseW * 0.84f;
            float trayD = caseD * 0.72f;
            ProceduralMeshFactory.MakePrimitive("PohaTray", PrimitiveType.Cube, steelMat, parent,
                new Vector3(0f, 0.012f, 0f), Vector3.zero, new Vector3(trayW, 0.024f, trayD));

            // Fluffy layered turmeric-yellow Poha mound
            ProceduralMeshFactory.MakePrimitive("PohaBed", PrimitiveType.Cube, pohaMat, parent,
                new Vector3(0f, 0.028f, 0f), Vector3.zero, new Vector3(trayW - 0.024f, 0.022f, trayD - 0.024f));
            ProceduralMeshFactory.MakePrimitive("PohaMoundL", PrimitiveType.Sphere, pohaMat, parent,
                new Vector3(-0.08f, 0.036f, 0.006f), Vector3.zero, new Vector3(0.22f, 0.056f, 0.16f));
            ProceduralMeshFactory.MakePrimitive("PohaMoundR", PrimitiveType.Sphere, pohaMat, parent,
                new Vector3(0.06f, 0.034f, -0.008f), Vector3.zero, new Vector3(0.20f, 0.050f, 0.15f));

            // Crispy sev strands sprinkled across top
            for (int i = 0; i < 16; i++)
            {
                float x = Mathf.Lerp(-0.15f, 0.14f, (i % 8) / 7f) + ((i * 19) % 5 - 2) * 0.008f;
                float z = (i < 8 ? 0.025f : -0.025f) + ((i * 13) % 5 - 2) * 0.009f;
                ProceduralMeshFactory.MakePrimitive($"Sev_{i}", PrimitiveType.Cube, sevMat, parent,
                    new Vector3(x, 0.060f, z), new Vector3(0f, i * 37f, 6f), new Vector3(0.032f, 0.005f, 0.005f));
            }

            // Roasted peanuts & green coriander dots
            for (int i = 0; i < 10; i++)
            {
                float x = Mathf.Lerp(-0.14f, 0.12f, i / 9f);
                float z = Mathf.Sin(i * 2.1f) * 0.055f;
                ProceduralMeshFactory.MakePrimitive($"Peanut_{i}", PrimitiveType.Sphere, peanutMat, parent,
                    new Vector3(x, 0.061f, z), new Vector3(0f, i * 50f, 0f), new Vector3(0.015f, 0.010f, 0.010f));
                ProceduralMeshFactory.MakePrimitive($"Coriander_{i}", PrimitiveType.Cube, herbMat, parent,
                    new Vector3(-x * 0.85f, 0.061f, -z * 0.75f), new Vector3(0f, i * 29f, 0f), new Vector3(0.010f, 0.004f, 0.010f));
            }

            // Two bright lemon wedges nestled on corner
            ProceduralMeshFactory.MakePrimitive("LemonWedge_1", PrimitiveType.Cylinder, lemonMat, parent,
                new Vector3(0.148f, 0.044f, 0.042f), new Vector3(18f, 22f, 68f), new Vector3(0.048f, 0.014f, 0.034f));
            ProceduralMeshFactory.MakePrimitive("LemonWedge_2", PrimitiveType.Cylinder, lemonMat, parent,
                new Vector3(0.158f, 0.042f, -0.022f), new Vector3(-16f, 55f, 72f), new Vector3(0.046f, 0.013f, 0.032f));

            // Resting steel serving spoon
            ProceduralMeshFactory.MakePrimitive("ServingSpoon", PrimitiveType.Cube, brassMat, parent,
                new Vector3(-0.14f, 0.054f, -0.068f), new Vector3(8f, 32f, 0f), new Vector3(0.012f, 0.005f, 0.12f));
        }

        private static void PopulateBreadPakodas(Transform parent, float caseW, float caseD, Material steelMat, Material brassMat)
        {
            var crustMat = GamePalette.MakeToon("Mat_PakodaBatter", GamePalette.Hex("#CF7C2B"), 0.22f, 0.14f, 0.002f);
            var edgeMat = GamePalette.MakeToon("Mat_PakodaEdge", GamePalette.Hex("#9E5418"), 0.18f, 0.10f, 0f);
            var fillingMat = GamePalette.MakeToon("Mat_AlooFilling", GamePalette.Hex("#B8A83B"), 0.16f, 0.06f, 0f);
            var chutneyMat = GamePalette.MakeToon("Mat_RedChutney", GamePalette.Vermilion, 0.20f, 0.30f, 0f);

            // Perforated steel resting tray
            float trayW = caseW * 0.72f;
            float trayD = caseD * 0.72f;
            ProceduralMeshFactory.MakePrimitive("PakodaTray", PrimitiveType.Cube, steelMat, parent,
                new Vector3(-0.042f, 0.008f, 0f), Vector3.zero, new Vector3(trayW, 0.014f, trayD));

            // Custom crisp triangular prism Bread Pakoda slice mesh
            Mesh pakodaMesh = CreateBreadPakodaMesh();

            // Two neat overlapping stacks of golden crispy triangles showing spicy potato filling seam!
            for (int stack = 0; stack < 2; stack++)
            {
                float sx = stack == 0 ? -0.125f : 0.025f;
                for (int layer = 0; layer < 3; layer++)
                {
                    float y = 0.018f + layer * 0.032f;
                    float yaw = stack == 0 ? -12f + layer * 8f : 14f - layer * 7f;
                    var piece = ProceduralMeshFactory.MakePart(
                        $"BreadPakoda_{stack}_{layer}", pakodaMesh, crustMat, parent,
                        new Vector3(sx + layer * 0.008f, y, (layer - 1) * 0.014f),
                        new Vector3(6f, yaw, 0f), Vector3.one);

                    // Visible aloo-masala filling seam along the cut diagonal face
                    ProceduralMeshFactory.MakePrimitive("FillingSeam", PrimitiveType.Cube, fillingMat, piece.transform,
                        new Vector3(0f, 0.012f, 0.000f), new Vector3(0f, 0f, 0f), new Vector3(0.088f, 0.008f, 0.005f));
                    // Subtle crispy toasted edge border
                    ProceduralMeshFactory.MakePrimitive("ToastEdge", PrimitiveType.Cube, edgeMat, piece.transform,
                        new Vector3(0f, 0.012f, -0.040f), new Vector3(0f, 0f, 0f), new Vector3(0.092f, 0.024f, 0.006f));
                }
            }

            // Small brass bowl of spicy red garlic chutney on right corner
            ProceduralMeshFactory.MakePrimitive("RedChutneyBowl", PrimitiveType.Cylinder, brassMat, parent,
                new Vector3(0.165f, 0.016f, 0.010f), Vector3.zero, new Vector3(0.078f, 0.016f, 0.078f));
            ProceduralMeshFactory.MakePrimitive("RedChutneyDip", PrimitiveType.Cylinder, chutneyMat, parent,
                new Vector3(0.165f, 0.030f, 0.010f), Vector3.zero, new Vector3(0.068f, 0.004f, 0.068f));
        }

        private static void PopulateJalebis(Transform parent, float caseW, float caseD, Material brassMat)
        {
            var jalebiMat = GamePalette.MakeToon("Mat_JalebiOrange", GamePalette.Hex("#FF6E1A"), 0.30f, 0.56f, 0.0018f);
            var syrupMat = GamePalette.MakeToon("Mat_SugarSyrup", new Color(0.95f, 0.62f, 0.14f), 0.25f, 0.72f, 0f);
            var pistaMat = GamePalette.MakeToon("Mat_PistachioSpeck", GamePalette.Hex("#6BA353"), 0.16f, 0.08f, 0f);

            // Wide ornate brass thaal dish gleaming with sugar syrup pool
            float dishR = Mathf.Min(caseW * 0.42f, caseD * 0.42f);
            ProceduralMeshFactory.MakePrimitive("JalebiThaal", PrimitiveType.Cylinder, brassMat, parent,
                new Vector3(0f, 0.010f, 0f), Vector3.zero, new Vector3(dishR * 2.15f, 0.010f, dishR * 2.15f));
            ProceduralMeshFactory.MakePrimitive("ThaalRimLeft", PrimitiveType.Cylinder, brassMat, parent,
                new Vector3(-0.14f, 0.010f, 0f), Vector3.zero, new Vector3(0.16f, 0.010f, 0.16f));
            ProceduralMeshFactory.MakePrimitive("ThaalRimRight", PrimitiveType.Cylinder, brassMat, parent,
                new Vector3(0.14f, 0.010f, 0f), Vector3.zero, new Vector3(0.16f, 0.010f, 0.16f));
            ProceduralMeshFactory.MakePrimitive("ChashniPool", PrimitiveType.Cylinder, syrupMat, parent,
                new Vector3(0f, 0.019f, 0f), Vector3.zero, new Vector3(dishR * 1.95f, 0.003f, dishR * 1.95f));

            // Custom coiled spiral Jalebi tube mesh!
            Mesh jalebiMesh = CreateJalebiSpiralMesh();
            Vector3[] coords =
            {
                new Vector3(-0.125f, 0.028f,  0.024f),
                new Vector3(-0.042f, 0.028f,  0.040f),
                new Vector3( 0.046f, 0.028f,  0.032f),
                new Vector3( 0.128f, 0.028f, -0.010f),
                new Vector3(-0.092f, 0.028f, -0.044f),
                new Vector3( 0.008f, 0.028f, -0.042f),
                // Upper overlapping glossy layer
                new Vector3(-0.056f, 0.046f,  0.004f),
                new Vector3( 0.038f, 0.046f, -0.002f),
                new Vector3(-0.006f, 0.062f,  0.008f)
            };
            for (int i = 0; i < coords.Length; i++)
            {
                float yaw = i * 48f;
                float tilt = i >= 6 ? 14f : 4f;
                ProceduralMeshFactory.MakePart($"Jalebi_{i}", jalebiMesh, jalebiMat, parent,
                    coords[i], new Vector3(tilt, yaw, (i % 2 == 0 ? 1 : -1) * 6f), Vector3.one);
                // Tiny pistachio garnish flecks on top coils
                if (i >= 5)
                {
                    ProceduralMeshFactory.MakePrimitive($"Pista_{i}", PrimitiveType.Sphere, pistaMat, parent,
                        coords[i] + new Vector3(0.010f, 0.011f, -0.008f), Vector3.zero, new Vector3(0.008f, 0.005f, 0.006f));
                }
            }
        }

        private static Mesh CreateBreadPakodaMesh()
        {
            var mesh = new Mesh { name = "Mesh_BreadPakoda" };
            float w = 0.048f;
            float d = 0.044f;
            float h = 0.024f;
            // Right/isosceles thick triangular slice
            Vector3 b0 = new Vector3(-w, 0f, -d);
            Vector3 b1 = new Vector3( w, 0f, -d);
            Vector3 b2 = new Vector3(0f, 0f,  d);
            Vector3 t0 = b0 + Vector3.up * h;
            Vector3 t1 = b1 + Vector3.up * h;
            Vector3 t2 = b2 + Vector3.up * h;

            var verts = new[]
            {
                // Top
                t0, t1, t2,
                // Bottom
                b0, b2, b1,
                // Side 0-1
                b0, b1, t1, t0,
                // Side 1-2
                b1, b2, t2, t1,
                // Side 2-0
                b2, b0, t0, t2
            };
            var tris = new[]
            {
                0, 2, 1,
                3, 5, 4,
                6, 8, 7, 6, 9, 8,
                10, 12, 11, 10, 13, 12,
                14, 16, 15, 14, 17, 16
            };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateJalebiSpiralMesh()
        {
            // Sweeps a circular tube along a 2.6-turn flat Archimedean spiral!
            int pathSteps = 44;
            int ringSides = 8;
            float tubeRadius = 0.0068f;
            var verts = new List<Vector3>((pathSteps + 1) * ringSides);
            var tris = new List<int>(pathSteps * ringSides * 6);

            Vector3[] centers = new Vector3[pathSteps + 1];
            for (int i = 0; i <= pathSteps; i++)
            {
                float u = (float)i / pathSteps;
                float angle = u * Mathf.PI * 2f * 2.65f;
                float rad = Mathf.Lerp(0.006f, 0.042f, u);
                float lift = Mathf.Sin(u * Mathf.PI * 5f) * 0.002f;
                centers[i] = new Vector3(Mathf.Cos(angle) * rad, lift, Mathf.Sin(angle) * rad);
            }

            for (int i = 0; i <= pathSteps; i++)
            {
                Vector3 tangent = i < pathSteps
                    ? (centers[i + 1] - centers[i]).normalized
                    : (centers[i] - centers[i - 1]).normalized;
                Vector3 up = Vector3.up;
                Vector3 side = Vector3.Cross(tangent, up).normalized;
                if (side.sqrMagnitude < 0.001f) side = Vector3.right;
                Vector3 normal = Vector3.Cross(side, tangent).normalized;

                for (int s = 0; s < ringSides; s++)
                {
                    float a = (s / (float)ringSides) * Mathf.PI * 2f;
                    verts.Add(centers[i] + (side * Mathf.Cos(a) + normal * Mathf.Sin(a)) * tubeRadius);
                }
            }

            for (int i = 0; i < pathSteps; i++)
            {
                int rowA = i * ringSides;
                int rowB = (i + 1) * ringSides;
                for (int s = 0; s < ringSides; s++)
                {
                    int nextS = (s + 1) % ringSides;
                    int i0 = rowA + s;
                    int i1 = rowA + nextS;
                    int i2 = rowB + s;
                    int i3 = rowB + nextS;
                    tris.Add(i0); tris.Add(i2); tris.Add(i1);
                    tris.Add(i1); tris.Add(i2); tris.Add(i3);
                }
            }

            var mesh = new Mesh { name = "Mesh_JalebiSpiral" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateTrapezoidGlassMesh(float backZ, float frontBottomZ, float frontTopZ, float bottomY, float topY)
        {
            float halfT = 0.002f;
            Vector3[] p =
            {
                new Vector3(-halfT, bottomY, backZ),
                new Vector3(-halfT, bottomY, frontBottomZ),
                new Vector3(-halfT, topY,    frontTopZ),
                new Vector3(-halfT, topY,    backZ),
                new Vector3( halfT, bottomY, backZ),
                new Vector3( halfT, bottomY, frontBottomZ),
                new Vector3( halfT, topY,    frontTopZ),
                new Vector3( halfT, topY,    backZ)
            };
            var tris = new[]
            {
                // Left face (-X)
                0, 1, 2, 0, 2, 3,
                // Right face (+X)
                4, 7, 6, 4, 6, 5
            };
            var mesh = new Mesh { name = "Mesh_TrapezoidGlass" };
            mesh.vertices = p;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void CreateBeamBetween(string name, Transform parent, Vector3 a, Vector3 b, float thickness, Material mat)
        {
            Vector3 dir = b - a;
            float len = dir.magnitude;
            if (len < 0.001f) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = (a + b) * 0.5f;
            go.transform.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up) * Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(thickness, len, thickness);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(col);
                else UnityEngine.Object.DestroyImmediate(col);
            }
        }

        private static Material MakeVitrineGlassMaterial(string name, Color color)
        {
            // Ultra-clear low-glare transparent glass so snacks are crisp from BOTH front & rear!
            var mat = GamePalette.MakeLitTransparent(name, new Color(0.80f, 0.92f, 0.96f, 0.14f));
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.12f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.0f);
            if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 0f);
            return mat;
        }
    }
}
