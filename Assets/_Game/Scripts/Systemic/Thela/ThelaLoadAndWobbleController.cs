using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.Systemic
{
    public enum ThelaLoadState
    {
        Light,      // 0% - 85%: smooth push, cozy light clink
        Heavy,      // 85% - 100%: slower push, deeper creak & wobble
        Overloaded  // > 100%: visible cart sag, hilarious loud squeaks, comedy NPC heckling!
    }

    public enum WheelTier
    {
        WoodenSpoked = 0, // +0 kg bonus
        RubberCycle  = 1, // +35 kg bonus
        HeavyAuto    = 2  // +85 kg bonus
    }

    /// <summary>
    /// Manages the Thela's real-world Weight System, Wheel Capacity Upgrades, Overload Sag Comedy,
    /// and realistic spring-damper Motion Wobble + Rattle Audio whenever the cart moves!
    /// Zero Rigidbody explosions — every placed prop stays cleanly parented while its visual mesh jiggles.
    /// </summary>
    public class ThelaLoadAndWobbleController : MonoBehaviour
    {
        [Header("Chassis & Wheel Capacity")]
        public float BaseChassisMaxWeightKg = 65f; // Tier 1 Wooden Crate Cart
        public WheelTier InstalledWheels = WheelTier.WoodenSpoked;
        public Transform ChassisVisualRoot;
        public float OverloadSagMeters = 0.045f;

        [Header("Wobble Physics (Visual Spring-Damper)")]
        public float WobbleFrequency = 9.5f;
        public float MaxTiltDegrees = 6.5f;
        public float RoadBumpAmplitude = 0.008f;
        public float WobbleDamping = 6.0f;

        [Header("Audio Hooks (Optional)")]
        public AudioSource ClinkRattleAudio;
        public AudioSource WheelCreakAudio;

        public float CurrentWeightKg { get; private set; }
        public float MaxWeightKg => BaseChassisMaxWeightKg + GetWheelCapacityBonus(InstalledWheels);
        public float LoadRatio => MaxWeightKg > 0f ? CurrentWeightKg / MaxWeightKg : 0f;
        public ThelaLoadState LoadState { get; private set; } = ThelaLoadState.Light;

        public float PushSpeedMultiplier => LoadState switch
        {
            ThelaLoadState.Light      => 1.0f,
            ThelaLoadState.Heavy      => 0.78f,
            ThelaLoadState.Overloaded => 0.48f,
            _                         => 1.0f
        };

        public event Action<ThelaLoadState, float, float> OnLoadStateChanged;
        public event Action OnOverloadBumpComedy;

        private Vector3 _lastPos;
        private float _lastYaw;
        private Vector3 _smoothedAccel;
        private float _wobblePhase;
        private float _currentSag;
        private Vector3 _chassisBaseLocalPos;
        private float _comedyCooldown;

        private readonly List<PlaceableItem> _cachedItems = new List<PlaceableItem>();

        private void Start()
        {
            _lastPos = transform.position;
            _lastYaw = transform.eulerAngles.y;
            if (ChassisVisualRoot != null)
                _chassisBaseLocalPos = ChassisVisualRoot.localPosition;
            RecalculateLoad();
        }

        public static float GetWheelCapacityBonus(WheelTier tier)
        {
            return tier switch
            {
                WheelTier.RubberCycle => 35f,
                WheelTier.HeavyAuto   => 85f,
                _                     => 0f
            };
        }

        public void SetWheelTier(WheelTier newTier)
        {
            InstalledWheels = newTier;
            RecalculateLoad();
        }

        public void RecalculateLoad()
        {
            RefreshCachedItems();

            // Count ALL PlaceableItems on this cart (whether placed via FreePlaceSurface, SnapShelfSlot, or parented directly in Editor!)
            float weight = 0f;
            for (int i = 0; i < _cachedItems.Count; i++)
                weight += _cachedItems[i].GetTotalWeightKg();

            var shelves = GetComponentsInChildren<AttachableShelf>(true);
            for (int i = 0; i < shelves.Length; i++)
                weight += shelves[i].ShelfWeightKg;

            CurrentWeightKg = weight;
            var prev = LoadState;
            float ratio = LoadRatio;

            LoadState = ratio > 1.0f ? ThelaLoadState.Overloaded
                      : ratio > 0.85f ? ThelaLoadState.Heavy
                      : ThelaLoadState.Light;

            if (prev != LoadState)
                OnLoadStateChanged?.Invoke(LoadState, CurrentWeightKg, MaxWeightKg);
        }

        private void RefreshCachedItems()
        {
            _cachedItems.Clear();
            GetComponentsInChildren(false, _cachedItems);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0.0001f) return;

            Vector3 worldVel = (transform.position - _lastPos) / dt;
            Vector3 localVel = transform.InverseTransformDirection(worldVel);
            float speed = worldVel.magnitude;
            float yawRate = Mathf.DeltaAngle(_lastYaw, transform.eulerAngles.y) / dt;

            _lastPos = transform.position;
            _lastYaw = transform.eulerAngles.y;

            if (ChassisVisualRoot != null)
            {
                float targetSag = LoadState == ThelaLoadState.Overloaded ? -OverloadSagMeters : 0f;
                _currentSag = Mathf.Lerp(_currentSag, targetSag, dt * 5f);
                ChassisVisualRoot.localPosition = _chassisBaseLocalPos + new Vector3(0f, _currentSag, 0f);
            }

            float overloadMult = LoadState == ThelaLoadState.Overloaded ? 1.8f : (LoadState == ThelaLoadState.Heavy ? 1.25f : 1.0f);
            if (speed > 0.05f || Mathf.Abs(yawRate) > 1.5f)
            {
                _wobblePhase += dt * (WobbleFrequency + speed * 2.5f);
                float bump = Mathf.Sin(_wobblePhase) * Mathf.Clamp01(speed * 0.5f) * overloadMult;
                float pitchTilt = Mathf.Clamp(-localVel.z * 2.2f + bump * 2.5f, -MaxTiltDegrees, MaxTiltDegrees);
                float rollTilt = Mathf.Clamp(yawRate * 0.06f + Mathf.Cos(_wobblePhase * 0.7f) * bump * 2.0f, -MaxTiltDegrees, MaxTiltDegrees);
                Vector3 targetTilt = new Vector3(pitchTilt, 0f, rollTilt);
                _smoothedAccel = Vector3.Lerp(_smoothedAccel, targetTilt, dt * 12f);

                float bounceY = Mathf.Abs(Mathf.Sin(_wobblePhase * 1.4f)) * RoadBumpAmplitude * Mathf.Clamp01(speed * 0.6f) * overloadMult;
                ApplyWobbleToAll(_smoothedAccel, bounceY);
                UpdateMotionAudio(speed, overloadMult);

                if (LoadState == ThelaLoadState.Overloaded)
                {
                    _comedyCooldown -= dt;
                    if (_comedyCooldown <= 0f)
                    {
                        _comedyCooldown = 7.5f;
                        OnOverloadBumpComedy?.Invoke();
                    }
                }
            }
            else if (_smoothedAccel.sqrMagnitude > 0.001f)
            {
                _smoothedAccel = Vector3.Lerp(_smoothedAccel, Vector3.zero, dt * WobbleDamping);
                ApplyWobbleToAll(_smoothedAccel, 0f);
                UpdateMotionAudio(0f, 1f);
            }
        }

        private void ApplyWobbleToAll(Vector3 tiltEuler, float bounceY)
        {
            for (int i = _cachedItems.Count - 1; i >= 0; i--)
            {
                if (_cachedItems[i] == null) { _cachedItems.RemoveAt(i); continue; }
                _cachedItems[i].ApplyVisualWobble(tiltEuler, bounceY);
            }
        }

        private void UpdateMotionAudio(float speed, float overloadMult)
        {
            float intensity = Mathf.Clamp01(speed / 2.8f);
            if (ClinkRattleAudio != null)
            {
                ClinkRattleAudio.volume = intensity * Mathf.Clamp01(_cachedItems.Count / 6f) * 0.65f;
                ClinkRattleAudio.pitch = Mathf.Lerp(0.92f, 1.15f, intensity);
                if (intensity > 0.05f && !ClinkRattleAudio.isPlaying) ClinkRattleAudio.Play();
                else if (intensity <= 0.05f && ClinkRattleAudio.isPlaying) ClinkRattleAudio.Stop();
            }
            if (WheelCreakAudio != null)
            {
                WheelCreakAudio.volume = intensity * (LoadState == ThelaLoadState.Overloaded ? 0.9f : 0.35f);
                WheelCreakAudio.pitch = LoadState == ThelaLoadState.Overloaded ? 0.78f : 1.0f * overloadMult;
                if (intensity > 0.05f && !WheelCreakAudio.isPlaying) WheelCreakAudio.Play();
                else if (intensity <= 0.05f && WheelCreakAudio.isPlaying) WheelCreakAudio.Stop();
            }
        }

        public void ApplyLayoutPreset(ThelaLayoutPreset preset, FreePlaceSurface targetDeck)
        {
            if (preset == null || targetDeck == null) return;
            foreach (var entry in preset.Entries)
            {
                for (int i = 0; i < _cachedItems.Count; i++)
                {
                    var item = _cachedItems[i];
                    if (item != null && item.ItemId == entry.ItemId)
                    {
                        Vector3 worldPos = targetDeck.transform.TransformPoint(entry.LocalPosition);
                        Quaternion worldRot = targetDeck.transform.rotation * Quaternion.Euler(entry.LocalEuler);
                        targetDeck.PlaceItem(item, worldPos, worldRot);
                        break;
                    }
                }
            }
            RecalculateLoad();
        }
    }
}
