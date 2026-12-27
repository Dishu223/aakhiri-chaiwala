using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Sprint1;

namespace ChaiThela.Gameplay
{
    public class CupItem : GrabbableItem
    {
        public CupType Type = CupType.Kulhad;
        public bool IsFilled { get; private set; }
        public BrewQuality Quality { get; private set; } = BrewQuality.None;
        public bool wasStrained;
        public bool IsStrained => wasStrained;
        public bool IsPlainLiquid { get; private set; }
        public IngredientId LiquidIngredient { get; private set; } = IngredientId.Water;
        public float LiquidMl { get; private set; }
        public float CupCleanliness { get { var g = GetComponent<GrabbableItem>(); return g != null ? g.Cleanliness01 : 1f; } }
        public GameObject LiquidFillVisual;

        public readonly Dictionary<IngredientId, int> BrewIngredients = new Dictionary<IngredientId, int>();
        private readonly List<GameObject> _extraStackVisuals = new List<GameObject>();

        public override string PromptTitle
        {
            get
            {
                string label = Type == CupType.Kulhad ? "Kulhad" : Type == CupType.CuttingGlass ? "Cutting Glass" : "Paper Cup";
                if (IsFilled)
                {
                    if (IsPlainLiquid)
                        return $"{label} ({LiquidIngredient} {Mathf.RoundToInt(LiquidMl)} ml)";
                    string strainTag = wasStrained ? " Strained" : "";
                    return $"{label} ({Quality}{strainTag} Chai)";
                }
                if (HasResidue)
                    return $"Dirty {label} ({Mathf.RoundToInt(Cleanliness01 * 100f)}%)";
                return StackCount > 1 ? $"Empty {label} ×{StackCount}" : $"Empty {label}";
            }
        }

        public override string PromptAction
        {
            get
            {
                var interactor = PlayerInteractor.Instance;
                var held = interactor?.ActiveHeld;
                if (held != null && held.Kind == ToolKind.Channi && !IsFilled)
                    return "[R] Hover Channi Over Cup Rim  ·  [LMB] Pour Through";
                if (held != null && held.Kind == ToolKind.Gamcha && HasResidue)
                    return "[R] / [LMB] Wipe Cup Clean with Gamcha";
                if (IsFilled) return "[E] Pick Up Chai (1/hand)";
                if (!IsHeld && held is CupItem heldCup &&
                    heldCup != this && !heldCup.IsFilled && heldCup.Type == Type)
                {
                    if (StackCount < 6)
                        return heldCup.StackCount > 1
                            ? $"[E] Return 1 Cup to Stack ({StackCount}/6)"
                            : $"[E] Return Cup to Stack ({StackCount}/6)";
                    return "Stack Full (6/6)  ·  [E] Take 1";
                }
                if (!IsHeld && StackCount > 1) return "[E] Take 1  ·  [R] Stack (Hold [R]: Pick #)";
                return "[E] Grab / Stack Cup";
            }
        }

        protected override void Awake()
        {
            base.Awake();
            Kind = ToolKind.Cup;
            IsStackableEmptyCup = !IsFilled;
            if (LiquidFillVisual != null)
                LiquidFillVisual.SetActive(false);
            if (Type == CupType.CuttingGlass)
                ApplyClearGlassLook();
        }

        private void Start()
        {
            if (Type == CupType.CuttingGlass)
                ApplyClearGlassLook();
        }

        private static Material _sharedClearCuttingGlassMat;
        private bool _clearGlassApplied;

        public static Material GetOrCreateSharedClearGlassMaterial()
        {
            if (_sharedClearCuttingGlassMat != null) return _sharedClearCuttingGlassMat;

            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            var m = new Material(sh) { name = "Mat_ClearCuttingGlass_Shared" };
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f); // Transparent
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetInt("_ZWrite", 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            Color gc = new Color(0.90f, 0.96f, 1.00f, 0.24f);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", gc);
            if (m.HasProperty("_Color")) m.SetColor("_Color", gc);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.95f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.04f);
            _sharedClearCuttingGlassMat = m;
            return _sharedClearCuttingGlassMat;
        }

        private static bool IsAlreadyTransparentGlass(Material mat)
        {
            if (mat == null) return false;
            if (mat.renderQueue >= 2900) return true;
            if (mat.HasProperty("_Surface") && mat.GetFloat("_Surface") >= 0.5f) return true;
            if (mat.HasProperty("_BaseColor") && mat.GetColor("_BaseColor").a < 0.85f) return true;
            if (mat.HasProperty("_Color") && mat.GetColor("_Color").a < 0.85f) return true;
            if (mat.shader != null && mat.shader.name.Contains("Glass")) return true;
            return false;
        }

