using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using ChaiThela.Core;
using ChaiThela.Gameplay;

namespace ChaiThela.UI
{
    /// <summary>
    /// Isolated Off-Screen 3D Cart Preview Studio (Unity 6.5 URP 17).
    /// Renders a visual-only clone of the player's Chai Thela on a clean studio plinth far from
    /// the live world at (0, -250, 0), with dedicated studio key/rim/fill lighting, 360 orbit,
    /// zoom, and camera angle presets—completely decoupled from live gameplay!
    /// </summary>
    public class Thela3DPreviewStudio : MonoBehaviour
    {
        public static Thela3DPreviewStudio Instance { get; private set; }

        public RawImage TargetRawImage;
        public float OrbitDistance = 4.2f;
        public float MinOrbitDistance = 2.2f;
        public float MaxOrbitDistance = 7.5f;
        public float OrbitPitch = 22f;
        public bool AutoSpin = true;

        private static readonly Vector3 StudioOrigin = new Vector3(0f, -250f, 0f);

        private GameObject _studioRoot;
        private GameObject _clonedCart;
        private Material _plinthMat;
        private Camera _cam;
        private RenderTexture _rt;
        private Vector3 _pivotOffset = new Vector3(0f, 1.15f, 0f);
        private float _autoFitDistance = 4.2f;
        private float _yawAngle = 145f;
        private bool _isActive;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void EnsureInitialized(RawImage rawImg)
        {
            TargetRawImage = rawImg;
            EnsureRenderTexture();
            EnsureStudioStage();
            if (_clonedCart == null)
                RebuildClonedCart();

            if (TargetRawImage != null)
            {
                TargetRawImage.texture = _rt;
                TargetRawImage.color = Color.white;
            }
        }

        private void EnsureRenderTexture()
        {
            if (_rt != null && _rt.IsCreated()) return;
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
            _rt = new RenderTexture(1024, 640, 24, RenderTextureFormat.ARGB32)
            {
                name = "Thela3DStudioRT",
                antiAliasing = 2
            };
            _rt.Create();
        }

        private void EnsureStudioStage()
        {
            if (_studioRoot == null)
            {
                _studioRoot = new GameObject("[Thela3DStudioStage]");
                _studioRoot.transform.position = StudioOrigin;
                DontDestroyOnLoad(_studioRoot);

                var plinth = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                plinth.name = "StudioPlinth";
                var col = plinth.GetComponent<Collider>();
                if (col != null) Destroy(col);
                plinth.transform.SetParent(_studioRoot.transform, false);
                plinth.transform.localPosition = new Vector3(0f, -0.06f, 0f);
                plinth.transform.localScale = new Vector3(3.4f, 0.06f, 3.4f);
                var mr = plinth.GetComponent<MeshRenderer>();
                Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (lit != null)
                {
                    _plinthMat = new Material(lit) { name = "Mat_StudioPlinth" };
                    _plinthMat.color = new Color(0.16f, 0.17f, 0.21f, 1f);
                    if (_plinthMat.HasProperty("_Smoothness")) _plinthMat.SetFloat("_Smoothness", 0.35f);
                    mr.sharedMaterial = _plinthMat;
                }

                CreateStudioLight("StudioKeyLight", new Vector3(3.2f, 4.5f, 3.2f), new Color(1.0f, 0.95f, 0.86f), 2.4f, 14f);
                CreateStudioLight("StudioRimLight", new Vector3(-3.0f, 3.2f, -3.0f), new Color(1.0f, 0.72f, 0.38f), 1.8f, 12f);
                CreateStudioLight("StudioFillLight", new Vector3(-2.6f, 2.0f, 2.8f), new Color(0.68f, 0.80f, 1.0f), 1.1f, 12f);

                var camGo = new GameObject("Thela3DStudioCam");
                camGo.transform.SetParent(_studioRoot.transform, false);
                _cam = camGo.AddComponent<Camera>();
                _cam.targetTexture = _rt;
                _cam.fieldOfView = 38f;
                _cam.nearClipPlane = 0.1f;
                _cam.farClipPlane = 35f;
                _cam.clearFlags = CameraClearFlags.SolidColor;
                _cam.backgroundColor = new Color(0.09f, 0.10f, 0.14f, 1f);
                _cam.allowHDR = false;
                _cam.depth = -10;
                _cam.enabled = false;

                var ucd = camGo.GetComponent<UniversalAdditionalCameraData>() ?? camGo.AddComponent<UniversalAdditionalCameraData>();
                ucd.renderPostProcessing = false;
                ucd.renderShadows = false;
            }

            if (_cam != null && _rt != null)
                _cam.targetTexture = _rt;
        }

