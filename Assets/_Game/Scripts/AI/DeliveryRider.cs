using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    public class DeliveryCrate : MonoBehaviour, IInteractable
    {
        public IngredientId Ingredient;
        public int Quantity = 6;
        public CupType? BonusCupType;
        public int BonusCupQty;

        public string PromptTitle => BonusCupType.HasValue ? $"Delivery Crate ({BonusCupQty} {BonusCupType} Cups)" : $"Delivery Crate ({Ingredient} ×{Quantity})";
        public string PromptAction => "[E] Unpack to Stall Stock";

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (BonusCupType.HasValue)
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
            Destroy(gameObject);
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }

    public class DeliveryRider : MonoBehaviour
    {
        public static DeliveryRider Instance { get; private set; }

        public Transform DropOffAnchor;
        private bool _active;
        private bool _delivered;
        private Vector3 _startPos;
        private Vector3 _stopPos;
        private Vector3 _exitPos;
        private float _phaseT;
        private IngredientId _pendingIngredient;
        private int _pendingQty;
        private CupType? _pendingCup;
        private int _pendingCupQty;
        private GameObject _scooterRoot;

        private void Awake()
        {
            Instance = this;
        }

        public void DispatchOrder(IngredientId id, int qty)
        {
            _pendingIngredient = id;
            _pendingQty = qty;
            _pendingCup = null;
            StartRide();
        }

        public void DispatchCupOrder(CupType type, int qty)
        {
            _pendingCup = type;
            _pendingCupQty = qty;
            StartRide();
        }

        private void StartRide()
        {
            if (_scooterRoot == null)
                _scooterRoot = BuildScooterVisual();

            Vector3 stallPos = DropOffAnchor != null ? DropOffAnchor.position : new Vector3(-9.8f, 0.16f, 10.2f);
            float roadZ = 4.6f; // north road lane right beside the corner sidewalk!
            _startPos = new Vector3(-34f, 0f, roadZ);
            _stopPos = new Vector3(stallPos.x + 1.2f, 0f, roadZ);
            _exitPos = new Vector3(36f, 0f, roadZ);

            _scooterRoot.transform.position = _startPos;
            _scooterRoot.transform.rotation = Quaternion.Euler(0, 90f, 0);
            _scooterRoot.SetActive(true);
            _active = true;
            _delivered = false;
            _phaseT = 0f;

            EconomyDomain.Instance?.RaiseToast("KiranaKart rider dispatched! ETA ~5s", GamePalette.UiBrass);
        }

        private void Update()
        {
            if (!_active || _scooterRoot == null) return;

            _phaseT += Time.deltaTime;
            if (!_delivered)
            {
                _scooterRoot.transform.position = Vector3.MoveTowards(_scooterRoot.transform.position, _stopPos, Time.deltaTime * 8.5f);
                if (Vector3.Distance(_scooterRoot.transform.position, _stopPos) < 0.25f)
                {
                    _delivered = true;
                    _phaseT = 0f;
                    ProceduralAudioBank.Instance?.PlayHorn();
                    SpawnCrate();
                    EconomyDomain.Instance?.RaiseToast("Bhaiya, KiranaKart delivery! Crate dropped.", GamePalette.UiBrass);
                }
            }
            else if (_phaseT > 1.8f)
            {
                _scooterRoot.transform.position = Vector3.MoveTowards(_scooterRoot.transform.position, _exitPos, Time.deltaTime * 9.5f);
                if (Vector3.Distance(_scooterRoot.transform.position, _exitPos) < 0.4f)
                {
                    _active = false;
                    _scooterRoot.SetActive(false);
                }
            }
        }

        private void SpawnCrate()
        {
            Vector3 pos = new Vector3(_stopPos.x + 0.4f, 0.34f, 7.95f); // right on the corner sidewalk beside the thela!
            var crate = ProceduralMeshFactory.MakePrimitive("DeliveryCrate", PrimitiveType.Cube,
                GamePalette.MakeToon("Mat_Crate", GamePalette.WallOchre, 0.12f, 0.04f, 0.004f),
                null, pos, Vector3.zero, new Vector3(0.46f, 0.34f, 0.42f), true);
            ProceduralMeshFactory.MakePrimitive("CrateBand", PrimitiveType.Cube,
                GamePalette.MakeToon("Mat_CrateBand", GamePalette.Vermilion),
                crate.transform, new Vector3(0, 0.05f, 0), Vector3.zero, new Vector3(1.03f, 0.18f, 1.03f));

            var dc = crate.AddComponent<DeliveryCrate>();
            dc.Ingredient = _pendingIngredient;
            dc.Quantity = _pendingQty;
            dc.BonusCupType = _pendingCup;
            dc.BonusCupQty = _pendingCupQty;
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
