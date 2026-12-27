using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    public enum CustomerState
    {
        Approaching,
        WaitingOrder,
        Leaving
    }

    public class CustomerAgent : MonoBehaviour, IInteractable
    {
        public CustomerOrder Order { get; private set; }
        public CustomerState State { get; private set; } = CustomerState.Approaching;

        // Instance event (kept for backward compatibility)
        public event Action<CustomerAgent> OnOrderClosed;

        // Static C# hooks for Agent 6 (Juice / VFX / Audio)
        public static event Action<CustomerAgent, ChaiScoreResult> OnCustomerServed;
        public static event Action<CustomerAgent, int, PaymentMethod> OnPaymentReceived;
        public static event Action<CustomerAgent, string> OnCustomerAngry;

        // Optional cached reflection handles so CustomerAgent reads CupItem.IsStrained / CupCleanliness
        // cleanly even before Phase 1/2 adds those 1-line properties to CupItem.cs!
        private static bool _cupPropsChecked;
        private static PropertyInfo _cupIsStrainedProp;
        private static FieldInfo _cupIsStrainedField;
        private static PropertyInfo _cupCleanlinessProp;
        private static FieldInfo _cupCleanlinessField;

        private NavMeshAgent _agent;
        private Vector3 _waitSpot;
        private Vector3 _exitSpot;
        private Vector3 _localOffsetFromStall;
        private Vector3 _lastStallPos;
        private float _walkBob;
        private Transform _visualRoot;
        private HumanoidProceduralRig _rig;
        private SeatSpot _claimedSeat;
        private bool _isSeated;
        private float _fallTimer;
        private bool _fallingToFlee;
        private GameObject _heldCupVisual;
        private GameObject _heldCupLiquid;
        private static Material _matCupKulhad;
        private static Material _matCupGlass;
        private static Material _matCupPaper;
        private static Material _matCupChai;

        private HumanoidProceduralRig GetRig()
        {
            if (_rig == null) _rig = GetComponent<HumanoidProceduralRig>();
            return _rig;
        }

        public string PromptTitle
        {
            get
            {
                if (State != CustomerState.WaitingOrder || Order == null) return "Passerby";
                string payHint = Order.PreferredPayment == PaymentMethod.UPI ? "UPI" : "Cash";
                return $"{Order.CustomerName} wants {Order.GetCompactTags()} ({payHint})";
            }
        }

        public string PromptAction
        {
            get
            {
                if (State != CustomerState.WaitingOrder) return "";
                var held = PlayerInteractor.Instance?.ActiveHeld;
                if (held is CupItem c && c.IsFilled)
                    return $"[E] Serve {c.Quality} Chai";
                if (held is ServingTray t && t.PlacedCups.Exists(x => x != null && x.IsFilled))
                    return "[E] Serve Filled Cup from Tray";
                return "Bring Filled Chai (Cup or Tray)";
            }
        }

        public void Initialize(CustomerOrder order, Vector3 waitSpot, Vector3 exitSpot, Transform visualRoot)
        {
            Order = order;
            _waitSpot = waitSpot;
            _exitSpot = exitSpot;
            _visualRoot = visualRoot;

            if (ThelaController.Instance != null)
            {
                _localOffsetFromStall = ThelaController.Instance.transform.InverseTransformPoint(waitSpot);
                _lastStallPos = ThelaController.Instance.transform.position;
            }

            // Try claiming a nearby stool/chair so customers sit naturally!
            if (ThelaController.Instance != null)
            {
                var seat = SeatSpot.FindNearestFree(ThelaController.Instance.transform.position, 5.2f);
                if (seat != null && seat.TryClaim(this))
                {
                    _claimedSeat = seat;
                    _waitSpot = seat.transform.position;
                }
            }

            _agent = gameObject.GetComponent<NavMeshAgent>();
            if (_agent == null) _agent = gameObject.AddComponent<NavMeshAgent>();
            _agent.speed = UnityEngine.Random.Range(1.55f, 2.05f);
            _agent.angularSpeed = 150f;
            _agent.radius = 0.34f;
            _agent.height = 1.72f;
            _agent.stoppingDistance = 0.25f;

            if (_agent.isOnNavMesh)
                _agent.SetDestination(_waitSpot);

            State = CustomerState.Approaching;
        }

        public bool CanInteract(PlayerInteractor interactor) => State == CustomerState.WaitingOrder;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (State != CustomerState.WaitingOrder || Order == null) return;
            var held = interactor.ActiveHeld;

            if (held is ServingTray tray)
            {
                var trayCup = tray.PopFilledCup();
                if (trayCup == null)
                {
                    EconomyDomain.Instance?.RaiseToast("No filled cups on tray yet!", GamePalette.UiVermilion);
                    return;
                }
                ServeCup(trayCup, null);
                Destroy(trayCup.gameObject);
                return;
            }

            if (held == null || held.Kind != ToolKind.Cup)
            {
                EconomyDomain.Instance?.RaiseToast($"{Order.CustomerName}: \"{Order.RequestLine}\"", GamePalette.UiParchmentDark);
                return;
            }

            var cup = held.GetComponent<CupItem>();
            if (cup == null || !cup.IsFilled)
            {
                EconomyDomain.Instance?.RaiseToast("That cup is empty! Pour chai from the Patila.", GamePalette.UiVermilion);
                return;
            }

            ServeCup(cup, interactor);
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }

        public void ForceFlee()
        {
            ReleaseDrinkCup();
            ReleaseSeat();
            State = CustomerState.Leaving;
            OnOrderClosed?.Invoke(this);
        }

        public void ForceDismissGracefully()
        {
            if (State == CustomerState.Leaving) return;
            LeaveStall();
        }

        public void KnockOffSeat(Vector3 fromPos)
        {
            ReleaseDrinkCup();
            _claimedSeat = null;
            _isSeated = false;
            if (Order != null) Order.IsSeated = false;
            var rig = GetRig();
            if (rig != null)
            {
                rig.IsSeated = false;
                rig.IsDrinking = false;
            }
            else
            {
                ApplyLegPose(false);
            }
            State = CustomerState.Leaving;
            OnOrderClosed?.Invoke(this);
            OnCustomerAngry?.Invoke(this, "Seat pulled out!");
            EconomyDomain.Instance?.RecordAngryWalkout(Order?.CustomerName ?? "Customer");

            _fallingToFlee = true;
            _fallTimer = 0.55f;
            Audio.ProceduralAudioBank.Instance?.PlaySlapHit();
            UI.GameJuiceFX.Instance?.Shake(0.045f, 0.14f);
            UI.GameJuiceFX.Instance?.SpawnFloatingText("THUD!", GamePalette.UiVermilion, null, 26);
            EconomyDomain.Instance?.RaiseToast($"{Order?.CustomerName ?? "Customer"}: \"Arey! Meri kursi kheench li!\"", GamePalette.UiVermilion);

            var hit = GetComponent<NpcHitReaction>();
            if (hit != null) hit.TakeHit(fromPos);
        }

        private void ReleaseSeat()
        {
            if (_claimedSeat != null)
            {
                _claimedSeat.Release(this);
                _claimedSeat = null;
            }
            if (_isSeated)
            {
                _isSeated = false;
                var rig = GetRig();
                if (rig != null) rig.IsSeated = false;
                if (_visualRoot != null) _visualRoot.localPosition = Vector3.zero;
            }
            if (_agent != null)
            {
                if (!_agent.enabled) _agent.enabled = true;
                if (_agent.isOnNavMesh) _agent.isStopped = false;
            }
        }

        private static void EnsureCupStrainHandlesCached()
        {
            if (_cupPropsChecked) return;
            _cupPropsChecked = true;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase;
            var t = typeof(CupItem);
            _cupIsStrainedProp = t.GetProperty("IsStrained", flags) ?? t.GetProperty("isStrained", flags);
            _cupIsStrainedField = t.GetField("IsStrained", flags) ?? t.GetField("isStrained", flags);
            _cupCleanlinessProp = t.GetProperty("CupCleanliness", flags) ?? t.GetProperty("cupCleanliness", flags);
            _cupCleanlinessField = t.GetField("CupCleanliness", flags) ?? t.GetField("cupCleanliness", flags);
        }

        private static void ReadCupStrainState(CupItem cup, out bool isStrained, out float cleanliness)
        {
            isStrained = true;
            cleanliness = 1f;
            if (cup == null) return;

            EnsureCupStrainHandlesCached();
            if (_cupIsStrainedProp != null && _cupIsStrainedProp.PropertyType == typeof(bool))
                isStrained = (bool)_cupIsStrainedProp.GetValue(cup);
            else if (_cupIsStrainedField != null && _cupIsStrainedField.FieldType == typeof(bool))
                isStrained = (bool)_cupIsStrainedField.GetValue(cup);

            if (_cupCleanlinessProp != null && _cupCleanlinessProp.PropertyType == typeof(float))
                cleanliness = Mathf.Clamp01((float)_cupCleanlinessProp.GetValue(cup));
            else if (_cupCleanlinessField != null && _cupCleanlinessField.FieldType == typeof(float))
                cleanliness = Mathf.Clamp01((float)_cupCleanlinessField.GetValue(cup));
        }

        public ChaiScoreResult EvaluateCup(CupItem cup)
        {
            bool exact = Order.MatchesBrew(cup.BrewIngredients, cup.Type, out int mismatches);
            ReadCupStrainState(cup, out bool isStrained, out float cupCleanliness);
            float timeRatio = Mathf.Clamp01(Order.RemainingSeconds / Mathf.Max(1f, Order.PatienceSeconds));

            float stallClean = (EconomyDomain.Instance?.CleanlinessPercent ?? 80f) / 100f;
            float cosmeticBonus = (EconomyDomain.Instance?.CosmeticAppealScore ?? 20f) / 100f;

            var score = new ChaiScoreResult
            {
                RecipeMatched = exact,
                Mismatches = mismatches,
                Quality = cup.Quality,
                IsStrained = isStrained,
                CupCleanliness = cupCleanliness,
                PatienceRatio = timeRatio,
                BasePriceINR = Order.BasePriceINR,
                Method = Order.PreferredPayment
            };

            int pay = Order.BasePriceINR;
            int tip = 0;
            float repDelta = 0f;

            if (cup.Quality == BrewQuality.Bad || cup.Quality == BrewQuality.None || mismatches >= 3)
            {
                pay = Mathf.Max(5, Mathf.RoundToInt(pay * 0.5f));
                tip = 0;
                repDelta = -1.5f;
                score.IsNegative = true;
                score.ReactionLine = !isStrained
                    ? DialogueDatabase.GetReaction("unstrained_chai", "Arre bhai, patti muh mein aa gayi!")
                    : DialogueDatabase.GetReaction("burnt_or_bad", "Thoda watery hai yaar...");
            }
            else
            {
                // 1) Brew quality bonus
                if (cup.Quality == BrewQuality.Perfect)
                    score.QualityBonusINR = exact ? 10 : 5;
                else if (cup.Quality == BrewQuality.Good && exact)
                    score.QualityBonusINR = 4;

                // 2) Straining / Channi bonus & penalty
                if (isStrained)
                {
                    if (cupCleanliness >= 0.90f)
                    {
                        score.StrainDeltaINR = 4; // spotless strained bonus
                        repDelta += 0.5f;
                    }
                    else if (cupCleanliness >= 0.70f)
                    {
                        score.StrainDeltaINR = 2;
                    }
                }
                else
                {
                    // Funny Hinglish penalty for unstrained tea with floating patti!
                    score.StrainDeltaINR = -4;
                    repDelta -= 0.5f;
                    score.IsNegative = true;
                }

                // 3) Patience / Wait-time bonus
                if (timeRatio > 0.60f) score.PatienceBonusINR = 3;
                else if (timeRatio > 0.35f) score.PatienceBonusINR = 1;

                // 4) Environment bonus (stall cleanliness + cosmetics)
                if (stallClean > 0.78f) score.EnvironmentBonusINR += 2;
                if (cosmeticBonus > 0.55f) score.EnvironmentBonusINR += 2;

                tip = Mathf.Max(0, score.QualityBonusINR + score.StrainDeltaINR + score.PatienceBonusINR + score.EnvironmentBonusINR);

                // Reputation delta
                if (exact && cup.Quality == BrewQuality.Perfect) repDelta += 1.5f;
                else if (exact && cup.Quality == BrewQuality.Good) repDelta += 0.6f;
                else if (!exact) repDelta -= 0.4f;

                // Reaction line selection
                if (!isStrained)
                {
                    score.ReactionLine = DialogueDatabase.GetReaction("unstrained_chai", "Arre bhai, patti muh mein aa gayi!");
                }
                else if (!exact && mismatches >= 1)
                {
                    score.ReactionLine = DialogueDatabase.GetReaction("wrong_recipe", "Order kuch aur tha bhaiya, par chalo pee leta hoon.");
                }
                else if (cup.Quality == BrewQuality.Perfect)
                {
                    score.ReactionLine = DialogueDatabase.GetReaction("perfect_kadak", "Arre waah! Ekdum kadak chai!");
                }
                else
                {
                    score.ReactionLine = DialogueDatabase.GetReaction("good_chai", "Badiya chai hai bhaiya!");
                }
            }

            score.FinalPayINR = pay;
            score.TipINR = tip;
            score.ReputationDelta = repDelta;
            return score;
        }

        private void ServeCup(CupItem cup, PlayerInteractor interactor)
        {
            var result = EvaluateCup(cup);

            if (result.IsNegative)
            {
                ProceduralAudioBank.Instance?.PlayBad();
                OnCustomerAngry?.Invoke(this, result.ReactionLine);
            }
            else if (result.Quality == BrewQuality.Perfect && result.RecipeMatched)
            {
                ProceduralAudioBank.Instance?.PlayPerfect();
            }
            else
            {
                ProceduralAudioBank.Instance?.PlayCoin();
            }

            EconomyDomain.Instance?.RecordSale(
                result.FinalPayINR,
                result.TipINR,
                Order.CustomerName,
                result.Method,
                result.Quality,
                result.IsStrained,
                result.ReputationDelta);

            OnCustomerServed?.Invoke(this, result);
            OnPaymentReceived?.Invoke(this, result.TotalCollectedINR, result.Method);

            if (result.Method == PaymentMethod.Cash)
                ProceduralAudioBank.Instance?.PlayCashCascade();

            string payTag = result.Method == PaymentMethod.UPI ? "UPI" : "CASH";
            string floatMsg = result.TipINR > 0
                ? $"+₹{result.FinalPayINR} (+₹{result.TipINR} TIP!) [{payTag}]"
                : $"+₹{result.FinalPayINR} [{payTag}]";

            UI.GameJuiceFX.Instance?.BurstGoldAt(transform.position + Vector3.up * 1.45f);
            UI.GameJuiceFX.Instance?.SpawnFloatingText(
                floatMsg,
                result.IsNegative ? GamePalette.UiVermilion : (result.TipINR >= 8 ? GamePalette.Marigold : GamePalette.MintFresh),
                new Vector2(0, 65),
                result.TipINR >= 8 ? 28 : 24);

            if (result.TipINR >= 8) UI.GameJuiceFX.Instance?.Shake(0.03f, 0.14f);

            string toastColorHex = result.IsNegative ? "bad" : "good";
            EconomyDomain.Instance?.RaiseToast(
                $"{Order.CustomerName}: \"{result.ReactionLine}\"",
                toastColorHex == "bad" ? GamePalette.UiVermilion : GamePalette.UiSage);

            if (interactor != null)
                interactor.ConsumeActiveHeld();

            StartCoroutine(SipAndReturnRoutine(cup.Type, result.ReactionLine, cup));
        }

        private System.Collections.IEnumerator SipAndReturnRoutine(CupType servedType, string reactionLine = null, CupItem sourceCup = null)
        {
            // Stay and enjoy the chai for 5.5 seconds before returning glass/trash!
            OnOrderClosed?.Invoke(this);
            State = CustomerState.Leaving;
            string bubbleText = string.IsNullOrEmpty(reactionLine)
                ? DialogueDatabase.GetReaction("perfect_kadak", "Ah, ekdum kadak!")
                : reactionLine;
            UI.SpeechBubble.Show(transform, bubbleText, 3.2f, 2.35f);

            var sipRig = GetRig();
            SpawnDrinkCup(servedType, sipRig, sourceCup);
            if (sipRig != null) sipRig.IsDrinking = true;
            float sipTime = 5.5f;
            float elapsed = 0f;
            while (elapsed < sipTime)
            {
                elapsed += Time.deltaTime;
                if (_heldCupLiquid != null)
                {
                    float drain = Mathf.Clamp01(1f - (elapsed / (sipTime * 0.85f)));
                    Vector3 ls = _heldCupLiquid.transform.localScale;
                    ls.y = Mathf.Max(0.002f, 0.022f * drain);
                    _heldCupLiquid.transform.localScale = ls;
                    if (drain <= 0.04f) _heldCupLiquid.SetActive(false);
                }
                if (sipRig == null && _visualRoot != null)
                    _visualRoot.localEulerAngles = new Vector3(Mathf.Sin(elapsed * 2.2f) * 3.5f, 0f, 0f);
                yield return null;
            }
            if (sipRig != null) { sipRig.IsDrinking = false; sipRig.IsSeated = false; }
            if (_heldCupLiquid != null) _heldCupLiquid.SetActive(false);
            if (_visualRoot != null) _visualRoot.localEulerAngles = Vector3.zero;
            ReleaseSeat();

            // Walk to UsedGlassCrate (reusable glass) or Dustbin (disposable cup)
            Vector3 dropGoal = Vector3.zero;
            bool hasCrate = servedType == CupType.CuttingGlass && Sprint1.UsedGlassCrate.Instance != null;
            var bin = FindDustbin();

            if (hasCrate)
                dropGoal = Sprint1.UsedGlassCrate.Instance.transform.position;
            else if (bin != null)
                dropGoal = bin.transform.position;

            if ((hasCrate || bin != null) && _agent != null && _agent.isOnNavMesh)
            {
                if (NavMesh.SamplePosition(dropGoal, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                    _agent.SetDestination(hit.position);
                float walkWait = 6.0f;
                while (walkWait > 0f && _agent != null && _agent.isOnNavMesh && Vector3.Distance(transform.position, dropGoal) > 1.35f)
                {
                    walkWait -= Time.deltaTime;
                    yield return null;
                }
                ReleaseDrinkCup();
                if (hasCrate && Sprint1.UsedGlassCrate.Instance != null)
                    Sprint1.UsedGlassCrate.Instance.DepositDirtyGlass();
                else if (servedType == CupType.Paper && UnityEngine.Random.value < 0.25f)
                    CleaningSystem.Instance?.SpawnLitter(transform.position + Vector3.right * 0.4f);
            }

            LeaveStall();
        }

        private static Mesh _taperedCupMesh;

        private static Mesh GetTaperedCupMesh()
        {
            if (_taperedCupMesh != null) return _taperedCupMesh;
            const int seg = 20;
            const float rBot = 0.024f;
            const float rTop = 0.033f;
            const float h = 0.082f;
            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();

            for (int i = 0; i <= seg; i++)
            {
                float a = (i / (float)seg) * Mathf.PI * 2f;
                float cx = Mathf.Cos(a);
                float cz = Mathf.Sin(a);
                verts.Add(new Vector3(cx * rBot, 0f, cz * rBot));
                verts.Add(new Vector3(cx * rTop, h, cz * rTop));
            }
            for (int i = 0; i < seg; i++)
            {
                int b0 = i * 2, t0 = b0 + 1, b1 = b0 + 2, t1 = b0 + 3;
                tris.Add(b0); tris.Add(t0); tris.Add(b1);
                tris.Add(b1); tris.Add(t0); tris.Add(t1);
            }
            int botCenter = verts.Count;
            verts.Add(Vector3.zero);
            for (int i = 0; i < seg; i++)
            {
                tris.Add(botCenter);
                tris.Add(i * 2);
                tris.Add((i + 1) * 2);
            }
            _taperedCupMesh = new Mesh { name = "NPCTaperedCup" };
            _taperedCupMesh.SetVertices(verts);
            _taperedCupMesh.SetTriangles(tris, 0);
            _taperedCupMesh.RecalculateNormals();
            _taperedCupMesh.RecalculateBounds();
            return _taperedCupMesh;
        }

        private void SpawnDrinkCup(CupType type, HumanoidProceduralRig rig, CupItem sourceCup = null)
        {
            ReleaseDrinkCup();
            GameObject cupGo = new GameObject($"NPC_HeldCup_{type}");
            bool clonedRealMesh = false;

            // 1. Prefer cloning the exact served cup's real mesh & materials (zero cylinder placeholder!)
            if (sourceCup != null)
            {
                var mfs = sourceCup.GetComponentsInChildren<MeshFilter>(true);
                for (int i = 0; i < mfs.Length; i++)
                {
                    var mf = mfs[i];
                    if (mf == null || mf.sharedMesh == null) continue;
                    if (mf.gameObject.name.StartsWith("StackCup_")) continue;
                    if (sourceCup.LiquidFillVisual != null && mf.transform.IsChildOf(sourceCup.LiquidFillVisual.transform)) continue;
                    var mr = mf.GetComponent<MeshRenderer>();
                    if (mr == null || !mr.enabled) continue;

                    var part = new GameObject($"CupPart_{i}");
                    part.transform.SetParent(cupGo.transform, false);
                    part.transform.localPosition = sourceCup.transform.InverseTransformPoint(mf.transform.position);
                    part.transform.localRotation = Quaternion.Inverse(sourceCup.transform.rotation) * mf.transform.rotation;
                    Vector3 srcLs = sourceCup.transform.lossyScale;
                    Vector3 mfLs = mf.transform.lossyScale;
                    part.transform.localScale = new Vector3(
                        Mathf.Abs(srcLs.x) > 1e-4f ? mfLs.x / srcLs.x : 1f,
                        Mathf.Abs(srcLs.y) > 1e-4f ? mfLs.y / srcLs.y : 1f,
                        Mathf.Abs(srcLs.z) > 1e-4f ? mfLs.z / srcLs.z : 1f);

                    var cmf = part.AddComponent<MeshFilter>();
                    cmf.sharedMesh = mf.sharedMesh;
                    var cmr = part.AddComponent<MeshRenderer>();
                    cmr.sharedMaterials = mr.sharedMaterials;
                    cmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    clonedRealMesh = true;
                }
            }

            // 2. Fallback (e.g. served by Chhotu): proper tapered cup mesh (never a flat grey cylinder!)
            float h = type == CupType.CuttingGlass ? 0.088f : 0.074f;
            float r = type == CupType.CuttingGlass ? 0.056f : 0.062f;
            if (!clonedRealMesh)
            {
                GameObject body = new GameObject("CupBody");
                body.transform.SetParent(cupGo.transform, false);
                body.AddComponent<MeshFilter>().sharedMesh = GetTaperedCupMesh();
                var bodyRend = body.AddComponent<MeshRenderer>();
                bodyRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                Color cupCol = type == CupType.Kulhad
                    ? new Color(0.70f, 0.38f, 0.22f, 1f)
                    : (type == CupType.CuttingGlass ? new Color(0.84f, 0.92f, 0.96f, 0.42f) : new Color(0.95f, 0.92f, 0.86f, 1f));

                if (type == CupType.CuttingGlass)
                {
                    if (_matCupGlass == null) _matCupGlass = GamePalette.MakeLitTransparent("Mat_NPCCup_CuttingGlass", cupCol);
                    bodyRend.sharedMaterial = _matCupGlass;
                }
                else if (type == CupType.Kulhad)
                {
                    if (_matCupKulhad == null) _matCupKulhad = GamePalette.MakeToon("Mat_NPCCup_Kulhad", cupCol, 0.25f, 0.1f, 0f);
                    bodyRend.sharedMaterial = _matCupKulhad;
                }
                else
                {
                    if (_matCupPaper == null) _matCupPaper = GamePalette.MakeToon("Mat_NPCCup_Paper", cupCol, 0.25f, 0.1f, 0f);
                    bodyRend.sharedMaterial = _matCupPaper;
                }
            }

            // Visible chai liquid inside cup
            GameObject liq = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            liq.name = "CupChai";
            liq.transform.SetParent(cupGo.transform, false);
            Collider liqCol = liq.GetComponent<Collider>();
            if (liqCol != null) Destroy(liqCol);
            liq.transform.localPosition = new Vector3(0f, h * 0.56f, 0f);
            liq.transform.localScale = new Vector3(r * 0.78f, 0.018f, r * 0.78f);
            Renderer liqRend = liq.GetComponent<Renderer>();
            if (liqRend != null)
            {
                if (_matCupChai == null) _matCupChai = GamePalette.MakeToon("Mat_NPCCupChai", new Color(0.68f, 0.35f, 0.14f, 1f), 0.72f, 0.25f, 0f);
                liqRend.sharedMaterial = _matCupChai;
                liqRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            _heldCupVisual = cupGo;
            _heldCupLiquid = liq;

            if (rig != null)
            {
                rig.AttachDrinkCup(cupGo);
            }
            else
            {
                cupGo.transform.SetParent(transform, false);
                cupGo.transform.localPosition = new Vector3(0.18f, 1.25f, 0.28f);
            }
        }

        private void ReleaseDrinkCup()
        {
            var rig = GetRig();
            if (rig != null) rig.DetachDrinkCup();
            if (_heldCupVisual != null)
            {
                Destroy(_heldCupVisual);
                _heldCupVisual = null;
            }
            _heldCupLiquid = null;
        }

        private static DustbinInteract FindDustbin()
        {
#if UNITY_6000_4_OR_NEWER
            return FindAnyObjectByType<DustbinInteract>();
#else
            return FindAnyObjectByType<DustbinInteract>();
#endif
        }

        /// <summary>
        /// Used by Chhotu Pourer automation so customers still sip (5.5s) and return glasses/trash!
        /// </summary>
        public void ForceSatisfiedLeave()
        {
            ServeByChhotu(Order != null ? Order.PreferredCup : CupType.CuttingGlass);
        }

        public void ServeByChhotu(CupType servedType)
        {
            if (State == CustomerState.Leaving) return;
            UI.GameJuiceFX.Instance?.BurstGoldAt(transform.position + Vector3.up * 1.45f);
            StartCoroutine(SipAndReturnRoutine(servedType, DialogueDatabase.GetReaction("good_chai")));
        }

        private void LeaveStall()
        {
            ReleaseDrinkCup();
            ReleaseSeat();
            State = CustomerState.Leaving;
            OnOrderClosed?.Invoke(this);
            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.isStopped = false;
                _agent.SetDestination(_exitSpot);
            }
        }

        private void OnDestroy() { ReleaseDrinkCup(); ReleaseSeat(); }

        private void Update()
        {
            // Brief comical fall tumble before sprinting away!
            if (_fallingToFlee && _visualRoot != null)
            {
                _fallTimer -= Time.deltaTime;
                float tilt = Mathf.Lerp(0f, 82f, Mathf.Clamp01(1f - _fallTimer / 0.55f));
                _visualRoot.localEulerAngles = new Vector3(-tilt, 0f, 12f);
                _visualRoot.localPosition = new Vector3(0f, -0.32f * Mathf.Clamp01(1f - _fallTimer / 0.55f), 0f);
                if (_fallTimer <= 0f)
                {
                    _fallingToFlee = false;
                    _visualRoot.localEulerAngles = Vector3.zero;
                    _visualRoot.localPosition = Vector3.zero;
                }
                return;
            }

            // Validate seat live so nobody EVER stays sitting in midair or on a tipped stool!
            if (_claimedSeat != null && !_claimedSeat.IsValidlyPlaced())
            {
                KnockOffSeat(_claimedSeat.transform.position);
                return;
            }

            // Also re-scan for a newly placed valid seat if standing while waiting!
            if (!_isSeated && _claimedSeat == null && State == CustomerState.WaitingOrder && ThelaController.Instance != null)
            {
                var openSeat = SeatSpot.FindNearestFree(ThelaController.Instance.transform.position, 5.2f);
                if (openSeat != null && openSeat.TryClaim(this))
                {
                    _claimedSeat = openSeat;
                    _waitSpot = openSeat.transform.position;
                    if (_agent != null && _agent.isOnNavMesh)
                    {
                        _agent.isStopped = false;
                        _agent.SetDestination(_waitSpot);
                    }
                    State = CustomerState.Approaching;
                }
            }

            if (State == CustomerState.WaitingOrder && Order != null)
            {
                if (EconomyDomain.Instance == null || !EconomyDomain.Instance.FreezeCustomerPatience)
                {
                    Order.RemainingSeconds -= Time.deltaTime;
                    if (Order.RemainingSeconds <= 0f)
                    {
                        string leaveLine = DialogueDatabase.GetReaction("impatient_leave", "Bahut der ho gayi, main ja raha hoon!");
                        UI.SpeechBubble.Show(transform, leaveLine, 2.8f, 2.35f);
                        EconomyDomain.Instance?.RaiseToast($"{Order.CustomerName} left impatiently!", GamePalette.UiVermilion);
                        EconomyDomain.Instance?.RecordAngryWalkout(Order.CustomerName);
                        OnCustomerAngry?.Invoke(this, leaveLine);
                        LeaveStall();
                    }
                }
            }

            if (ThelaController.Instance != null && (State == CustomerState.Approaching || State == CustomerState.WaitingOrder))
            {
                Vector3 stallPos = ThelaController.Instance.transform.position;
                if (Vector3.Distance(stallPos, _lastStallPos) > 0.25f)
                {
                    _lastStallPos = stallPos;
                    if (_claimedSeat != null)
                    {
                        float distFromStall = Vector3.Distance(_claimedSeat.transform.position, stallPos);
                        if (distFromStall > 6.5f) ReleaseSeat();
                    }

                    if (_claimedSeat == null)
                    {
                        _waitSpot = ThelaController.Instance.transform.TransformPoint(_localOffsetFromStall);
                        if (NavMesh.SamplePosition(_waitSpot, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                            _waitSpot = hit.position;
                        if (_agent != null && _agent.isOnNavMesh)
                        {
                            _agent.isStopped = false;
                            _agent.SetDestination(_waitSpot);
                        }
                        State = CustomerState.Approaching;
                    }
                }
            }

            // Walk bob / NATURAL SEATED POSE (skip legacy bob/lean when HumanoidProceduralRig is active!)
            var rig = GetRig();
            bool hasRig = rig != null;
            bool moving = !_isSeated && _agent != null && _agent.enabled && _agent.isOnNavMesh && _agent.velocity.sqrMagnitude > 0.08f;
            if (_visualRoot != null)
            {
                if (_isSeated)
                {
                    if (_claimedSeat != null && _claimedSeat.IsValidlyPlaced())
                    {
                        Vector3 seatTarget = _claimedSeat.transform.position;
                        transform.position = Vector3.Lerp(transform.position, seatTarget, 1f - Mathf.Exp(-18f * Time.deltaTime));
                    }
                    else
                    {
                        ReleaseSeat();
                        State = CustomerState.Approaching;
                    }
                    if (hasRig)
                    {
                        rig.IsSeated = _isSeated;
                        _visualRoot.localPosition = Vector3.zero;
                        _visualRoot.localRotation = Quaternion.identity;
                    }
                    else if (_isSeated)
                    {
                        ApplyLegPose(true);
                    }
                }
                else if (hasRig)
                {
                    rig.IsSeated = false;
                    _visualRoot.localPosition = Vector3.zero;
                    _visualRoot.localRotation = Quaternion.identity;
                }
                else if (moving)
                {
                    _walkBob += Time.deltaTime * 11f;
                    _visualRoot.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(_walkBob)) * 0.045f, 0f);
                    _visualRoot.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(_walkBob * 0.5f) * 2.2f);
                    ApplyLegPose(false);
                }
                else
                {
                    _visualRoot.localPosition = new Vector3(0f, Mathf.Sin(Time.time * 2.2f) * 0.012f, 0f);
                    _visualRoot.localEulerAngles = Vector3.zero;
                    ApplyLegPose(false);
                }
            }

            if (State == CustomerState.Approaching)
            {
                Vector2 myXZ = new Vector2(transform.position.x, transform.position.z);
                Vector2 goalXZ = new Vector2(_waitSpot.x, _waitSpot.z);
                float horizDist = Vector2.Distance(myXZ, goalXZ);
                if (horizDist <= 0.78f)
                {
                    State = CustomerState.WaitingOrder;
                    if (_agent != null && _agent.enabled && _agent.isOnNavMesh) _agent.isStopped = true;

                    if (_claimedSeat != null && _claimedSeat.IsValidlyPlaced())
                    {
                        Vector2 seatXZ = new Vector2(_claimedSeat.transform.position.x, _claimedSeat.transform.position.z);
                        if (Vector2.Distance(myXZ, seatXZ) <= 0.95f)
                        {
                            if (_agent != null && _agent.enabled) _agent.enabled = false;
                            transform.position = new Vector3(_claimedSeat.transform.position.x, transform.position.y, _claimedSeat.transform.position.z);
                            _isSeated = true;
                            if (Order != null) Order.IsSeated = true;
                        }
                    }

                    if (ThelaController.Instance != null)
                    {
                        Vector3 look = ThelaController.Instance.transform.position - transform.position;
                        look.y = 0f;
                        if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
                    }
                    AmbientNpcSpawner.Instance?.NotifyCustomerArrived(this);
                }
            }
            else if (State == CustomerState.Leaving)
            {
                if (Vector3.Distance(transform.position, _exitSpot) < 1.8f)
                    Destroy(gameObject);
            }
        }

        private void ApplyLegPose(bool seated)
        {
            if (_visualRoot == null) return;
            var lLeg = _visualRoot.Find("Leg_L");
            var rLeg = _visualRoot.Find("Leg_R");
            var lShoe = _visualRoot.Find("Shoe_L");
            var rShoe = _visualRoot.Find("Shoe_R");
            var lShin = _visualRoot.Find("Shin_L");
            var rShin = _visualRoot.Find("Shin_R");

            if (seated && lLeg != null && (lShin == null || rShin == null))
            {
                var mat = lLeg.GetComponent<Renderer>()?.sharedMaterial;
                if (mat != null)
                {
                    if (lShin == null)
                        lShin = Core.ProceduralMeshFactory.MakePrimitive("Shin_L", PrimitiveType.Capsule, mat, _visualRoot, Vector3.zero, Vector3.zero, new Vector3(0.125f, 0.21f, 0.125f)).transform;
                    if (rShin == null)
                        rShin = Core.ProceduralMeshFactory.MakePrimitive("Shin_R", PrimitiveType.Capsule, mat, _visualRoot, Vector3.zero, Vector3.zero, new Vector3(0.125f, 0.21f, 0.125f)).transform;
                }
            }

            if (seated)
            {
                _visualRoot.localPosition = new Vector3(0f, -0.26f + Mathf.Sin(Time.time * 2.0f) * 0.008f, -0.02f);
                _visualRoot.localEulerAngles = Vector3.zero;

                if (lLeg != null) { lLeg.localPosition = new Vector3(-0.105f, 0.72f, 0.14f); lLeg.localScale = new Vector3(0.135f, 0.21f, 0.135f); lLeg.localEulerAngles = new Vector3(90f, 0f, 0f); }
                if (rLeg != null) { rLeg.localPosition = new Vector3(0.105f, 0.72f, 0.14f); rLeg.localScale = new Vector3(0.135f, 0.21f, 0.135f); rLeg.localEulerAngles = new Vector3(90f, 0f, 0f); }
                if (lShin != null) { lShin.gameObject.SetActive(true); lShin.localPosition = new Vector3(-0.105f, 0.49f, 0.31f); lShin.localEulerAngles = Vector3.zero; }
                if (rShin != null) { rShin.gameObject.SetActive(true); rShin.localPosition = new Vector3(0.105f, 0.49f, 0.31f); rShin.localEulerAngles = Vector3.zero; }
                if (lShoe != null) { lShoe.localPosition = new Vector3(-0.105f, 0.31f, 0.36f); }
                if (rShoe != null) { rShoe.localPosition = new Vector3(0.105f, 0.31f, 0.36f); }
            }
            else
            {
                if (lLeg != null) { lLeg.localPosition = new Vector3(-0.105f, 0.42f, 0f); lLeg.localScale = new Vector3(0.145f, 0.42f, 0.145f); lLeg.localEulerAngles = new Vector3(0f, 0f, -2f); }
                if (rLeg != null) { rLeg.localPosition = new Vector3(0.105f, 0.42f, 0f); rLeg.localScale = new Vector3(0.145f, 0.42f, 0.145f); rLeg.localEulerAngles = new Vector3(0f, 0f, 2f); }
                if (lShin != null) lShin.gameObject.SetActive(false);
                if (rShin != null) rShin.gameObject.SetActive(false);
                if (lShoe != null) { lShoe.localPosition = new Vector3(-0.105f, 0.06f, 0.055f); }
                if (rShoe != null) { rShoe.localPosition = new Vector3(0.105f, 0.06f, 0.055f); }
            }
        }
    }
}
