using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.World;

namespace ChaiThela.Gameplay
{
    public class AmbientWalker : MonoBehaviour
    {
        public Vector3[] Waypoints;
        public Transform VisualRoot;

        private NavMeshAgent _agent;
        private HumanoidProceduralRig _rig;
        private int _index;
        private float _bob;
        private float _waypointCooldown;
        private Vector3 _lastCheckPos;
        private float _stuckTimer;

        public void Init(Vector3[] waypoints, int startIdx, Transform visual)
        {
            Waypoints = waypoints;
            _index = startIdx;
            VisualRoot = visual;
            _rig = GetComponent<HumanoidProceduralRig>();
            _lastCheckPos = transform.position;

            _agent = gameObject.AddComponent<NavMeshAgent>();
            _agent.speed = UnityEngine.Random.Range(1.25f, 1.75f);
            _agent.angularSpeed = 120f;
            _agent.acceleration = 5f;
            _agent.autoBraking = false;
            _agent.radius = 0.28f;
            _agent.height = 1.7f;
            _agent.stoppingDistance = 0.4f;
            _agent.avoidancePriority = UnityEngine.Random.Range(25, 75);
            if (_agent.isOnNavMesh && Waypoints.Length > 0)
                _agent.SetDestination(Waypoints[_index]);
        }

