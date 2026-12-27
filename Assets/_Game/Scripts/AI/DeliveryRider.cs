using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;
using ChaiThela.Sprint1;

namespace ChaiThela.Gameplay
{
    public enum DeliveryBoxKind
    {
        Ingredient,
        Cup,
        FoodCase,
        StallUpgrade
    }

    [Serializable]
    public struct DeliveryBoxOrder
    {
        public DeliveryBoxKind Kind;
        public IngredientId Ingredient;
        public CupType Cup;
        public StallUpgradeId UpgradeId;
        public int FoodCaseKindIndex; // 0=Samosa, 1=Poha, 2=BreadPakoda, 3=Jalebi
        public int Quantity;
        public string Label;
    }

    /// <summary>
    /// Legacy single-box crate kept for compatibility with any existing references.
    /// Phase 4 prefers SupplyDeliveryCrate for batched multi-item unpacking.
    /// </summary>
    public class DeliveryCrate : MonoBehaviour, IInteractable
    {
        public DeliveryBoxKind BoxKind = DeliveryBoxKind.Ingredient;
        public IngredientId Ingredient;
        public int Quantity = 6;
        public CupType? BonusCupType;
        public int BonusCupQty;
        public int FoodCaseKindIndex = -1;
        public StallUpgradeId UpgradeId;
        public string BoxLabel = "Delivery Box";

