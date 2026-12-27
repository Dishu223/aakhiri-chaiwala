using UnityEngine;

namespace ChaiThela.Effects
{
    /// <summary>
    /// Unity 6.5 URP 17 controller implementing the TNTC "Half-Life: Alyx" liquid physics technique:
    /// - Tracks linear & angular velocity of any Patila, Jug, Cutting Glass, or Kulhad.
    /// - Drives a damped-inertia plane normal (_PlaneNormal) and world-space level (_PlanePos) via MaterialPropertyBlock.
    /// - Zero GC allocations, zero material leaks, works cleanly on DX12 + URP 17 with ChaiThela/URP/ChaiAlyxLiquid.
    /// </summary>
    [DisallowMultipleComponent]
    public class ChaiAlyxLiquidController : MonoBehaviour
    {
        [Header("Liquid Level & Vessel Height")]
        [SerializeField] private Renderer targetRenderer;
        [Range(0f, 1f)] public float FillAmount = 0.65f;
        [SerializeField] private float vesselHeightMeters = 0.14f;

        [Header("Slosh Inertia Physics")]
        [SerializeField] private float maxSloshAngleDeg = 22f;
        [SerializeField] private float wobbleSpeed = 7.5f;
        [SerializeField] private float wobbleDamping = 2.8f;
        [SerializeField] private float velocitySensitivity = 0.65f;
        [SerializeField] private float angularSensitivity = 0.18f;

        private static readonly int PlanePosId = Shader.PropertyToID("_PlanePos");
        private static readonly int PlaneNormalId = Shader.PropertyToID("_PlaneNormal");
        private static readonly int InertiaId = Shader.PropertyToID("_Inertia");

        private MaterialPropertyBlock _mpb;
        private Vector3 _lastPos;
        private Quaternion _lastRot;
        private Vector2 _sloshVel;
        private Vector2 _sloshAngle;
        private float _inertiaEnergy;
        private bool _initialized;

        private void Awake()
        {
            if (targetRenderer == null) targetRenderer = GetComponent<Renderer>();
            _mpb = new MaterialPropertyBlock();
            _lastPos = transform.position;
            _lastRot = transform.rotation;
            _initialized = true;
        }

        private void LateUpdate()
        {
            if (targetRenderer == null) return;
            if (!_initialized)
            {
                _mpb = new MaterialPropertyBlock();
                _lastPos = transform.position;
                _lastRot = transform.rotation;
                _initialized = true;
            }

            float dt = Mathf.Clamp(Time.deltaTime, 0f, 0.05f);
            if (dt <= 1e-5f) return;

            // Linear velocity impulse
            Vector3 worldVel = (transform.position - _lastPos) / dt;
            _lastPos = transform.position;

            // Angular velocity impulse
            Quaternion deltaRot = transform.rotation * Quaternion.Inverse(_lastRot);
            _lastRot = transform.rotation;
            deltaRot.ToAngleAxis(out float angleDeg, out Vector3 axis);
            if (angleDeg > 180f) angleDeg -= 360f;
            Vector3 angVel = (float.IsFinite(angleDeg) && Mathf.Abs(angleDeg) > 1e-4f &&
                              float.IsFinite(axis.x) && float.IsFinite(axis.y) && float.IsFinite(axis.z))
                ? axis * (angleDeg / dt) * Mathf.Deg2Rad
                : Vector3.zero;

            // Feed horizontal motion + rotation into damped harmonic slosh pendulum
            Vector2 impulse = new Vector2(
                -worldVel.x * velocitySensitivity + angVel.z * angularSensitivity,
                -worldVel.z * velocitySensitivity - angVel.x * angularSensitivity);

            _sloshVel += impulse * dt * 18f;
            float k = wobbleSpeed * wobbleSpeed;
            _sloshVel += (-k * _sloshAngle - wobbleDamping * _sloshVel) * dt;
            _sloshVel.x = float.IsFinite(_sloshVel.x) ? Mathf.Clamp(_sloshVel.x, -400f, 400f) : 0f;
            _sloshVel.y = float.IsFinite(_sloshVel.y) ? Mathf.Clamp(_sloshVel.y, -400f, 400f) : 0f;
            _sloshAngle += _sloshVel * dt;
            _sloshAngle.x = Mathf.Clamp(_sloshAngle.x, -maxSloshAngleDeg, maxSloshAngleDeg);
            _sloshAngle.y = Mathf.Clamp(_sloshAngle.y, -maxSloshAngleDeg, maxSloshAngleDeg);

            float energyTarget = Mathf.Clamp01(worldVel.magnitude * 0.6f + angVel.magnitude * 0.25f + _sloshAngle.magnitude * 0.04f);
            _inertiaEnergy = Mathf.Lerp(_inertiaEnergy, energyTarget, 1f - Mathf.Exp(-6f * dt));

            // Keep plane horizontal with gravity, offset by damped slosh tilt
            Quaternion sloshTilt = Quaternion.Euler(_sloshAngle.y, 0f, -_sloshAngle.x);
            Vector3 planeNormal = (sloshTilt * Vector3.up).normalized;

            // Compute height-preserving world-space cut plane position inside vessel
            Bounds b = targetRenderer.bounds;
            float minY = b.min.y;
            float maxY = Mathf.Max(b.max.y, minY + Mathf.Max(0.02f, vesselHeightMeters * 0.25f));
            float levelY = Mathf.Lerp(minY + 0.004f, maxY - 0.004f, Mathf.Clamp01(FillAmount));
            Vector3 planePos = new Vector3(b.center.x, levelY, b.center.z);

            targetRenderer.GetPropertyBlock(_mpb);
            _mpb.SetVector(PlanePosId, new Vector4(planePos.x, planePos.y, planePos.z, 1f));
            _mpb.SetVector(PlaneNormalId, new Vector4(planeNormal.x, planeNormal.y, planeNormal.z, 0f));
            _mpb.SetFloat(InertiaId, _inertiaEnergy);
            targetRenderer.SetPropertyBlock(_mpb);
        }
    }
}
