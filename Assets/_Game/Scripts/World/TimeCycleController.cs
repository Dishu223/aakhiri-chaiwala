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

        private float _lastAppliedHour = -999f;

        private static readonly Color ColDawnTop      = GamePalette.Hex("#354A75");
        private static readonly Color ColMorningTop   = GamePalette.Hex("#3E70A8");
        private static readonly Color ColDawnHoriz    = GamePalette.Hex("#F7A668");
        private static readonly Color ColMorningHoriz = GamePalette.Hex("#F4DCBA");
        private static readonly Color ColDawnSun      = GamePalette.Hex("#FFB673");
        private static readonly Color ColMorningSun   = GamePalette.Hex("#FFF0CF");
        private static readonly Color ColDawnFog      = GamePalette.Hex("#D9A682");
        private static readonly Color ColMorningFog   = GamePalette.Hex("#DFD2BE");
        private static readonly Color ColDawnAmb      = GamePalette.Hex("#7D7690");
        private static readonly Color ColMorningAmb   = GamePalette.Hex("#8E9AAF");

        private static readonly Color ColDayTop       = GamePalette.Hex("#3A73AD");
        private static readonly Color ColDayHoriz     = GamePalette.Hex("#F0DEC2");
        private static readonly Color ColDaySun       = GamePalette.Hex("#FFF1D0");
        private static readonly Color ColDayFog       = GamePalette.Hex("#E3D5BD");
        private static readonly Color ColDayAmb       = GamePalette.Hex("#99A5B8");

        private static readonly Color ColDuskEndTop   = GamePalette.Hex("#1F2A4D");
        private static readonly Color ColDuskStartH   = GamePalette.Hex("#F5C17A");
        private static readonly Color ColDuskEndH     = GamePalette.Hex("#E06D4C");
        private static readonly Color ColDuskStartSun = GamePalette.Hex("#FFDA94");
        private static readonly Color ColDuskEndSun   = GamePalette.Hex("#FF8A4C");
        private static readonly Color ColDuskStartFog = GamePalette.Hex("#E0B387");
        private static readonly Color ColDuskEndFog   = GamePalette.Hex("#3A314A");
        private static readonly Color ColDuskStartAmb = GamePalette.Hex("#8F8291");
        private static readonly Color ColDuskEndAmb   = GamePalette.Hex("#3B3A57");

        private static readonly Color ColNightTop     = GamePalette.Hex("#0E1428");
        private static readonly Color ColNightHoriz   = GamePalette.Hex("#212642");
        private static readonly Color ColNightSun     = GamePalette.Hex("#8FA4D6");
        private static readonly Color ColNightFog     = GamePalette.Hex("#1A1F33");
        private static readonly Color ColNightAmb     = GamePalette.Hex("#262B45");
        private static readonly Color ColMoonLight    = GamePalette.Hex("#9EB4E4");
        private static readonly Color ColMoonSky      = GamePalette.Hex("#DCE6FA");

        private static readonly int IdTopColor     = Shader.PropertyToID("_TopColor");
        private static readonly int IdHorizonColor = Shader.PropertyToID("_HorizonColor");
        private static readonly int IdBottomColor  = Shader.PropertyToID("_BottomColor");
        private static readonly int IdSunColor     = Shader.PropertyToID("_SunColor");
        private static readonly int IdMoonColor    = Shader.PropertyToID("_MoonColor");
        private static readonly int IdSunDir       = Shader.PropertyToID("_SunDir");
        private static readonly int IdMoonDir      = Shader.PropertyToID("_MoonDir");
        private static readonly int IdNightFactor  = Shader.PropertyToID("_NightFactor");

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
            if (Mathf.Abs(timeOfDayHours - _lastAppliedHour) >= 0.004f)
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
            _lastAppliedHour = t;

            float angleRad = ((t - 6f) / 24f) * Mathf.PI * 2f;
            Vector3 sunDir = new Vector3(Mathf.Cos(angleRad), Mathf.Sin(angleRad), -0.32f).normalized;
            Vector3 moonDir = -sunDir;

            float nightFactor = Mathf.Clamp01(Mathf.InverseLerp(0.12f, -0.20f, sunDir.y));

            Color topCol, horizonCol, sunCol, fogCol, ambCol;
            float sunIntensity;

            if (t >= 5.5f && t < 8.5f)
            {
                float k = Mathf.InverseLerp(5.5f, 8.5f, t);
                topCol = Color.Lerp(ColDawnTop, ColMorningTop, k);
                horizonCol = Color.Lerp(ColDawnHoriz, ColMorningHoriz, k);
                sunCol = Color.Lerp(ColDawnSun, ColMorningSun, k);
                sunIntensity = Mathf.Lerp(0.75f, 1.35f, k);
                fogCol = Color.Lerp(ColDawnFog, ColMorningFog, k);
                ambCol = Color.Lerp(ColDawnAmb, ColMorningAmb, k);
            }
            else if (t >= 8.5f && t < 15.8f)
            {
                topCol = ColDayTop;
                horizonCol = ColDayHoriz;
                sunCol = ColDaySun;
                sunIntensity = 1.45f;
                fogCol = ColDayFog;
                ambCol = ColDayAmb;
            }
            else if (t >= 15.8f && t < 19.3f)
            {
                float k = Mathf.InverseLerp(15.8f, 19.3f, t);
                topCol = Color.Lerp(ColDayTop, ColDuskEndTop, k);
                horizonCol = Color.Lerp(ColDuskStartH, ColDuskEndH, k);
                sunCol = Color.Lerp(ColDuskStartSun, ColDuskEndSun, k);
                sunIntensity = Mathf.Lerp(1.35f, 0.35f, k);
                fogCol = Color.Lerp(ColDuskStartFog, ColDuskEndFog, k);
                ambCol = Color.Lerp(ColDuskStartAmb, ColDuskEndAmb, k);
            }
            else
            {
                topCol = ColNightTop;
                horizonCol = ColNightHoriz;
                sunCol = ColNightSun;
                sunIntensity = 0.28f;
                fogCol = ColNightFog;
                ambCol = ColNightAmb;
            }

            if (SunLight != null)
            {
                Vector3 activeLightDir = sunDir.y >= 0f ? sunDir : moonDir;
                SunLight.transform.rotation = Quaternion.LookRotation(-activeLightDir, Vector3.up);
                SunLight.color = sunDir.y >= 0f ? sunCol : ColMoonLight;
                SunLight.intensity = sunIntensity;
            }

            if (SkyMaterial != null)
            {
                SkyMaterial.SetColor(IdTopColor, topCol);
                SkyMaterial.SetColor(IdHorizonColor, horizonCol);
                SkyMaterial.SetColor(IdBottomColor, fogCol * 0.6f);
                SkyMaterial.SetColor(IdSunColor, sunCol);
                SkyMaterial.SetColor(IdMoonColor, ColMoonSky);
                SkyMaterial.SetVector(IdSunDir, sunDir);
                SkyMaterial.SetVector(IdMoonDir, moonDir);
                SkyMaterial.SetFloat(IdNightFactor, nightFactor);
            }

            RenderSettings.ambientLight = ambCol;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogCol;
            RenderSettings.fogDensity = IsNight ? 0.010f : 0.0052f;
        }
    }
}
