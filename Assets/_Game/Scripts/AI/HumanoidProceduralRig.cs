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
    /// Drives the real 21-bone Mixamo-compatible Humanoid armature exported from Blender
    /// (Hips, Spine, Chest, Neck, Head, Left/RightUpperArm, LowerArm, UpperLeg, LowerLeg, Foot)
    /// directly in LateUpdate so ZERO characters ever stay stuck in T/A-pose!
    /// </summary>
    public class HumanoidProceduralRig : MonoBehaviour
    {
        public RigPoseState CurrentState = RigPoseState.Idle;
        public bool IsSeated;
        public bool IsDrinking;

        private bool _bonesBound;
        private Transform _hips, _spine, _chest, _head;
        private Transform _lUpperArm, _rUpperArm, _lLowerArm, _rLowerArm;
        private Transform _lUpperLeg, _rUpperLeg, _lLowerLeg, _rLowerLeg;
        private Quaternion _hipsBase, _spineBase, _chestBase, _headBase;
        private Quaternion _lUABase, _rUABase, _lLABase, _rLABase;
        private Quaternion _lULBase, _rULBase, _lLLBase, _rLLBase;
        private Vector3 _hipsBasePos;
        private NavMeshAgent _agent;
        private float _phase;
        private float _walkPhase;
        private float _blendSpeed = 12f;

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
                if (n == "Hips") { _hips = all[i]; _hipsBase = _hips.localRotation; _hipsBasePos = _hips.localPosition; }
                else if (n == "Spine") { _spine = all[i]; _spineBase = _spine.localRotation; }
                else if (n == "Chest") { _chest = all[i]; _chestBase = _chest.localRotation; }
                else if (n == "Head") { _head = all[i]; _headBase = _head.localRotation; }
                else if (n == "LeftUpperArm") { _lUpperArm = all[i]; _lUABase = _lUpperArm.localRotation; }
                else if (n == "RightUpperArm") { _rUpperArm = all[i]; _rUABase = _rUpperArm.localRotation; }
                else if (n == "LeftLowerArm") { _lLowerArm = all[i]; _lLABase = _lLowerArm.localRotation; }
                else if (n == "RightLowerArm") { _rLowerArm = all[i]; _rLABase = _rLowerArm.localRotation; }
                else if (n == "LeftUpperLeg") { _lUpperLeg = all[i]; _lULBase = _lUpperLeg.localRotation; }
                else if (n == "RightUpperLeg") { _rUpperLeg = all[i]; _rULBase = _rUpperLeg.localRotation; }
                else if (n == "LeftLowerLeg") { _lLowerLeg = all[i]; _lLLBase = _lLowerLeg.localRotation; }
                else if (n == "RightLowerLeg") { _rLowerLeg = all[i]; _rLLBase = _rLowerLeg.localRotation; }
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

            // State selection with clean hysteresis to prevent rapid Idle <-> Walk flicker
            if (IsSeated)
            {
                CurrentState = RigPoseState.Sit;
            }
            else if (IsDrinking)
            {
                CurrentState = RigPoseState.Drink;
            }
            else if (CurrentState == RigPoseState.Walk)
            {
                if (speed < 0.12f) CurrentState = RigPoseState.Idle;
            }
            else
            {
                if (speed > 0.28f) CurrentState = RigPoseState.Walk;
                else CurrentState = RigPoseState.Idle;
            }

            float dt = Time.deltaTime;
            float t = Time.time + _phase;
            float breathe = Mathf.Sin(t * 2.1f);
            float blend = 1f - Mathf.Exp(-_blendSpeed * dt);

            if (CurrentState == RigPoseState.Walk)
                _walkPhase += dt * Mathf.Clamp(speed * 4.0f, 3.8f, 7.5f);

            // Reset to clean rest pose first before computing character-relative targets
            Vector3 targetHipsOffset = Vector3.zero;
            Vector3 chestOff = new Vector3(breathe * 0.9f, 0f, 0f);
            Vector3 headOff = new Vector3(0f, Mathf.Sin(t * 0.5f) * 2.5f, 0f);

            // Target world-space arm directions relative to character root (eliminates flipped Blender bone Euler axes!)
            Vector3 downL = (transform.up * -0.99f - transform.right * 0.11f + transform.forward * 0.03f).normalized;
            Vector3 downR = (transform.up * -0.99f + transform.right * 0.11f + transform.forward * 0.03f).normalized;
            Vector3 lArmDir = downL;
            Vector3 rArmDir = downR;
            Vector3 lLegOff = Vector3.zero;
            Vector3 rLegOff = Vector3.zero;
            Vector3 lShinOff = Vector3.zero;
            Vector3 rShinOff = Vector3.zero;
            Vector3 lLAOff = new Vector3(-8f, 0f, 0f);
            Vector3 rLAOff = new Vector3(-8f, 0f, 0f);

            switch (CurrentState)
            {
                case RigPoseState.Idle:
                    targetHipsOffset = new Vector3(0f, breathe * 0.005f, 0f);
                    break;

                case RigPoseState.Walk:
                    float stride = Mathf.Sin(_walkPhase);
                    float opp = -stride;
                    targetHipsOffset = new Vector3(0f, Mathf.Abs(stride) * 0.015f, 0f);
                    // Relaxed human stride (18° instead of stiff 26° scissors) + natural knee bend!
                    lLegOff = new Vector3(stride * 18f, 0f, 0f);
                    rLegOff = new Vector3(opp * 18f, 0f, 0f);
                    lShinOff = new Vector3(Mathf.Max(0f, -stride) * 32f + Mathf.Max(0f, stride) * 6f, 0f, 0f);
                    rShinOff = new Vector3(Mathf.Max(0f, -opp) * 32f + Mathf.Max(0f, opp) * 6f, 0f, 0f);
                    // Gentle natural arm swing (0.20 instead of wide 0.34 pendulum)
                    lArmDir = (transform.up * -0.97f - transform.right * 0.10f + transform.forward * (opp * 0.20f)).normalized;
                    rArmDir = (transform.up * -0.97f + transform.right * 0.10f + transform.forward * (stride * 0.20f)).normalized;
                    lLAOff = new Vector3(-12f, 0f, 0f);
                    rLAOff = new Vector3(-12f, 0f, 0f);
                    // Very subtle torso counter-yaw (1.2° instead of exaggerated twist)
                    chestOff = new Vector3(1.5f, stride * 1.2f, 0f);
                    headOff = Vector3.zero;
                    break;

                case RigPoseState.Sit:
                    targetHipsOffset = new Vector3(0f, -0.34f, 0f);
                    lLegOff = new Vector3(-86f, 0f, -4f);
                    rLegOff = new Vector3(-86f, 0f, 4f);
                    lShinOff = new Vector3(86f, 0f, 0f);
                    rShinOff = new Vector3(86f, 0f, 0f);
                    lArmDir = (transform.up * -0.88f - transform.right * 0.10f + transform.forward * 0.42f).normalized;
                    rArmDir = (transform.up * -0.88f + transform.right * 0.10f + transform.forward * 0.42f).normalized;
                    lLAOff = new Vector3(-42f, 0f, 0f);
                    rLAOff = new Vector3(-42f, 0f, 0f);
                    chestOff = new Vector3(breathe * 1.1f, 0f, 0f);
                    headOff = new Vector3(0f, Mathf.Sin(t * 0.8f) * 8f, 0f);
                    if (IsDrinking)
                    {
                        float sitSip = Mathf.Sin(t * 2.4f) * 0.5f + 0.5f;
                        rArmDir = (transform.up * (-0.45f + sitSip * 0.25f) + transform.right * 0.12f + transform.forward * 0.82f).normalized;
                        rLAOff = new Vector3(-68f - sitSip * 22f, 0f, 0f);
                        headOff = new Vector3(sitSip * -10f, 0f, 0f);
                    }
                    break;

                case RigPoseState.Drink:
                    targetHipsOffset = new Vector3(0f, breathe * 0.006f, 0f);
                    float sip = Mathf.Sin(t * 2.4f) * 0.5f + 0.5f;
                    rArmDir = (transform.up * (-0.45f + sip * 0.25f) + transform.right * 0.12f + transform.forward * 0.82f).normalized;
                    rLAOff = new Vector3(-68f - sip * 22f, 0f, 0f);
                    headOff = new Vector3(sip * -10f, 0f, 0f);
                    break;
            }

            if (_hips != null)
                _hips.localPosition = Vector3.Lerp(_hips.localPosition, _hipsBasePos + targetHipsOffset, blend);

            BlendRot(_chest, _chestBase, chestOff, blend);
            BlendRot(_head, _headBase, headOff, blend);
            BlendArmToWorldDir(_lUpperArm, _lUABase, lArmDir, blend);
            BlendArmToWorldDir(_rUpperArm, _rUABase, rArmDir, blend);
            BlendRot(_lLowerArm, _lLABase, lLAOff, blend);
            BlendRot(_rLowerArm, _rLABase, rLAOff, blend);
            BlendRot(_lUpperLeg, _lULBase, lLegOff, blend);
            BlendRot(_rUpperLeg, _rULBase, rLegOff, blend);
            BlendRot(_lLowerLeg, _lLLBase, lShinOff, blend);
            BlendRot(_rLowerLeg, _rLLBase, rShinOff, blend);
        }

        private static void BlendArmToWorldDir(Transform tr, Quaternion baseRot, Vector3 targetWorldDir, float blend)
        {
            if (tr == null || tr.parent == null) return;
            // Compute arm bone's rest world-space +Y direction (bone shaft points from shoulder to elbow)
            Quaternion restWorld = tr.parent.rotation * baseRot;
            Vector3 restDir = restWorld * Vector3.up;
            Quaternion swingWorld = Quaternion.FromToRotation(restDir, targetWorldDir) * restWorld;
            Quaternion targetLocal = Quaternion.Inverse(tr.parent.rotation) * swingWorld;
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
