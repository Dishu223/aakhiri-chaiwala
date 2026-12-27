using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Cup stack dispenser whose visible cup count mirrors ACTUAL EconomyDomain stock in real time
    /// (0 stock = 0 cups shown on the thela!).
    /// Phase 4: Exposes RefillPulse() for SupplyDeliveryCrate unpack animations.
    /// [E] = pick up 1 cup · Tap [R] = whole stack (up to 6) · Hold [R] = choose exact count!
    /// </summary>
    public class CupStackDispenser : MonoBehaviour, IInteractable
    {
        public CupType Type = CupType.Kulhad;
        public string DisplayName = "Kulhad Stack";
        public int MaxVisibleStack = 8;

        private readonly List<GameObject> _visualCups = new List<GameObject>();
        private Mesh _cupMesh;
        private Material _cupMat;

        private void Awake()
        {
            _cupMesh = Type == CupType.Kulhad ? ProceduralMeshFactory.CreateKulhadMesh()
                     : Type == CupType.CuttingGlass ? ProceduralMeshFactory.CreateCuttingGlassMesh()
                     : ProceduralMeshFactory.CreatePaperCupMesh();
            Color col = Type == CupType.Kulhad ? GamePalette.TerracottaCup
                      : Type == CupType.CuttingGlass ? GamePalette.GlassTint
                      : GamePalette.UiParchment;
            _cupMat = Type == CupType.CuttingGlass
                ? CupItem.GetOrCreateSharedClearGlassMaterial()
                : GamePalette.MakeToon($"Mat_Disp_{Type}", col, 0.25f, 0.08f, 0.0025f);
        }

        private void Start()
        {
            if (EconomyDomain.Instance != null)
                EconomyDomain.Instance.OnEconomyChanged += RefreshVisualStock;
            RefreshVisualStock();
        }

        private void OnDestroy()
        {
            if (EconomyDomain.Instance != null)
                EconomyDomain.Instance.OnEconomyChanged -= RefreshVisualStock;
        }

        public void RefillPulse()
        {
            RefreshVisualStock();
            Effects.ProceduralAnimDirector.PlaySnapBounce(transform);
        }

        public void RefreshVisualStock()
        {
            for (int i = _visualCups.Count - 1; i >= 0; i--)
                if (_visualCups[i] != null) Destroy(_visualCups[i]);
            _visualCups.Clear();

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var ch = transform.GetChild(i);
                if (ch.name.StartsWith("Stack_"))
                    Destroy(ch.gameObject);
            }

            int stock = EconomyDomain.Instance != null ? EconomyDomain.Instance.GetCupStock(Type) : 0;
            int visCount = Mathf.Clamp(stock, 0, MaxVisibleStack);
            string fbxKey = GetCatalogKey(Type);
            for (int i = 0; i < visCount; i++)
            {
                var slot = new GameObject($"Stack_{i}");
                slot.transform.SetParent(transform, false);
                slot.transform.localPosition = new Vector3(0f, i * 0.042f, 0f);
                if (BlenderAssetIntegrator.TryAttachByKey(slot, fbxKey, Vector3.zero, Vector3.zero, 0.09f, true, false) == null)
                {
                    ProceduralMeshFactory.MakePart("FallbackMesh", _cupMesh, _cupMat, slot.transform,
                        Vector3.zero, Vector3.zero, Vector3.one);
                }
                _visualCups.Add(slot);
            }

            var bc = GetComponent<BoxCollider>();
            if (bc != null)
            {
                float h = visCount == 0 ? 0.08f : (0.09f + (visCount - 1) * 0.036f);
                bc.size = new Vector3(0.12f, h, 0.12f);
                bc.center = new Vector3(0f, h * 0.5f, 0f);
            }
        }

        public string PromptTitle
        {
            get
            {
                int stock = EconomyDomain.Instance != null ? EconomyDomain.Instance.GetCupStock(Type) : 0;
                return stock > 0 ? $"{DisplayName} ({stock} left)" : $"{DisplayName} (EMPTY)";
            }
        }

        public string PromptAction
        {
            get
            {
                var interactor = PlayerInteractor.Instance;
                var heldCup = GetReturnableCupFromActiveHand(interactor);
                if (heldCup != null)
                {
                    if (heldCup.StackCount > 1)
                        return $"[E] Return 1 Cup to Stack  ·  [RMB] Return All (×{heldCup.StackCount})";
                    return "[E] Return Cup to Stack";
                }

                if (interactor != null && interactor.ActiveHeld is CupItem filledCup && filledCup.IsFilled && filledCup.Type == Type)
                    return "Cannot stack filled cup!";

                int stock = EconomyDomain.Instance != null ? EconomyDomain.Instance.GetCupStock(Type) : 0;
                if (stock <= 0) return "Order more via Phone [Tab]";
                return "[E] Take 1  ·  [R] Stack (Hold [R]: Pick #)";
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            var returnable = GetReturnableCupFromActiveHand(interactor);
            if (returnable != null)
            {
                TryReturnCup(interactor, returnable, 1);
                return;
            }

            if (interactor != null && interactor.ActiveHeld is CupItem filledCup && filledCup.IsFilled && filledCup.Type == Type)
            {
                EconomyDomain.Instance?.RaiseToast("Can't return a filled cup to the empty stack!", GamePalette.UiVermilion);
                return;
            }

            TakeAmount(interactor, 1);
        }

        public void OnSecondaryInteract(PlayerInteractor interactor)
        {
            var returnable = GetReturnableCupFromActiveHand(interactor);
            if (returnable != null)
                TryReturnCup(interactor, returnable, returnable.StackCount);
        }

        private CupItem GetReturnableCupFromActiveHand(PlayerInteractor interactor)
        {
            if (interactor == null) return null;
            var cup = interactor.ActiveHeld as CupItem;
            if (cup == null || cup.IsFilled || cup.Type != Type) return null;
            return cup;
        }

        public bool TryReturnCup(PlayerInteractor interactor, CupItem cup, int count = 1)
        {
            if (interactor == null || cup == null) return false;
            if (cup.IsFilled)
            {
                EconomyDomain.Instance?.RaiseToast("Can't return a filled cup to the empty stack!", GamePalette.UiVermilion);
                return false;
            }
            if (cup.Type != Type)
            {
                EconomyDomain.Instance?.RaiseToast($"Wrong cup type! This stack holds {Type}.", GamePalette.UiVermilion);
                return false;
            }

            int amount = Mathf.Clamp(count, 1, cup.StackCount);
            if (amount >= cup.StackCount)
            {
                interactor.ConsumeActiveHeld();
            }
            else
            {
                cup.RemoveFromStack(amount);
            }

            EconomyDomain.Instance?.AddCups(Type, amount);
            RefreshVisualStock();
            Effects.ProceduralAnimDirector.PlaySnapBounce(transform);
            ProceduralAudioBank.Instance?.PlayClink();
            EconomyDomain.Instance?.RaiseToast(
                amount > 1 ? $"Returned {amount} {Type} cups to stack" : $"Returned {Type} cup to stack",
                GamePalette.UiSage);
            return true;
        }

        public int GetMaxTakeable(PlayerInteractor interactor)
        {
            int stock = EconomyDomain.Instance != null ? EconomyDomain.Instance.GetCupStock(Type) : 0;
            if (stock <= 0) return 0;

            for (int h = 0; h < 2; h++)
            {
                var item = interactor.GetHand(h);
                if (item is CupItem c && !c.IsFilled && c.Type == Type && c.StackCount < 6)
                    return Mathf.Min(stock, 6 - c.StackCount);
            }
            if (interactor.FindFreeHand() != -1)
                return Mathf.Min(stock, 6);
            return 0;
        }

        public void TakeAmount(PlayerInteractor interactor, int requested)
        {
            int stock = EconomyDomain.Instance != null ? EconomyDomain.Instance.GetCupStock(Type) : 0;
            if (stock <= 0)
            {
                EconomyDomain.Instance?.RaiseToast($"Out of {Type} cups! Order on Phone [Tab]", GamePalette.UiVermilion);
                return;
            }
            int maxCanTake = GetMaxTakeable(interactor);
            if (maxCanTake <= 0)
            {
                EconomyDomain.Instance?.RaiseToast("Hands full! Place an item [Q] first.", GamePalette.UiVermilion);
                return;
            }

            int take = Mathf.Clamp(requested, 1, maxCanTake);
            EconomyDomain.Instance?.AddCups(Type, -take);

            for (int h = 0; h < 2; h++)
            {
                var existing = interactor.GetHand(h) as CupItem;
                if (existing != null && !existing.IsFilled && existing.Type == Type && existing.StackCount < 6)
                {
                    existing.AddToStack(take);
                    ProceduralAudioBank.Instance?.PlayClink();
                    EconomyDomain.Instance?.RaiseToast($"Picked {take} {Type} cup{(take > 1 ? "s" : "")} (×{existing.StackCount})", GamePalette.UiSage);
                    return;
                }
            }

            var cupItem = SpawnSingleCup(Type);
            if (take > 1) cupItem.AddToStack(take - 1);
            interactor.Grab(cupItem);
            ProceduralAudioBank.Instance?.PlayClink();
            EconomyDomain.Instance?.RaiseToast($"Picked {take} {Type} cup{(take > 1 ? "s" : "")}", GamePalette.UiSage);
        }

        private static string GetCatalogKey(CupType type)
        {
            return type == CupType.Kulhad ? "Cup_Kulhad"
                 : type == CupType.CuttingGlass ? "Cup_CuttingGlass"
                 : "Cup_Paper";
        }

        public static CupItem SpawnSingleCup(CupType type)
        {
            string fbxKey = GetCatalogKey(type);
            var cupGo = new GameObject($"Cup_{type}");
            cupGo.AddComponent<BlenderAssetSlot>().AssetName = fbxKey;

            // Attach the EXACT same Blender FBX asset used by RefreshVisualStock() so single cups match the stack 1-for-1
            bool attachedFbx = BlenderAssetIntegrator.TryAttachByKey(
                cupGo, fbxKey, Vector3.zero, Vector3.zero, 0.09f, true, false) != null;

            if (!attachedFbx)
            {
                Mesh mesh = type == CupType.Kulhad ? ProceduralMeshFactory.CreateKulhadMesh()
                          : type == CupType.CuttingGlass ? ProceduralMeshFactory.CreateCuttingGlassMesh()
                          : ProceduralMeshFactory.CreatePaperCupMesh();
                Color col = type == CupType.Kulhad ? GamePalette.TerracottaCup
                          : type == CupType.CuttingGlass ? GamePalette.GlassTint
                          : GamePalette.UiParchment;

                Material cupMat = type == CupType.CuttingGlass
                    ? CupItem.GetOrCreateSharedClearGlassMaterial()
                    : GamePalette.MakeToon($"Mat_{type}Cup", col, 0.25f, 0.08f, 0.0028f);
                ProceduralMeshFactory.MakePart("CupMesh", mesh, cupMat, cupGo.transform, Vector3.zero, Vector3.zero, Vector3.one);
            }

            var liq = ProceduralMeshFactory.MakePrimitive("ChaiLiquid", PrimitiveType.Cylinder,
                GamePalette.MakeToon("Mat_CupLiquid", GamePalette.ChaiBrew, 0.1f, 0.25f, 0f),
                cupGo.transform, new Vector3(0, 0.068f, 0), Vector3.zero, new Vector3(0.062f, 0.006f, 0.062f));
            liq.SetActive(false);

            var bc = cupGo.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.095f, 0.10f, 0.095f);
            bc.center = new Vector3(0, 0.05f, 0);

            var rb = cupGo.AddComponent<Rigidbody>();
            rb.mass = 0.2f;

            var cupItem = cupGo.AddComponent<CupItem>();
            cupItem.Type = type;
            cupItem.DisplayName = type.ToString();
            cupItem.LiquidFillVisual = liq;
            cupItem.HeldLocalPos = new Vector3(0.28f, -0.22f, 0.48f);
            cupItem.HeldLocalRot = Vector3.zero;
            if (type == CupType.CuttingGlass)
                cupItem.ApplyClearGlassLook();
            return cupItem;
        }
    }
}