        private void Update()
        {
            if (_agent == null || !_agent.isOnNavMesh || Waypoints == null || Waypoints.Length == 0) return;

            if (_waypointCooldown > 0f)
                _waypointCooldown -= Time.deltaTime;

            // Stuck / oscillation guard: if blocked or sliding in place for >1.4s, smoothly advance!
            _stuckTimer += Time.deltaTime;
            if (_stuckTimer >= 1.4f)
            {
                if (Vector3.Distance(transform.position, _lastCheckPos) < 0.08f && _waypointCooldown <= 0f)
                {
                    _index = (_index + 1) % Waypoints.Length;
                    _agent.SetDestination(Waypoints[_index]);
                    _waypointCooldown = 1.5f;
                }
                _lastCheckPos = transform.position;
                _stuckTimer = 0f;
            }

            // Use TRUE horizontal distance instead of NavMeshAgent.remainingDistance (which can transiently
            // report ~0.03m while 35m away, flipping waypoints back and forth like a pendulum!).
            Vector2 posXZ = new Vector2(transform.position.x, transform.position.z);
            Vector2 wpXZ = new Vector2(Waypoints[_index].x, Waypoints[_index].z);
            if (_waypointCooldown <= 0f && Vector2.Distance(posXZ, wpXZ) <= 1.35f)
            {
                _index = (_index + 1) % Waypoints.Length;
                _agent.SetDestination(Waypoints[_index]);
                _waypointCooldown = 1.5f;
            }

            if (_rig == null)
                _rig = GetComponent<HumanoidProceduralRig>();

            if (VisualRoot != null)
            {
                if (_rig != null)
                {
                    VisualRoot.localPosition = Vector3.zero;
                    VisualRoot.localRotation = Quaternion.identity;
                }
                else if (_agent.velocity.sqrMagnitude > 0.05f)
                {
                    _bob += Time.deltaTime * 10f;
                    VisualRoot.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(_bob)) * 0.04f, 0f);
                    VisualRoot.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(_bob * 0.5f) * 2.0f);
                }
            }
        }
    }

    public class AmbientNpcSpawner : MonoBehaviour
    {
        public static AmbientNpcSpawner Instance { get; private set; }

        public ThelaController Stall;
        public int AmbientWalkerCount = 12;
        public int MaxActiveCustomers = 3;

        public readonly List<CustomerAgent> ActiveCustomers = new List<CustomerAgent>();
        public event Action OnOrdersUpdated;

        private int _nextOrderId = 1;
        private float _spawnTimer = 3.0f;

        private static readonly string[] MaleNames =
        {
            "Sharmaji", "Rohan", "Vikram", "Raju", "Karan", "Deepak", "Verma Uncle", "Arjun", "Suresh", "Manoj"
        };

        private static readonly string[] FemaleNames =
        {
            "Priya", "Anita Didi", "Neha", "Meenakshi", "Sunita Aunty", "Kavita", "Pooja", "Ananya", "Rekha Didi", "Divya"
        };

        private static readonly string[] Requests =
        {
            "Ek cutting kadak dena bhaiya!",
            "Adrak wali chai, kam cheeni please.",
            "Kulhad masala chai, garam-garam!",
            "Elaichi chai jaldi, train aa rahi hai.",
            "Kali mirch + adrak, gala kharab hai!",
            "Gud wali adrak chai, no sugar please!"
        };

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            SpawnAmbientWalkers();
            // Spawn 2 initial sample customers right near the thela so testing is immediate!
            SpawnCustomer(immediate: true);
            SpawnCustomer(immediate: false);
        }

        private void SpawnAmbientWalkers()
        {
            // Route pedestrian loops cleanly around sidewalks/roads WITHOUT walking through the thela, Chhotu, dustbin, or dishwasher!
            Vector3[] loopA =
            {
                new Vector3(-18, 0, 6.2f), new Vector3(18, 0, 6.2f),
                new Vector3(18, 0, -13.2f), new Vector3(-18, 0, -13.2f)
            };
            Vector3[] loopB =
            {
                new Vector3(-15.5f, 0, 26), new Vector3(-15.5f, 0, -26),
                new Vector3(15.5f, 0, -26), new Vector3(15.5f, 0, 26)
            };

            Color[] skins = { GamePalette.SkinWarmA, GamePalette.SkinWarmB, GamePalette.SkinWarmC };
            Color[] tops = { GamePalette.ShirtSky, GamePalette.SareeMagenta, GamePalette.HoodieMustard, GamePalette.WallTerracotta, GamePalette.WallTeal, GamePalette.KurtaCream };
            Color[] bottoms = { GamePalette.TrousersSlate, GamePalette.DarkWood, GamePalette.OutlineInk };

            for (int i = 0; i < AmbientWalkerCount; i++)
            {
                var loop = (i % 2 == 0) ? loopA : loopB;
                int startIdx = i % loop.Length;
                Vector3 pos = loop[startIdx] + new Vector3(UnityEngine.Random.Range(-1.5f, 1.5f), 0f, UnityEngine.Random.Range(-1.5f, 1.5f));
                if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                    pos = hit.position;

                var npc = new GameObject($"AmbientNPC_{i}");
                npc.transform.position = pos;
                var ncap = npc.AddComponent<CapsuleCollider>();
                ncap.center = new Vector3(0, 0.86f, 0);
                ncap.height = 1.72f;
                ncap.radius = 0.34f;
                var hitReact = npc.AddComponent<NpcHitReaction>();
                int style = i % 3;
                var visual = ProceduralMeshFactory.BuildStylizedNpc($"NPC_Style{style}", npc.transform,
                    skins[i % skins.Length], tops[i % tops.Length], bottoms[i % bottoms.Length], GamePalette.HairDark, style);
                string[] riggedKeys =
                {
                    "Rigged_Commuter_Rajesh", "Rigged_Aunty_Sunita", "Rigged_Student_Arjun", "Rigged_Student_Priya",
                    "Rigged_Constable_Ramesh", "Rigged_Corporate_Vikram", "Rigged_OldUncle_Sharma", "Rigged_AutoDriver_Munna",
                    "Rigged_Doctor_Meera", "Rigged_GymBro_Kabir", "Rigged_Grandma_Dadi", "Rigged_Vlogger_Saurav",
                    "Rigged_VloggerWife_Ritu", "Rigged_Chef_Halwai", "Rigged_Delivery_Rider"
                };
                string walkerKey = riggedKeys[i % riggedKeys.Length];
                if (walkerKey == "Rigged_Constable_Ramesh") hitReact.IsConstable = true;
                if (BlenderAssetIntegrator.TryAttachByKey(npc, walkerKey, Vector3.zero, Vector3.zero, 1.68f, true, false) != null)
                {
                    visual.SetActive(false);
                }

                var walker = npc.AddComponent<AmbientWalker>();
                walker.Init(loop, (startIdx + 1) % loop.Length, visual.activeSelf ? visual.transform : npc.transform.Find(BlenderAssetIntegrator.VisualContainerName));
                npc.AddComponent<HumanoidProceduralRig>();
            }
        }

        private void Update()
        {
            if (ActiveCustomers.Count >= MaxActiveCustomers) return;

            float demand = TimeCycleController.Instance != null ? TimeCycleController.Instance.GetCustomerDemandMultiplier() : 1f;
            float attract = EconomyDomain.Instance != null ? EconomyDomain.Instance.GetAttractivenessNormalized() : 0.6f;
            float priceMult = ChaiThela.Sprint1.DynamicPricingDomain.Instance != null ? ChaiThela.Sprint1.DynamicPricingDomain.Instance.GetArrivalMultiplier() : 1f;
            float interval = Mathf.Lerp(16f, 6.5f, Mathf.Clamp01(demand * 0.6f + attract * 0.4f)) / Mathf.Max(0.25f, priceMult);

            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer <= 0f)
            {
                SpawnCustomer(false);
                _spawnTimer = interval;
            }
        }

        public void SpawnCustomer(bool immediate)
        {
            if (Stall == null || ActiveCustomers.Count >= MaxActiveCustomers) return;

            int slot = ActiveCustomers.Count;
            Vector3 stallFront = Stall.transform.position + Stall.transform.forward * 2.05f;
            Vector3 waitSpot = stallFront + Stall.transform.right * ((slot - 1) * 1.20f);
            float sideSign = (slot % 2 == 0) ? 1f : -1f;
            Vector3 spawnPos = immediate
                ? waitSpot + Stall.transform.forward * 2.4f
                : stallFront + Stall.transform.forward * 2.2f + Stall.transform.right * (sideSign * 10.5f);
            Vector3 exitSpot = stallFront + Stall.transform.forward * 3.0f + Stall.transform.right * (-sideSign * 16f);

            if (NavMesh.SamplePosition(waitSpot, out NavMeshHit hitW, 6f, NavMesh.AllAreas)) waitSpot = hitW.position;
            if (NavMesh.SamplePosition(spawnPos, out NavMeshHit hitS, 10f, NavMesh.AllAreas))
                spawnPos = hitS.position;
            else if (NavMesh.SamplePosition(waitSpot + Stall.transform.forward * 3.5f, out NavMeshHit hitFallback, 8f, NavMesh.AllAreas))
                spawnPos = hitFallback.position;
            else
                spawnPos = waitSpot + Stall.transform.forward * 2.5f;
            if (NavMesh.SamplePosition(exitSpot, out NavMeshHit hitE, 10f, NavMesh.AllAreas)) exitSpot = hitE.position;

            string[] maleKeys =
            {
                "Rigged_Commuter_Rajesh", "Rigged_Student_Arjun", "Rigged_Corporate_Vikram",
                "Rigged_OldUncle_Sharma", "Rigged_AutoDriver_Munna", "Rigged_GymBro_Kabir",
                "Rigged_Vlogger_Saurav", "Rigged_Chef_Halwai", "Rigged_Delivery_Rider"
            };
            string[] femaleKeys =
            {
                "Rigged_Aunty_Sunita", "Rigged_Student_Priya", "Rigged_Doctor_Meera",
                "Rigged_Grandma_Dadi", "Rigged_VloggerWife_Ritu"
            };
            bool isFemale = UnityEngine.Random.value < 0.38f;
            int style = isFemale ? 1 : (UnityEngine.Random.value < 0.5f ? 0 : 2);
            var order = CreateRandomOrder(isFemale);
            var go = new GameObject($"Customer_{order.CustomerName}");
            go.transform.position = spawnPos;

            Color skin = style == 0 ? GamePalette.SkinWarmA : style == 1 ? GamePalette.SkinWarmB : GamePalette.SkinWarmC;
            Color top = style == 0 ? GamePalette.ShirtSky : style == 1 ? GamePalette.SareeMagenta : GamePalette.HoodieMustard;
            var visual = ProceduralMeshFactory.BuildStylizedNpc($"CustomerVisual_{style}", go.transform, skin, top, GamePalette.TrousersSlate, GamePalette.HairDark, style);
            string custKey = isFemale ? femaleKeys[UnityEngine.Random.Range(0, femaleKeys.Length)] : maleKeys[UnityEngine.Random.Range(0, maleKeys.Length)];
            var attachedCust = BlenderAssetIntegrator.TryAttachByKey(go, custKey, Vector3.zero, Vector3.zero, 1.68f, true, false);
            if (attachedCust != null) visual.SetActive(false);

            var cap = go.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0, 0.88f, 0);
            cap.height = 1.72f;
            cap.radius = 0.34f;
            go.AddComponent<NpcHitReaction>();

            var agent = go.AddComponent<CustomerAgent>();
            var custVisRoot = attachedCust != null ? go.transform.Find(BlenderAssetIntegrator.VisualContainerName) : visual.transform;
            agent.Initialize(order, waitSpot, exitSpot, custVisRoot != null ? custVisRoot : visual.transform);
            go.AddComponent<HumanoidProceduralRig>();
            agent.OnOrderClosed += HandleOrderClosed;
            ActiveCustomers.Add(agent);
            OnOrdersUpdated?.Invoke();
        }

        public void NotifyCustomerArrived(CustomerAgent agent)
        {
            OnOrdersUpdated?.Invoke();
        }

        private void HandleOrderClosed(CustomerAgent agent)
        {
            ActiveCustomers.Remove(agent);
            OnOrdersUpdated?.Invoke();
        }

        private CustomerOrder CreateRandomOrder(bool isFemale)
        {
            int preset = UnityEngine.Random.Range(0, 6);
            string[] pool = isFemale ? FemaleNames : MaleNames;
            // Pick a unique gender-matched name not currently used by another active customer
            string chosenName = pool[UnityEngine.Random.Range(0, pool.Length)];
            for (int tries = 0; tries < 12; tries++)
            {
                bool taken = false;
                for (int i = 0; i < ActiveCustomers.Count; i++)
                    if (ActiveCustomers[i] != null && ActiveCustomers[i].Order != null && ActiveCustomers[i].Order.CustomerName == chosenName)
                        taken = true;
                if (!taken) break;
                chosenName = pool[UnityEngine.Random.Range(0, pool.Length)];
            }

            float waitSec = UnityEngine.Random.Range(180f, 300f); // 3 to 5 minutes!
            var order = new CustomerOrder
            {
                OrderId = _nextOrderId++,
                CustomerName = chosenName,
                RequestLine = Requests[preset],
                PatienceSeconds = waitSec,
                RemainingSeconds = waitSec
            };

            switch (preset)
            {
                case 0:
                    order.PreferredCup = CupType.CuttingGlass;
                    order.WantsAdrak = true;
                    order.BasePriceINR = 15;
                    break;
                case 1:
                    order.PreferredCup = CupType.Paper;
                    order.WantsAdrak = true;
                    order.LessSugar = true;
                    order.BasePriceINR = 15;
                    break;
                case 2:
                    order.PreferredCup = CupType.Kulhad;
                    order.WantsAdrak = true;
                    order.WantsElaichi = true;
                    order.BasePriceINR = 25;
                    break;
                case 3:
                    order.PreferredCup = CupType.CuttingGlass;
                    order.WantsElaichi = true;
                    order.BasePriceINR = 20;
                    break;
                case 4:
                    order.PreferredCup = CupType.Kulhad;
                    order.WantsAdrak = true;
                    order.WantsKaliMirch = true;
                    order.BasePriceINR = 25;
                    break;
                default:
                    order.PreferredCup = CupType.Kulhad;
                    order.WantsAdrak = true;
                    order.WantsGud = true;
                    order.BasePriceINR = 25;
                    break;
            }
            return order;
        }
    }
}