        public bool HasVisualModel()
        {
            return transform.Find("VisualModel") != null;
        }

        public void ApplyClearGlassLook()
        {
            Material fallbackClear = GetOrCreateSharedClearGlassMaterial();
            var rends = GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                if (r == null) continue;
                if (LiquidFillVisual != null && r.transform.IsChildOf(LiquidFillVisual.transform)) continue;
                string nm = r.gameObject.name;
                if (nm.Contains("Outline") || nm.Contains("Shell"))
                {
                    r.gameObject.SetActive(false);
                    continue;
                }

                // Preserve any genuine translucent glass material (e.g. Blender FBX) so single cups match the stack 1-for-1
                if (IsAlreadyTransparentGlass(r.sharedMaterial))
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    _clearGlassApplied = true;
                    continue;
                }

                r.sharedMaterial = fallbackClear;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _clearGlassApplied = true;
            }
        }

        private bool _liquidFitted;
        private Vector3 _liquidBasePos;
        private Vector3 _liquidBaseScale;
        private bool _hasLiquidBase;

        private void FitLiquidInsideCup()
        {
            if (LiquidFillVisual == null || _liquidFitted) return;
            float inset = Type == CupType.Kulhad ? 0.84f
                        : Type == CupType.CuttingGlass ? 0.86f
                        : 0.88f;
            float rimDrop = Type == CupType.CuttingGlass ? 0.014f : 0.012f;
            Effects.LiquidMaterialUtility.FitLiquidInsideVessel(transform, LiquidFillVisual.transform, inset, rimDrop);
            _liquidBasePos = LiquidFillVisual.transform.localPosition;
            _liquidBaseScale = LiquidFillVisual.transform.localScale;
            _hasLiquidBase = true;
            _liquidFitted = true;
        }

        private bool _wasAirborne;
        private float _peakAirborneY;
        private bool _hasShattered;
        private const float ShatterDropHeightMeters = 0.55f;
        private const float ShatterImpactSpeed = 4.2f;

        private void Update()
        {
            if (Type == CupType.CuttingGlass && !_clearGlassApplied) ApplyClearGlassLook();
            // Track peak fall height while freely dropped/tossed (not held, not snapped)
            if (!IsHeld && !_hasShattered && _rb != null && !_rb.isKinematic)
            {
                if (Mathf.Abs(_rb.linearVelocity.y) > 0.35f)
                {
                    if (!_wasAirborne)
                    {
                        _wasAirborne = true;
                        _peakAirborneY = transform.position.y;
                    }
                    else if (transform.position.y > _peakAirborneY)
                    {
                        _peakAirborneY = transform.position.y;
                    }
                }
            }
            else
            {
                _wasAirborne = false;
                _peakAirborneY = transform.position.y;
            }

            if (!IsFilled || LiquidFillVisual == null || !LiquidFillVisual.activeSelf || !_hasLiquidBase) return;
            Effects.LiquidMaterialUtility.AnimateLiquidSurface(
                LiquidFillVisual.transform,
                _liquidBasePos,
                _liquidBaseScale,
                phaseOffset: Mathf.Abs(transform.position.x * 2.3f + transform.position.z * 1.7f),
                isSimmering: false,
                isMoving: IsHeld);
        }

        public void SetStrained(bool strained)
        {
            wasStrained = strained;
        }

        public override void RestoreCleanliness()
        {
            base.RestoreCleanliness();
        }

        public void AddToStack(int delta)
        {
            if (IsFilled) return;
            StackCount = Mathf.Clamp(StackCount + delta, 1, 6);
            RebuildStackVisuals();
        }

        public void RemoveFromStack(int delta)
        {
            if (IsFilled || delta <= 0) return;
            StackCount = Mathf.Clamp(StackCount - delta, 1, 6);
            RebuildStackVisuals();
        }

        public CupItem PopOneFromStack()
        {
            if (StackCount <= 1) return this;
            StackCount--;
            RebuildStackVisuals();
            CupItem popped = CupStackDispenser.SpawnSingleCup(Type);
            if (popped != null)
            {
                if (!popped.HasVisualModel())
                    CopyPrimaryVisualTo(popped);
                if (Type == CupType.CuttingGlass)
                    popped.ApplyClearGlassLook();
            }
            return popped;
        }

        private bool TryFindPrimaryVisual(out MeshFilter srcMf, out MeshRenderer srcMr)
        {
            srcMf = null;
            srcMr = null;
            var mfs = GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < mfs.Length; i++)
            {
                var mf = mfs[i];
                if (mf == null || mf.sharedMesh == null) continue;
                string nm = mf.gameObject.name;
                if (nm.StartsWith("StackCup_") || nm.Contains("Outline") || nm.Contains("Shell")) continue;
                if (LiquidFillVisual != null && mf.transform.IsChildOf(LiquidFillVisual.transform)) continue;
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || mr.sharedMaterial == null) continue;
                srcMf = mf;
                srcMr = mr;
                return true;
            }
            return false;
        }

        private void CopyPrimaryVisualTo(CupItem target)
        {
            if (target == null) return;
            if (!TryFindPrimaryVisual(out MeshFilter srcMf, out MeshRenderer srcMr)) return;

            var tgtMfs = target.GetComponentsInChildren<MeshFilter>(true);
            bool applied = false;
            for (int i = 0; i < tgtMfs.Length; i++)
            {
                var tmf = tgtMfs[i];
                if (tmf == null) continue;
                string nm = tmf.gameObject.name;
                if (nm.StartsWith("StackCup_")) continue;
                if (nm.Contains("Outline") || nm.Contains("Shell"))
                {
                    tmf.gameObject.SetActive(false);
                    continue;
                }
                if (target.LiquidFillVisual != null && tmf.transform.IsChildOf(target.LiquidFillVisual.transform)) continue;
                var tmr = tmf.GetComponent<MeshRenderer>();
                if (tmr == null) continue;

                if (!applied)
                {
                    tmf.sharedMesh = srcMf.sharedMesh;
                    tmr.sharedMaterials = srcMr.sharedMaterials;
                    tmf.transform.localScale = srcMf.transform.localScale;
                    tmr.shadowCastingMode = srcMr.shadowCastingMode;
                    tmr.receiveShadows = srcMr.receiveShadows;
                    applied = true;
                }
                else
                {
                    tmr.enabled = false;
                }
            }
        }

        private void RebuildStackVisuals()
        {
            for (int i = 0; i < _extraStackVisuals.Count; i++)
                if (_extraStackVisuals[i] != null) Destroy(_extraStackVisuals[i]);
            _extraStackVisuals.Clear();

            if (!TryFindPrimaryVisual(out MeshFilter srcMf, out MeshRenderer srcMr)) return;
            var srcMesh = srcMf.sharedMesh;
            if (srcMesh == null || srcMr.sharedMaterials == null || srcMr.sharedMaterials.Length == 0) return;

            // Preserve wrapper rotation and scale relative to the CupItem root (important for Blender FBX normalization)
            Quaternion relRot = Quaternion.Inverse(transform.rotation) * srcMf.transform.rotation;
            Vector3 rootLossy = transform.lossyScale;
            Vector3 srcLossy = srcMf.transform.lossyScale;
            Vector3 relScale = new Vector3(
                Mathf.Abs(rootLossy.x) > 1e-5f ? srcLossy.x / rootLossy.x : 1f,
                Mathf.Abs(rootLossy.y) > 1e-5f ? srcLossy.y / rootLossy.y : 1f,
                Mathf.Abs(rootLossy.z) > 1e-5f ? srcLossy.z / rootLossy.z : 1f);
            Vector3 relBasePos = transform.InverseTransformPoint(srcMf.transform.position);

            for (int i = 1; i < StackCount; i++)
            {
                var g = ProceduralMeshFactory.MakePart($"StackCup_{i}", srcMesh, srcMr.sharedMaterial, transform,
                    relBasePos + new Vector3(0f, i * 0.036f, 0f), relRot.eulerAngles, relScale);
                var gr = g.GetComponent<MeshRenderer>();
                if (gr != null)
                {
                    gr.sharedMaterials = srcMr.sharedMaterials;
                    gr.shadowCastingMode = srcMr.shadowCastingMode;
                    gr.receiveShadows = srcMr.receiveShadows;
                }
                _extraStackVisuals.Add(g);
            }

            var bc = GetComponent<BoxCollider>();
            if (bc != null)
            {
                float h = 0.10f + (StackCount - 1) * 0.036f;
                bc.size = new Vector3(0.11f, h, 0.11f);
                bc.center = new Vector3(0f, h * 0.5f, 0f);
            }
        }

        public override void OnPrimaryInteract(PlayerInteractor interactor)
        {
            // If held player item is a brewed Patila, pour directly into this cup (or through hovered Channi!)
            var heldPatila = interactor.ActiveHeld != null ? interactor.ActiveHeld.GetComponent<ChaiPatila>() : null;
            if (heldPatila != null && !IsFilled && heldPatila.IsBrewComplete && heldPatila.ServingsRemaining > 0)
            {
                var otherHand = interactor.GetHand(1 - interactor.ActiveHand);
                var channi = otherHand != null ? otherHand.GetComponent<ChanniStrainer>() : null;
                if (channi != null && channi.IsHoveringCup(this))
                {
                    heldPatila.PourThroughChanni(this, channi);
                    return;
                }
                heldPatila.PourIntoCup(this);
                return;
            }

            // If holding a matching empty cup, return/stack it back on top of this world cup stack!
            if (!IsHeld && !IsFilled && interactor.ActiveHeld is CupItem heldCup &&
                heldCup != this && !heldCup.IsFilled && heldCup.Type == Type && StackCount < 6)
            {
                AddToStack(1);
                if (heldCup.StackCount <= 1)
                    interactor.ConsumeActiveHeld();
                else
                    heldCup.RemoveFromStack(1);
                Audio.ProceduralAudioBank.Instance?.PlayClink();
                EconomyDomain.Instance?.RaiseToast($"Stacked {Type} cup ({StackCount}/6)", GamePalette.UiSage);
                return;
            }

            // If this is a placed empty stack (> 1 cup), [E] takes just 1 cup!
            if (!IsFilled && StackCount > 1 && !IsHeld)
            {
                if (interactor.FindFreeHand() == -1 && !interactor.CanGrabItem(this))
                {
                    EconomyDomain.Instance?.RaiseToast("Hands full!", Core.GamePalette.UiVermilion);
                    return;
                }
                var one = PopOneFromStack();
                interactor.Grab(one);
                Audio.ProceduralAudioBank.Instance?.PlayClink();
                return;
            }
            base.OnPrimaryInteract(interactor);
        }

        public CupItem PopMultipleFromStack(int count)
        {
            int take = Mathf.Clamp(count, 1, StackCount);
            if (take >= StackCount) return this;
            StackCount -= take;
            RebuildStackVisuals();
            var bundle = CupStackDispenser.SpawnSingleCup(Type);
            if (bundle != null)
            {
                if (!bundle.HasVisualModel())
                    CopyPrimaryVisualTo(bundle);
                if (Type == CupType.CuttingGlass)
                    bundle.ApplyClearGlassLook();
                if (take > 1) bundle.AddToStack(take - 1);
            }
            return bundle;
        }

        public void Fill(Dictionary<IngredientId, int> ingredients, BrewQuality quality, bool strained = false)
        {
            IsFilled = true;
            IsStackableEmptyCup = false;
            Quality = quality;
            wasStrained = strained;
            BrewIngredients.Clear();
            foreach (var kv in ingredients)
                BrewIngredients[kv.Key] = kv.Value;

            bool isNimbu = ingredients.ContainsKey(IngredientId.Water)
                        && !ingredients.ContainsKey(IngredientId.ChaiPatti)
                        && !ingredients.ContainsKey(IngredientId.Milk);
            if (isNimbu)
                DisplayName = "Chilled Nimbu Paani";

            if (LiquidFillVisual != null)
            {
                LiquidFillVisual.SetActive(true);
                FitLiquidInsideCup();
                var r = LiquidFillVisual.GetComponent<Renderer>();
                if (r != null)
                {
                    Color c = isNimbu ? new Color(0.92f, 0.89f, 0.54f, 1f)
                            : quality == BrewQuality.Perfect ? new Color(0.70f, 0.35f, 0.12f, 1f)
                            : quality == BrewQuality.Bad ? new Color(0.30f, 0.16f, 0.08f, 1f)
                            : new Color(0.76f, 0.44f, 0.19f, 1f);
                    float smooth = isNimbu ? 0.94f : 0.88f;
                    float alpha = isNimbu ? 0.78f : 0.95f;
                    float foam = isNimbu ? 0.04f : (quality == BrewQuality.Perfect ? 0.36f : 0.24f);
                    float simmer = isNimbu ? 0.08f : 0.16f;
                    Effects.LiquidMaterialUtility.ApplyLiquidStyle(r, c, smooth, alpha, 0.08f, foam, simmer);
                }
            }
        }

        public void FillWithLiquid(IngredientId ingredient, float ml = 150f)
        {
            IsFilled = true;
            IsPlainLiquid = true;
            IsStackableEmptyCup = false;
            LiquidIngredient = ingredient;
            LiquidMl = Mathf.Max(10f, ml);
            Quality = BrewQuality.None;
            wasStrained = true;
            BrewIngredients.Clear();
            BrewIngredients[ingredient] = 1;

            if (LiquidFillVisual != null)
            {
                LiquidFillVisual.SetActive(true);
                FitLiquidInsideCup();
                var r = LiquidFillVisual.GetComponent<Renderer>();
                if (r != null)
                {
                    bool isMilk = ingredient == IngredientId.Milk;
                    Color c = isMilk
                        ? new Color(0.96f, 0.94f, 0.88f, 1f)
                        : new Color(0.68f, 0.86f, 0.93f, 1f);
                    Effects.LiquidMaterialUtility.ApplyLiquidStyle(r, c, isMilk ? 0.80f : 0.95f, isMilk ? 0.97f : 0.72f, isMilk ? 0.04f : 0.12f, isMilk ? 0.14f : 0.0f, isMilk ? 0.06f : 0.12f);
                }
            }
        }

        public void EmptyLiquid()
        {
            IsFilled = false;
            IsPlainLiquid = false;
            LiquidMl = 0f;
            Quality = BrewQuality.None;
            wasStrained = false;
            IsStackableEmptyCup = true;
            BrewIngredients.Clear();
            if (LiquidFillVisual != null)
                LiquidFillVisual.SetActive(false);
        }

        public bool TransferLiquidTo(CupItem target, ChanniStrainer channi = null)
        {
            if (target == null || target == this || !IsFilled || target.IsFilled) return false;

            if (IsPlainLiquid)
            {
                target.FillWithLiquid(LiquidIngredient, LiquidMl);
                EmptyLiquid();
                return true;
            }

            bool strained = wasStrained;
            if (channi != null && !strained && channi.ReceiveStrainedPour(target, null, 1f / ChanniStrainer.MaxSludge, out int bonusINR))
            {
                strained = true;
                if (bonusINR > 0)
                    EconomyDomain.Instance?.RecordSale(0, bonusINR, "Channi Strained Bonus");
            }
            target.Fill(BrewIngredients, Quality, strained);
            EmptyLiquid();
            return true;
        }
    
        private void OnCollisionEnter(Collision collision)
        {
            if (_hasShattered || IsHeld || collision == null) return;
            // Only Cutting Glass and Terracotta Kulhad shatter (paper cups just bounce)
            if (Type != CupType.CuttingGlass && Type != CupType.Kulhad) return;

            float impactSpeed = collision.relativeVelocity.magnitude;
            float dropHeight = _wasAirborne ? Mathf.Max(0f, _peakAirborneY - transform.position.y) : 0f;
            _wasAirborne = false;

            // Throwing onto any NPC (customer or passerby) breaks the cup cleanly at a lower threshold!
            var npcHit = collision.gameObject.GetComponentInParent<NpcHitReaction>();
            var customer = collision.gameObject.GetComponentInParent<CustomerAgent>();
            bool hitNpc = npcHit != null || customer != null || collision.gameObject.GetComponentInParent<UnityEngine.AI.NavMeshAgent>() != null;

            if (hitNpc)
            {
                if (impactSpeed < 1.6f)
                    return;
                if (npcHit != null)
                    npcHit.TakeHit(transform.position);
            }
            else
            {
                if (dropHeight < ShatterDropHeightMeters && impactSpeed < ShatterImpactSpeed)
                    return;

                // Ignore ultra-soft taps against other cups during stacking
                if (collision.gameObject.GetComponentInParent<CupItem>() != null && impactSpeed < 4.5f)
                    return;
            }

            _hasShattered = true;
            Vector3 hitPt = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            Vector3 hitNrm = collision.contactCount > 0 ? collision.GetContact(0).normal : Vector3.up;

            Color liqCol = IsPlainLiquid
                ? (LiquidIngredient == IngredientId.Milk ? Effects.FluidPourStream.MilkColor : Effects.FluidPourStream.WaterColor)
                : (Quality == BrewQuality.Perfect ? Effects.FluidPourStream.KadakChaiColor : Effects.FluidPourStream.ChaiColor);

            Effects.CupShatterFX.Shatter(hitPt, hitNrm, collision.relativeVelocity, Type, IsFilled, liqCol);

            // If stacked empty cups were tossed from high up, keep remaining stack minus 1 broken cup
            if (!IsFilled && StackCount > 1)
            {
                _hasShattered = false;
                AddToStack(-1);
                return;
            }

            Destroy(gameObject);
        }
    }
}
