#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ChaiThela.RailwayStation.Runtime;

namespace ChaiThela.EditorTools.RailwayStation
{
    /// <summary>
    /// Golden-Dusk URP Lighting & Post-FX Builder (v3 — Zero PlayMode MissingReferenceException!).
    /// Explicitly persists every VolumeComponent as a sub-asset via AssetDatabase.AddObjectToAsset,
    /// configures Camera HDR + VolumeLayerMask, and attaches StationPostFXRuntimeGuard.
    /// </summary>
    public static class StationLightingAndPostFXBuilder
    {
        public const string PostFxProfilePath = StationMaterialBank.RootDir + "/ChaiJunction_GoldenDusk_VolumeProfile.asset";

        public static void BuildAll(Transform root, StationMaterialBank mats, Camera previewCam)
        {
            var lightingRoot = new GameObject("Station_GoldenDusk_Lighting");
            lightingRoot.transform.SetParent(root, false);

            // 1. Directional Golden-Dusk Sun
            var sunGo = new GameObject("Sun_GoldenDusk_Directional");
            sunGo.transform.SetParent(lightingRoot.transform, false);
            sunGo.transform.rotation = Quaternion.Euler(14.5f, -118f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.00f, 0.72f, 0.42f);
            sun.intensity = 2.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.82f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.35f;

            // 2. Cool Twilight Fill
            var fillGo = new GameObject("Sky_TwilightFill_Directional");
            fillGo.transform.SetParent(lightingRoot.transform, false);
            fillGo.transform.rotation = Quaternion.Euler(38f, 62f, 0f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.42f, 0.50f, 0.85f);
            fill.intensity = 0.38f;
            fill.shadows = LightShadows.None;

            // 3. Warm Platform & Concourse Hero Point Lights
            AddWarmPointLight(lightingRoot.transform, "Light_Concourse_Hero", new Vector3(0f, 5.2f, -16f), 26f, 4.2f, new Color(1.00f, 0.76f, 0.44f));
            AddWarmPointLight(lightingRoot.transform, "Light_PF1_ChaiBay",    new Vector3(4.5f, 4.6f, -5.0f), 20f, 3.6f, new Color(1.00f, 0.78f, 0.46f));
            AddWarmPointLight(lightingRoot.transform, "Light_PF23_ChaiBay",   new Vector3(4.5f, 4.6f, 15.8f), 20f, 3.6f, new Color(1.00f, 0.78f, 0.46f));
            AddWarmPointLight(lightingRoot.transform, "Light_PF1_West",       new Vector3(-42f, 4.6f, -5.0f), 22f, 2.8f, new Color(1.00f, 0.80f, 0.50f));
            AddWarmPointLight(lightingRoot.transform, "Light_PF1_East",       new Vector3( 42f, 4.6f, -5.0f), 22f, 2.8f, new Color(1.00f, 0.80f, 0.50f));
            AddWarmPointLight(lightingRoot.transform, "Light_PF23_West",      new Vector3(-42f, 4.6f, 15.8f), 22f, 2.8f, new Color(1.00f, 0.80f, 0.50f));
            AddWarmPointLight(lightingRoot.transform, "Light_PF23_East",      new Vector3( 42f, 4.6f, 15.8f), 22f, 2.8f, new Color(1.00f, 0.80f, 0.50f));
            AddWarmPointLight(lightingRoot.transform, "Light_FOB_West",       new Vector3(-28f, 8.6f, 15.0f), 22f, 3.0f, new Color(1.00f, 0.84f, 0.58f));
            AddWarmPointLight(lightingRoot.transform, "Light_FOB_East",       new Vector3( 28f, 8.6f, 15.0f), 22f, 3.0f, new Color(1.00f, 0.84f, 0.58f));

            // 4. RenderSettings + Skybox + Fog
            if (mats.DuskSkyboxMat != null)
                RenderSettings.skybox = mats.DuskSkyboxMat;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor     = new Color(0.24f, 0.22f, 0.38f);
            RenderSettings.ambientEquatorColor = new Color(0.54f, 0.34f, 0.24f);
            RenderSettings.ambientGroundColor  = new Color(0.14f, 0.11f, 0.10f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.32f, 0.22f, 0.24f);
            RenderSettings.fogDensity = 0.0022f;
            DynamicGI.UpdateEnvironment();

            // 5. Persisted URP Global Volume (Fixes PlayMode MissingReferenceException!)
            VolumeProfile profile = BuildAndPersistVolumeProfile();
            var volGo = new GameObject("GlobalVolume_GoldenDusk_PostFX");
            volGo.transform.SetParent(lightingRoot.transform, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 100f;
            vol.weight = 1f;
            vol.sharedProfile = profile;

            // 6. Reflection Probe for metallic rails & wet terrazzo
            var probeGo = new GameObject("ReflectionProbe_StationHero");
            probeGo.transform.SetParent(lightingRoot.transform, false);
            probeGo.transform.position = new Vector3(0f, 6f, 8f);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.size = new Vector3(160f, 30f, 90f);
            probe.intensity = 0.85f;

            // 7. Attach Runtime Guard so Edit Mode == Play Mode 100% of the time!
            var guard = lightingRoot.AddComponent<StationPostFXRuntimeGuard>();
            guard.TargetVolume = vol;
            guard.DuskSkyboxMaterial = mats.DuskSkyboxMat;

            // 8. Configure Preview Camera HDR + PostFX + VolumeLayerMask
            if (previewCam != null)
            {
                previewCam.allowHDR = true;
                previewCam.farClipPlane = 1800f;
                var urpCam = previewCam.GetComponent<UniversalAdditionalCameraData>();
                if (urpCam == null) urpCam = previewCam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                urpCam.renderPostProcessing = true;
                urpCam.volumeLayerMask = ~0;
                urpCam.volumeTrigger = previewCam.transform;
                urpCam.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                urpCam.antialiasingQuality = AntialiasingQuality.High;
            }
        }

        private static VolumeProfile BuildAndPersistVolumeProfile()
        {
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostFxProfilePath);
            VolumeProfile profile;
            if (existing != null)
            {
                profile = existing;
                // Clean old sub-assets cleanly
                var subAssets = AssetDatabase.LoadAllAssetsAtPath(PostFxProfilePath);
                foreach (var obj in subAssets)
                {
                    if (obj != null && obj != profile)
                        Object.DestroyImmediate(obj, true);
                }
                profile.components.Clear();
            }
            else
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, PostFxProfilePath);
            }

