using System;
using UnityEngine;
using UnityEngine.Rendering;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;

namespace ChaiThela.World
{
    /// <summary>
    /// Real-time Indian day/night cycle with a natural solar arc, smooth twilight sun-to-moon handoff,
    /// physically grounded 3-color Trilight ambient bounce (Sky / Equator / Ground),
    /// crisp soft shadow tuning, continuous atmospheric fog, rush multipliers,
    /// and Phase 3 DayPhase transitions + Night Close Thermal Hisab loop.
    /// </summary>
    public class TimeCycleController : MonoBehaviour
    {
        public static TimeCycleController Instance { get; private set; }

        [Header("Clock Settings")]
        [SerializeField] private int startDay = 1;
        [SerializeField] [Range(0f, 24f)] private float timeOfDayHours = 16.8f;
        [SerializeField] private float inGameMinutesPerRealSecond = 1.6f;
        [SerializeField] private float autoCloseHour = 22.0f;

        [Header("Scene References")]
        public Light SunLight;
        public Material SkyMaterial;

        public int CurrentDay { get; private set; }
        public float Hours => timeOfDayHours;
        public bool IsNight => timeOfDayHours < 5.5f || timeOfDayHours >= 19.2f;
        public DayPhase CurrentPhase { get; private set; } = DayPhase.EveningChaiRush;

        public event Action<int> OnNewDay;
        public event Action<DayPhase> OnPhaseChanged;
        public event Action OnNightCloseStarted;

        private bool _shadowsConfigured;
        private bool _nightSettlementTriggeredForDay;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            CurrentDay = startDay;
            CurrentPhase = EvaluatePhase(timeOfDayHours);
            ConfigureRealisticShadows();
            ApplyLighting();
        }

        private void ConfigureRealisticShadows()
        {
            if (_shadowsConfigured) return;
            _shadowsConfigured = true;

            if (SunLight != null)
            {
                SunLight.shadows = LightShadows.Soft;
                SunLight.shadowResolution = LightShadowResolution.VeryHigh;
                SunLight.shadowBias = 0.02f;
                SunLight.shadowNormalBias = 0.25f;
                SunLight.shadowNearPlane = 0.2f;
            }
        }

        private void Update()
        {
            if (EconomyDomain.Instance != null && EconomyDomain.Instance.FreezeWorldTime)
                return;

            timeOfDayHours += (Time.deltaTime * inGameMinutesPerRealSecond) / 60f;

            // Trigger Night Close settlement cleanly at autoCloseHour
            if (!_nightSettlementTriggeredForDay && timeOfDayHours >= autoCloseHour)
            {
                CloseStallForNight();
            }

            if (timeOfDayHours >= 24f)
            {
                timeOfDayHours -= 24f;
                if (!_nightSettlementTriggeredForDay)
                {
                    CloseStallForNight();
                }
            }

            UpdatePhase();
            ApplyLighting();
        }

        private DayPhase EvaluatePhase(float h)
        {
            if (h >= 5.5f && h < 7.5f) return DayPhase.DawnOpen;
            if (h >= 7.5f && h < 11.0f) return DayPhase.MorningRush;
            if (h >= 11.0f && h < 16.0f) return DayPhase.AfternoonLull;
            if (h >= 16.0f && h < 20.0f) return DayPhase.EveningChaiRush;
            return DayPhase.NightClose;
        }

        private void UpdatePhase()
        {
            DayPhase next = EvaluatePhase(timeOfDayHours);
            if (next != CurrentPhase)
            {
                CurrentPhase = next;
                OnPhaseChanged?.Invoke(CurrentPhase);
                if (CurrentPhase == DayPhase.NightClose)
                {
                    OnNightCloseStarted?.Invoke();
                }
            }
        }

        public void SetTimeSpeed(float minutesPerSec) => inGameMinutesPerRealSecond = Mathf.Max(0f, minutesPerSec);

        /// <summary>
        /// Closes the stall for the night and opens the itemized Thermal Hisab receipt.
        /// Idempotent per day — safe to call manually or automatically at night close.
        /// </summary>
        public void CloseStallForNight()
        {
            if (_nightSettlementTriggeredForDay) return;
            _nightSettlementTriggeredForDay = true;
            AmbientNpcSpawner.Instance?.ClearQueueGracefully();
            EconomyDomain.Instance?.EndOfDaySettlement();
        }

