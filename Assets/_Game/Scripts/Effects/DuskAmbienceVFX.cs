using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Gameplay;
using ChaiThela.World;

namespace ChaiThela.Effects
{
    /// <summary>
    /// Auto-bootstrapping Chai Dusk Atmospheric VFX:
    /// Spawns warm golden floating dust motes and softly twinkling dusk fireflies around the player & stall.
    /// Automatically syncs with TimeCycleController (lush during Golden Dusk & Night, off during bright midday).
    /// </summary>
    public class DuskAmbienceVFX : MonoBehaviour
    {
        public static DuskAmbienceVFX Instance { get; private set; }

        private ParticleSystem _dustMotes;
        private ParticleSystem _fireflies;
        private float _nextSyncTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoSpawn()
        {
            if (Instance != null) return;
            var go = new GameObject("_DuskAmbienceVFX");
            DontDestroyOnLoad(go);
            go.AddComponent<DuskAmbienceVFX>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            BuildSystems();
        }

        private void BuildSystems()
        {
            // 1. Warm floating golden dust motes
            var dGo = new GameObject("WarmDustMotes");
            dGo.transform.SetParent(transform, false);
            _dustMotes = dGo.AddComponent<ParticleSystem>();
            var dm = _dustMotes.main;
            dm.maxParticles = 36;
            dm.startLifetime = new ParticleSystem.MinMaxCurve(4.0f, 7.0f);
            dm.startSpeed = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
            dm.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
            dm.startColor = new Color(1f, 0.90f, 0.65f, 0.48f);
            dm.simulationSpace = ParticleSystemSimulationSpace.World;
            var de = _dustMotes.emission; de.rateOverTime = 6f;
            var ds = _dustMotes.shape; ds.shapeType = ParticleSystemShapeType.Box; ds.scale = new Vector3(9f, 3.2f, 9f);
            var dn = _dustMotes.noise; dn.enabled = true; dn.strength = 0.16f; dn.frequency = 0.35f; dn.scrollSpeed = 0.15f;
            var dpr = _dustMotes.GetComponent<ParticleSystemRenderer>();
            dpr.material = ParticleTextureFactory.GetFireflyAdditiveMaterial();
            dpr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // 2. Twinkling dusk fireflies
            var fGo = new GameObject("DuskFireflies");
            fGo.transform.SetParent(transform, false);
            _fireflies = fGo.AddComponent<ParticleSystem>();
            var fm = _fireflies.main;
            fm.maxParticles = 24;
            fm.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6.0f);
            fm.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            fm.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
            fm.startColor = GamePalette.DiwaliWarm;
            fm.simulationSpace = ParticleSystemSimulationSpace.World;
            var fe = _fireflies.emission; fe.rateOverTime = 4.5f;
            var fs = _fireflies.shape; fs.shapeType = ParticleSystemShapeType.Box; fs.scale = new Vector3(14f, 3.5f, 14f);
            var fn = _fireflies.noise; fn.enabled = true; fn.strength = 0.32f; fn.frequency = 0.55f; fn.scrollSpeed = 0.28f;
            var col = _fireflies.colorOverLifetime; col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(GamePalette.WarmBulbGlow, 0f), new GradientColorKey(GamePalette.Marigold, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.25f), new GradientAlphaKey(0.2f, 0.5f), new GradientAlphaKey(0.85f, 0.78f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = grad;
            var fpr = _fireflies.GetComponent<ParticleSystemRenderer>();
            fpr.material = ParticleTextureFactory.GetFireflyAdditiveMaterial();
            fpr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void Update()
        {
            if (PlayerController.Instance != null)
                transform.position = PlayerController.Instance.transform.position + Vector3.up * 1.6f;

            if (Time.unscaledTime < _nextSyncTime) return;
            _nextSyncTime = Time.unscaledTime + 0.35f;

            float mult = 1f;
            if (TimeCycleController.Instance != null)
            {
                float h = TimeCycleController.Instance.Hours;
                bool duskOrNight = h >= 16.0f || h < 6.0f;
                bool dawn = h >= 6.0f && h < 8.0f;
                mult = duskOrNight ? 1.0f : dawn ? 0.45f : 0.18f;
            }
            if (StallVFXDirector.Instance != null && StallVFXDirector.Instance.IsRaining)
                mult = 0f;

            var de = _dustMotes.emission; de.rateOverTime = 6.5f * mult;
            var fe = _fireflies.emission; fe.rateOverTime = 4.5f * mult;
        }
    }
}
