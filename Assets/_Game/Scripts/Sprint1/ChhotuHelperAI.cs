using UnityEngine;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.UI;

namespace ChaiThela.Sprint1
{
    public enum ChhotuRole
    {
        Pourer,
        Cleaner,
        Runner,
        Chef
    }

    /// <summary>
    /// #58 + #71: Hired Chhotu helper AI with selectable roles (Pourer, Cleaner, Runner, Chef),
    /// wage fairness affecting MistakeChance, and Bulk Order assignment!
    /// Press [E] to cycle role cleanly; [RMB] to raise daily wage by ₹25.
    /// </summary>
    public class ChhotuHelperAI : MonoBehaviour, IInteractable
    {
        public const int MinWageINR = 50;
        public const int MaxWageINR = 250;

        [Header("Staff Settings")]
        [SerializeField] private string helperName = "Chhotu";
        [SerializeField] private ChhotuRole currentRole = ChhotuRole.Cleaner;
        [SerializeField] [Range(MinWageINR, MaxWageINR)] private int dailyWageINR = 125;
        [SerializeField] private int fairWageINR = 150;
        [SerializeField] private float taskIntervalSeconds = 30f;

        /// <summary>
        /// True while ANY Chhotu helper is assigned the Pourer role and occupying the thela.
        /// While true, the player cannot interact with thela cooking items (except storage & unassigning Chhotu).
        /// </summary>
        public static bool IsAnyPourerBusyAtThela { get; private set; }
        public static ChhotuHelperAI ActivePourer { get; private set; }

        public string HelperName => helperName;
        public ChhotuRole CurrentRole => currentRole;
        public int DailyWageINR => dailyWageINR;
        public int FairWageINR => fairWageINR;

        /// <summary>
        /// Underpaid Chhotu makes more mistakes; fair or generous pay makes Chhotu reliable!
        /// </summary>
        public float MistakeChance => Mathf.Clamp01((fairWageINR - dailyWageINR) / 100f);

        public bool HasBulkOrder { get; private set; }
        public string ActiveBulkOrderLabel { get; private set; }
        public int ActiveBulkOrderPayoutINR { get; private set; }
        public float BulkOrderProgress01 => HasBulkOrder ? Mathf.Clamp01(1f - _bulkTimer / Mathf.Max(0.1f, _bulkDuration)) : 0f;
        public float TaskSecondsRemaining => Mathf.Max(0f, _taskTimer);
        public float TaskIntervalSeconds => Mathf.Max(0.1f, taskIntervalSeconds);
        public float TaskProgress01 => Mathf.Clamp01(1f - _taskTimer / Mathf.Max(0.1f, taskIntervalSeconds));
        public string ActiveOrderSummary
        {
            get
            {
                if (HasBulkOrder) return $"{ActiveBulkOrderLabel} (Bulk · ₹{ActiveBulkOrderPayoutINR})";
                if (currentRole != ChhotuRole.Pourer) return $"{currentRole} duty around stall";
                var sp = AmbientNpcSpawner.Instance;
                if (sp != null)
                {
                    for (int i = 0; i < sp.ActiveCustomers.Count; i++)
                    {
                        var c = sp.ActiveCustomers[i];
                        if (c != null && c.State == CustomerState.WaitingOrder && c.Order != null)
                            return $"{c.Order.CustomerName} · {c.Order.GetCompactTags()} (₹{c.Order.BasePriceINR})";
                    }
                }
                return "Waiting for next customer...";
            }
        }

        private float _taskTimer;
        private float _bulkTimer;
        private float _bulkDuration;

        public string PromptTitle => $"{helperName} ({currentRole})";
        public string PromptAction => $"[E] Cycle Role · [RMB] Wage ₹{dailyWageINR}/day (Err {Mathf.RoundToInt(MistakeChance * 100)}%)";

        private void Awake()
        {
            _taskTimer = taskIntervalSeconds;
            if (GetComponentInChildren<Renderer>() == null)
                BuildFallbackVisual();
        }