        /// <summary>
        /// Called by ThermalHisabUI's "Start Day N+1 (Sleep to Dawn)" button.
        /// Advances day counter, resets clock to 06:00 AM, preserves cash/unlocks/stock.
        /// </summary>
        public void StartNextDay()
        {
            CurrentDay++;
            timeOfDayHours = 6.0f;
            _nightSettlementTriggeredForDay = false;
            UpdatePhase();
            ApplyLighting();
            OnNewDay?.Invoke(CurrentDay);
            EconomyDomain.Instance?.RaiseToast($"Day {CurrentDay} · Subah ho gayi! Fresh dawn rush.", GamePalette.UiBrass);
        }

        public void SleepToDawn()
        {
            if (!_nightSettlementTriggeredForDay)
            {
                CloseStallForNight();
            }
            else
            {
                StartNextDay();
            }
        }

        public void JumpToGoldenHour()
        {
            timeOfDayHours = 17.4f;
            UpdatePhase();
            ApplyLighting();
        }

        public void JumpToNight()
        {
            timeOfDayHours = 21.0f;
            UpdatePhase();
            ApplyLighting();
        }

        public string GetFormattedTime()
        {
            int h24 = Mathf.FloorToInt(timeOfDayHours) % 24;
            int min = Mathf.FloorToInt((timeOfDayHours - Mathf.Floor(timeOfDayHours)) * 60f);
            string suffix = h24 >= 12 ? "PM" : "AM";
            int h12 = h24 % 12;
            if (h12 == 0) h12 = 12;
            return $"{h12:00}:{min:00} {suffix}";
        }

        public string GetPhaseLabel()
        {
            return CurrentPhase switch
            {
                DayPhase.DawnOpen => "Dawn Open",
                DayPhase.MorningRush => "Morning Rush",
                DayPhase.AfternoonLull => "Afternoon Lull",
                DayPhase.EveningChaiRush => "Evening Chai Rush",
                DayPhase.NightClose => "Night Close",
                _ => "Evening Chai Rush"
            };
        }

        public float GetCustomerDemandMultiplier()
        {
            return CurrentPhase switch
            {
                DayPhase.DawnOpen => 0.85f,
                DayPhase.MorningRush => 1.55f,
                DayPhase.AfternoonLull => 0.90f,
                DayPhase.EveningChaiRush => 1.75f,
                DayPhase.NightClose => 0.0f,
                _ => 1.0f
            };
        }

