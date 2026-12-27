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

        private struct OrderPreset
        {
            public CupType Cup;
            public bool WantsAdrak;
            public bool WantsElaichi;
            public bool WantsKaliMirch;
            public bool WantsGud;
            public bool LessSugar;
            public int BasePriceINR;
            public string RequestLine;
        }

        private static readonly OrderPreset[] AllPresets =
        {
            // === TIER 1 STARTER PRESETS (Water, Milk, Patti, Sugar, Adrak, CuttingGlass, Kulhad) ===
            new OrderPreset
            {
                Cup = CupType.CuttingGlass,
                WantsAdrak = true,
                BasePriceINR = 15,
                RequestLine = "Ek cutting kadak adrak dena bhaiya!"
            },
            new OrderPreset
            {
                Cup = CupType.CuttingGlass,
                WantsAdrak = true,
                LessSugar = true,
                BasePriceINR = 15,
                RequestLine = "Adrak wali chai, kam cheeni please."
            },
            new OrderPreset
            {
                Cup = CupType.Kulhad,
                WantsAdrak = false,
                BasePriceINR = 20,
                RequestLine = "Ek garam kulhad kadak chai dena!"
            },
            new OrderPreset
            {
                Cup = CupType.Kulhad,
                WantsAdrak = true,
                BasePriceINR = 20,
                RequestLine = "Kulhad adrak chai, garam-garam!"
            },
            new OrderPreset
            {
                Cup = CupType.CuttingGlass,
                WantsAdrak = false,
                BasePriceINR = 12,
                RequestLine = "Ek plain cutting chai jaldi bhaiya!"
            },

            // === UNLOCKABLE PRESETS (Phase 4 unlocks Paper, Elaichi, KaliMirch, Gud) ===
            new OrderPreset
            {
                Cup = CupType.Paper,
                WantsAdrak = true,
                LessSugar = true,
                BasePriceINR = 15,
                RequestLine = "Paper cup adrak chai, kam cheeni."
            },
            new OrderPreset
            {
                Cup = CupType.Kulhad,
                WantsAdrak = true,
                WantsElaichi = true,
                BasePriceINR = 25,
                RequestLine = "Kulhad masala chai, adrak-elaichi!"
            },
            new OrderPreset
            {
                Cup = CupType.CuttingGlass,
                WantsElaichi = true,
                BasePriceINR = 20,
                RequestLine = "Elaichi chai jaldi, train aa rahi hai."
            },
            new OrderPreset
            {
                Cup = CupType.Kulhad,
                WantsAdrak = true,
                WantsKaliMirch = true,
                BasePriceINR = 25,
                RequestLine = "Kali mirch + adrak, gala kharab hai!"
            },
            new OrderPreset
            {
                Cup = CupType.Kulhad,
                WantsAdrak = true,
                WantsGud = true,
                BasePriceINR = 25,
                RequestLine = "Gud wali adrak chai, no sugar please!"
            }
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

            // Pause spawning during Night Close
            if (TimeCycleController.Instance != null && TimeCycleController.Instance.CurrentPhase == DayPhase.NightClose)
                return;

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

        public void ClearQueueGracefully()
        {
            var copy = new List<CustomerAgent>(ActiveCustomers);
            for (int i = 0; i < copy.Count; i++)
            {
                if (copy[i] != null)
                    copy[i].ForceDismissGracefully();
            }
            ActiveCustomers.Clear();
            _spawnTimer = 4.0f;
            OnOrdersUpdated?.Invoke();
        }

        public void SpawnCustomer(bool immediate)
        {
            if (Stall == null || ActiveCustomers.Count >= MaxActiveCustomers) return;

            int slot = ActiveCustomers.Count;
            Vector3 stallFront = Stall.transform.position + Stall.transform.forward * 1.95f;
            Vector3 waitSpot = stallFront + Stall.transform.right * ((slot - 1) * 1.15f);
            Vector3 spawnPos = immediate
                ? waitSpot + Stall.transform.forward * 2.2f
                : stallFront + Stall.transform.right * (UnityEngine.Random.value < 0.5f ? -18f : 18f);
            Vector3 exitSpot = stallFront + Stall.transform.right * (UnityEngine.Random.value < 0.5f ? 22f : -22f);

            if (NavMesh.SamplePosition(spawnPos, out NavMeshHit hitS, 6f, NavMesh.AllAreas)) spawnPos = hitS.position;
            if (NavMesh.SamplePosition(waitSpot, out NavMeshHit hitW, 4f, NavMesh.AllAreas)) waitSpot = hitW.position;
            if (NavMesh.SamplePosition(exitSpot, out NavMeshHit hitE, 6f, NavMesh.AllAreas)) exitSpot = hitE.position;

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

        private static bool IsPresetAllowed(OrderPreset preset, EconomyDomain econ)
        {
            if (econ == null)
            {
                // Safe Day-1 fallback if EconomyDomain isn't ready yet
                return !preset.WantsElaichi && !preset.WantsKaliMirch && !preset.WantsGud && preset.Cup != CupType.Paper;
            }

            if (!econ.IsCupUnlocked(preset.Cup)) return false;
            if (preset.WantsAdrak && !econ.IsIngredientUnlocked(IngredientId.Adrak)) return false;
            if (preset.WantsElaichi && !econ.IsIngredientUnlocked(IngredientId.Elaichi)) return false;
            if (preset.WantsKaliMirch && !econ.IsIngredientUnlocked(IngredientId.KaliMirch)) return false;
            if (preset.WantsGud && !econ.IsIngredientUnlocked(IngredientId.Gud)) return false;

            return true;
        }

        private CustomerOrder CreateRandomOrder(bool isFemale)
        {
            var econ = EconomyDomain.Instance;
            var eligible = new List<OrderPreset>();
            for (int i = 0; i < AllPresets.Length; i++)
            {
                if (IsPresetAllowed(AllPresets[i], econ))
                    eligible.Add(AllPresets[i]);
            }

            OrderPreset chosenPreset = eligible.Count > 0
                ? eligible[UnityEngine.Random.Range(0, eligible.Count)]
                : AllPresets[0]; // guaranteed starter cutting chai fallback

            string[] pool = isFemale ? FemaleNames : MaleNames;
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

            // Dynamic rush-aware patience curve (gives Morning/Evening Rush real arcade tension!)
            string phase = TimeCycleController.Instance != null ? TimeCycleController.Instance.GetPhaseLabel() : "";
            float waitSec = (phase.Contains("Evening") || phase.Contains("Golden Dusk")) ? UnityEngine.Random.Range(65f, 95f)
                          : phase.Contains("Morning Rush") ? UnityEngine.Random.Range(75f, 105f)
                          : phase.Contains("Night") ? UnityEngine.Random.Range(120f, 160f)
                          : UnityEngine.Random.Range(95f, 130f);
            var order = new CustomerOrder
            {
                OrderId = _nextOrderId++,
                CustomerName = chosenName,
                RequestLine = chosenPreset.RequestLine,
                PreferredCup = chosenPreset.Cup,
                WantsAdrak = chosenPreset.WantsAdrak,
                WantsElaichi = chosenPreset.WantsElaichi,
                WantsKaliMirch = chosenPreset.WantsKaliMirch,
                WantsGud = chosenPreset.WantsGud,
                LessSugar = chosenPreset.LessSugar,
                BasePriceINR = (ChaiThela.Sprint1.DynamicPricingDomain.Instance != null)
                    ? ChaiThela.Sprint1.DynamicPricingDomain.Instance.GetPrice(
                        chosenPreset.Cup == CupType.Kulhad
                            ? ChaiThela.Sprint1.MenuPriceItem.KulhadChai
                            : ChaiThela.Sprint1.MenuPriceItem.CuttingChai)
                        + (chosenPreset.WantsElaichi && chosenPreset.Cup != CupType.Kulhad ? 5 : 0)
                    : chosenPreset.BasePriceINR,
                PatienceSeconds = waitSec,
                RemainingSeconds = waitSec,
                PreferredPayment = UnityEngine.Random.value < 0.55f ? PaymentMethod.UPI : PaymentMethod.Cash
            };

            return order;
        }
    }
}
