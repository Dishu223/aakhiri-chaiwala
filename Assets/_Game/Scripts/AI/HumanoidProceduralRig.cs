using UnityEngine;
using UnityEngine.AI;

namespace ChaiThela.Gameplay
{
    public enum RigPoseState
    {
        Idle,
        Walk,
        Sit,
        Drink
    }

    /// <summary>
    /// Overhauled natural procedural locomotion & pose driver for Mixamo/Blender Z-up Humanoid armatures:
    /// - Idle: organic breathing, subtle weight-shift sway, calm head drift, relaxed arm poise
    /// - Walk: speed-scaled stride, smooth sin^2 vertical bounce, pelvis/chest counter-twist,
    ///   relaxed bent elbows swinging contralaterally, trailing knee bend, slight forward lean
    /// - Sit: grounded hip drop, natural thigh/shin angles, resting hands on lap, calm look-around
    /// - Drink (standing or seated): natural 3-phase sip cycle (raise -> pause & sip -> lower)
    /// - Carrying cup: right arm stays gently bent forward holding the visible cup while walking to bin/crate
    /// - Automatic NavMeshAgent.baseOffset ground snapping so shoes rest flush on sidewalks/roads.
    /// </summary>
    public class HumanoidProceduralRig : MonoBehaviour
    {
        public RigPoseState CurrentState = RigPoseState.Idle;
        public bool IsSeated;
        public bool IsDrinking;
        public bool IsCarryingCup;

        private bool _bonesBound;
        private Transform _hips, _chest, _head;
        private Transform _lUpperArm, _rUpperArm, _lLowerArm, _rLowerArm;
        private Transform _lUpperLeg, _rUpperLeg, _lLowerLeg, _rLowerLeg;
        private Transform _rHand;

        private Quaternion _hipsBaseRot, _chestBase, _headBase;
        private Quaternion _lUABase, _rUABase, _lLABase, _rLABase;
        private Quaternion _lULBase, _rULBase, _lLLBase, _rLLBase;
        private Vector3 _hipsBasePos;

        // Cached bone rest directions in parent-local space (immune to Blender Z-up export!)
        private Vector3 _lUADirRest, _rUADirRest;
        private Vector3 _lLADirRest, _rLADirRest;
        private Vector3 _lULDirRest, _rULDirRest;
        private Vector3 _lLLDirRest, _rLLDirRest;

        private NavMeshAgent _agent;
        private float _phase;
        private float _walkPhase;
        private float _drinkTimer;
        private bool _wasDrinking;
        private const float BlendSpeed = 10f;

        // Visible held cup attachment (kept under root transform to stay immune to Blender scale=100 bones!)
        private Transform _attachedCup;
        private Transform _cupSocket;

        // Ground-snap calibration (eliminates NavMesh voxel float gap under shoes!)
        private float _groundProbeTimer;
        private float _targetBaseOffset;
        private float _visualFootOffsetY;
        private bool _footOffsetMeasured;
        private readonly RaycastHit[] _groundHits = new RaycastHit[24];

        private void Start()
        {
            _agent = GetComponent<NavMeshAgent>();
            _phase = Random.Range(0f, 10f);
            _walkPhase = _phase;
            TryBindBones();
            MeasureVisualFootOffset();
        }

        /// <summary>Attaches a visible handheld cup to the character's right hand (or lower arm tip fallback).</summary>
        public void AttachDrinkCup(GameObject cupVisual)
        {
            if (cupVisual == null) return;
            if (!_bonesBound) TryBindBones();

            DetachDrinkCup();
            _cupSocket = _rHand != null ? _rHand : _rLowerArm;

            // Keep cup under NPC root (scale = 1,1,1) so Blender/Mixamo scale=100 bones NEVER blow up the cup size!
            cupVisual.transform.SetParent(transform, false);
            cupVisual.transform.localScale = Vector3.one;
            cupVisual.transform.position = ComputeWorldCupPos();
            cupVisual.transform.rotation = transform.rotation;

            _attachedCup = cupVisual.transform;
            IsCarryingCup = true;
        }

