using System;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;

namespace ChaiThela.World
{
    /// <summary>
    /// Real-time Indian day/night cycle shifting our ChaiDusk/SkyGradient skybox, sun angle,
    /// directional light warmth, indigo shadow fog, streetlights, and customer rush intensity.
    /// </summary>
    public class TimeCycleController : MonoBehaviour
    {
        public static TimeCycleController Instance { get; private set; }

        [Header("Clock Settings")]
        [SerializeField] private int startDay = 1;
        [SerializeField] [Range(0f, 24f)] private float timeOfDayHours = 16.5f; // Starts in gorgeous golden afternoon!
        [SerializeField] private float inGameMinutesPerRealSecond = 1.6f; // ~15 real mins per day

        [Header("Scene References")]
        public Light SunLight;
        public Material SkyMaterial;

        public int CurrentDay { get; private set; }
        public float Hours => timeOfDayHours;
        public bool IsNight => timeOfDayHours < 6f || timeOfDayHours >= 19.2f;

        public event Action<int> OnNewDay;

        private float _prevScale = 1.6f;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            CurrentDay = startDay;
            _prevScale = inGameMinutesPerRealSecond;
        }

        private void Update()
        {
            timeOfDayHours += (Time.deltaTime * inGameMinutesPerRealSecond) / 60f;
            if (timeOfDayHours >= 24f)
            {
                timeOfDayHours -= 24f;
                CurrentDay++;
                EconomyDomain.Instance?.EndOfDaySettlement();
                OnNewDay?.Invoke(CurrentDay);
            }
            ApplyLighting();
        }

        public void SetTimeSpeed(float minutesPerSec)
        {
            inGameMinutesPerRealSecond = Mathf.Max(0f, minutesPerSec);
            _prevScale = inGameMinutesPerRealSecond;
        }

        public void SleepToDawn()
        {
            if (timeOfDayHours >= 5.5f)
            {
                CurrentDay++;
                EconomyDomain.Instance?.EndOfDaySettlement();
                OnNewDay?.Invoke(CurrentDay);
            }
            timeOfDayHours = 6.0f;
            ApplyLighting();
            EconomyDomain.Instance?.RaiseToast($"Day {CurrentDay} · Subah ho gayi! Fresh dawn rush.", GamePalette.UiBrass);
        }

        public void JumpToGoldenHour()
        {
            timeOfDayHours = 17.6f;
            ApplyLighting();
        }

        public void JumpToNight()
        {
            timeOfDayHours = 21.0f;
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
            if (timeOfDayHours < 7.5f) return "Dawn";
            if (timeOfDayHours < 10.5f) return "Morning Rush";
            if (timeOfDayHours < 16.0f) return "Afternoon";
            if (timeOfDayHours < 19.2f) return "Golden Dusk";
            return "Quiet Night";
        }

        public float GetCustomerDemandMultiplier()
        {
            if (timeOfDayHours >= 7.5f && timeOfDayHours < 10.5f) return 1.55f;
            if (timeOfDayHours >= 16.5f && timeOfDayHours < 19.8f) return 1.75f;
            if (timeOfDayHours >= 10.5f && timeOfDayHours < 16.5f) return 0.90f;
            return 0.35f; // least customers at night!
        }

        public void ApplyLighting()
        {
            float t = timeOfDayHours;
            float sunElev = Mathf.Sin((t - 6f) / 12f * Mathf.PI); // +1 noon, 0 horizon, -1 midnight
            float sunYaw = Mathf.Lerp(-65f, 115f, Mathf.InverseLerp(5f, 20f, t));
            float pitch = Mathf.Lerp(-12f, 56f, Mathf.Clamp01(sunElev));

            Color topCol, horizonCol, sunCol, fogCol, ambCol;
            float sunIntensity;

            if (t >= 6f && t < 8.5f)
            {
                float k = Mathf.InverseLerp(6f, 8.5f, t);
                topCol = Color.Lerp(GamePalette.Hex("#354A75"), GamePalette.Hex("#3E70A8"), k);
                horizonCol = Color.Lerp(GamePalette.Hex("#F7A668"), GamePalette.Hex("#F4DCBA"), k);
                sunCol = Color.Lerp(GamePalette.Hex("#FFB673"), GamePalette.Hex("#FFF0CF"), k);
                sunIntensity = Mathf.Lerp(0.85f, 1.35f, k);
                fogCol = Color.Lerp(GamePalette.Hex("#D9A682"), GamePalette.Hex("#DFD2BE"), k);
                ambCol = Color.Lerp(GamePalette.Hex("#7D7690"), GamePalette.Hex("#8E9AAF"), k);
            }
            else if (t >= 8.5f && t < 15.8f)
            {
                topCol = GamePalette.Hex("#3A73AD");
                horizonCol = GamePalette.Hex("#F0DEC2");
                sunCol = GamePalette.Hex("#FFF1D0");
                sunIntensity = 1.45f;
                fogCol = GamePalette.Hex("#E3D5BD");
                ambCol = GamePalette.Hex("#99A5B8");
            }
            else if (t >= 15.8f && t < 19.3f)
            {
                float k = Mathf.InverseLerp(15.8f, 19.3f, t);
                topCol = Color.Lerp(GamePalette.Hex("#3A73AD"), GamePalette.Hex("#1F2A4D"), k);
                horizonCol = Color.Lerp(GamePalette.Hex("#F5C17A"), GamePalette.Hex("#E06D4C"), k);
                sunCol = Color.Lerp(GamePalette.Hex("#FFDA94"), GamePalette.Hex("#FF8A4C"), k);
                sunIntensity = Mathf.Lerp(1.35f, 0.35f, k);
                fogCol = Color.Lerp(GamePalette.Hex("#E0B387"), GamePalette.Hex("#473B57"), k);
                ambCol = Color.Lerp(GamePalette.Hex("#8F8291"), GamePalette.Hex("#3B3A57"), k);
            }
            else
            {
                topCol = GamePalette.Hex("#10162B");
                horizonCol = GamePalette.Hex("#262B47");
                sunCol = GamePalette.Hex("#8FA4D6");
                sunIntensity = 0.24f;
                fogCol = GamePalette.Hex("#1E2238");
                ambCol = GamePalette.Hex("#262A42");
            }

            if (SunLight != null)
            {
                SunLight.transform.rotation = Quaternion.Euler(Mathf.Max(6f, pitch), sunYaw, 0f);
                SunLight.color = sunCol;
                SunLight.intensity = sunIntensity;
            }

            if (SkyMaterial != null)
            {
                SkyMaterial.SetColor("_TopColor", topCol);
                SkyMaterial.SetColor("_HorizonColor", horizonCol);
                SkyMaterial.SetColor("_BottomColor", fogCol * 0.6f);
                SkyMaterial.SetColor("_SunColor", sunCol);
                if (SunLight != null)
                    SkyMaterial.SetVector("_SunDir", -SunLight.transform.forward);
            }

            RenderSettings.ambientLight = ambCol;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogCol;
            RenderSettings.fogDensity = IsNight ? 0.011f : 0.0055f;
        }
    }
}