            var tm = AddAndPersist<Tonemapping>(profile);
            tm.mode.Override(TonemappingMode.ACES);

            var bloom = AddAndPersist<Bloom>(profile);
            bloom.threshold.Override(0.92f);
            bloom.intensity.Override(0.68f);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(new Color(1.00f, 0.84f, 0.62f));

            var ca = AddAndPersist<ColorAdjustments>(profile);
            ca.postExposure.Override(0.10f);
            ca.contrast.Override(16f);
            ca.saturation.Override(12f);
            ca.colorFilter.Override(new Color(1.00f, 0.96f, 0.91f));

            var st = AddAndPersist<SplitToning>(profile);
            st.shadows.Override(new Color(0.16f, 0.22f, 0.44f));
            st.highlights.Override(new Color(1.00f, 0.78f, 0.46f));
            st.balance.Override(-12f);

            var wb = AddAndPersist<WhiteBalance>(profile);
            wb.temperature.Override(6f);
            wb.tint.Override(2f);

            var dof = AddAndPersist<DepthOfField>(profile);
            dof.mode.Override(DepthOfFieldMode.Bokeh);
            dof.focusDistance.Override(26f);
            dof.focalLength.Override(38f);
            dof.aperture.Override(9.5f);
            dof.active = false;

            var vig = AddAndPersist<Vignette>(profile);
            vig.intensity.Override(0.24f);
            vig.smoothness.Override(0.45f);
            vig.color.Override(new Color(0.06f, 0.04f, 0.10f));

            var ch = AddAndPersist<ChromaticAberration>(profile);
            ch.intensity.Override(0.045f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static T AddAndPersist<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T comp = profile.Add<T>(true);
            comp.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
            AssetDatabase.AddObjectToAsset(comp, profile);
            EditorUtility.SetDirty(comp);
            return comp;
        }

        private static void AddWarmPointLight(Transform parent, string name, Vector3 pos, float range, float intensity, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = col;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }
    }
}
#endif