        private Vector3 ComputeWorldCupPos()
        {
            if (_cupSocket != null)
            {
                if (_rHand != null)
                    return _cupSocket.position + transform.forward * 0.035f + Vector3.up * -0.025f;
                // _rLowerArm fallback: offset along world forearm toward hand (approx 0.24m)
                return _cupSocket.position + transform.forward * 0.14f + Vector3.up * 0.04f;
            }
            return transform.position + transform.right * 0.20f + Vector3.up * 1.18f + transform.forward * 0.30f;
        }

        /// <summary>Detaches and clears any held cup visual.</summary>
        public GameObject DetachDrinkCup()
        {
            IsCarryingCup = false;
            _cupSocket = null;
            if (_attachedCup == null) return null;
            GameObject go = _attachedCup.gameObject;
            _attachedCup.SetParent(null, true);
            _attachedCup = null;
            return go;
        }

        private void MeasureVisualFootOffset()
        {
            if (_footOffsetMeasured) return;
            if (IsSeated || CurrentState == RigPoseState.Walk) return;

            var renderers = GetComponentsInChildren<Renderer>(false);
            float minY = float.MaxValue;
            bool found = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null || !r.enabled || r is ParticleSystemRenderer) continue;
                if (_attachedCup != null && r.transform.IsChildOf(_attachedCup)) continue;
                if (r.bounds.min.y < minY)
                {
                    minY = r.bounds.min.y;
                    found = true;
                }
            }
            if (found)
            {
                _visualFootOffsetY = Mathf.Clamp(minY - transform.position.y, -0.15f, 0.25f);
                _footOffsetMeasured = true;
            }
        }

        private void UpdateGroundSnap(float dt)
        {
            if (_agent == null || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
                return;

            if (IsSeated)
            {
                _agent.baseOffset = Mathf.Lerp(_agent.baseOffset, 0f, 1f - Mathf.Exp(-10f * dt));
                return;
            }

            if (!_footOffsetMeasured)
                MeasureVisualFootOffset();

            _groundProbeTimer -= dt;
            if (_groundProbeTimer <= 0f)
            {
                _groundProbeTimer = 0.14f;
                Vector3 rayOrigin = transform.position + Vector3.up * 0.95f;
                int count = Physics.RaycastNonAlloc(rayOrigin, Vector3.down, _groundHits, 1.9f, ~0, QueryTriggerInteraction.Ignore);

                float navSurfaceY = transform.position.y - _agent.baseOffset;
                float bestGroundY = float.MinValue;
                bool foundGround = false;

                for (int i = 0; i < count; i++)
                {
                    var col = _groundHits[i].collider;
                    if (col == null) continue;
                    if (col.transform.IsChildOf(transform)) continue;
                    if (col.GetComponentInParent<NavMeshAgent>() != null) continue;
                    if (col.GetComponentInParent<CharacterController>() != null) continue;
                    if (col.GetComponentInParent<ThelaController>() != null) continue;
                    if (col.GetComponentInParent<GrabbableItem>() != null) continue;
                    if (col.GetComponentInParent<SnapAnchor>() != null) continue;
                    if (_groundHits[i].normal.y < 0.65f) continue;

                    float hy = _groundHits[i].point.y;
                    if (Mathf.Abs(hy - navSurfaceY) > 0.45f) continue;

                    if (!foundGround || hy > bestGroundY)
                    {
                        bestGroundY = hy;
                        foundGround = true;
                    }
                }

                if (foundGround)
                    _targetBaseOffset = Mathf.Clamp((bestGroundY - navSurfaceY) - _visualFootOffsetY, -0.32f, 0.16f);
            }

            _agent.baseOffset = Mathf.Lerp(_agent.baseOffset, _targetBaseOffset, 1f - Mathf.Exp(-14f * dt));
        }

        public void TryBindBones()
        {
            var all = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                string n = all[i].name;
                if (n == "Hips") { _hips = all[i]; _hipsBasePos = _hips.localPosition; _hipsBaseRot = _hips.localRotation; }
                else if (n == "Chest") { _chest = all[i]; _chestBase = _chest.localRotation; }
                else if (n == "Head") { _head = all[i]; _headBase = _head.localRotation; }
                else if (n == "LeftUpperArm") { _lUpperArm = all[i]; _lUABase = _lUpperArm.localRotation; _lUADirRest = _lUABase * Vector3.up; }
                else if (n == "RightUpperArm") { _rUpperArm = all[i]; _rUABase = _rUpperArm.localRotation; _rUADirRest = _rUABase * Vector3.up; }
                else if (n == "LeftLowerArm") { _lLowerArm = all[i]; _lLABase = _lLowerArm.localRotation; _lLADirRest = _lLABase * Vector3.up; }
                else if (n == "RightLowerArm") { _rLowerArm = all[i]; _rLABase = _rLowerArm.localRotation; _rLADirRest = _rLABase * Vector3.up; }
                else if (n == "LeftUpperLeg") { _lUpperLeg = all[i]; _lULBase = _lUpperLeg.localRotation; _lULDirRest = _lULBase * Vector3.up; }
                else if (n == "RightUpperLeg") { _rUpperLeg = all[i]; _rULBase = _rUpperLeg.localRotation; _rULDirRest = _rULBase * Vector3.up; }
                else if (n == "LeftLowerLeg") { _lLowerLeg = all[i]; _lLLBase = _lLowerLeg.localRotation; _lLLDirRest = _lLLBase * Vector3.up; }
                else if (n == "RightLowerLeg") { _rLowerLeg = all[i]; _rLLBase = _rLowerLeg.localRotation; _rLLDirRest = _rLLBase * Vector3.up; }
                else if (n == "RightHand" || n.EndsWith("RightHand") || n == "Hand_R" || n == "mixamorig:RightHand")
                {
                    _rHand = all[i];
                }
            }
            _bonesBound = _hips != null && _lUpperArm != null && _lUpperLeg != null;
        }

        /// <summary>
        /// Smooth 3-phase human sip envelope (0 = relaxed holding cup at chest, 1 = cup at mouth sipping).
        /// Repeats naturally every 2.75 seconds instead of robotic continuous sine waving.
        /// </summary>
        private static float EvaluateSipCycle(float drinkTime)
        {
            float cycle = Mathf.Repeat(drinkTime, 2.75f);
            if (cycle < 0.65f)
            {
                // Smooth raise to mouth
                float u = cycle / 0.65f;
                return u * u * (3f - 2f * u);
            }
            if (cycle < 1.30f)
            {
                // Hold at mouth to sip
                return 1f;
            }
            if (cycle < 1.95f)
            {
                // Smooth lower to chest rest
                float u = 1f - (cycle - 1.30f) / 0.65f;
                return u * u * (3f - 2f * u);
            }
            // Relaxed pause between sips
            return 0f;
        }

        private void LateUpdate()
        {
            if (_agent == null)
                _agent = GetComponent<NavMeshAgent>();

            float dt = Mathf.Clamp(Time.deltaTime, 0f, 0.05f);
            UpdateGroundSnap(dt);

            if (!_bonesBound)
            {
                TryBindBones();
                if (!_bonesBound) return;
            }

            float speed = (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
                ? _agent.velocity.magnitude : 0f;

            if (IsSeated)
                CurrentState = RigPoseState.Sit;
            else if (IsDrinking)
                CurrentState = RigPoseState.Drink;
            else if (CurrentState == RigPoseState.Walk)
                CurrentState = speed < 0.12f ? RigPoseState.Idle : RigPoseState.Walk;
            else
                CurrentState = speed > 0.25f ? RigPoseState.Walk : RigPoseState.Idle;

            if (IsDrinking && !_wasDrinking) _drinkTimer = 0f;
            if (IsDrinking) _drinkTimer += dt;
            _wasDrinking = IsDrinking;

            float t = Time.time + _phase;
            float breathe = Mathf.Sin(t * 1.9f);
            float weightShift = Mathf.Sin(t * 0.55f);
            float blend = 1f - Mathf.Exp(-BlendSpeed * dt);

            if (CurrentState == RigPoseState.Walk)
                _walkPhase += dt * Mathf.Clamp(speed * 3.9f, 3.8f, 6.6f);

            // Root-space axes
            Vector3 up = transform.up;
            Vector3 fwd = transform.forward;
            Vector3 right = transform.right;

            // Default natural relaxed standing pose
            Vector3 worldHipsOffset = Vector3.zero;
            Vector3 hipsEulerOff = Vector3.zero;
            Vector3 lUADir = (-up * 0.98f - right * 0.12f + fwd * 0.03f).normalized;
            Vector3 rUADir = (-up * 0.98f + right * 0.12f + fwd * 0.03f).normalized;
            Vector3 lLADir = (-up * 0.94f - right * 0.08f + fwd * 0.22f).normalized;
            Vector3 rLADir = (-up * 0.94f + right * 0.08f + fwd * 0.22f).normalized;
            Vector3 lULDir = (-up * 0.99f - right * 0.03f).normalized;
            Vector3 rULDir = (-up * 0.99f + right * 0.03f).normalized;
            Vector3 lLLDir = (-up).normalized;
            Vector3 rLLDir = (-up).normalized;
            Vector3 chestOff = new Vector3(breathe * 1.2f, 0f, 0f);
            Vector3 headOff = new Vector3(Mathf.Sin(t * 0.9f) * 1.4f, Mathf.Sin(t * 0.42f) * 4.5f, Mathf.Sin(t * 0.35f) * 1.2f);

            switch (CurrentState)
            {
                case RigPoseState.Idle:
                {
                    // Subtle alive breathing + gentle lateral weight shift
                    worldHipsOffset = up * (breathe * 0.005f) + right * (weightShift * 0.012f);
                    hipsEulerOff = new Vector3(0f, weightShift * 1.8f, weightShift * 1.1f);
                    chestOff = new Vector3(breathe * 1.4f, -weightShift * 1.5f, -weightShift * 0.9f);
                    // Relaxed slight elbow bend & breathing shoulder lift
                    lUADir = (-up * 0.98f - right * (0.12f + breathe * 0.01f) + fwd * 0.04f).normalized;
                    rUADir = (-up * 0.98f + right * (0.12f + breathe * 0.01f) + fwd * 0.04f).normalized;
                    lLADir = (-up * 0.93f - right * 0.08f + fwd * (0.24f + breathe * 0.015f)).normalized;
                    rLADir = (-up * 0.93f + right * 0.08f + fwd * (0.24f + breathe * 0.015f)).normalized;
                    break;
                }

                case RigPoseState.Walk:
                {
                    float s = Mathf.Sin(_walkPhase);      // -1..+1
                    float c = Mathf.Cos(_walkPhase);
                    float opp = -s;
                    float speedNorm = Mathf.Clamp01(speed / 1.8f);

                    // Smooth sin^2 vertical double-bounce (never sharp triangle snap!)
                    float bounce = (s * s) * 0.024f * (0.65f + 0.35f * speedNorm);
                    float lateralSway = c * 0.010f * speedNorm;
                    worldHipsOffset = up * bounce + right * lateralSway;

                    // Natural pelvis yaw + subtle hip drop, counter-rotated by chest!
                    hipsEulerOff = new Vector3(1.5f * speedNorm, s * 4.5f, c * 2.2f);
                    chestOff = new Vector3(3.8f * speedNorm + breathe * 0.6f, -s * 5.2f, -c * 1.6f);
                    headOff = new Vector3(-2.0f * speedNorm, s * 1.8f, 0f);

                    // Fluid human stride (thigh swing scaled by speed)
                    float strideAmp = Mathf.Lerp(0.24f, 0.38f, speedNorm);
                    float lThighFwd = s * strideAmp;
                    float rThighFwd = opp * strideAmp;
                    lULDir = (-up * 0.94f + fwd * lThighFwd - right * 0.025f).normalized;
                    rULDir = (-up * 0.94f + fwd * rThighFwd + right * 0.025f).normalized;

                    // Trailing knee bend: bends naturally as the foot lifts off behind & swings through!
                    float lKneeBack = Mathf.Max(0f, -s) * 0.48f + Mathf.Max(0f, c) * 0.22f;
                    float rKneeBack = Mathf.Max(0f, -opp) * 0.48f + Mathf.Max(0f, -c) * 0.22f;
                    lLLDir = (-up * 0.92f + fwd * (lThighFwd * 0.58f - lKneeBack)).normalized;
                    rLLDir = (-up * 0.92f + fwd * (rThighFwd * 0.58f - rKneeBack)).normalized;

                    // Contralateral relaxed arm swing with natural bent elbow
                    lUADir = (-up * 0.95f - right * 0.11f + fwd * (opp * 0.26f)).normalized;
                    lLADir = (-up * 0.84f - right * 0.08f + fwd * (opp * 0.30f + 0.34f)).normalized;

                    if (IsCarryingCup)
                    {
                        // Keep right arm steady in front holding the empty cup while walking to crate/bin!
                        rUADir = (-up * 0.72f + right * 0.14f + fwd * 0.62f).normalized;
                        rLADir = (fwd * 0.86f - right * 0.18f + up * (0.28f + s * 0.04f)).normalized;
                    }
                    else
                    {
                        rUADir = (-up * 0.95f + right * 0.11f + fwd * (s * 0.26f)).normalized;
                        rLADir = (-up * 0.84f + right * 0.08f + fwd * (s * 0.30f + 0.34f)).normalized;
                    }
                    break;
                }

                case RigPoseState.Sit:
                {
                    // Grounded hip drop centered cleanly on seat
                    worldHipsOffset = up * (-0.31f + breathe * 0.003f);
                    hipsEulerOff = new Vector3(-4f, 0f, 0f);

                    // Natural relaxed thighs forward, shins slightly tucked under seat
                    lULDir = (fwd * 0.97f - up * 0.17f - right * 0.07f).normalized;
                    rULDir = (fwd * 0.97f - up * 0.17f + right * 0.07f).normalized;
                    lLLDir = (-up * 0.98f - fwd * 0.08f).normalized;
                    rLLDir = (-up * 0.98f - fwd * 0.08f).normalized;

                    // Relaxed resting arms on thighs/lap
                    lUADir = (-up * 0.84f - right * 0.12f + fwd * 0.48f).normalized;
                    lLADir = (fwd * 0.84f - up * 0.42f + right * 0.10f).normalized;
                    rUADir = (-up * 0.84f + right * 0.12f + fwd * 0.48f).normalized;
                    rLADir = (fwd * 0.84f - up * 0.42f - right * 0.10f).normalized;

                    chestOff = new Vector3(breathe * 1.1f - 3f, Mathf.Sin(t * 0.4f) * 2.5f, 0f);
                    headOff = new Vector3(1.5f, Mathf.Sin(t * 0.52f) * 5.0f, 0f);

                    if (IsDrinking)
                    {
                        ApplyNaturalSipPose(EvaluateSipCycle(_drinkTimer), up, fwd, right, ref rUADir, ref rLADir, ref chestOff, ref headOff);
                    }
                    break;
                }

                case RigPoseState.Drink:
                {
                    worldHipsOffset = up * (breathe * 0.004f) + right * (weightShift * 0.008f);
                    lUADir = (-up * 0.96f - right * 0.12f + fwd * 0.08f).normalized;
                    lLADir = (-up * 0.90f - right * 0.08f + fwd * 0.28f).normalized;
                    ApplyNaturalSipPose(EvaluateSipCycle(_drinkTimer), up, fwd, right, ref rUADir, ref rLADir, ref chestOff, ref headOff);
                    break;
                }
            }

            if (_hips != null && _hips.parent != null)
            {
                Vector3 localOffset = _hips.parent.InverseTransformVector(worldHipsOffset);
                _hips.localPosition = Vector3.Lerp(_hips.localPosition, _hipsBasePos + localOffset, blend);
                _hips.localRotation = Quaternion.Slerp(_hips.localRotation, _hipsBaseRot * Quaternion.Euler(hipsEulerOff), blend);
            }

            BlendRot(_chest, _chestBase, chestOff, blend);
            BlendRot(_head, _headBase, headOff, blend);

            AimBoneWorldDir(_lUpperArm, _lUABase, _lUADirRest, lUADir, blend);
            AimBoneWorldDir(_rUpperArm, _rUABase, _rUADirRest, rUADir, blend);
            AimBoneWorldDir(_lLowerArm, _lLABase, _lLADirRest, lLADir, blend);
            AimBoneWorldDir(_rLowerArm, _rLABase, _rLADirRest, rLADir, blend);
            AimBoneWorldDir(_lUpperLeg, _lULBase, _lULDirRest, lULDir, blend);
            AimBoneWorldDir(_rUpperLeg, _rULBase, _rULDirRest, rULDir, blend);
            AimBoneWorldDir(_lLowerLeg, _lLLBase, _lLLDirRest, lLLDir, blend);
            AimBoneWorldDir(_rLowerLeg, _rLLBase, _rLLDirRest, rLLDir, blend);

            // Track world-space hand position & upright rotation AFTER arm bones finish rotating (100% immune to bone scale!)
            if (_attachedCup != null)
            {
                float sipTilt = IsDrinking ? EvaluateSipCycle(_drinkTimer) * 28f : 0f;
                _attachedCup.localScale = Vector3.one;
                _attachedCup.position = Vector3.Lerp(_attachedCup.position, ComputeWorldCupPos(), Mathf.Clamp01(blend * 1.8f + 0.35f));
                Quaternion cupWorldTarget = transform.rotation * Quaternion.Euler(-sipTilt, 0f, 0f);
                _attachedCup.rotation = Quaternion.Slerp(_attachedCup.rotation, cupWorldTarget, blend);
            }
        }

        private static void ApplyNaturalSipPose(
            float sip, Vector3 up, Vector3 fwd, Vector3 right,
            ref Vector3 rUADir, ref Vector3 rLADir, ref Vector3 chestOff, ref Vector3 headOff)
        {
            // sip=0: relaxed cup hold at chest/belly level; sip=1: brought cleanly to mouth
            rUADir = Vector3.Lerp(
                (-up * 0.72f + right * 0.14f + fwd * 0.62f).normalized,
                (-up * 0.25f + right * 0.16f + fwd * 0.90f).normalized,
                sip).normalized;

            rLADir = Vector3.Lerp(
                (fwd * 0.84f - right * 0.22f + up * 0.28f).normalized,
                (up * 0.82f - right * 0.28f + fwd * 0.34f).normalized,
                sip).normalized;

            chestOff = new Vector3(Mathf.Lerp(0f, 3.5f, sip), 0f, 0f);
            headOff = new Vector3(Mathf.Lerp(4f, -12f, sip), 0f, 0f);
        }

        private static void AimBoneWorldDir(Transform tr, Quaternion baseRot, Vector3 restDirInParent, Vector3 targetWorldDir, float blend)
        {
            if (tr == null || tr.parent == null) return;
            Quaternion restWorld = tr.parent.rotation * baseRot;
            Vector3 restWorldDir = tr.parent.TransformDirection(restDirInParent).normalized;
            Quaternion targetWorld = Quaternion.FromToRotation(restWorldDir, targetWorldDir) * restWorld;
            Quaternion targetLocal = Quaternion.Inverse(tr.parent.rotation) * targetWorld;
            tr.localRotation = Quaternion.Slerp(tr.localRotation, targetLocal, blend);
        }

        private static void BlendRot(Transform tr, Quaternion baseRot, Vector3 localEulerOffset, float blend)
        {
            if (tr == null) return;
            Quaternion target = baseRot * Quaternion.Euler(localEulerOffset);
            tr.localRotation = Quaternion.Slerp(tr.localRotation, target, blend);
        }
    }
}