        public void ApplyLighting()
        {
            float t = timeOfDayHours;

            // Natural solar arc shifted slightly so Golden Dusk (4:30 PM - 7:00 PM) keeps a warm raking sun
            // casting crisp long shadows before handing off smoothly to cool moonlight after 7:10 PM.
            float angleRad = ((t - 6.2f) / 24f) * Mathf.PI * 2f;
            Vector3 sunDir = new Vector3(Mathf.Cos(angleRad), Mathf.Sin(angleRad), -0.38f).normalized;
            Vector3 moonDir = -sunDir;

            float nightFactor = Mathf.Clamp01(Mathf.InverseLerp(0.08f, -0.18f, sunDir.y));

            Color topCol, horizonCol, sunCol, fogCol;
            Color ambSky, ambEquator, ambGround;
            float sunIntensity, shadowStrength;

            if (t >= 5.5f && t < 8.5f)
            {
                float k = Mathf.InverseLerp(5.5f, 8.5f, t);
                topCol = Color.Lerp(GamePalette.Hex("#354A75"), GamePalette.Hex("#3B78B8"), k);
                horizonCol = Color.Lerp(GamePalette.Hex("#F7A668"), GamePalette.Hex("#F5DFC0"), k);
                sunCol = Color.Lerp(GamePalette.Hex("#FFB36B"), GamePalette.Hex("#FFF3D8"), k);
                sunIntensity = Mathf.Lerp(1.10f, 1.80f, k);
                shadowStrength = Mathf.Lerp(0.80f, 0.88f, k);
                fogCol = Color.Lerp(GamePalette.Hex("#D9A886"), GamePalette.Hex("#E4D8C4"), k);

                ambSky = Color.Lerp(GamePalette.Hex("#6B78A3"), GamePalette.Hex("#88AED6"), k);
                ambEquator = Color.Lerp(GamePalette.Hex("#B8896D"), GamePalette.Hex("#C8BAA4"), k);
                ambGround = Color.Lerp(GamePalette.Hex("#433A36"), GamePalette.Hex("#5B534A"), k);
            }
            else if (t >= 8.5f && t < 16.0f)
            {
                topCol = GamePalette.Hex("#3878BA");
                horizonCol = GamePalette.Hex("#F2E3C9");
                sunCol = GamePalette.Hex("#FFF5DC");
                sunIntensity = 1.90f;
                shadowStrength = 0.88f;
                fogCol = GamePalette.Hex("#E7DAC5");

                ambSky = GamePalette.Hex("#89B0D8");
                ambEquator = GamePalette.Hex("#CFC2AE");
                ambGround = GamePalette.Hex("#5C544B");
            }
            else if (t >= 16.0f && t < 19.3f)
            {
                float k = Mathf.InverseLerp(16.0f, 19.3f, t);
                topCol = Color.Lerp(GamePalette.Hex("#3878BA"), GamePalette.Hex("#1E294D"), k);
                horizonCol = Color.Lerp(GamePalette.Hex("#F7C278"), GamePalette.Hex("#E06A48"), k);
                sunCol = Color.Lerp(GamePalette.Hex("#FFD48A"), GamePalette.Hex("#FF8243"), k);
                sunIntensity = Mathf.Lerp(1.75f, 0.58f, k);
                shadowStrength = Mathf.Lerp(0.88f, 0.72f, k);
                fogCol = Color.Lerp(GamePalette.Hex("#E2B588"), GamePalette.Hex("#3B314D"), k);

                ambSky = Color.Lerp(GamePalette.Hex("#7D95BA"), GamePalette.Hex("#38436A"), k);
                ambEquator = Color.Lerp(GamePalette.Hex("#CFA177"), GamePalette.Hex("#6E4B49"), k);
                ambGround = Color.Lerp(GamePalette.Hex("#52453B"), GamePalette.Hex("#28232E"), k);
            }
            else
            {
                topCol = GamePalette.Hex("#0D1326");
                horizonCol = GamePalette.Hex("#1E2542");
                sunCol = GamePalette.Hex("#9BB4E8");
                sunIntensity = 0.45f;
                shadowStrength = 0.65f;
                fogCol = GamePalette.Hex("#191F34");

                ambSky = GamePalette.Hex("#273357");
                ambEquator = GamePalette.Hex("#2F334B");
                ambGround = GamePalette.Hex("#1A1A24");
            }

            if (SunLight != null)
            {
                // Smooth sun-to-moon handoff: fade directional intensity cleanly across the horizon crossing (-0.02f)
                // so there is never an abrupt directional or color snap at dusk/dawn.
                bool useSun = sunDir.y >= -0.02f;
                float handoffFade = Mathf.Clamp01(Mathf.Abs(sunDir.y + 0.02f) / 0.06f);

                // Clamp active directional light elevation to >= 15° so shadows never stretch infinitely flat or vanish
                Vector3 rawDir = useSun ? sunDir : moonDir;
                Vector3 clampedDir = new Vector3(rawDir.x, Mathf.Max(0.26f, rawDir.y), rawDir.z).normalized;
                SunLight.transform.rotation = Quaternion.LookRotation(-clampedDir, Vector3.up);
                SunLight.color = useSun ? sunCol : GamePalette.Hex("#9EB8EC");
                SunLight.intensity = sunIntensity * Mathf.Lerp(0.15f, 1f, handoffFade);
                SunLight.shadows = LightShadows.Soft;
                SunLight.shadowStrength = shadowStrength * Mathf.Lerp(0.25f, 1f, handoffFade);
                SunLight.shadowBias = 0.02f;
                SunLight.shadowNormalBias = 0.25f;
            }

            if (SkyMaterial != null)
            {
                SkyMaterial.SetColor("_TopColor", topCol);
                SkyMaterial.SetColor("_HorizonColor", horizonCol);
                SkyMaterial.SetColor("_BottomColor", fogCol * 0.6f);
                SkyMaterial.SetColor("_SunColor", sunCol);
                SkyMaterial.SetColor("_MoonColor", GamePalette.Hex("#DCE6FA"));
                SkyMaterial.SetVector("_SunDir", sunDir);
                SkyMaterial.SetVector("_MoonDir", moonDir);
                SkyMaterial.SetFloat("_NightFactor", nightFactor);
            }

            // Physically grounded 3-color Trilight ambient (Sky -> Horizon Equator -> Ground Bounce)
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambSky;
            RenderSettings.ambientEquatorColor = ambEquator;
            RenderSettings.ambientGroundColor = ambGround;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogCol;
            RenderSettings.fogDensity = Mathf.Lerp(0.0040f, 0.0082f, nightFactor);
        }
    }
}
