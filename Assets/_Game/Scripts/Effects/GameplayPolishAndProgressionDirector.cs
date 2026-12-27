using UnityEngine;
using UnityEngine.InputSystem;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Audio;

namespace ChaiThela.Effects
{
    /// <summary>
    /// Step 2.24 Gameplay Polish &amp; Progression Director (zero setup, auto-bootstraps at runtime):
    /// 1. Hold [Left Shift] while aiming at/near a brewing lit ChaiPatila -> 3x faster brewing (NEVER accelerates 10s burn timer!) + golden flipbook SparkStar particles.
    /// 2. Satisfying Money Earning Effects: golden flipbook SparkStar coin burst, camera punch, CashCoin/UpiDing SFX, floating "+₹XX".
    /// 3. Rush-Hour Combo Streak: 3+ consecutive sales within 45s grant bonus tips.
    /// 4. Spilled Chai &amp; Broken Glass Cleanup: press [F] near puddles/shards to sweep clean with flipbook SmokePuff dust (+₹3 hygiene bonus).
    /// 5. Quick-Spot Upgrade Payoffs: dusk stall lights auto-brighten nicely &amp; cash milestones enhance warm brass glow.
    /// </summary>
    public class GameplayPolishAndProgressionDirector : MonoBehaviour
    {
        public static GameplayPolishAndProgressionDirector Instance { get; private set; }

        private ChaiPatila _fastBrewPatila;
        private float _savedBoilTime = 30f;
        private ParticleSystem _goldBrewPS;
        private ParticleSystem _coinBurstPS;
        private ParticleSystem _dustSweepPS;

        private int _streakCount;
        private float _streakTimer;
        private const float StreakWindowSeconds = 45f;

        private float _upgradeTimer;
        private bool _hookedEconomy;
        private bool _inPaymentHandler;
        private readonly System.Collections.Generic.Dictionary<Light, float> _baseLightIntensities = new System.Collections.Generic.Dictionary<Light, float>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("GameplayPolishAndProgressionDirector");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<GameplayPolishAndProgressionDirector>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            RestoreFastBrew();
            if (_hookedEconomy && EconomyDomain.Instance != null)
                EconomyDomain.Instance.OnPaymentReceived -= HandlePaymentReceived;
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!_hookedEconomy && EconomyDomain.Instance != null)
            {
                EconomyDomain.Instance.OnPaymentReceived += HandlePaymentReceived;
                _hookedEconomy = true;
            }

            float dt = Mathf.Clamp(Time.deltaTime, 0f, 0.05f);
            if (_streakTimer > 0f)
            {
                _streakTimer -= dt;
                if (_streakTimer <= 0f) _streakCount = 0;
            }

            UpdatePatilaFastBrew();
            UpdateCleanupPrompt();