        private void Update()
        {
            // Track active Pourer occupation so player can't interfere with thela cooking while Chhotu brews!
            if (currentRole == ChhotuRole.Pourer)
            {
                IsAnyPourerBusyAtThela = true;
                ActivePourer = this;
                if (ThelaController.Instance != null)
                {
                    Vector3 target = ThelaController.Instance.transform.position - ThelaController.Instance.transform.forward * 1.15f;
                    target.y = transform.position.y;
                    transform.position = Vector3.MoveTowards(transform.position, target, 1.8f * Time.deltaTime);
                    Vector3 look = ThelaController.Instance.transform.position - transform.position;
                    look.y = 0f;
                    if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 5f * Time.deltaTime);

                    // CHH-01: Pourer steady tilt & focus lean animation on Chhotu's visual model
                    var vis = transform.Find(BlenderAssetIntegrator.VisualContainerName);
                    if (vis != null)
                    {
                        float cycle = Mathf.Repeat(Time.time * 0.9f, 1f);
                        float tilt = Mathf.Sin(cycle * Mathf.PI) * 14f;
                        vis.localEulerAngles = new Vector3(tilt, 0f, Mathf.Sin(Time.time * 2.1f) * 2.5f);
                        vis.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(Time.time * 1.8f)) * 0.015f, 0f);
                    }
                }
            }
            else if (ActivePourer == this)
            {
                IsAnyPourerBusyAtThela = false;
                ActivePourer = null;
            }

            if (HasBulkOrder)
            {
                _bulkTimer -= Time.deltaTime;
                if (_bulkTimer <= 0f)
                    CompleteBulkOrder();
                return;
            }

            _taskTimer -= Time.deltaTime;
            if (_taskTimer <= 0f)
            {
                _taskTimer = taskIntervalSeconds;
                PerformRoleTick();
            }
        }

        private void OnDisable()
        {
            if (ActivePourer == this)
            {
                IsAnyPourerBusyAtThela = false;
                ActivePourer = null;
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            CycleRole();
        }

        public void OnSecondaryInteract(PlayerInteractor interactor)
        {
            int next = Mathf.Min(MaxWageINR, dailyWageINR + 25);
            if (next == dailyWageINR) next = MinWageINR;
            SetDailyWage(next);
        }

        public void CycleRole()
        {
            int next = ((int)currentRole + 1) % 4;
            currentRole = (ChhotuRole)next;
            ProceduralAudioBank.Instance?.PlayClick();
            SpeechBubble.Show(transform, $"Ji bhaiya! Ab main {currentRole}!", 2.5f, 1.95f);
            EconomyDomain.Instance?.RaiseToast($"{helperName} switched to {currentRole} role.", GamePalette.UiBrass);
        }

        public void SetRole(ChhotuRole role)
        {
            currentRole = role;
        }

        public void SetDailyWage(int wageINR)
        {
            dailyWageINR = Mathf.Clamp(wageINR, MinWageINR, MaxWageINR);
            string mood = MistakeChance <= 0.01f
                ? "Shukriya bhaiya! Full focus!"
                : "Thoda aur badha do bhaiya...";
            SpeechBubble.Show(transform, $"₹{dailyWageINR}/day · {mood}", 2.6f, 1.95f);
            EconomyDomain.Instance?.RaiseToast($"{helperName} wage set to ₹{dailyWageINR}/day (Mistake chance {Mathf.RoundToInt(MistakeChance * 100)}%)",
                MistakeChance <= 0.1f ? GamePalette.UiSage : GamePalette.UiVermilion);
        }

        /// <summary>
        /// #71: Assigns a bulk catering / office tea order to Chhotu.
        /// </summary>
        public void AssignBulkOrder(string label, int payoutINR)
        {
            if (string.IsNullOrWhiteSpace(label)) label = "Office Chai Batch";
            HasBulkOrder = true;
            ActiveBulkOrderLabel = label;
            ActiveBulkOrderPayoutINR = Mathf.Max(0, payoutINR);
            _bulkDuration = currentRole == ChhotuRole.Chef || currentRole == ChhotuRole.Pourer ? 10f : 14f;
            _bulkTimer = _bulkDuration;

            ProceduralAudioBank.Instance?.PlayPop();
            SpeechBubble.Show(transform, $"Bulk order: {label}! Lag gaya kaam pe!", 3.2f, 1.95f);
            EconomyDomain.Instance?.RaiseToast($"{helperName} started bulk order: {label} (₹{ActiveBulkOrderPayoutINR})", GamePalette.UiBrass);
        }

        private void CompleteBulkOrder()
        {
            string label = ActiveBulkOrderLabel;
            int payout = ActiveBulkOrderPayoutINR;
            HasBulkOrder = false;
            ActiveBulkOrderLabel = string.Empty;
            ActiveBulkOrderPayoutINR = 0;

            bool madeMistake = Random.value < MistakeChance;
            if (madeMistake)
            {
                int reduced = Mathf.RoundToInt(payout * 0.65f);
                EconomyDomain.Instance?.RecordSale(reduced, 0, $"{label} (spilled some!)");
                ProceduralAudioBank.Instance?.PlayBad();
                SpeechBubble.Show(transform, "Sorry bhaiya, thoda gir gaya!", 3.0f, 1.95f);
                CleaningSystem.Instance?.SpawnSpill(transform.position + transform.forward * 0.8f);
            }
            else
            {
                int bonusTip = dailyWageINR >= fairWageINR ? 20 : 0;
                EconomyDomain.Instance?.RecordSale(payout, bonusTip, $"{label} (Bulk Order)");
                ProceduralAudioBank.Instance?.PlayCashCascade();
                SpeechBubble.Show(transform, "Bulk order delivered! Ekdum kadak!", 3.0f, 1.95f);
            }
        }

        private void PerformRoleTick()
        {
            switch (currentRole)
            {
                case ChhotuRole.Cleaner:
                    var mess = FindAnyObjectByType<MessSpot>();
                    if (mess != null && Random.value >= MistakeChance)
                    {
                        Destroy(mess.gameObject);
                        ProceduralAudioBank.Instance?.PlaySweep();
                        SpeechBubble.Show(transform, "Saaf kar diya bhaiya!", 2.0f, 1.95f);
                    }
                    break;

                case ChhotuRole.Pourer:
                    var spawner = AmbientNpcSpawner.Instance;
                    if (spawner != null && spawner.ActiveCustomers.Count > 0)
                    {
                        CustomerAgent target = null;
                        for (int i = 0; i < spawner.ActiveCustomers.Count; i++)
                        {
                            var c = spawner.ActiveCustomers[i];
                            if (c != null && c.State == CustomerState.WaitingOrder && c.Order != null)
                            {
                                target = c;
                                break;
                            }
                        }
                        if (target != null)
                        {
                            // Consume real stock (cup + milk + water + patti + sugar/gud)!
                            var eco = EconomyDomain.Instance;
                            if (eco != null)
                            {
                                if (eco.GetCupStock(target.Order.PreferredCup) <= 0)
                                {
                                    eco.RaiseToast($"Chhotu needs {target.Order.PreferredCup} cups!", GamePalette.UiVermilion);
                                    SpeechBubble.Show(transform, $"Bhaiya! {target.Order.PreferredCup} khatam!", 2.5f, 2.35f);
                                    break;
                                }
                                eco.AddCups(target.Order.PreferredCup, -1);
                                eco.ConsumeIngredient(IngredientId.ChaiPatti, 1);
                                eco.ConsumeIngredient(IngredientId.Milk, 1);
                                eco.ConsumeIngredient(target.Order.WantsGud ? IngredientId.Gud : IngredientId.Sugar, 1);
                                if (target.Order.WantsAdrak) eco.ConsumeIngredient(IngredientId.Adrak, 1);
                                if (target.Order.WantsElaichi) eco.ConsumeIngredient(IngredientId.Elaichi, 1);
                                if (target.Order.WantsKaliMirch) eco.ConsumeIngredient(IngredientId.KaliMirch, 1);
                            }

                            bool mistake = Random.value < MistakeChance;
                            int payout = mistake ? Mathf.RoundToInt(target.Order.BasePriceINR * 0.7f) : target.Order.BasePriceINR;
                            int tip = (!mistake && dailyWageINR >= fairWageINR) ? 5 : 0;
                            eco?.RecordSale(payout, tip, $"{target.Order.CustomerName} (Chhotu)");
                            ProceduralAudioBank.Instance?.PlayCashCascade();
                            SpeechBubble.Show(transform, mistake ? "Thodi cheeni kam/zyada ho gayi!" : "Order ready bhaiya! Ekdum kadak!", 2.8f, 2.35f);
                            target.ServeByChhotu(target.Order.PreferredCup);
                        }
                    }
                    break;

                case ChhotuRole.Chef:
                    if (Random.value < MistakeChance * 0.5f)
                        SpeechBubble.Show(transform, "Oops! Cheeni zyada ho gayi!", 2.2f, 1.95f);
                    break;

                case ChhotuRole.Runner:
                    if (Random.value >= MistakeChance)
                        EconomyDomain.Instance?.AddCups(CupType.Paper, 1);
                    break;
            }
        }

        private void BuildFallbackVisual()
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "ChhotuBody";
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            body.transform.localScale = new Vector3(0.42f, 0.58f, 0.42f);
            body.GetComponent<Renderer>().sharedMaterial = GamePalette.MakeToon("Mat_ChhotuShirt", GamePalette.HoodieMustard, 0.2f, 0.08f, 0.003f);

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "ChhotuHead";
            head.transform.SetParent(transform, false);
            head.transform.localPosition = new Vector3(0f, 1.48f, 0f);
            head.transform.localScale = Vector3.one * 0.34f;
            head.GetComponent<Renderer>().sharedMaterial = GamePalette.MakeToon("Mat_ChhotuSkin", GamePalette.SkinWarmA, 0.2f, 0.08f, 0.003f);
            Destroy(head.GetComponent<Collider>());
        }
    }
}
