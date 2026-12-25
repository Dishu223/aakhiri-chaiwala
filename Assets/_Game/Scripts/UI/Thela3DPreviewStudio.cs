using UnityEngine;
using UnityEngine.UI;
using ChaiThela.Core;
using ChaiThela.Gameplay;

namespace ChaiThela.UI
{
    /// <summary>
    /// Live 3D RenderTexture studio camera orbiting around the actual Chai Thela
    /// so players can inspect paint schemes, lights, Diwali jhalar, garlands, and cases
    /// inside the [C] Customization Studio panel in real time!
    /// </summary>
    public class Thela3DPreviewStudio : MonoBehaviour
    {
        public static Thela3DPreviewStudio Instance { get; private set; }

        public RawImage TargetRawImage;
        public float OrbitDistance = 3.8f;
        public float OrbitHeight = 1.95f;
        public bool AutoSpin = true;

        private Camera _cam;
        private RenderTexture _rt;
        private float _yawAngle = 140f;

        private void Awake() => Instance = this;

        public void EnsureInitialized(RawImage rawImg)
        {
            TargetRawImage = rawImg;
            if (_rt == null)
            {
                _rt = new RenderTexture(512, 320, 16, RenderTextureFormat.ARGB32);
                _rt.name = "Thela3DPreviewRT";
                _rt.Create();
            }
            if (_cam == null)
            {
                var go = new GameObject("Thela3DPreviewCam");
                go.transform.SetParent(transform, false);
                _cam = go.AddComponent<Camera>();
                _cam.targetTexture = _rt;
                _cam.fieldOfView = 42f;
                _cam.clearFlags = CameraClearFlags.SolidColor;
                _cam.backgroundColor = GamePalette.UiSlate;
                _cam.enabled = false;
            }
            if (TargetRawImage != null)
                TargetRawImage.texture = _rt;
        }

        public void SetActive(bool on)
        {
            if (_cam != null) _cam.enabled = on;
        }

        public void RotateStep(float deltaDeg)
        {
            AutoSpin = false;
            _yawAngle += deltaDeg;
        }

        private void LateUpdate()
        {
            if (_cam == null || !_cam.enabled || ThelaController.Instance == null) return;
            if (AutoSpin) _yawAngle += Time.unscaledDeltaTime * 22f;

            Vector3 pivot = ThelaController.Instance.transform.position + Vector3.up * 1.25f;
            float rad = _yawAngle * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Sin(rad) * OrbitDistance, OrbitHeight - 1.25f, Mathf.Cos(rad) * OrbitDistance);
            _cam.transform.position = pivot + offset;
            _cam.transform.LookAt(pivot);
        }

        private void OnDestroy()
        {
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
        }
    }
}