            _upgradeTimer -= dt;
            if (_upgradeTimer <= 0f)
            {
                _upgradeTimer = 2.0f;
                ApplyMilestoneLightingPayoffs();
            }
        }

        private void UpdatePatilaFastBrew()
        {
            var kb = Keyboard.current;
            var patila = ChaiPatila.Instance;
            var interactor = PlayerInteractor.Instance;

            // Only accelerate BREWING (never accelerate the 10s burn / boil-over grace timer!)
            bool wantsFast = kb != null && kb.leftShiftKey.isPressed && patila != null &&
                             patila.IsHeating && !patila.IsReadyForNeedle && !patila.IsBrewComplete &&
                             patila.BrewProgress < 0.995f;

            if (wantsFast && interactor != null)
            {
                bool aimedAtPatila = interactor.CurrentTarget is ChaiPatila;
                float dist = Vector3.Distance(interactor.transform.position, patila.transform.position);
                wantsFast = aimedAtPatila || dist <= 1.85f;
            }

            if (wantsFast && patila != null)
            {
                if (_fastBrewPatila != patila)
                {
                    RestoreFastBrew();
                    _fastBrewPatila = patila;
                    _savedBoilTime = patila.BoilTimeSeconds;
                    patila.BoilTimeSeconds = Mathf.Max(2f, _savedBoilTime / 3f);
                    if (patila.BoilOverGraceSeconds > 10f) patila.BoilOverGraceSeconds = 10f;
                }
                EnsureGoldBrewParticles();
                _goldBrewPS.transform.position = patila.transform.position + Vector3.up * 0.14f;
                if (!_goldBrewPS.isPlaying) _goldBrewPS.Play();
            }
            else
            {
                RestoreFastBrew();
                if (_goldBrewPS != null && _goldBrewPS.isPlaying)
                    _goldBrewPS.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void RestoreFastBrew()
        {
            if (_fastBrewPatila != null)
            {
                _fastBrewPatila.BoilTimeSeconds = _savedBoilTime;
                _fastBrewPatila = null;
            }
        }

        private void HandlePaymentReceived(int amountINR, int tipINR, PaymentMethod method, string label)
        {
            if (_inPaymentHandler) return;
            _inPaymentHandler = true;
            try
            {
                int total = Mathf.Max(0, amountINR + tipINR);
                bool isActualServe = amountINR > 0;
                if (isActualServe)
                {
                    _streakCount++;
                    _streakTimer = StreakWindowSeconds;
                }

                Vector3 burstPos = ThelaController.Instance != null
                    ? ThelaController.Instance.transform.position + Vector3.up * 1.38f
                    : (Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 1.2f : Vector3.up);

                EnsureCoinBurstParticles();
                _coinBurstPS.transform.position = burstPos;
                _coinBurstPS.Emit(Mathf.Clamp(12 + total / 3, 14, 34));

                string sfxId = method == PaymentMethod.UPI ? "UpiDing" : "CashCoin";
                ChaiAudioPlayer.Play(sfxId, burstPos, 0.95f);

                if (UI.GameJuiceFX.Instance != null)
                {
                    UI.GameJuiceFX.Instance.Shake(0.018f, 0.11f);
                    string txt = tipINR > 0 ? $"+₹{total}  (Tip +₹{tipINR})" : $"+₹{total}";
                    UI.GameJuiceFX.Instance.SpawnFloatingText(txt, GamePalette.UiBrass, null, 28);
                }

                if (isActualServe && _streakCount >= 3 && _streakCount % 3 == 0 && EconomyDomain.Instance != null)
                {
                    int bonus = Mathf.Min(25, 3 + _streakCount * 2);
                    EconomyDomain.Instance.RecordSale(0, bonus, $"Chai Streak ×{_streakCount}!");
                    if (UI.GameJuiceFX.Instance != null)
                        UI.GameJuiceFX.Instance.SpawnFloatingText($"{_streakCount}× STREAK! +₹{bonus}", new Color(1f, 0.85f, 0.25f), null, 30);
                }
            }
            finally
            {
                _inPaymentHandler = false;
            }
        }

        private void UpdateCleanupPrompt()
        {
            var kb = Keyboard.current;
            var interactor = PlayerInteractor.Instance;
            if (kb == null || !kb.fKey.wasPressedThisFrame || interactor == null) return;

            Vector3 pPos = interactor.transform.position;
            GameObject[] allObjs = FindSceneObjectsCompat();
            int cleaned = 0;
            Vector3 lastCleanPos = pPos;

            for (int i = 0; i < allObjs.Length; i++)
            {
                var go = allObjs[i];
                if (go == null) continue;
                string nm = go.name;
                if (nm != "SpilledChaiPuddle" && nm != "ShatteredCupShards" && nm != "GlassShatterGroup" && nm != "KulhadShatterGroup") continue;
                if (Vector3.Distance(pPos, go.transform.position) <= 2.4f)
                {
                    lastCleanPos = go.transform.position;
                    Destroy(go);
                    cleaned++;
                }
            }

            if (cleaned > 0)
            {
                EnsureDustSweepParticles();
                _dustSweepPS.transform.position = lastCleanPos + Vector3.up * 0.08f;
                _dustSweepPS.Emit(18);
                ChaiAudioPlayer.Play("BroomSweep", lastCleanPos, 0.9f);
                int reward = cleaned * 3;
                EconomyDomain.Instance?.RecordSale(0, reward, "Spotless Stall Bonus");
                EconomyDomain.Instance?.RaiseToast($"Swept clean! (+₹{reward} hygiene bonus)", GamePalette.UiSage);
            }
        }

        private void ApplyMilestoneLightingPayoffs()
        {
            var thela = ThelaController.Instance;
            if (thela == null || thela.StallLights == null) return;

            int cash = EconomyDomain.Instance != null ? EconomyDomain.Instance.CashINR : 0;
            float tierBoost = cash >= 5000 ? 1.28f : (cash >= 2000 ? 1.12f : 1.0f);
            for (int i = 0; i < thela.StallLights.Count; i++)
            {
                var lt = thela.StallLights[i];
                if (lt == null) continue;
                if (!_baseLightIntensities.TryGetValue(lt, out float baseInt))
                {
                    baseInt = Mathf.Clamp(lt.intensity, 0.8f, 2.8f);
                    _baseLightIntensities[lt] = baseInt;
                }
                lt.color = Color.Lerp(new Color(1f, 0.86f, 0.65f), new Color(1f, 0.78f, 0.42f), Mathf.Clamp01(cash / 10000f));
                lt.intensity = Mathf.Clamp(baseInt * tierBoost, 0.8f, 3.2f);
            }
        }

        private void EnsureGoldBrewParticles()
        {
            if (_goldBrewPS != null) return;
            var go = new GameObject("PatilaFastBrewGoldFX");
            go.transform.SetParent(transform, false);
            _goldBrewPS = go.AddComponent<ParticleSystem>();
            _goldBrewPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _goldBrewPS.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.28f, 0.65f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.032f, 0.062f);
            main.startColor = new Color(1f, 0.84f, 0.25f, 0.95f);
            main.gravityModifier = -0.18f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;

            var em = _goldBrewPS.emission;
            em.enabled = true;
            em.rateOverTime = 24f;

            var sh = _goldBrewPS.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.095f;
            sh.rotation = new Vector3(-90f, 0f, 0f);

            FlipbookParticleUtility.ApplyFlipbook(_goldBrewPS, FlipbookKind.SparkStar);
        }

        private void EnsureCoinBurstParticles()
        {
            if (_coinBurstPS != null) return;
            var go = new GameObject("MoneyEarnedCoinBurstFX");
            go.transform.SetParent(transform, false);
            _coinBurstPS = go.AddComponent<ParticleSystem>();
            _coinBurstPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _coinBurstPS.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.05f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.1f, 2.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.055f, 0.095f);
            main.startColor = new Color(1f, 0.86f, 0.22f, 1f);
            main.gravityModifier = 0.85f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;

            var em = _coinBurstPS.emission;
            em.enabled = false;

            var sh = _coinBurstPS.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 36f;
            sh.radius = 0.08f;
            sh.rotation = new Vector3(-90f, 0f, 0f);

            FlipbookParticleUtility.ApplyFlipbook(_coinBurstPS, FlipbookKind.SparkStar);
        }

        private void EnsureDustSweepParticles()
        {
            if (_dustSweepPS != null) return;
            var go = new GameObject("CleanupDustSweepFX");
            go.transform.SetParent(transform, false);
            _dustSweepPS = go.AddComponent<ParticleSystem>();
            _dustSweepPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _dustSweepPS.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.70f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 1.05f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.startColor = new Color(0.88f, 0.80f, 0.68f, 0.72f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = _dustSweepPS.emission;
            em.enabled = false;

            FlipbookParticleUtility.ApplyFlipbook(_dustSweepPS, FlipbookKind.SmokePuff);
        }

        private static GameObject[] FindSceneObjectsCompat()
        {
#if UNITY_6000_4_OR_NEWER
            return FindObjectsByType<GameObject>();
#else
            return FindObjectsByType<GameObject>(FindObjectsSortMode.None);
#endif
        }
    }
}
