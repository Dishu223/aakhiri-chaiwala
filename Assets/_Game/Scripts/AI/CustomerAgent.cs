using System;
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

        public event Action<CustomerAgent> OnOrderClosed;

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
        private float _approachTotalTime;
        private float _approachStuckTimer;
        private Vector3 _lastApproachCheckPos;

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
                return $"{Order.CustomerName} wants {Order.GetCompactTags()}";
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
                var seat = SeatSpot.FindNearestFree(ThelaController.Instance.transform.position, 7.5f);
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

            if (!_agent.isOnNavMesh && NavMesh.SamplePosition(transform.position, out NavMeshHit warpHit, 10f, NavMesh.AllAreas))
                _agent.Warp(warpHit.position);

            if (_agent.isOnNavMesh)
                _agent.SetDestination(_waitSpot);

            _approachTotalTime = 0f;
            _approachStuckTimer = 0f;
            _lastApproachCheckPos = transform.position;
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
            ReleaseSeat();
            State = CustomerState.Leaving;
            OnOrderClosed?.Invoke(this);
        }

        public void KnockOffSeat(Vector3 fromPos)
        {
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

            _fallingToFlee = true;
            _fallTimer = 0.55f;
            Audio.ProceduralAudioBank.Instance?.PlaySlapHit();
            UI.GameJuiceFX.Instance?.Shake(0.045f, 0.14f);
            UI.GameJuiceFX.Instance?.PulseEdgeFlash(GamePalette.UiVermilion, 0.26f, 0.28f);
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

        private void ServeCup(CupItem cup, PlayerInteractor interactor)
        {
            bool exact = Order.MatchesBrew(cup.BrewIngredients, cup.Type, out int mismatches);
            int pay = Order.BasePriceINR;
            int tip = 0;

            bool isBadServe = cup.Quality == BrewQuality.Bad || mismatches >= 3;
            bool isPerfectServe = false;

            if (isBadServe)
            {
                pay = Mathf.Max(5, Mathf.RoundToInt(pay * 0.5f));
                ProceduralAudioBank.Instance?.PlayBad();
                UI.GameJuiceFX.Instance?.ResetCombo();
                UI.GameJuiceFX.Instance?.PulseEdgeFlash(GamePalette.UiVermilion, 0.30f, 0.34f);
                UI.GameJuiceFX.Instance?.Shake(0.032f, 0.14f);
                EconomyDomain.Instance?.RaiseToast($"{Order.CustomerName}: \"Thoda watery hai...\" (₹{pay})", GamePalette.UiVermilion);
            }
            else
            {
                float cleanBonus = (EconomyDomain.Instance?.CleanlinessPercent ?? 80f) / 100f;
                float cosmeticBonus = (EconomyDomain.Instance?.CosmeticAppealScore ?? 20f) / 100f;
                float timeRatio = Mathf.Clamp01(Order.RemainingSeconds / Mathf.Max(1f, Order.PatienceSeconds));

                if (cup.Quality == BrewQuality.Perfect) tip += exact ? 10 : 5;
                else if (cup.Quality == BrewQuality.Good && exact) tip += 4;
                if (timeRatio > 0.55f) tip += 3;
                if (cleanBonus > 0.78f) tip += 2;
                if (cosmeticBonus > 0.55f) tip += 2;

                isPerfectServe = (cup.Quality == BrewQuality.Perfect && exact) || tip >= 10;
                if (isPerfectServe)
                    ProceduralAudioBank.Instance?.PlayPerfect();
                else
                    ProceduralAudioBank.Instance?.PlayCoin();
            }

            EconomyDomain.Instance?.RecordSale(pay, tip, $"{Order.CustomerName}");
            ProceduralAudioBank.Instance?.PlayCashCascade();
            Vector3 fxPos = transform.position + Vector3.up * 1.45f;
            if (!isBadServe)
            {
                UI.GameJuiceFX.Instance?.RegisterServe(isPerfectServe, fxPos);
            }
            UI.GameJuiceFX.Instance?.SpawnFloatingText(tip > 0 ? $"+₹{pay}  (+₹{tip} TIP!)" : $"+₹{pay}", tip >= 8 ? GamePalette.Marigold : GamePalette.MintFresh, new Vector2(0, 65), tip >= 8 ? 28 : 24);
            if (interactor != null)
                interactor.ConsumeActiveHeld();

            StartCoroutine(SipAndReturnRoutine(cup.Type));
        }

        private System.Collections.IEnumerator SipAndReturnRoutine(CupType servedType)
        {
            // Stay and enjoy the chai for 5.5 seconds before returning glass/trash!
            OnOrderClosed?.Invoke(this);
            State = CustomerState.Leaving;
            UI.SpeechBubble.Show(transform, "Ah, ekdum kadak!", 2.8f, 2.35f);

            var sipRig = GetRig();
            if (sipRig != null) sipRig.IsDrinking = true;
            float sipTime = 5.5f;
            float elapsed = 0f;
            while (elapsed < sipTime)
            {
                elapsed += Time.deltaTime;
                if (sipRig == null && _visualRoot != null)
                    _visualRoot.localEulerAngles = new Vector3(Mathf.Sin(elapsed * 2.2f) * 3.5f, 0f, 0f);
                yield return null;
            }
            if (sipRig != null) { sipRig.IsDrinking = false; sipRig.IsSeated = false; }
            if (_visualRoot != null) _visualRoot.localEulerAngles = Vector3.zero;
            ReleaseSeat();

            // Walk to UsedGlassCrate (reusable glass) or Dustbin (disposable cup)
            Vector3 dropGoal = Vector3.zero;
            bool hasCrate = servedType == CupType.CuttingGlass && Sprint1.UsedGlassCrate.Instance != null;
            var bin = FindAnyObjectByType<DustbinInteract>();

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
                if (hasCrate && Sprint1.UsedGlassCrate.Instance != null)
                    Sprint1.UsedGlassCrate.Instance.DepositDirtyGlass();
                else if (servedType == CupType.Paper && UnityEngine.Random.value < 0.25f)
                    CleaningSystem.Instance?.SpawnLitter(transform.position + Vector3.right * 0.4f);
            }

            LeaveStall();
        }

        /// <summary>
        /// Used by Chhotu Pourer automation so customers still sip (5.5s) and return glasses/trash!
        /// </summary>
        public void ForceSatisfiedLeave()
        {
            ServeByChhotu(Order != null ? Order.PreferredCup : CupType.Paper);
        }

        public void ServeByChhotu(CupType servedType)
        {
            if (State == CustomerState.Leaving) return;
            UI.GameJuiceFX.Instance?.BurstGoldAt(transform.position + Vector3.up * 1.45f);
            StartCoroutine(SipAndReturnRoutine(servedType));
        }

        private void LeaveStall()
        {
            ReleaseSeat();
            State = CustomerState.Leaving;
            OnOrderClosed?.Invoke(this);
            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.isStopped = false;
                _agent.SetDestination(_exitSpot);
            }
        }

        private void OnDestroy() => ReleaseSeat();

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
                var openSeat = SeatSpot.FindNearestFree(ThelaController.Instance.transform.position, 7.5f);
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
                        UI.GameJuiceFX.Instance?.ResetCombo();
                        UI.GameJuiceFX.Instance?.PulseEdgeFlash(GamePalette.UiVermilion, 0.24f, 0.32f);
                        EconomyDomain.Instance?.RaiseToast($"{Order.CustomerName} left impatiently!", GamePalette.UiVermilion);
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
                        // Never allow anyone to stay seated in mid-air without a valid seat right beneath them!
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
                _approachTotalTime += Time.deltaTime;
                _approachStuckTimer += Time.deltaTime;

                Vector2 myXZ = new Vector2(transform.position.x, transform.position.z);
                Vector2 goalXZ = new Vector2(_waitSpot.x, _waitSpot.z);
                float horizDist = Vector2.Distance(myXZ, goalXZ);

                // Stuck-approach watchdog: guarantees no customer ever stays stuck in COMING!
                bool forceArrive = false;
                if (_approachStuckTimer >= 2.0f)
                {
                    float moved = Vector3.Distance(transform.position, _lastApproachCheckPos);
                    _lastApproachCheckPos = transform.position;
                    _approachStuckTimer = 0f;

                    if (moved < 0.14f)
                    {
                        if (horizDist <= 2.6f || _approachTotalTime >= 8.5f)
                        {
                            // Close enough or blocked too long: step cleanly to target/seat
                            if (horizDist > 1.25f)
                            {
                                Vector3 targetPos = _claimedSeat != null && _claimedSeat.IsValidlyPlaced()
                                    ? _claimedSeat.transform.position : _waitSpot;
                                if (_agent != null && _agent.enabled && NavMesh.SamplePosition(targetPos, out NavMeshHit snapHit, 3f, NavMesh.AllAreas))
                                    _agent.Warp(snapHit.position);
                                else
                                    transform.position = new Vector3(targetPos.x, transform.position.y, targetPos.z);
                            }
                            forceArrive = true;
                        }
                        else if (_agent != null)
                        {
                            if (!_agent.isOnNavMesh && NavMesh.SamplePosition(transform.position, out NavMeshHit fixHit, 10f, NavMesh.AllAreas))
                                _agent.Warp(fixHit.position);
                            if (_agent.isOnNavMesh)
                            {
                                _agent.isStopped = false;
                                if (NavMesh.SamplePosition(_waitSpot, out NavMeshHit destHit, 4f, NavMesh.AllAreas))
                                    _agent.SetDestination(destHit.position);
                                else
                                    _agent.SetDestination(_waitSpot);
                            }
                        }
                    }
                }

                if (horizDist <= 1.08f || forceArrive)
                {
                    State = CustomerState.WaitingOrder;
                    if (_agent != null && _agent.enabled && _agent.isOnNavMesh) _agent.isStopped = true;

                    if (_claimedSeat != null && _claimedSeat.IsValidlyPlaced())
                    {
                        Vector2 seatXZ = new Vector2(_claimedSeat.transform.position.x, _claimedSeat.transform.position.z);
                        if (Vector2.Distance(myXZ, seatXZ) <= 1.45f || forceArrive)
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
                // Adjust body slightly down so hips rest cleanly ON top of stool/chair seat (0.42m..0.46m)!
                _visualRoot.localPosition = new Vector3(0f, -0.26f + Mathf.Sin(Time.time * 2.0f) * 0.008f, -0.02f);
                _visualRoot.localEulerAngles = Vector3.zero;

                // Horizontal thighs resting forward on seat (shortened scale!)
                if (lLeg != null) { lLeg.localPosition = new Vector3(-0.105f, 0.72f, 0.14f); lLeg.localScale = new Vector3(0.135f, 0.21f, 0.135f); lLeg.localEulerAngles = new Vector3(90f, 0f, 0f); }
                if (rLeg != null) { rLeg.localPosition = new Vector3(0.105f, 0.72f, 0.14f); rLeg.localScale = new Vector3(0.135f, 0.21f, 0.135f); rLeg.localEulerAngles = new Vector3(90f, 0f, 0f); }
                // Vertical lower shins straight down from knee to floor!
                if (lShin != null) { lShin.gameObject.SetActive(true); lShin.localPosition = new Vector3(-0.105f, 0.49f, 0.31f); lShin.localEulerAngles = Vector3.zero; }
                if (rShin != null) { rShin.gameObject.SetActive(true); rShin.localPosition = new Vector3(0.105f, 0.49f, 0.31f); rShin.localEulerAngles = Vector3.zero; }
                // Shoes planted solidly on the sidewalk!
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
