using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    public enum DeliveryBoxKind
    {
        Ingredient,
        Cup,
        FoodCase
    }

    [System.Serializable]
    public struct DeliveryBoxOrder
    {
        public DeliveryBoxKind Kind;
        public IngredientId Ingredient;
        public CupType Cup;
        public int FoodCaseKindIndex; // 0=Samosa, 1=Poha, 2=BreadPakoda, 3=Jalebi
        public int Quantity;
        public string Label;
    }

    public class DeliveryCrate : MonoBehaviour, IInteractable
    {
        public DeliveryBoxKind BoxKind = DeliveryBoxKind.Ingredient;
        public IngredientId Ingredient;
        public int Quantity = 6;
        public CupType? BonusCupType;
        public int BonusCupQty;
        public int FoodCaseKindIndex = -1;
        public string BoxLabel = "Delivery Box";

        public string PromptTitle
        {
            get
            {
                if (BoxKind == DeliveryBoxKind.FoodCase)
                {
                    string lbl = string.IsNullOrEmpty(BoxLabel) && FoodCaseKindIndex >= 0
                        ? ChaiThela.Advanced.DisplayCaseCatalog.GetShortName((ChaiThela.Advanced.DisplayCaseKind)FoodCaseKindIndex) + " Case"
                        : BoxLabel;
                    return $"Food Case Box ({lbl})";
                }
                if (BonusCupType.HasValue) return $"Delivery Box ({BonusCupQty} {BonusCupType} Cups)";
                return $"Delivery Box ({Ingredient} ×{Quantity})";
            }
        }

        public string PromptAction => BoxKind == DeliveryBoxKind.FoodCase
            ? "[E] Unpack & Install on Flagship Thela"
            : "[E] Unpack to Stall Stock";

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (BoxKind == DeliveryBoxKind.FoodCase && FoodCaseKindIndex >= 0)
            {
                EconomyDomain.Instance?.UnlockFoodCase(FoodCaseKindIndex);
                var adv = Object.FindAnyObjectByType<ChaiThela.Advanced.AdvancedThelaController>();
                if (adv != null)
                {
                    bool placed = adv.BuyAndPlaceCase((ChaiThela.Advanced.DisplayCaseKind)FoodCaseKindIndex, chargeCash: false);
                    if (placed)
                        EconomyDomain.Instance?.RaiseToast($"Unlocked & Installed {BoxLabel}!", GamePalette.UiSage);
                    else
                        EconomyDomain.Instance?.RaiseToast($"Unlocked {BoxLabel}! (All 6 shelves full — swap with [RMB])", GamePalette.UiBrass);
                }
                else
                {
                    EconomyDomain.Instance?.RaiseToast($"Unlocked {BoxLabel}!", GamePalette.UiSage);
                }
            }
            else if (BonusCupType.HasValue)
            {
                EconomyDomain.Instance?.AddCups(BonusCupType.Value, BonusCupQty);
                EconomyDomain.Instance?.RaiseToast($"Unpacked {BonusCupQty} {BonusCupType.Value} Cups!", GamePalette.UiSage);
            }
            else
            {
                EconomyDomain.Instance?.AddStock(Ingredient, Quantity);
                EconomyDomain.Instance?.RaiseToast($"Unpacked {Quantity}× {Ingredient}!", GamePalette.UiSage);
            }
            ProceduralAudioBank.Instance?.PlayClick();
            DeliveryRider.NotifyBoxRemoved(this);
            Destroy(gameObject);
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }

    /// <summary>
    /// Queued KiranaKart scooter delivery system:
    /// - NEVER overwrites back-to-back paid orders (FIFO queue of batches!)
    /// - Delivers right beside whichever Thela the player is closest to (Starter or Advanced Flagship!)
    /// - 1 ordered item = 1 physical delivery box, neatly stacked vertically on top of each other!
    /// </summary>
    public class DeliveryRider : MonoBehaviour
    {
        public static DeliveryRider Instance { get; private set; }
        public static readonly List<DeliveryCrate> ActiveBoxes = new List<DeliveryCrate>();

        public Transform DropOffAnchor;

        private readonly Queue<List<DeliveryBoxOrder>> _pendingBatches = new Queue<List<DeliveryBoxOrder>>();
        private List<DeliveryBoxOrder> _currentBatch;
        private bool _active;
        private bool _delivered;
        private Vector3 _startPos;
        private Vector3 _stopPos;
        private Vector3 _dropBasePos;
        private Vector3 _exitPos;
        private float _phaseT;
        private GameObject _scooterRoot;

        private void Awake()
        {
            Instance = this;
            ActiveBoxes.Clear();
        }

        public static void NotifyBoxRemoved(DeliveryCrate crate)
        {
            ActiveBoxes.Remove(crate);
        }

        public void DispatchOrder(IngredientId id, int qty)
        {
            EnqueueBatch(new List<DeliveryBoxOrder>
            {
                new DeliveryBoxOrder { Kind = DeliveryBoxKind.Ingredient, Ingredient = id, Quantity = qty, Label = id.ToString() }
            });
        }

        public void DispatchCupOrder(CupType type, int qty)
        {
            EnqueueBatch(new List<DeliveryBoxOrder>
            {
                new DeliveryBoxOrder { Kind = DeliveryBoxKind.Cup, Cup = type, Quantity = qty, Label = $"{type} Cups" }
            });
        }

        public void DispatchFoodCase(int kindIndex, string label)
        {
            EnqueueBatch(new List<DeliveryBoxOrder>
            {
                new DeliveryBoxOrder { Kind = DeliveryBoxKind.FoodCase, FoodCaseKindIndex = kindIndex, Quantity = 1, Label = label }
            });
        }

        public void EnqueueBatch(List<DeliveryBoxOrder> orders)
        {
            if (orders == null || orders.Count == 0) return;
            _pendingBatches.Enqueue(new List<DeliveryBoxOrder>(orders));
            if (!_active)
            {
                StartNextBatch();
            }
            else
            {
                EconomyDomain.Instance?.RaiseToast($"Queued {orders.Count} more box{(orders.Count > 1 ? "es" : "")} · Rider on the way!", GamePalette.UiBrass);
            }
        }

        private void StartNextBatch()
        {
            if (_pendingBatches.Count == 0)
            {
                _active = false;
                if (_scooterRoot != null) _scooterRoot.SetActive(false);
                return;
            }

            _currentBatch = _pendingBatches.Dequeue();
            if (_scooterRoot == null)
                _scooterRoot = BuildScooterVisual();

            Vector3 stallPos = ResolveActiveStallPosition();
            // Park rider on nearest road lane parallel to stall X, dropping boxes cleanly on sidewalk beside stall!
            float dropZ = stallPos.z >= 0f ? stallPos.z - 2.1f : stallPos.z + 2.1f;
            float roadZ = stallPos.z >= 0f ? 4.6f : -4.6f;

            _startPos = new Vector3(-34f, 0f, roadZ);
            _stopPos = new Vector3(stallPos.x + 1.4f, 0f, roadZ);
            _dropBasePos = new Vector3(stallPos.x + 2.0f, 0.16f, Mathf.Clamp(dropZ, -11.5f, 11.5f));
            _exitPos = new Vector3(36f, 0f, roadZ);

            _scooterRoot.transform.position = _startPos;
            _scooterRoot.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            _scooterRoot.SetActive(true);
            _active = true;
            _delivered = false;
            _phaseT = 0f;

            int count = _currentBatch.Count;
            EconomyDomain.Instance?.RaiseToast($"KiranaKart rider dispatched ({count} box{(count > 1 ? "es" : "")})! ETA ~5s", GamePalette.UiBrass);
        }

        private Vector3 ResolveActiveStallPosition()
        {
            Vector3 playerPos = PlayerController.Instance != null ? PlayerController.Instance.transform.position : Vector3.zero;
            Vector3 best = DropOffAnchor != null ? DropOffAnchor.position : new Vector3(-9.8f, 0.16f, 10.2f);
            float bestD = Vector3.Distance(playerPos, best);

            var adv = Object.FindAnyObjectByType<ChaiThela.Advanced.AdvancedThelaController>();
            if (adv != null)
            {
                float dAdv = Vector3.Distance(playerPos, adv.transform.position);
                if (dAdv < bestD) best = adv.transform.position;
            }
            return best;
        }

        private void Update()
        {
            if (!_active || _scooterRoot == null) return;

            _phaseT += Time.deltaTime;
            if (!_delivered)
            {
                _scooterRoot.transform.position = Vector3.MoveTowards(_scooterRoot.transform.position, _stopPos, Time.deltaTime * 9.0f);
                if (Vector3.Distance(_scooterRoot.transform.position, _stopPos) < 0.25f)
                {
                    _delivered = true;
                    _phaseT = 0f;
                    ProceduralAudioBank.Instance?.PlayHorn();
                    SpawnStackedBoxes(_currentBatch);
                    int n = _currentBatch != null ? _currentBatch.Count : 1;
                    EconomyDomain.Instance?.RaiseToast($"KiranaKart arrived! {n} box{(n > 1 ? "es" : "")} stacked by your stall.", GamePalette.UiBrass);
                }
            }
            else if (_phaseT > 1.6f)
            {
                _scooterRoot.transform.position = Vector3.MoveTowards(_scooterRoot.transform.position, _exitPos, Time.deltaTime * 10.5f);
                if (Vector3.Distance(_scooterRoot.transform.position, _exitPos) < 0.45f)
                {
                    StartNextBatch();
                }
            }
        }

        private void SpawnStackedBoxes(List<DeliveryBoxOrder> orders)
        {
            if (orders == null || orders.Count == 0) return;

            // Prune destroyed references
            for (int i = ActiveBoxes.Count - 1; i >= 0; i--)
                if (ActiveBoxes[i] == null) ActiveBoxes.RemoveAt(i);

            // Find current stack height right at dropBasePos (stack cleanly on top of any unopened boxes!)
            const float boxH = 0.34f;
            int stackIndex = 0;
            for (int i = 0; i < ActiveBoxes.Count; i++)
            {
                Vector3 p = ActiveBoxes[i].transform.position;
                if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(_dropBasePos.x, _dropBasePos.z)) < 0.7f)
                    stackIndex++;
            }

            for (int i = 0; i < orders.Count; i++)
            {
                var ord = orders[i];
                bool isCase = ord.Kind == DeliveryBoxKind.FoodCase;
                float curH = isCase ? 0.38f : boxH;
                Vector3 size = isCase ? new Vector3(0.56f, curH, 0.46f) : new Vector3(0.46f, boxH, 0.42f);

                // Subtle organic alternating yaw so stacked boxes feel physically real & readable!
                float yaw = (stackIndex % 2 == 0 ? 1f : -1f) * Random.Range(2f, 8f);
                Vector3 pos = new Vector3(_dropBasePos.x, _dropBasePos.y + curH * 0.5f + stackIndex * 0.355f, _dropBasePos.z);

                Color boxCol = isCase ? GamePalette.RoyalTeal
                             : ord.Kind == DeliveryBoxKind.Cup ? GamePalette.WallCream
                             : GamePalette.WallOchre;
                Color bandCol = isCase ? GamePalette.Marigold
                              : ord.Kind == DeliveryBoxKind.Cup ? GamePalette.RoyalTeal
                              : GamePalette.Vermilion;

                var crate = ProceduralMeshFactory.MakePrimitive($"DeliveryBox_{ord.Label}_{i}", PrimitiveType.Cube,
                    GamePalette.MakeToon($"Mat_Box_{ord.Kind}", boxCol, 0.14f, 0.06f, 0.0038f),
                    null, pos, new Vector3(0f, yaw, 0f), size, true);
                ProceduralMeshFactory.MakePrimitive("BoxBand", PrimitiveType.Cube,
                    GamePalette.MakeToon($"Mat_BoxBand_{ord.Kind}", bandCol),
                    crate.transform, new Vector3(0f, 0.04f, 0f), Vector3.zero, new Vector3(1.03f, 0.18f, 1.03f));

                var dc = crate.AddComponent<DeliveryCrate>();
                dc.BoxKind = ord.Kind;
                dc.Ingredient = ord.Ingredient;
                dc.Quantity = ord.Quantity;
                dc.FoodCaseKindIndex = ord.FoodCaseKindIndex;
                dc.BoxLabel = ord.Label;
                if (ord.Kind == DeliveryBoxKind.Cup)
                {
                    dc.BonusCupType = ord.Cup;
                    dc.BonusCupQty = ord.Quantity;
                }

                ActiveBoxes.Add(dc);
                stackIndex++;
            }
        }

        private GameObject BuildScooterVisual()
        {
            var root = new GameObject("KiranaKart_Scooter");
            var bodyMat = GamePalette.MakeToon("Mat_Scooter", GamePalette.Saffron, 0.25f, 0.3f, 0.004f);
            var darkMat = GamePalette.MakeToon("Mat_Tire", GamePalette.OutlineInk);
            var boxMat = GamePalette.MakeToon("Mat_DelBox", GamePalette.MintFresh);

            ProceduralMeshFactory.MakePrimitive("Chassis", PrimitiveType.Cube, bodyMat, root.transform, new Vector3(0, 0.55f, 0), Vector3.zero, new Vector3(0.55f, 0.38f, 1.45f));
            ProceduralMeshFactory.MakePrimitive("Stem", PrimitiveType.Cube, bodyMat, root.transform, new Vector3(0, 0.92f, 0.52f), new Vector3(-12, 0, 0), new Vector3(0.42f, 0.58f, 0.22f));
            ProceduralMeshFactory.MakePrimitive("Handle", PrimitiveType.Cylinder, darkMat, root.transform, new Vector3(0, 1.18f, 0.45f), new Vector3(0, 0, 90), new Vector3(0.06f, 0.34f, 0.06f));
            ProceduralMeshFactory.MakePrimitive("WheelF", PrimitiveType.Cylinder, darkMat, root.transform, new Vector3(0, 0.24f, 0.58f), new Vector3(0, 0, 90), new Vector3(0.44f, 0.08f, 0.44f));
            ProceduralMeshFactory.MakePrimitive("WheelB", PrimitiveType.Cylinder, darkMat, root.transform, new Vector3(0, 0.24f, -0.52f), new Vector3(0, 0, 90), new Vector3(0.44f, 0.08f, 0.44f));
            ProceduralMeshFactory.MakePrimitive("CargoBox", PrimitiveType.Cube, boxMat, root.transform, new Vector3(0, 1.02f, -0.58f), Vector3.zero, new Vector3(0.54f, 0.48f, 0.46f));

            var rider = ProceduralMeshFactory.BuildStylizedNpc("Rider", root.transform, GamePalette.SkinWarmB, GamePalette.MintFresh, GamePalette.TrousersSlate, GamePalette.HairDark, 2);
            rider.transform.localPosition = new Vector3(0, 0.25f, 0.05f);
            root.SetActive(false);
            return root;
        }
    }
}