        private void CreateStudioLight(string label, Vector3 localPos, Color color, float intensity, float range)
        {
            var go = new GameObject(label);
            go.transform.SetParent(_studioRoot.transform, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        public void RebuildClonedCart()
        {
            EnsureStudioStage();
            if (_clonedCart != null)
            {
                Destroy(_clonedCart);
                _clonedCart = null;
            }

            ThelaController thela = ThelaController.Instance != null
                ? ThelaController.Instance
                : FindFirstObjectByType<ThelaController>();

            if (thela == null)
            {
                _clonedCart = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _clonedCart.name = "StudioCartFallback";
                var c = _clonedCart.GetComponent<Collider>();
                if (c != null) Destroy(c);
                _clonedCart.transform.SetParent(_studioRoot.transform, false);
                _clonedCart.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                _clonedCart.transform.localScale = new Vector3(1.8f, 1.4f, 1.0f);
                _pivotOffset = new Vector3(0f, 0.9f, 0f);
                _autoFitDistance = 4.0f;
                OrbitDistance = _autoFitDistance;
                return;
            }

            _clonedCart = new GameObject("StudioClonedThela");
            _clonedCart.transform.SetParent(_studioRoot.transform, false);
            _clonedCart.transform.localPosition = Vector3.zero;
            _clonedCart.transform.localRotation = Quaternion.identity;

            Matrix4x4 invThela = thela.transform.worldToLocalMatrix;
            var srcRenderers = thela.GetComponentsInChildren<MeshRenderer>(includeInactive: false);
            Bounds combined = new Bounds(Vector3.zero, Vector3.zero);
            bool hasBounds = false;

            for (int i = 0; i < srcRenderers.Length; i++)
            {
                var sr = srcRenderers[i];
                if (sr == null || !sr.enabled) continue;
                var sf = sr.GetComponent<MeshFilter>();
                if (sf == null || sf.sharedMesh == null) continue;

                var part = new GameObject(sr.gameObject.name);
                part.transform.SetParent(_clonedCart.transform, false);

                Matrix4x4 rel = invThela * sr.transform.localToWorldMatrix;
                part.transform.localPosition = rel.GetColumn(3);
                part.transform.localRotation = rel.rotation;
                part.transform.localScale = rel.lossyScale;

                var mf = part.AddComponent<MeshFilter>();
                mf.sharedMesh = sf.sharedMesh;
                var mr = part.AddComponent<MeshRenderer>();
                mr.sharedMaterials = sr.sharedMaterials;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;

                Bounds wb = mr.bounds;
                if (!hasBounds) { combined = wb; hasBounds = true; }
                else combined.Encapsulate(wb);
            }

            if (hasBounds)
            {
                Vector3 localCenter = combined.center - StudioOrigin;
                float minY = combined.min.y - StudioOrigin.y;
                _clonedCart.transform.localPosition = new Vector3(-localCenter.x, -minY, -localCenter.z);
                _pivotOffset = new Vector3(0f, Mathf.Clamp(combined.size.y * 0.48f, 0.6f, 1.8f), 0f);
                float maxDim = Mathf.Max(combined.size.x, combined.size.y, combined.size.z);
                _autoFitDistance = Mathf.Clamp(maxDim * 1.55f, MinOrbitDistance, MaxOrbitDistance);
                OrbitDistance = _autoFitDistance;
            }
            else
            {
                _pivotOffset = new Vector3(0f, 1.15f, 0f);
                _autoFitDistance = 4.2f;
            }
        }

        public void SetActive(bool on)
        {
            _isActive = on;
            if (on)
            {
                EnsureRenderTexture();
                EnsureStudioStage();
                if (_clonedCart == null)
                    RebuildClonedCart();
                if (TargetRawImage != null)
                    TargetRawImage.texture = _rt;
            }
            if (_studioRoot != null) _studioRoot.SetActive(on);
            if (_cam != null) _cam.enabled = on;
        }

        public void RotateStep(float deltaDeg)
        {
            AutoSpin = false;
            _yawAngle += deltaDeg;
        }

        public void DragOrbit(Vector2 pixelDelta)
        {
            AutoSpin = false;
            _yawAngle += pixelDelta.x * 0.45f;
            OrbitPitch = Mathf.Clamp(OrbitPitch - pixelDelta.y * 0.35f, 5f, 75f);
        }

        public void ZoomStep(float scrollDelta)
        {
            OrbitDistance = Mathf.Clamp(OrbitDistance - scrollDelta * 0.35f, MinOrbitDistance, MaxOrbitDistance);
        }

        public void SetPreset(float yawDeg, float pitchDeg, float distanceMult = 1f)
        {
            AutoSpin = false;
            _yawAngle = yawDeg;
            OrbitPitch = Mathf.Clamp(pitchDeg, 5f, 75f);
            OrbitDistance = Mathf.Clamp(_autoFitDistance * distanceMult, MinOrbitDistance, MaxOrbitDistance);
        }

        private void LateUpdate()
        {
            if (!_isActive || _cam == null || !_cam.enabled) return;
            if (AutoSpin) _yawAngle += Time.unscaledDeltaTime * 22f;

            Vector3 pivot = StudioOrigin + _pivotOffset;
            Quaternion rot = Quaternion.Euler(OrbitPitch, _yawAngle, 0f);
            Vector3 offset = rot * new Vector3(0f, 0f, -OrbitDistance);
            _cam.transform.position = pivot + offset;
            _cam.transform.LookAt(pivot);
        }

        private void OnDestroy()
        {
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
            if (_plinthMat != null) Destroy(_plinthMat);
            if (_studioRoot != null) Destroy(_studioRoot);
        }
    }
}