        public string PromptTitle
        {
            get
            {
                if (BoxKind == DeliveryBoxKind.StallUpgrade)
                    return $"Upgrade Box ({BoxLabel})";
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

        public string PromptAction => BoxKind == DeliveryBoxKind.FoodCase || BoxKind == DeliveryBoxKind.StallUpgrade
            ? "[E] Unpack & Install on Thela"
            : "[E] Unpack to Stall Stock";

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (BoxKind == DeliveryBoxKind.StallUpgrade)
            {
                EconomyDomain.Instance?.UnlockUpgrade(UpgradeId);
                DeliveryRider.SpawnStallUpgradeOnCart(UpgradeId);
                EconomyDomain.Instance?.RaiseToast($"Unlocked & Installed {BoxLabel}!", GamePalette.UiBrass);
            }
            else if (BoxKind == DeliveryBoxKind.FoodCase && FoodCaseKindIndex >= 0)
            {
                EconomyDomain.Instance?.UnlockFoodCase(FoodCaseKindIndex);
                var adv = UnityEngine.Object.FindAnyObjectByType<ChaiThela.Advanced.AdvancedThelaController>();
                if (adv != null)
                {
                    bool placed = adv.BuyAndPlaceCase((ChaiThela.Advanced.DisplayCaseKind)FoodCaseKindIndex, chargeCash: false);
                    EconomyDomain.Instance?.RaiseToast(
                        placed ? $"Unlocked & Installed {BoxLabel}!" : $"Unlocked {BoxLabel}! (All 6 shelves full — swap with [RMB])",
                        placed ? GamePalette.UiSage : GamePalette.UiBrass);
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
    /// Lightweight fallback timer spawned only when no DeliveryRider exists in the scene.
    /// Delivers a SupplyDeliveryCrate at the cart supply drop spot after 4–6 seconds.
    /// </summary>
    public class DelayedCrateDropper : MonoBehaviour
    {
        public void ScheduleDrop(List<DeliveryBoxOrder> orders, float delaySeconds)
        {
            StartCoroutine(DropRoutine(new List<DeliveryBoxOrder>(orders), delaySeconds));
        }

        private IEnumerator DropRoutine(List<DeliveryBoxOrder> orders, float delaySeconds)
        {
            EconomyDomain.Instance?.RaiseToast($"Kirana/Mandi order confirmed ({orders.Count} item{(orders.Count == 1 ? "" : "s")})! Crate ETA ~{Mathf.RoundToInt(delaySeconds)}s", GamePalette.UiBrass);
            yield return new WaitForSeconds(delaySeconds);

            Vector3 stallPos = DeliveryRider.ResolveActiveStallPositionStatic(null);
            float dropZ = stallPos.z >= 0f ? stallPos.z - 2.1f : stallPos.z + 2.1f;
            Vector3 dropPos = new Vector3(stallPos.x + 2.0f, 0.16f, Mathf.Clamp(dropZ, -11.5f, 11.5f));
            var crate = DeliveryRider.SpawnSupplyCrateAt(dropPos, orders);
            ProceduralAudioBank.Instance?.PlayHorn();
            EconomyDomain.Instance?.RaiseToast($"Supply crate arrived beside your stall! Press [E] to unpack.", GamePalette.UiBrass);
            DeliveryRider.NotifyDeliveryArrived(crate, orders.Count);
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Phase 4 Queued Kirana/Mandi Scooter Delivery System:
    /// - Dispatches DeliveryRider with FIFO batch queue
    /// - Spawns interactive SupplyDeliveryCrate beside active stall
    /// - If no DeliveryRider exists in the scene, falls back to a 5s timer dropping SupplyDeliveryCrate directly
    /// - Fires OnDeliveryArrived, OnCrateUnpacked, and forwards OnUpgradeUnlocked events
    /// - Spawns physical Tier-1 upgrades (Elaichi/KaliMirch/Gud Dabbas, Serving Tray, 2x Extra Stools, Brass Bell)
    /// </summary>
    public class DeliveryRider : MonoBehaviour
    {
        public static DeliveryRider Instance { get; private set; }
        public static readonly List<DeliveryCrate> ActiveBoxes = new List<DeliveryCrate>();
        public static readonly List<SupplyDeliveryCrate> ActiveCrates = new List<SupplyDeliveryCrate>();

        // Static events for easy UI/VFX/Audio hookup (even if DeliveryRider spawns late)
        public static event Action<SupplyDeliveryCrate, int> OnDeliveryArrived;
        public static event Action<SupplyDeliveryCrate, int> OnCrateUnpacked;
        public static event Action<StallUpgradeId> OnUpgradeSpawned;

        public Transform DropOffAnchor;
        [SerializeField] private float fallbackDropDelaySeconds = 5.0f;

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
            ActiveCrates.Clear();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public static void NotifyBoxRemoved(DeliveryCrate crate)
        {
            ActiveBoxes.Remove(crate);
        }

        public static void NotifyDeliveryArrived(SupplyDeliveryCrate crate, int itemCount)
        {
            if (crate != null && !ActiveCrates.Contains(crate))
                ActiveCrates.Add(crate);
            OnDeliveryArrived?.Invoke(crate, itemCount);
        }

        public static void NotifySupplyCrateUnpacked(SupplyDeliveryCrate crate, int itemCount)
        {
            ActiveCrates.Remove(crate);
            OnCrateUnpacked?.Invoke(crate, itemCount);
        }

        /// <summary>
        /// Safe entry point: routes through DeliveryRider if present, or spawns a 5s SupplyDeliveryCrate timer fallback.
        /// </summary>
        public static void DispatchOrFallback(List<DeliveryBoxOrder> orders, float delaySeconds = 5.0f)
        {
            if (orders == null || orders.Count == 0) return;
            if (Instance != null)
            {
                Instance.EnqueueBatch(orders);
            }
            else
            {
                var dropperGo = new GameObject("DelayedCrateDropper");
                var dropper = dropperGo.AddComponent<DelayedCrateDropper>();
                dropper.ScheduleDrop(orders, Mathf.Clamp(delaySeconds, 4f, 6f));
            }
        }

        public void DispatchOrder(IngredientId id, int qty)
        {
            EnqueueBatch(new List<DeliveryBoxOrder>
            {
                new DeliveryBoxOrder { Kind = DeliveryBoxKind.Ingredient, Ingredient = id, Quantity = qty, Label = $"{id} ×{qty}" }
            });
        }

        public void DispatchCupOrder(CupType type, int qty)
        {
            EnqueueBatch(new List<DeliveryBoxOrder>
            {
                new DeliveryBoxOrder { Kind = DeliveryBoxKind.Cup, Cup = type, Quantity = qty, Label = $"{type} Cups ×{qty}" }
            });
        }

        public void DispatchFoodCase(int kindIndex, string label)
        {
            EnqueueBatch(new List<DeliveryBoxOrder>
            {
                new DeliveryBoxOrder { Kind = DeliveryBoxKind.FoodCase, FoodCaseKindIndex = kindIndex, Quantity = 1, Label = label }
            });
        }

        public void DispatchUpgrade(StallUpgradeId upgradeId, string label)
        {
            EnqueueBatch(new List<DeliveryBoxOrder>
            {
                new DeliveryBoxOrder { Kind = DeliveryBoxKind.StallUpgrade, UpgradeId = upgradeId, Quantity = 1, Label = label }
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
                EconomyDomain.Instance?.RaiseToast($"Queued {orders.Count} more item{(orders.Count > 1 ? "s" : "")} · Rider on the way!", GamePalette.UiBrass);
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
            EconomyDomain.Instance?.RaiseToast($"KiranaKart rider dispatched ({count} item{(count > 1 ? "s" : "")})! ETA ~{Mathf.RoundToInt(fallbackDropDelaySeconds)}s", GamePalette.UiBrass);
        }

        private Vector3 ResolveActiveStallPosition()
        {
            return ResolveActiveStallPositionStatic(DropOffAnchor);
        }

        public static Vector3 ResolveActiveStallPositionStatic(Transform dropOffAnchor)
        {
            Vector3 playerPos = PlayerController.Instance != null ? PlayerController.Instance.transform.position : Vector3.zero;
            Vector3 best = dropOffAnchor != null ? dropOffAnchor.position : new Vector3(-9.8f, 0.16f, 10.2f);
            if (ThelaController.Instance != null)
                best = ThelaController.Instance.transform.position;

            float bestD = Vector3.Distance(playerPos, best);
            var adv = UnityEngine.Object.FindAnyObjectByType<ChaiThela.Advanced.AdvancedThelaController>();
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
                    var crate = SpawnSupplyCrateAt(_dropBasePos, _currentBatch);
                    int n = _currentBatch != null ? _currentBatch.Count : 1;
                    EconomyDomain.Instance?.RaiseToast($"Delivery arrived! Press [E] on crate to unpack {n} item{(n > 1 ? "s" : "")}.", GamePalette.UiBrass);
                    NotifyDeliveryArrived(crate, n);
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

        public static SupplyDeliveryCrate SpawnSupplyCrateAt(Vector3 basePos, List<DeliveryBoxOrder> orders)
        {
            if (orders == null || orders.Count == 0) return null;

            for (int i = ActiveCrates.Count - 1; i >= 0; i--)
                if (ActiveCrates[i] == null) ActiveCrates.RemoveAt(i);

            const float crateH = 0.38f;
            int stackIndex = 0;
            for (int i = 0; i < ActiveCrates.Count; i++)
            {
                Vector3 p = ActiveCrates[i].transform.position;
                if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(basePos.x, basePos.z)) < 0.75f)
                    stackIndex++;
            }

            bool hasUpgrade = false;
            bool hasCase = false;
            for (int i = 0; i < orders.Count; i++)
            {
                if (orders[i].Kind == DeliveryBoxKind.StallUpgrade) hasUpgrade = true;
                if (orders[i].Kind == DeliveryBoxKind.FoodCase) hasCase = true;
            }

            Vector3 size = (hasUpgrade || hasCase)
                ? new Vector3(0.58f, crateH + 0.04f, 0.48f)
                : new Vector3(0.50f, crateH, 0.44f);
            float yaw = (stackIndex % 2 == 0 ? 1f : -1f) * UnityEngine.Random.Range(2f, 7f);
            Vector3 pos = new Vector3(basePos.x, basePos.y + size.y * 0.5f + stackIndex * 0.40f, basePos.z);

            Color boxCol = hasUpgrade ? GamePalette.Saffron : hasCase ? GamePalette.RoyalTeal : GamePalette.WallOchre;
            Color bandCol = hasUpgrade ? GamePalette.UiEspresso : hasCase ? GamePalette.Marigold : GamePalette.Vermilion;

            var crateGo = ProceduralMeshFactory.MakePrimitive($"SupplyDeliveryCrate_{stackIndex}", PrimitiveType.Cube,
                GamePalette.MakeToon($"Mat_SupplyCrate_{(hasUpgrade ? "Upg" : hasCase ? "Case" : "Std")}", boxCol, 0.14f, 0.08f, 0.0038f),
                null, pos, new Vector3(0f, yaw, 0f), size, true);
            ProceduralMeshFactory.MakePrimitive("CrateBand", PrimitiveType.Cube,
                GamePalette.MakeToon($"Mat_SupplyBand_{(hasUpgrade ? "Upg" : hasCase ? "Case" : "Std")}", bandCol),
                crateGo.transform, new Vector3(0f, 0.05f, 0f), Vector3.zero, new Vector3(1.03f, 0.18f, 1.03f));

            var crate = crateGo.AddComponent<SupplyDeliveryCrate>();
            string label = hasUpgrade ? "Stall Upgrade Crate" : hasCase ? "Food Case Crate" : "Kirana/Mandi Supply Crate";
            crate.SetOrders(orders, label);
            ActiveCrates.Add(crate);
            return crate;
        }

        /// <summary>
        /// Physically spawns unlocked Tier-1 upgrades onto or beside the active thela.
        /// Safe to call even if an object of that upgrade type already exists in the scene.
        /// </summary>
        public static void SpawnStallUpgradeOnCart(StallUpgradeId upgradeId)
        {
            Transform stall = ThelaController.Instance != null ? ThelaController.Instance.transform : null;
            Vector3 stallPos = stall != null ? stall.position : ResolveActiveStallPositionStatic(null);
            Vector3 right = stall != null ? stall.right : Vector3.right;
            Vector3 forward = stall != null ? stall.forward : Vector3.forward;

            switch (upgradeId)
            {
                case StallUpgradeId.ElaichiDabba:
                    SpawnSpiceDabbaIfMissing(IngredientId.Elaichi, "Elaichi Dabba", stall, stallPos + right * 0.52f + Vector3.up * 0.98f + forward * 0.08f, GamePalette.ElaichiGreen);
                    break;
                case StallUpgradeId.KaliMirchDabba:
                    SpawnSpiceDabbaIfMissing(IngredientId.KaliMirch, "Kali Mirch Dabba", stall, stallPos + right * 0.68f + Vector3.up * 0.98f + forward * 0.08f, GamePalette.PepperDark);
                    break;
                case StallUpgradeId.GudDabba:
                    SpawnSpiceDabbaIfMissing(IngredientId.Gud, "Gud (Jaggery) Dabba", stall, stallPos + right * 0.84f + Vector3.up * 0.98f + forward * 0.08f, GamePalette.Saffron);
                    break;
                case StallUpgradeId.ServingTray:
                    SpawnServingTrayOnCart(stall, stallPos - right * 0.35f + Vector3.up * 0.98f + forward * 0.16f);
                    break;
                case StallUpgradeId.ExtraStools:
                    SpawnExtraStoolsByCart(stallPos, right, forward);
                    break;
                case StallUpgradeId.BrassBell:
                    SpawnBrassBellOnCart(stall, stallPos + right * 0.18f + Vector3.up * 1.02f + forward * 0.28f);
                    break;
            }

            OnUpgradeSpawned?.Invoke(upgradeId);
        }

        private static void SpawnSpiceDabbaIfMissing(IngredientId ing, string displayName, Transform parent, Vector3 worldPos, Color fillColor)
        {
#if UNITY_6000_4_OR_NEWER
            var existing = UnityEngine.Object.FindObjectsByType<IngredientDabba>();
#else
            var existing = UnityEngine.Object.FindObjectsByType<IngredientDabba>(FindObjectsSortMode.None);
#endif
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null && existing[i].Ingredient == ing)
                {
                    existing[i].gameObject.SetActive(true);
                    existing[i].RefillPulse();
                    return;
                }
            }

            var go = new GameObject($"Dabba_{ing}_Unlocked");
            go.transform.position = worldPos;
            if (parent != null) go.transform.SetParent(parent, true);

            ProceduralMeshFactory.MakePrimitive("TinBody", PrimitiveType.Cylinder,
                GamePalette.MakeToon($"Mat_Tin_{ing}", GamePalette.Brass, 0.25f, 0.4f, 0.0025f),
                go.transform, new Vector3(0f, 0.045f, 0f), Vector3.zero, new Vector3(0.11f, 0.045f, 0.11f));
            var mound = ProceduralMeshFactory.MakePrimitive("FillMound", PrimitiveType.Sphere,
                GamePalette.MakeToon($"Mat_Fill_{ing}", fillColor, 0.12f, 0.05f, 0f),
                go.transform, new Vector3(0f, 0.082f, 0f), Vector3.zero, new Vector3(0.085f, 0.032f, 0.085f));

            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.13f, 0.12f, 0.13f);
            bc.center = new Vector3(0f, 0.06f, 0f);

            var dabba = go.AddComponent<IngredientDabba>();
            dabba.Ingredient = ing;
            dabba.DisplayName = displayName;
            dabba.FillMound = mound.transform;
            dabba.MaxDisplayStock = 18;
            dabba.RefillPulse();
        }

        private static void SpawnServingTrayOnCart(Transform parent, Vector3 worldPos)
        {
            var go = new GameObject("ServingTray_Unlocked");
            go.transform.position = worldPos;
            if (parent != null) go.transform.SetParent(parent, true);

            ProceduralMeshFactory.MakePrimitive("TrayBase", PrimitiveType.Cube,
                GamePalette.MakeToon("Mat_TrayUnlocked", GamePalette.Brass, 0.3f, 0.5f, 0.0025f),
                go.transform, Vector3.zero, Vector3.zero, new Vector3(0.36f, 0.022f, 0.26f));
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.38f, 0.06f, 0.28f);
            bc.center = new Vector3(0f, 0.02f, 0f);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.6f;

            var tray = go.AddComponent<ServingTray>();
            tray.DisplayName = "Brass Serving Tray";
            Effects.ProceduralAnimDirector.PlaySnapBounce(go.transform);
        }

        private static void SpawnExtraStoolsByCart(Vector3 stallPos, Vector3 right, Vector3 forward)
        {
            Vector3[] offsets =
            {
                forward * 2.15f - right * 1.65f,
                forward * 2.15f + right * 1.65f
            };
            for (int s = 0; s < offsets.Length; s++)
            {
                Vector3 pos = stallPos + offsets[s];
                pos.y = 0.16f;
                var go = new GameObject($"Furn_ExtraStool_{s + 1}");
                go.transform.position = pos;
                var mat = GamePalette.MakeToon($"Mat_ExtraStool_{s}", GamePalette.RoyalTeal, 0.22f, 0.25f, 0.003f);
                ProceduralMeshFactory.MakePart("Seat", ProceduralMeshFactory.CreateStoolTopMesh(), mat, go.transform, new Vector3(0f, 0.38f, 0f), Vector3.zero, Vector3.one);
                Vector3[] legs = { new(-0.11f, 0.19f, -0.11f), new(0.11f, 0.19f, -0.11f), new(-0.11f, 0.19f, 0.11f), new(0.11f, 0.19f, 0.11f) };
                for (int i = 0; i < 4; i++)
                    ProceduralMeshFactory.MakePrimitive($"Leg_{i}", PrimitiveType.Cube, mat, go.transform, legs[i], Vector3.zero, new Vector3(0.045f, 0.38f, 0.045f));
                var bc = go.AddComponent<BoxCollider>();
                bc.size = new Vector3(0.35f, 0.43f, 0.35f);
                bc.center = new Vector3(0f, 0.215f, 0f);
                go.AddComponent<Rigidbody>().isKinematic = true;
                var g = go.AddComponent<GrabbableItem>();
                g.Kind = ToolKind.Furniture;
                g.DisplayName = "Customer Stool";
                g.PlaceableOnFloor = true;
                go.AddComponent<SeatSpot>().SeatHeight = 0.42f;
            }
            if (EconomyDomain.Instance != null)
                EconomyDomain.Instance.SetSeatingCount(EconomyDomain.Instance.SeatingCount + 2);
        }

        private static void SpawnBrassBellOnCart(Transform parent, Vector3 worldPos)
        {
            var existing = UnityEngine.Object.FindAnyObjectByType<BrassBellInteract>();
            if (existing != null)
            {
                existing.gameObject.SetActive(true);
                Effects.ProceduralAnimDirector.PlaySnapBounce(existing.transform);
                return;
            }
            var go = new GameObject("BrassBell_Unlocked");
            go.transform.position = worldPos;
            if (parent != null) go.transform.SetParent(parent, true);

            ProceduralMeshFactory.MakePrimitive("BellBase", PrimitiveType.Cylinder,
                GamePalette.MakeToon("Mat_BellBase", GamePalette.OutlineInk),
                go.transform, new Vector3(0f, 0.012f, 0f), Vector3.zero, new Vector3(0.11f, 0.012f, 0.11f));
            ProceduralMeshFactory.MakePrimitive("BellDome", PrimitiveType.Sphere,
                GamePalette.MakeToon("Mat_BellDome", GamePalette.Brass, 0.35f, 0.6f, 0.002f),
                go.transform, new Vector3(0f, 0.055f, 0f), Vector3.zero, new Vector3(0.095f, 0.075f, 0.095f));
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.13f, 0.11f, 0.13f);
            bc.center = new Vector3(0f, 0.055f, 0f);
            go.AddComponent<BrassBellInteract>();
            Effects.ProceduralAnimDirector.PlaySnapBounce(go.transform);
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
