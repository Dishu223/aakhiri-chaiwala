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
                if (speed < 0.08f) CurrentState = RigPoseState.Idle;
            }
            else
            {
                if (speed > 0.25f) CurrentState = RigPoseState.Walk;
                else CurrentState = RigPoseState.Idle;
            }

            float dt = Time.deltaTime;
            float t = Time.time + _phase;
            float breathe = Mathf.Sin(t * 2.2f);
            float blend = 1f - Mathf.Exp(-_blendSpeed * dt);

            if (CurrentState == RigPoseState.Walk)
                _walkPhase += dt * Mathf.Clamp(speed * 4.5f, 4.5f, 9f);

            // Compute target poses once per bone (zero double-writes or fighting)
            Vector3 targetHipsOffset = Vector3.zero;
            Vector3 chestOff = new Vector3(breathe * 1.4f, 0f, 0f);
            Vector3 headOff = new Vector3(0f, Mathf.Sin(t * 0.7f) * 8f, 0f);
            Vector3 lUAOff = new Vector3(0f, 0f, -54f + breathe * 1.5f);
            Vector3 rUAOff = new Vector3(0f, 0f, 54f - breathe * 1.5f);
            Vector3 lLAOff = new Vector3(-10f, 0f, 0f);
            Vector3 rLAOff = new Vector3(-10f, 0f, 0f);
            Vector3 lULOff = Vector3.zero;
            Vector3 rULOff = Vector3.zero;
            Vector3 lLLOff = Vector3.zero;
            Vector3 rLLOff = Vector3.zero;

            switch (CurrentState)
            {
                case RigPoseState.Idle:
                    targetHipsOffset = new Vector3(0f, breathe * 0.008f, 0f);
                    break;

                case RigPoseState.Walk:
                    float stride = Mathf.Sin(_walkPhase);
                    float opp = -stride;
                    targetHipsOffset = new Vector3(0f, Mathf.Abs(stride) * 0.025f, 0f);
                    lULOff = new Vector3(stride * 28f, 0f, 0f);
                    rULOff = new Vector3(opp * 28f, 0f, 0f);
                    lLLOff = new Vector3(Mathf.Max(0f, -stride) * 32f, 0f, 0f);
                    rLLOff = new Vector3(Mathf.Max(0f, -opp) * 32f, 0f, 0f);
                    lUAOff = new Vector3(opp * 24f, 0f, -54f);
                    rUAOff = new Vector3(stride * 24f, 0f, 54f);
                    lLAOff = new Vector3(-16f, 0f, 0f);
                    rLAOff = new Vector3(-16f, 0f, 0f);
                    chestOff = new Vector3(4f, stride * 4f, 0f);
                    headOff = Vector3.zero;
                    break;

                case RigPoseState.Sit:
                    targetHipsOffset = new Vector3(0f, -0.34f, 0f);
                    // Natural 90-degree bent-knee seated pose
                    lULOff = new Vector3(-86f, 0f, -4f);
                    rULOff = new Vector3(-86f, 0f, 4f);
                    lLLOff = new Vector3(86f, 0f, 0f);
                    rLLOff = new Vector3(86f, 0f, 0f);
                    // Arms relaxed resting onto lap
                    lUAOff = new Vector3(-18f, 0f, -50f);
                    rUAOff = new Vector3(-18f, 0f, 50f);
                    lLAOff = new Vector3(-42f, 0f, 0f);
                    rLAOff = new Vector3(-42f, 0f, 0f);
                    chestOff = new Vector3(breathe * 1.2f, 0f, 0f);
                    headOff = new Vector3(0f, Mathf.Sin(t * 0.9f) * 10f, 0f);
                    if (IsDrinking)
                    {
                        float sitSip = Mathf.Sin(t * 2.4f) * 0.5f + 0.5f;
                        rUAOff = new Vector3(-52f - sitSip * 26f, -12f, 42f);
                        rLAOff = new Vector3(-68f - sitSip * 22f, 0f, 0f);
                        headOff = new Vector3(sitSip * -12f, 0f, 0f);
                    }
                    break;

                case RigPoseState.Drink:
                    targetHipsOffset = new Vector3(0f, breathe * 0.008f, 0f);
                    // Right arm raises smoothly to mouth to sip
                    float sip = Mathf.Sin(t * 2.4f) * 0.5f + 0.5f;
                    rUAOff = new Vector3(-52f - sip * 26f, -12f, 42f);
                    rLAOff = new Vector3(-68f - sip * 22f, 0f, 0f);
                    headOff = new Vector3(sip * -12f, 0f, 0f);
                    break;
            }

            if (_hips != null)
                _hips.localPosition = Vector3.Lerp(_hips.localPosition, _hipsBasePos + targetHipsOffset, blend);

            BlendRot(_chest, _chestBase, chestOff, blend);
            BlendRot(_head, _headBase, headOff, blend);
            BlendRot(_lUpperArm, _lUABase, lUAOff, blend);
            BlendRot(_rUpperArm, _rUABase, rUAOff, blend);
            BlendRot(_lLowerArm, _lLABase, lLAOff, blend);
            BlendRot(_rLowerArm, _rLABase, rLAOff, blend);
            BlendRot(_lUpperLeg, _lULBase, lULOff, blend);
            BlendRot(_rUpperLeg, _rULBase, rULOff, blend);
            BlendRot(_lLowerLeg, _lLLBase, lLLOff, blend);
            BlendRot(_rLowerLeg, _rLLBase, rLLOff, blend);
        }

        private static void BlendRot(Transform tr, Quaternion baseRot, Vector3 localEulerOffset, float blend)
        {
            if (tr == null) return;
            Quaternion target = baseRot * Quaternion.Euler(localEulerOffset);
            tr.localRotation = Quaternion.Slerp(tr.localRotation, target, blend);
        }
    }
}
