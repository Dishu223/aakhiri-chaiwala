using UnityEngine;
using UnityEngine.AI;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.UI;

namespace ChaiThela.Sprint1
{
    public enum DogState
    {
        Idle,
        Approach,
        EatBiscuit,
        WagStay,
        SleepNearThela,
        HappyRun,
        Leave
    }

    /// <summary>
    /// #18: Friendly Indian street dog that hangs around the chai thela.
    /// Aim and press [E] to feed a ₹5 Parle-G biscuit, triggering EatBiscuit (head bob)
    /// -> WagStay (tail wag) -> SleepNearThela / HappyRun / Leave with hinglish speech bubbles!
    /// </summary>
    public class StrayDogAI : MonoBehaviour, IInteractable
    {
        public const int BiscuitCostINR = 5;

        [Header("Dog References (optional — auto-created if null)")]
        public Transform HeadTransform;
        public Transform TailTransform;
        public Transform ThelaRestSpot;
        public Transform RoamOrigin;

        [Header("Behavior Tuning")]
        [SerializeField] private float approachSpeed = 2.0f;
        [SerializeField] private float happyRunSpeed = 3.6f;
        [SerializeField] private float eatDuration = 3.2f;
        [SerializeField] private float wagDuration = 5.0f;
        [SerializeField] private float sleepDuration = 9.0f;
        [SerializeField] private float happyRunDuration = 4.5f;

        public DogState CurrentState { get; private set; } = DogState.Idle;
        public int BiscuitsFed { get; private set; }
        public float Friendship { get; private set; }

        private NavMeshAgent _agent;
        private float _stateTimer;
        private float _animTime;
        private Quaternion _headBaseRot = Quaternion.identity;
        private Quaternion _tailBaseRot = Quaternion.identity;
        private Vector3 _bodyBaseLocalPos;
        private Vector3 _runTarget;

        public string PromptTitle => "Sheru (Street Dog)";
        public string PromptAction => CurrentState == DogState.EatBiscuit
            ? "Eating Parle-G..."
            : $"[E] Feed Parle-G (₹{BiscuitCostINR})";

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            if (RoamOrigin == null) RoamOrigin = transform;
            if (HeadTransform != null) _headBaseRot = HeadTransform.localRotation;
            if (TailTransform != null) _tailBaseRot = TailTransform.localRotation;
            _bodyBaseLocalPos = transform.localPosition;
        }

        private void Start()
        {
            if (HeadTransform == null || TailTransform == null)
                BuildFallbackDogVisualsIfEmpty();
            EnterState(DogState.Idle);
        }

