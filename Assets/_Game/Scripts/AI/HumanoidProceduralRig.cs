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
    /// Clean, axis-independent procedural locomotion & pose driver for Blender Z-up Exported
    /// Mixamo-compatible Humanoid armatures.
    ///
    /// Every limb direction is computed in CHARACTER-ROOT space (never hardcoded local Euler axes)
    /// and converted via FromToRotation, and Hips vertical offsets are converted via
    /// parent.InverseTransformVector(Vector3.up * y) so Z-up armatures NEVER shift Hips
    /// forward/backward horizontally when walking or sitting!
    /// </summary>
    public class HumanoidProceduralRig : MonoBehaviour
    {
        public RigPoseState CurrentState = RigPoseState.Idle;
        public bool IsSeated;
        public bool IsDrinking;

        private bool _bonesBound;
        private Transform _hips, _chest, _head;
        private Transform _lUpperArm, _rUpperArm, _lLowerArm, _rLowerArm;
        private Transform _lUpperLeg, _rUpperLeg, _lLowerLeg, _rLowerLeg;

        private Quaternion _chestBase, _headBase;
        private Quaternion _lUABase, _rUABase, _lLABase, _rLABase;
        private Quaternion _lULBase, _rULBase, _lLLBase, _rLLBase;
        private Vector3 _hipsBasePos;

        // Cached bone rest directions in parent-local space (immune to Z-up Blender export!)
        private Vector3 _lUADirRest, _rUADirRest;
        private Vector3 _lLADirRest, _rLADirRest;
        private Vector3 _lULDirRest, _rULDirRest;
        private Vector3 _lLLDirRest, _rLLDirRest;

        private NavMeshAgent _agent;
        private float _phase;
        private float _walkPhase;
        private const float BlendSpeed = 12f;

        private void Start()
        {
            _agent = GetComponent<NavMeshAgent>();
            _phase = Random.Range(0f, 10f);
            _walkPhase = _phase;
            TryBindBones();
        }

        public void TryBindBones()
        {
            var all = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                string n = all[i].name;
                if (n == "Hips") { _hips = all[i]; _hipsBasePos = _hips.localPosition; }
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
            }
            _bonesBound = _hips != null && _lUpperArm != null && _lUpperLeg != null;
        }

        private void LateUpdate()
        {
            if (!_bonesBound)
            {
                TryBindBones();
                if (!_bonesBound) return;
            }

            if (_agent == null)
                _agent = GetComponent<NavMeshAgent>();

            float speed = (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
                ? _agent.velocity.magnitude : 0f;

            if (IsSeated)
                CurrentState = RigPoseState.Sit;
            else if (IsDrinking)
                CurrentState = RigPoseState.Drink;
            else if (CurrentState == RigPoseState.Walk)
                CurrentState = speed < 0.12f ? RigPoseState.Idle : RigPoseState.Walk;
            else
                CurrentState = speed > 0.28f ? RigPoseState.Walk : RigPoseState.Idle;

            float dt = Time.deltaTime;
            float t = Time.time + _phase;
            float breathe = Mathf.Sin(t * 2.0f);
            float blend = 1f - Mathf.Exp(-BlendSpeed * dt);

            if (CurrentState == RigPoseState.Walk)
                _walkPhase += dt * Mathf.Clamp(speed * 3.8f, 3.6f, 6.8f);

            // Root-space axes
            Vector3 up = transform.up;
            Vector3 fwd = transform.forward;
            Vector3 right = transform.right;

            // Default relaxed standing pose (arms hang cleanly straight down at sides!)
            float worldHipsY = 0f;
            Vector3 lUADir = (-up * 0.99f - right * 0.11f + fwd * 0.02f).normalized;
            Vector3 rUADir = (-up * 0.99f + right * 0.11f + fwd * 0.02f).normalized;
            Vector3 lLADir = (-up * 0.98f - right * 0.09f + fwd * 0.14f).normalized;
            Vector3 rLADir = (-up * 0.98f + right * 0.09f + fwd * 0.14f).normalized;
            Vector3 lULDir = (-up).normalized;
            Vector3 rULDir = (-up).normalized;
            Vector3 lLLDir = (-up).normalized;
            Vector3 rLLDir = (-up).normalized;
            Vector3 chestOff = new Vector3(breathe * 0.7f, 0f, 0f);
            Vector3 headOff = new Vector3(0f, Mathf.Sin(t * 0.45f) * 2.0f, 0f);

            switch (CurrentState)
            {
                case RigPoseState.Idle:
                    worldHipsY = breathe * 0.004f;
                    break;

                case RigPoseState.Walk:
                {
                    float s = Mathf.Sin(_walkPhase);       // -1..+1
                    float c = Mathf.Cos(_walkPhase);
                    float opp = -s;

                    // Subtle vertical step lift ONLY (world Y — NEVER horizontal wobble!)
                    worldHipsY = Mathf.Abs(s) * 0.016f;

                    // Smooth human upper-leg stride (±19° forward/back)
                    float lThighFwd = s * 0.32f;
                    float rThighFwd = opp * 0.32f;
                    lULDir = (-up * 0.95f + fwd * lThighFwd).normalized;
                    rULDir = (-up * 0.95f + fwd * rThighFwd).normalized;

                    // Natural trailing knee bend (shin angles backward as leg lifts/swings!)
                    float lKneeBack = Mathf.Max(0f, -s) * 0.48f + Mathf.Max(0f, c) * 0.14f;
                    float rKneeBack = Mathf.Max(0f, -opp) * 0.48f + Mathf.Max(0f, -c) * 0.14f;
                    lLLDir = (-up * 0.92f + fwd * (lThighFwd * 0.55f - lKneeBack)).normalized;
                    rLLDir = (-up * 0.92f + fwd * (rThighFwd * 0.55f - rKneeBack)).normalized;

                    // Gentle contralateral arm swing (no stiff pendulum!)
                    lUADir = (-up * 0.97f - right * 0.10f + fwd * (opp * 0.20f)).normalized;
                    rUADir = (-up * 0.97f + right * 0.10f + fwd * (s * 0.20f)).normalized;
                    lLADir = (-up * 0.90f - right * 0.09f + fwd * (opp * 0.26f + 0.22f)).normalized;
                    rLADir = (-up * 0.90f + right * 0.09f + fwd * (s * 0.26f + 0.22f)).normalized;

                    chestOff = Vector3.zero;
                    headOff = Vector3.zero;
                    break;
                }

                case RigPoseState.Sit:
                {
                    // Drop hips STRAIGHT DOWN in WORLD Y so butt stays dead-center on the seat!
                    worldHipsY = -0.32f;

                    // Thighs straight forward (90°), shins straight down to floor!
                    lULDir = (fwd * 0.98f - up * 0.16f - right * 0.05f).normalized;
                    rULDir = (fwd * 0.98f - up * 0.16f + right * 0.05f).normalized;
                    lLLDir = (-up * 0.99f + fwd * 0.06f).normalized;
                    rLLDir = (-up * 0.99f + fwd * 0.06f).normalized;

                    // Arms resting comfortably onto lap
                    lUADir = (-up * 0.88f - right * 0.10f + fwd * 0.44f).normalized;
                    rUADir = (-up * 0.88f + right * 0.10f + fwd * 0.44f).normalized;
                    lLADir = (fwd * 0.88f - up * 0.44f).normalized;
                    rLADir = (fwd * 0.88f - up * 0.44f).normalized;

                    chestOff = new Vector3(breathe * 0.7f, 0f, 0f);
                    headOff = new Vector3(0f, Mathf.Sin(t * 0.55f) * 3.0f, 0f);

                    if (IsDrinking)
                    {
                        float sip = Mathf.Sin(t * 2.2f) * 0.5f + 0.5f;
                        rUADir = (-up * (0.45f - sip * 0.25f) + right * 0.10f + fwd * 0.84f).normalized;
                        rLADir = (up * (0.55f + sip * 0.30f) - right * 0.20f + fwd * 0.45f).normalized;
                        headOff = new Vector3(sip * -8f, 0f, 0f);
                    }
                    break;
                }

                case RigPoseState.Drink:
                {
                    worldHipsY = breathe * 0.004f;
                    float sip = Mathf.Sin(t * 2.2f) * 0.5f + 0.5f;
                    rUADir = (-up * (0.45f - sip * 0.25f) + right * 0.10f + fwd * 0.84f).normalized;
                    rLADir = (up * (0.55f + sip * 0.30f) - right * 0.20f + fwd * 0.45f).normalized;
                    headOff = new Vector3(sip * -8f, 0f, 0f);
                    break;
                }
            }

            // Convert world vertical offset cleanly into Hips parent local space!
            if (_hips != null && _hips.parent != null)
            {
                Vector3 localOffset = _hips.parent.InverseTransformVector(Vector3.up * worldHipsY);
                _hips.localPosition = Vector3.Lerp(_hips.localPosition, _hipsBasePos + localOffset, blend);
            }

            BlendRot(_chest, _chestBase, chestOff, blend);
            BlendRot(_head, _headBase, headOff, blend);

            // Aim every limb cleanly in world space using its true rest shaft direction!
            AimBoneWorldDir(_lUpperArm, _lUABase, _lUADirRest, lUADir, blend);
            AimBoneWorldDir(_rUpperArm, _rUABase, _rUADirRest, rUADir, blend);
            AimBoneWorldDir(_lLowerArm, _lLABase, _lLADirRest, lLADir, blend);
            AimBoneWorldDir(_rLowerArm, _rLABase, _rLADirRest, rLADir, blend);
            AimBoneWorldDir(_lUpperLeg, _lULBase, _lULDirRest, lULDir, blend);
            AimBoneWorldDir(_rUpperLeg, _rULBase, _rULDirRest, rULDir, blend);
            AimBoneWorldDir(_lLowerLeg, _lLLBase, _lLLDirRest, lLLDir, blend);
            AimBoneWorldDir(_rLowerLeg, _rLLBase, _rLLDirRest, rLLDir, blend);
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
