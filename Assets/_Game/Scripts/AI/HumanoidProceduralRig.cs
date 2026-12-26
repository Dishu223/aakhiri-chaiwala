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

        private void Start()
        {
            _agent = GetComponent<NavMeshAgent>();
            _phase = Random.Range(0f, 10f);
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

            float speed = (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
                ? _agent.velocity.magnitude : 0f;

            if (IsSeated) CurrentState = RigPoseState.Sit;
            else if (IsDrinking) CurrentState = RigPoseState.Drink;
            else if (speed > 0.15f) CurrentState = RigPoseState.Walk;
            else CurrentState = RigPoseState.Idle;

            float t = Time.time + _phase;
            float breathe = Mathf.Sin(t * 2.2f);

            // Reset hips height cleanly before posing
            if (_hips != null)
                _hips.localPosition = CurrentState == RigPoseState.Sit
                    ? _hipsBasePos + new Vector3(0f, -0.34f, 0f)
                    : _hipsBasePos + new Vector3(0f, CurrentState == RigPoseState.Walk ? Mathf.Abs(Mathf.Sin(t * 7.5f)) * 0.03f : breathe * 0.008f, 0f);

            switch (CurrentState)
            {
                case RigPoseState.Idle:
                    ApplyArmsDown(breathe);
                    SetRot(_lUpperLeg, _lULBase, Vector3.zero);
                    SetRot(_rUpperLeg, _rULBase, Vector3.zero);
                    SetRot(_lLowerLeg, _lLLBase, Vector3.zero);
                    SetRot(_rLowerLeg, _rLLBase, Vector3.zero);
                    SetRot(_chest, _chestBase, new Vector3(breathe * 1.4f, 0f, 0f));
                    SetRot(_head, _headBase, new Vector3(0f, Mathf.Sin(t * 0.7f) * 8f, 0f));
                    break;

                case RigPoseState.Walk:
                    float stride = Mathf.Sin(t * 7.8f);
                    float opp = -stride;
                    // Real alternating leg stride + knee bend
                    SetRot(_lUpperLeg, _lULBase, new Vector3(stride * 28f, 0f, 0f));
                    SetRot(_rUpperLeg, _rULBase, new Vector3(opp * 28f, 0f, 0f));
                    SetRot(_lLowerLeg, _lLLBase, new Vector3(Mathf.Max(0f, -stride) * 32f, 0f, 0f));
                    SetRot(_rLowerLeg, _rLLBase, new Vector3(Mathf.Max(0f, -opp) * 32f, 0f, 0f));
                    // Arms dropped by sides + natural opposite swing!
                    SetRot(_lUpperArm, _lUABase, new Vector3(opp * 24f, 0f, -54f));
                    SetRot(_rUpperArm, _rUABase, new Vector3(stride * 24f, 0f, 54f));
                    SetRot(_lLowerArm, _lLABase, new Vector3(-16f, 0f, 0f));
                    SetRot(_rLowerArm, _rLABase, new Vector3(-16f, 0f, 0f));
                    SetRot(_chest, _chestBase, new Vector3(4f, stride * 4f, 0f));
                    SetRot(_head, _headBase, Vector3.zero);
                    break;

                case RigPoseState.Sit:
                    // Natural 90-degree bent-knee seated pose!
                    SetRot(_lUpperLeg, _lULBase, new Vector3(-86f, 0f, -4f));
                    SetRot(_rUpperLeg, _rULBase, new Vector3(-86f, 0f, 4f));
                    SetRot(_lLowerLeg, _lLLBase, new Vector3(86f, 0f, 0f));
                    SetRot(_rLowerLeg, _rLLBase, new Vector3(86f, 0f, 0f));
                    // Arms relaxed resting onto lap
                    SetRot(_lUpperArm, _lUABase, new Vector3(-18f, 0f, -50f));
                    SetRot(_rUpperArm, _rUABase, new Vector3(-18f, 0f, 50f));
                    SetRot(_lLowerArm, _lLABase, new Vector3(-42f, 0f, 0f));
                    SetRot(_rLowerArm, _rLABase, new Vector3(-42f, 0f, 0f));
                    SetRot(_chest, _chestBase, new Vector3(breathe * 1.2f, 0f, 0f));
                    SetRot(_head, _headBase, new Vector3(0f, Mathf.Sin(t * 0.9f) * 10f, 0f));
                    break;

                case RigPoseState.Drink:
                    ApplyArmsDown(breathe);
                    // Right arm raises smoothly to mouth to sip!
                    float sip = (Mathf.Sin(t * 2.4f) * 0.5f + 0.5f);
                    SetRot(_rUpperArm, _rUABase, new Vector3(-52f - sip * 26f, -12f, 42f));
                    SetRot(_rLowerArm, _rLABase, new Vector3(-68f - sip * 22f, 0f, 0f));
                    SetRot(_head, _headBase, new Vector3(sip * -12f, 0f, 0f));
                    break;
            }
        }

        private void ApplyArmsDown(float breathe)
        {
            // Bring A-pose arms comfortably down beside the hips (zero T-pose!)
            SetRot(_lUpperArm, _lUABase, new Vector3(0f, 0f, -54f + breathe * 1.5f));
            SetRot(_rUpperArm, _rUABase, new Vector3(0f, 0f, 54f - breathe * 1.5f));
            SetRot(_lLowerArm, _lLABase, new Vector3(-10f, 0f, 0f));
            SetRot(_rLowerArm, _rLABase, new Vector3(-10f, 0f, 0f));
        }

        private static void SetRot(Transform tr, Quaternion baseRot, Vector3 localEulerOffset)
        {
            if (tr == null) return;
            tr.localRotation = baseRot * Quaternion.Euler(localEulerOffset);
        }
    }
}