        private void Update()
        {
            _animTime += Time.deltaTime;
            _stateTimer -= Time.deltaTime;

            switch (CurrentState)
            {
                case DogState.Idle:
                    AnimateTail(1.5f, 10f);
                    if (_stateTimer <= 0f)
                        EnterState(ThelaRestSpot != null ? DogState.Approach : DogState.WagStay);
                    break;

                case DogState.Approach:
                    AnimateTail(3.2f, 16f);
                    if (ThelaRestSpot != null)
                        MoveToward(ThelaRestSpot.position, approachSpeed);
                    if (_stateTimer <= 0f || (ThelaRestSpot != null && FlatDistance(transform.position, ThelaRestSpot.position) < 1.3f))
                        EnterState(DogState.Idle);
                    break;

                case DogState.EatBiscuit:
                    AnimateHeadBob(9.5f, 18f);
                    AnimateTail(7.5f, 28f);
                    if (_stateTimer <= 0f)
                        EnterState(DogState.WagStay);
                    break;

                case DogState.WagStay:
                    AnimateHeadReset();
                    AnimateTail(10.0f, 36f);
                    if (_stateTimer <= 0f)
                    {
                        float roll = Random.value;
                        if (roll < 0.45f) EnterState(DogState.SleepNearThela);
                        else if (roll < 0.80f) EnterState(DogState.HappyRun);
                        else EnterState(DogState.Leave);
                    }
                    break;

                case DogState.SleepNearThela:
                    AnimateHeadTiltSleep();
                    AnimateTail(0.6f, 4f);
                    if (_stateTimer <= 0f)
                        EnterState(DogState.Idle);
                    break;

                case DogState.HappyRun:
                    AnimateTail(12.0f, 40f);
                    MoveToward(_runTarget, happyRunSpeed);
                    if (FlatDistance(transform.position, _runTarget) < 1.2f)
                        PickRandomRunPoint(5.5f);
                    if (_stateTimer <= 0f)
                        EnterState(ThelaRestSpot != null ? DogState.Approach : DogState.Idle);
                    break;

                case DogState.Leave:
                    AnimateTail(1.2f, 8f);
                    MoveToward(_runTarget, approachSpeed * 0.9f);
                    if (_stateTimer <= 0f)
                        EnterState(DogState.Idle);
                    break;
            }
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            return CurrentState != DogState.EatBiscuit;
        }

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            FeedBiscuit();
        }

        public void OnSecondaryInteract(PlayerInteractor interactor)
        {
            PetDog();
        }

        public bool FeedBiscuit()
        {
            if (CurrentState == DogState.EatBiscuit) return false;

            if (EconomyDomain.Instance != null)
            {
                if (!EconomyDomain.Instance.TrySpend(BiscuitCostINR, "Parle-G Biscuit"))
                    return false;
            }

            BiscuitsFed++;
            Friendship = Mathf.Clamp01(Friendship + 0.2f);
            ProceduralAudioBank.Instance?.PlayCrunch();

            string line = DialogueDatabase.GetRandom("dog_reactions", "♥ Woof! Parle-G mast tha!");
            SpeechBubble.Show(transform, $"♥ {line}", 3.4f, 1.35f);
            EconomyDomain.Instance?.RaiseToast($"Fed Sheru a Parle-G! (-₹{BiscuitCostINR})", GamePalette.UiSage);

            EnterState(DogState.EatBiscuit);
            return true;
        }

        public void PetDog()
        {
            Friendship = Mathf.Clamp01(Friendship + 0.05f);
            ProceduralAudioBank.Instance?.PlayPop();
            string line = DialogueDatabase.GetRandom("dog_reactions", "♥ Good boy Sheru!");
            SpeechBubble.Show(transform, $"♥ {line}", 2.6f, 1.35f);
            if (CurrentState == DogState.Idle || CurrentState == DogState.SleepNearThela)
                EnterState(DogState.WagStay);
        }

        public void EnterState(DogState next)
        {
            CurrentState = next;
            switch (next)
            {
                case DogState.Idle:
                    _stateTimer = Random.Range(4f, 8f);
                    StopAgent();
                    break;
                case DogState.Approach:
                    _stateTimer = 8f;
                    break;
                case DogState.EatBiscuit:
                    _stateTimer = eatDuration;
                    StopAgent();
                    break;
                case DogState.WagStay:
                    _stateTimer = wagDuration;
                    StopAgent();
                    break;
                case DogState.SleepNearThela:
                    _stateTimer = sleepDuration;
                    StopAgent();
                    SpeechBubble.Show(transform, "Zzz... garam thela ke paas neend!", 2.8f, 1.25f);
                    break;
                case DogState.HappyRun:
                    _stateTimer = happyRunDuration;
                    PickRandomRunPoint(6.0f);
                    break;
                case DogState.Leave:
                    _stateTimer = 6.5f;
                    PickRandomRunPoint(10.0f);
                    break;
            }
        }

        private void MoveToward(Vector3 target, float speed)
        {
            if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
            {
                _agent.isStopped = false;
                _agent.speed = speed;
                _agent.SetDestination(target);
            }
            else
            {
                Vector3 dir = target - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.02f)
                {
                    dir.Normalize();
                    transform.position += dir * (speed * Time.deltaTime);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 6f);
                }
            }
        }

        private void StopAgent()
        {
            if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
                _agent.isStopped = true;
        }

        private void PickRandomRunPoint(float radius)
        {
            Vector3 center = ThelaRestSpot != null ? ThelaRestSpot.position : (RoamOrigin != null ? RoamOrigin.position : transform.position);
            Vector2 rnd = Random.insideUnitCircle.normalized * Random.Range(radius * 0.6f, radius);
            _runTarget = new Vector3(center.x + rnd.x, transform.position.y, center.z + rnd.y);
            if (_agent != null && _agent.isOnNavMesh && NavMesh.SamplePosition(_runTarget, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                _runTarget = hit.position;
        }

        private void AnimateHeadBob(float freq, float degrees)
        {
            // DOG-04: Eating biscuit chomp + head dip directly on Blender VisualModel!
            var vis = transform.Find(BlenderAssetIntegrator.VisualContainerName);
            if (vis != null)
            {
                float dip = Mathf.Abs(Mathf.Sin(_animTime * freq)) * degrees * 0.65f + 8f;
                vis.localEulerAngles = new Vector3(dip, 0f, 0f);
                vis.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(_animTime * freq * 0.5f)) * 0.015f, 0f);
            }
            if (HeadTransform == null) return;
            float pitch = Mathf.Abs(Mathf.Sin(_animTime * freq)) * degrees + 16f;
            HeadTransform.localRotation = _headBaseRot * Quaternion.Euler(pitch, 0f, 0f);
        }

        private void AnimateHeadTiltSleep()
        {
            // DOG-01 / DOG-02: Gentle resting sit/sleep breathing on Blender VisualModel!
            var vis = transform.Find(BlenderAssetIntegrator.VisualContainerName);
            if (vis != null)
            {
                vis.localPosition = new Vector3(0f, -0.06f + Mathf.Sin(_animTime * 1.4f) * 0.01f, 0f);
                vis.localEulerAngles = new Vector3(6f, 0f, 10f);
            }
            if (HeadTransform == null) return;
            HeadTransform.localRotation = Quaternion.Slerp(HeadTransform.localRotation, _headBaseRot * Quaternion.Euler(22f, 0f, 18f), Time.deltaTime * 4f);
        }

        private void AnimateHeadReset()
        {
            if (HeadTransform == null) return;
            HeadTransform.localRotation = Quaternion.Slerp(HeadTransform.localRotation, _headBaseRot, Time.deltaTime * 6f);
        }

        private void AnimateTail(float freq, float angle)
        {
            // DOG-03 / DOG-05: Happy tail-wag sway & bouncy trot on Blender VisualModel!
            var vis = transform.Find(BlenderAssetIntegrator.VisualContainerName);
            if (vis != null && CurrentState == DogState.HappyRun)
            {
                vis.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(_animTime * 11f)) * 0.045f, 0f);
                vis.localEulerAngles = new Vector3(0f, Mathf.Sin(_animTime * freq) * 6f, 0f);
            }
            if (TailTransform == null) return;
            float yaw = Mathf.Sin(_animTime * freq) * angle;
            TailTransform.localRotation = _tailBaseRot * Quaternion.Euler(0f, yaw, 0f);
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private void BuildFallbackDogVisualsIfEmpty()
        {
            if (GetComponentInChildren<Renderer>() != null) return;

            var furMat = GamePalette.MakeToon("Mat_StrayDogFur", GamePalette.Hex("#C79557"), 0.2f, 0.08f, 0.003f);
            var darkMat = GamePalette.MakeToon("Mat_StrayDogNose", GamePalette.HairDark, 0.1f, 0.15f, 0.002f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 0.34f, 0f);
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            body.transform.localScale = new Vector3(0.28f, 0.30f, 0.28f);
            body.GetComponent<Renderer>().sharedMaterial = furMat;
            Destroy(body.GetComponent<Collider>());

            var headPivot = new GameObject("HeadPivot");
            headPivot.transform.SetParent(transform, false);
            headPivot.transform.localPosition = new Vector3(0f, 0.44f, 0.30f);
            HeadTransform = headPivot.transform;
            _headBaseRot = HeadTransform.localRotation;

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(HeadTransform, false);
            head.transform.localScale = new Vector3(0.22f, 0.20f, 0.24f);
            head.GetComponent<Renderer>().sharedMaterial = furMat;
            Destroy(head.GetComponent<Collider>());

            var nose = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            nose.name = "Nose";
            nose.transform.SetParent(HeadTransform, false);
            nose.transform.localPosition = new Vector3(0f, -0.02f, 0.12f);
            nose.transform.localScale = Vector3.one * 0.05f;
            nose.GetComponent<Renderer>().sharedMaterial = darkMat;
            Destroy(nose.GetComponent<Collider>());

            var tailPivot = new GameObject("TailPivot");
            tailPivot.transform.SetParent(transform, false);
            tailPivot.transform.localPosition = new Vector3(0f, 0.40f, -0.28f);
            TailTransform = tailPivot.transform;
            _tailBaseRot = TailTransform.localRotation;

            var tail = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            tail.name = "Tail";
            tail.transform.SetParent(TailTransform, false);
            tail.transform.localPosition = new Vector3(0f, 0.10f, -0.10f);
            tail.transform.localRotation = Quaternion.Euler(-45f, 0f, 0f);
            tail.transform.localScale = new Vector3(0.06f, 0.16f, 0.06f);
            tail.GetComponent<Renderer>().sharedMaterial = furMat;
            Destroy(tail.GetComponent<Collider>());

            if (GetComponent<Collider>() == null)
            {
                var box = gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.35f, 0f);
                box.size = new Vector3(0.45f, 0.65f, 0.80f);
            }
        }
    }
}
