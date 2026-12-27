using System;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Phase 2 Hollow Milk Jug & Water Jug dynamic depleting liquid controller.
    /// Drives a real interior liquid surface disc/cylinder inside MilkJug_Hollow.obj / WaterJug_Hollow.obj
    /// from full (1000 ml) down to empty (0 ml) as you pour, and rises smoothly when refilled.
    /// Enforces zero-overflow transfer math: min(requested, sourceAvailable, targetRemaining).
    /// </summary>
    public class LiquidJugVisual : MonoBehaviour
    {
        public IngredientId Ingredient = IngredientId.Milk;
        public Transform LiquidTop;

        [Header("Capacity & Levels (ml)")]
        public float CapacityMl = 1000f;
        [Range(0f, 1000f)]
        public float CurrentMl = 1000f;
        public float DefaultPourStepMl = 200f;
        public int MaxDisplayStock = 12;

        [Header("Hollow Interior Visual Mapping (meters)")]
        [Tooltip("Interior floor Y inside the hollow jug OBJ mesh")]
        public float MinY = 0.026f;
        [Tooltip("Maximum liquid surface Y below the spout/rim")]
        public float MaxY = 0.160f;
        public float MinRadius = 0.043f;
        public float MaxRadius = 0.051f;
        public bool UseHollowInteriorVisual = true;

        /// <summary>Fired whenever liquid is poured from a jug: (jug, ingredient, pouredMl, originPos).</summary>
        public static event Action<LiquidJugVisual, IngredientId, float, Vector3> OnLiquidPoured;

        public bool IsEmpty => CurrentMl <= 0.01f;
        public float FillRatio01 => CapacityMl > 0.01f ? Mathf.Clamp01(CurrentMl / CapacityMl) : 0f;

        private float _displayedFill01;
        private Renderer _liquidRenderer;
        private float _liquidBaseDia = 0.092f;

        private void Awake()
        {
            CurrentMl = Mathf.Clamp(CurrentMl, 0f, CapacityMl);
            EnsureInteriorLiquidDisc();
            _displayedFill01 = FillRatio01;
        }

        private void Start()
        {
            if (EconomyDomain.Instance != null)
                EconomyDomain.Instance.OnEconomyChanged += Refresh;
            SyncFromEconomyIfNeeded();
            Refresh();
        }

        private void OnDestroy()
        {
            if (EconomyDomain.Instance != null)
                EconomyDomain.Instance.OnEconomyChanged -= Refresh;
        }

        private void Update()
        {
            if (LiquidTop == null) return;
            float target = FillRatio01;
            if (Mathf.Abs(_displayedFill01 - target) > 0.001f)
            {
                _displayedFill01 = Mathf.Lerp(_displayedFill01, target, Time.deltaTime * 8f);
                ApplyLiquidHeight(_displayedFill01);
            }
            else if (LiquidTop.gameObject.activeSelf && target > 0.01f)
            {
                var grab = GetComponent<GrabbableItem>();
                bool isHeld = grab != null && grab.IsHeld;
                float y = Mathf.Lerp(MinY, MaxY, _displayedFill01);
                float cylHalfH = Mathf.Max(0.006f, (y - MinY) * 0.5f);
                float midCurve = 1f - 0.18f * Mathf.Abs(_displayedFill01 - 0.42f);
                float fallbackDia = Mathf.Lerp(MinRadius, MaxRadius, midCurve) * 2f;
                float dia = _liquidBaseDia > 0.01f ? _liquidBaseDia : fallbackDia;
                Effects.LiquidMaterialUtility.AnimateLiquidSurface(
                    LiquidTop,
                    new Vector3(0f, MinY + cylHalfH, 0f),
                    new Vector3(dia, cylHalfH, dia),
                    Mathf.Abs(transform.position.x * 3.1f),
                    isSimmering: false,
                    isMoving: isHeld);
            }
        }

        /// <summary>Zero-overflow transfer formula shared across jugs, patila, and cups.</summary>
        public static float ComputeSafeTransfer(float requested, float sourceAvailable, float targetRemaining)
        {
            return Mathf.Max(0f, Mathf.Min(requested, Mathf.Min(sourceAvailable, targetRemaining)));
        }

        /// <summary>
        /// Attempts to pour up to requestedMl respecting both this jug's remaining volume
        /// and the target vessel's remaining capacity. Emits zero stream and clear toast if empty.
        /// </summary>
        public bool TryPour(float requestedMl, float targetRemainingMl, out float pouredMl)
        {
            pouredMl = 0f;
            if (IsEmpty)
            {
                ProceduralAudioBank.Instance?.PlayBad();
                string msg = Ingredient == IngredientId.Milk
                    ? "Milk Jug is empty — order Milk on Phone [Tab]"
                    : "Water Jug is empty — refill at Water Tap / Purifier!";
                EconomyDomain.Instance?.RaiseToast(msg, GamePalette.UiVermilion);
                return false;
            }

            float transfer = ComputeSafeTransfer(requestedMl, CurrentMl, targetRemainingMl);
            if (transfer <= 0.01f)
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast("Target vessel is already full!", GamePalette.UiBrass);
                return false;
            }

            CurrentMl = Mathf.Max(0f, CurrentMl - transfer);
            pouredMl = transfer;
            Refresh();
            OnLiquidPoured?.Invoke(this, Ingredient, pouredMl, transform.position + Vector3.up * MaxY);
            return true;
        }

        public bool TryPour(float targetRemainingMl, out float pouredMl)
        {
            return TryPour(DefaultPourStepMl, targetRemainingMl, out pouredMl);
        }

        public void Refill(float amountMl)
        {
            if (amountMl <= 0f) return;
            CurrentMl = Mathf.Clamp(CurrentMl + amountMl, 0f, CapacityMl);
            Refresh();
        }

        public void RefillFull()
        {
            CurrentMl = CapacityMl;
            Refresh();
        }

        private void SyncFromEconomyIfNeeded()
        {
            if (EconomyDomain.Instance == null) return;
            if (Ingredient == IngredientId.Milk)
            {
                int stock = EconomyDomain.Instance.GetStock(IngredientId.Milk);
                if (stock <= 0) CurrentMl = 0f;
            }
        }

        public void Refresh()
        {
            EnsureInteriorLiquidDisc();
            if (LiquidTop == null) return;

            bool hasVisual = transform.Find(BlenderAssetIntegrator.VisualContainerName) != null;
            if (hasVisual && !UseHollowInteriorVisual)
            {
                LiquidTop.gameObject.SetActive(false);
                return;
            }

            if (Ingredient == IngredientId.Milk && EconomyDomain.Instance != null)
            {
                int qty = EconomyDomain.Instance.GetStock(Ingredient);
                if (qty <= 0 && CurrentMl > 0f)
                {
                    CurrentMl = 0f;
                }
            }

            _displayedFill01 = FillRatio01;
            ApplyLiquidHeight(_displayedFill01);
        }

        private void ApplyLiquidHeight(float fill01)
        {
            if (LiquidTop == null) return;
            bool visible = fill01 > 0.005f;
            LiquidTop.gameObject.SetActive(visible);
            if (!visible) return;

            float y = Mathf.Lerp(MinY, MaxY, fill01);
            // Measure actual hollow jug inner wall at current liquid height (fallback to smooth taper)
            float midCurve = 1f - 0.18f * Mathf.Abs(fill01 - 0.42f);
            float fallbackDia = Mathf.Lerp(MinRadius, MaxRadius, midCurve) * 2f;
            float dia = Effects.LiquidMaterialUtility.TryMeasureInnerWallDiameter(
                transform, LiquidTop, y, out float measuredDia, bandHeightLocal: 0.025f, wallTuck: 0.97f)
                ? measuredDia
                : fallbackDia;
            // Solid-feeling cylinder surface inside hollow interior
            float cylHalfH = Mathf.Max(0.006f, (y - MinY) * 0.5f);
            LiquidTop.localPosition = new Vector3(0f, MinY + cylHalfH, 0f);
            _liquidBaseDia = dia;
            LiquidTop.localScale = new Vector3(dia, cylHalfH, dia);
        }

        private void EnsureInteriorLiquidDisc()
        {
            if (LiquidTop == null)
            {
                Transform existing = transform.Find("InteriorLiquidColumn");
                if (existing != null)
                {
                    LiquidTop = existing;
                }
                else
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    go.name = "InteriorLiquidColumn";
                    go.transform.SetParent(transform, false);
                    var col = go.GetComponent<Collider>();
                    if (col != null) Destroy(col);
                    LiquidTop = go.transform;
                }
            }

            if (_liquidRenderer == null && LiquidTop != null)
                _liquidRenderer = LiquidTop.GetComponent<Renderer>();

            if (_liquidRenderer != null)
            {
                bool isMilk = Ingredient == IngredientId.Milk;
                Color c = isMilk ? GamePalette.ChaiMilk : new Color(0.68f, 0.86f, 0.93f, 1f);
                Effects.LiquidMaterialUtility.ApplyLiquidStyle(_liquidRenderer, c, isMilk ? 0.80f : 0.95f, isMilk ? 0.97f : 0.74f, isMilk ? 0.04f : 0.12f, isMilk ? 0.12f : 0.0f, isMilk ? 0.06f : 0.10f);
            }
        }

        public float GetFillRatio() => FillRatio01;
        public int GetCurrentMl() => Mathf.RoundToInt(CurrentMl);

        public void RefillPulse()
        {
            if (EconomyDomain.Instance != null)
            {
                float econMl = EconomyDomain.Instance.GetStockMl(Ingredient);
                if (econMl > CurrentMl)
                    CurrentMl = Mathf.Clamp(econMl, 0f, CapacityMl);
            }
            Refresh();
            Effects.ProceduralAnimDirector.PlaySnapBounce(transform);
        }
    }
}
