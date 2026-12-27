using UnityEngine;
using UnityEngine.InputSystem;

namespace ChaiThela.Effects
{
    /// <summary>
    /// Standalone Play-Mode test harness for the AlyxLiquidTest sample scene.
    /// Provides on-screen controls (Fill, Tilt, Shake, Auto-Sway) to inspect the
    /// Half-Life: Alyx plane-sliced liquid shader and physics slosh in isolation.
    /// </summary>
    public class AlyxLiquidTestRig : MonoBehaviour
    {
        [Header("Scene References")]
        public Transform[] vesselPivots;
        public ChaiAlyxLiquidController[] liquids;

        [Header("Default Controls")]
        [Range(0f, 1f)] public float fillAmount = 0.65f;
        [Range(-35f, 35f)] public float manualTiltDeg = 0f;
        public bool autoSway = true;

        private float _swayTime;
        private float _shakeTimer;
        private Vector3[] _baseLocalPositions;
        private Quaternion[] _baseLocalRotations;
        private bool _cached;

        private void Awake()
        {
            CacheRestPose();
        }

        private void CacheRestPose()
        {
            if (_cached || vesselPivots == null) return;
            _baseLocalPositions = new Vector3[vesselPivots.Length];
            _baseLocalRotations = new Quaternion[vesselPivots.Length];
            for (int i = 0; i < vesselPivots.Length; i++)
            {
                if (vesselPivots[i] == null) continue;
                _baseLocalPositions[i] = vesselPivots[i].localPosition;
                _baseLocalRotations[i] = vesselPivots[i].localRotation;
            }
            _cached = true;
        }

        private void Update()
        {
            if (!_cached) CacheRestPose();

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.spaceKey.wasPressedThisFrame)
                    TriggerShake();
                if (kb.rKey.wasPressedThisFrame)
                {
                    manualTiltDeg = 0f;
                    fillAmount = 0.65f;
                }
                if (kb.tKey.wasPressedThisFrame)
                    autoSway = !autoSway;
            }

            float dt = Mathf.Clamp(Time.deltaTime, 0f, 0.05f);
            if (autoSway) _swayTime += dt;
            if (_shakeTimer > 0f) _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);

            float shakeOffset = 0f;
            float shakeTilt = 0f;
            if (_shakeTimer > 0f)
            {
                float decay = _shakeTimer / 0.65f;
                shakeOffset = Mathf.Sin(Time.time * 34f) * 0.06f * decay;
                shakeTilt = Mathf.Sin(Time.time * 28f) * 14f * decay;
            }

            if (vesselPivots != null)
            {
                for (int i = 0; i < vesselPivots.Length; i++)
                {
                    Transform pivot = vesselPivots[i];
                    if (pivot == null) continue;

                    float phaseOffset = i * 0.65f;
                    float zTilt = manualTiltDeg + (autoSway ? Mathf.Sin(_swayTime * 1.45f + phaseOffset) * 18f : 0f) + shakeTilt;
                    float xSlide = (autoSway ? Mathf.Sin(_swayTime * 0.9f + phaseOffset) * 0.06f : 0f) + shakeOffset;

                    pivot.localPosition = _baseLocalPositions[i] + new Vector3(xSlide, 0f, 0f);
                    pivot.localRotation = _baseLocalRotations[i] * Quaternion.Euler(0f, 0f, zTilt);
                }
            }

            if (liquids != null)
            {
                for (int i = 0; i < liquids.Length; i++)
                {
                    if (liquids[i] != null)
                        liquids[i].FillAmount = fillAmount;
                }
            }
        }

        public void TriggerShake()
        {
            _shakeTimer = 0.65f;
        }

        private void OnGUI()
        {
            const float pad = 16f;
            const float width = 290f;
            GUILayout.BeginArea(new Rect(pad, pad, width, 240f), "Alyx Liquid Test Controls", GUI.skin.window);
            GUILayout.Space(8f);

            GUILayout.Label($"Fill Level: {Mathf.RoundToInt(fillAmount * 100f)}%");
            fillAmount = GUILayout.HorizontalSlider(fillAmount, 0.05f, 0.95f);

            GUILayout.Space(6f);
            GUILayout.Label($"Manual Tilt: {manualTiltDeg:0.0} deg");
            manualTiltDeg = GUILayout.HorizontalSlider(manualTiltDeg, -35f, 35f);

            GUILayout.Space(8f);
            autoSway = GUILayout.Toggle(autoSway, " Auto-Sway Vessels (T)");

            GUILayout.Space(8f);
            if (GUILayout.Button("Shake Liquids (Space)", GUILayout.Height(30f)))
                TriggerShake();

            if (GUILayout.Button("Reset Tilt & Fill (R)", GUILayout.Height(24f)))
            {
                manualTiltDeg = 0f;
                fillAmount = 0.65f;
            }

            GUILayout.EndArea();
        }
    }
}
