using System;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;

namespace ChaiThela.World
{
    /// <summary>
    /// Real-time Indian day/night cycle with a true East-Up-West sun arc,
    /// opposite-side moonrise + subtle night stars, fog, ambient tint, and rush multipliers.
    /// </summary>
    public class TimeCycleController : MonoBehaviour
    {
        public static TimeCycleController Instance { get; private set; }

        [Header("Clock Settings")]
        [SerializeField] private int startDay = 1;
        [SerializeField] [Range(0f, 24f)] private float timeOfDayHours = 16.5f;
        [SerializeField] private float inGameMinutesPerRealSecond = 1.6f;

        [Header("Scene References")]
        public Light SunLight;
        public Material SkyMaterial;

        public int CurrentDay { get; private set; }
        public float Hours => timeOfDayHours;
        public bool IsNight => timeOfDayHours < 5.5f || timeOfDayHours >= 19.2f;

        public event Action<int> OnNewDay;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            CurrentDay = startDay;
        }

        private void Update()
        {
            if (EconomyDomain.Instance != null && EconomyDomain.Instance.FreezeWorldTime)
                return;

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

        public void SetTimeSpeed(float minutesPerSec) => inGameMinutesPerRealSecond = Mathf.Max(0f, minutesPerSec);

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
            if (timeOfDayHours < 5.0f) return "Late Night";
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
            return 0.35f;
        }

        public void ApplyLighting()
        {
            float t = timeOfDayHours;

            // True 360-degree vertical solar arc:
            // 6 AM = East (+X, Y=0) -> 12 PM = Overhead (Y=+1) -> 6 PM = West (-X, Y=0) -> 12 AM = Below (Y=-1)
            float angleRad = ((t - 6f) / 24f) * Mathf.PI * 2f;
            Vector3 sunDir = new Vector3(Mathf.Cos(angleRad), Mathf.Sin(angleRad), -0.32f).normalized;
            Vector3 moonDir = -sunDir; // Exact opposite side of the sky!

            float nightFactor = Mathf.Clamp01(Mathf.InverseLerp(0.12f, -0.20f, sunDir.y));

            Color topCol, horizonCol, sunCol, fogCol, ambCol;
            float sunIntensity;

            if (t >= 5.5f && t < 8.5f)
            {
                float k = Mathf.InverseLerp(5.5f, 8.5f, t);
                topCol = Color.Lerp(GamePalette.Hex("#354A75"), GamePalette.Hex("#3E70A8"), k);
                horizonCol = Color.Lerp(GamePalette.Hex("#F7A668"), GamePalette.Hex("#F4DCBA"), k);
                sunCol = Color.Lerp(GamePalette.Hex("#FFB673"), GamePalette.Hex("#FFF0CF"), k);
                sunIntensity = Mathf.Lerp(0.75f, 1.35f, k);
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
                fogCol = Color.Lerp(GamePalette.Hex("#E0B387"), GamePalette.Hex("#3A314A"), k);
                ambCol = Color.Lerp(GamePalette.Hex("#8F8291"), GamePalette.Hex("#3B3A57"), k);
            }
            else
            {
                topCol = GamePalette.Hex("#0E1428");
                horizonCol = GamePalette.Hex("#212642");
                sunCol = GamePalette.Hex("#8FA4D6");
                sunIntensity = 0.28f;
                fogCol = GamePalette.Hex("#1A1F33");
                ambCol = GamePalette.Hex("#262B45");
            }

            if (SunLight != null)
            {
                Vector3 activeLightDir = sunDir.y >= 0f ? sunDir : moonDir;
                SunLight.transform.rotation = Quaternion.LookRotation(-activeLightDir, Vector3.up);
                SunLight.color = sunDir.y >= 0f ? sunCol : GamePalette.Hex("#9EB4E4");
                SunLight.intensity = sunIntensity;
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

            RenderSettings.ambientLight = ambCol;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogCol;
            RenderSettings.fogDensity = IsNight ? 0.010f : 0.0052f;
        }
    }
}
