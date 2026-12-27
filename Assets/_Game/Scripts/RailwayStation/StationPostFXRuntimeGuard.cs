using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ChaiThela.RailwayStation.Runtime
{
    /// <summary>
    /// Guarantees identical Golden-Dusk URP lighting & post-processing between Edit Mode and Play Mode.
    /// Prevents MissingReferenceException on Tonemapping / VolumeComponents if a VolumeProfile has
    /// missing sub-assets, enforces Camera HDR + PostFX + VolumeLayerMask, and refreshes DynamicGI.
    /// </summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(-200)]
    public class StationPostFXRuntimeGuard : MonoBehaviour
    {
        [Header("Core References")]
        public Volume TargetVolume;
        public Material DuskSkyboxMaterial;

        [Header("Golden-Dusk Ambient & Fog")]
        public Color AmbientSkyColor     = new Color(0.24f, 0.22f, 0.38f, 1f);
        public Color AmbientEquatorColor = new Color(0.54f, 0.34f, 0.24f, 1f);
        public Color AmbientGroundColor  = new Color(0.14f, 0.11f, 0.10f, 1f);
        public Color FogColor            = new Color(0.32f, 0.22f, 0.24f, 1f);
        public float FogDensity          = 0.0022f;

        private VolumeProfile _runtimeFallbackProfile;

        private void Awake()
        {
            ApplyAll();
        }

        private void OnEnable()
        {
            ApplyAll();
        }

        private void Start()
        {
            ApplyAll();
        }

        private void OnDestroy()
        {
            if (_runtimeFallbackProfile != null)
            {
                if (Application.isPlaying) Destroy(_runtimeFallbackProfile);
                else DestroyImmediate(_runtimeFallbackProfile);
                _runtimeFallbackProfile = null;
            }
        }

        public void ApplyAll()
        {
            ApplyRenderSettings();
            EnsureValidVolume();
            EnsureCameraPostFX();
        }

        private void ApplyRenderSettings()
        {
            if (DuskSkyboxMaterial != null)
                RenderSettings.skybox = DuskSkyboxMaterial;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = AmbientSkyColor;
            RenderSettings.ambientEquatorColor = AmbientEquatorColor;
            RenderSettings.ambientGroundColor = AmbientGroundColor;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogDensity = FogDensity;

            DynamicGI.UpdateEnvironment();
        }

        private void EnsureValidVolume()
        {
            if (TargetVolume == null)
                TargetVolume = GetComponentInChildren<Volume>(true);
            if (TargetVolume == null) return;

            TargetVolume.isGlobal = true;
            TargetVolume.priority = 100f;
            TargetVolume.weight = 1f;

            VolumeProfile prof = TargetVolume.sharedProfile;
            bool corrupt = (prof == null || prof.components == null || prof.components.Count == 0);
            if (!corrupt)
            {
                for (int i = 0; i < prof.components.Count; i++)
                {
                    if (prof.components[i] == null)
                    {
                        corrupt = true;
                        break;
                    }
                }
                if (!corrupt)
                {
                    bool hasTm = prof.TryGet<Tonemapping>(out var tm);
                    if (!hasTm || tm == null)
                        corrupt = true;
                }
            }

            if (corrupt)
            {
                if (_runtimeFallbackProfile == null)
                    _runtimeFallbackProfile = BuildCleanRuntimeProfile();
                TargetVolume.sharedProfile = _runtimeFallbackProfile;
            }
        }

        private static VolumeProfile BuildCleanRuntimeProfile()
        {
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            p.name = "ChaiJunction_GoldenDusk_RuntimeFallback";

            var tm = p.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.ACES);

            var bloom = p.Add<Bloom>(true);
            bloom.threshold.Override(0.92f);
            bloom.intensity.Override(0.68f);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(new Color(1.00f, 0.84f, 0.62f));

            var ca = p.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.10f);
            ca.contrast.Override(16f);
            ca.saturation.Override(12f);
            ca.colorFilter.Override(new Color(1.00f, 0.96f, 0.91f));

            var st = p.Add<SplitToning>(true);
            st.shadows.Override(new Color(0.16f, 0.22f, 0.44f));
            st.highlights.Override(new Color(1.00f, 0.78f, 0.46f));
            st.balance.Override(-12f);

            var wb = p.Add<WhiteBalance>(true);
            wb.temperature.Override(6f);
            wb.tint.Override(2f);

            var dof = p.Add<DepthOfField>(true);
            dof.mode.Override(DepthOfFieldMode.Bokeh);
            dof.focusDistance.Override(26f);
            dof.focalLength.Override(38f);
            dof.aperture.Override(9.5f);
            dof.active = false;

            var vig = p.Add<Vignette>(true);
            vig.intensity.Override(0.24f);
            vig.smoothness.Override(0.45f);
            vig.color.Override(new Color(0.06f, 0.04f, 0.10f));

            var ch = p.Add<ChromaticAberration>(true);
            ch.intensity.Override(0.045f);

            return p;
        }

        private static void EnsureCameraPostFX()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            cam.allowHDR = true;
            if (cam.farClipPlane < 1500f) cam.farClipPlane = 1800f;

            var urp = cam.GetComponent<UniversalAdditionalCameraData>();
            if (urp != null)
            {
                urp.renderPostProcessing = true;
                urp.volumeLayerMask = ~0;
                urp.volumeTrigger = cam.transform;
                urp.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                urp.antialiasingQuality = AntialiasingQuality.High;
            }
        }
    }
}
