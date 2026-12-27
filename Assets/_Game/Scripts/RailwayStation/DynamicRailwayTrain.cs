using System;
using UnityEngine;

namespace ChaiThela.RailwayStation.Runtime
{
    public enum TrainLifecycleState
    {
        Cruising,
        Approaching,
        WaitingAtStation,
        Departing
    }

    /// <summary>
    /// Full lifecycle Indian Railways dynamic train controller running on a CircularTrackSpline.
    /// Features smooth kinematic braking into the platform, configurable station dwell timer,
    /// heavy slow departure acceleration, bogie-span curve articulation for every coach,
    /// wheelset rotation, gentle rail sway, and headlight beam pulsing.
    /// </summary>
    public class DynamicRailwayTrain : MonoBehaviour
    {
        [Serializable]
        public class ArticulatedCar
        {
            public Transform Root;
            public float CenterOffsetBehindHead;
            public float BogieHalfSpan = 6.8f;
            public Transform[] Wheelsets;
        }

        [Header("Identity & Route")]
        public string TrainName = "12951 Rajdhani Express";
        public int PlatformNumber = 1;
        public CircularTrackSpline Track;

        [Header("Physics & Schedule")]
        public float CruiseSpeed = 20f;
        public float ApproachTriggerDist = 175f;
        public float DepartClearDist = 145f;
        public float Acceleration = 1.65f;
        public float MaxBrakingDecel = 2.6f;
        public float DwellDuration = 40f;

        [Header("Initial State")]
        public TrainLifecycleState InitialState = TrainLifecycleState.Cruising;
        public float InitialDistanceOnTrack = 200f;
        public float InitialDwellRemaining = 25f;

        [Header("Articulated Rolling Stock")]
        public ArticulatedCar[] Cars;
        public Renderer HeadlightRenderer;

        public TrainLifecycleState CurrentState { get; private set; }
        public float CurrentSpeed { get; private set; }
        public float HeadDistance { get; private set; }
        public float DwellRemaining { get; private set; }

        public event Action<DynamicRailwayTrain> OnTrainArrived;
        public event Action<DynamicRailwayTrain> OnTrainDeparting;

        private float _wheelAngle;
        private float _swayPhase;
        private MaterialPropertyBlock _headlightMpb;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Start()
        {
            _headlightMpb = new MaterialPropertyBlock();
            CurrentState = InitialState;
            HeadDistance = Track != null ? Track.WrapDistance(InitialDistanceOnTrack) : InitialDistanceOnTrack;

            switch (InitialState)
            {
                case TrainLifecycleState.WaitingAtStation:
                    CurrentSpeed = 0f;
                    DwellRemaining = Mathf.Clamp(InitialDwellRemaining, 3f, DwellDuration);
                    if (Track != null) HeadDistance = Track.WrapDistance(Track.StationStopDistance);
                    break;
                case TrainLifecycleState.Approaching:
                    CurrentSpeed = CruiseSpeed * 0.65f;
                    break;
                case TrainLifecycleState.Departing:
                    CurrentSpeed = 3.5f;
                    break;
                default:
                    CurrentSpeed = CruiseSpeed;
                    break;
            }

            UpdateArticulatedCars(0f);
        }

        private void Update()
        {
            if (Track == null || Cars == null || Cars.Length == 0) return;

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            float distToStop = Track.ForwardDistance(HeadDistance, Track.StationStopDistance);

            switch (CurrentState)
            {
                case TrainLifecycleState.Cruising:
                {
                    CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, CruiseSpeed, Acceleration * dt);
                    HeadDistance = Track.WrapDistance(HeadDistance + CurrentSpeed * dt);
                    if (distToStop <= ApproachTriggerDist && distToStop > 2f)
                        CurrentState = TrainLifecycleState.Approaching;
                    break;
                }
                case TrainLifecycleState.Approaching:
                {
                    float remaining = Track.ForwardDistance(HeadDistance, Track.StationStopDistance);
                    if (remaining <= 0.35f || remaining > ApproachTriggerDist + 40f)
                    {
                        HeadDistance = Track.WrapDistance(Track.StationStopDistance);
                        CurrentSpeed = 0f;
                        DwellRemaining = DwellDuration;
                        CurrentState = TrainLifecycleState.WaitingAtStation;
                        OnTrainArrived?.Invoke(this);
                    }
                    else
                    {
                        // Exact kinematic braking curve: v = sqrt(2 * a * d)
                        float desiredDecel = (CurrentSpeed * CurrentSpeed) / Mathf.Max(1.0f, 2f * remaining);
                        float decel = Mathf.Clamp(desiredDecel, 0.65f, MaxBrakingDecel);
                        float targetV = Mathf.Sqrt(2f * Mathf.Min(1.35f, MaxBrakingDecel) * remaining);
                        CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, Mathf.Min(CruiseSpeed, targetV), decel * dt);
                        if (CurrentSpeed < 0.75f && remaining > 0.35f) CurrentSpeed = 0.75f;
                        float step = Mathf.Min(remaining, CurrentSpeed * dt);
                        HeadDistance = Track.WrapDistance(HeadDistance + step);
                    }
                    break;
                }
                case TrainLifecycleState.WaitingAtStation:
                {
                    CurrentSpeed = 0f;
                    DwellRemaining -= dt;
                    if (DwellRemaining <= 0f)
                    {
                        DwellRemaining = 0f;
                        CurrentState = TrainLifecycleState.Departing;
                        OnTrainDeparting?.Invoke(this);
                    }
                    break;
                }
                case TrainLifecycleState.Departing:
                {
                    // Heavy slow start ramping up smoothly
                    float rampFactor = Mathf.Lerp(0.45f, 1.0f, Mathf.Clamp01(CurrentSpeed / 6f));
                    CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, CruiseSpeed, Acceleration * rampFactor * dt);
                    HeadDistance = Track.WrapDistance(HeadDistance + CurrentSpeed * dt);
                    float distSinceStop = Track.ForwardDistance(Track.StationStopDistance, HeadDistance);
                    if (distSinceStop >= DepartClearDist)
                        CurrentState = TrainLifecycleState.Cruising;
                    break;
                }
            }

            UpdateArticulatedCars(dt);
            UpdateHeadlightGlow();
        }

        private void UpdateArticulatedCars(float dt)
        {
            _wheelAngle += (CurrentSpeed / 0.52f) * Mathf.Rad2Deg * dt;
            _swayPhase += dt * (2.5f + CurrentSpeed * 0.25f);
            float swayAmp = Mathf.Clamp01(CurrentSpeed / CruiseSpeed) * 0.38f;

            for (int i = 0; i < Cars.Length; i++)
            {
                var car = Cars[i];
                if (car.Root == null) continue;

                float centerDist = HeadDistance - car.CenterOffsetBehindHead;
                Track.Evaluate(centerDist + car.BogieHalfSpan, out Vector3 frontBogie, out _);
                Track.Evaluate(centerDist - car.BogieHalfSpan, out Vector3 rearBogie, out _);

                Vector3 mid = (frontBogie + rearBogie) * 0.5f;
                Vector3 fwd = (frontBogie - rearBogie);
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 1e-4f)
                    Track.Evaluate(centerDist, out _, out fwd);
                fwd.Normalize();

                float rollDeg = Mathf.Sin(_swayPhase + i * 1.15f) * swayAmp;
                car.Root.position = mid;
                car.Root.rotation = Quaternion.LookRotation(fwd, Vector3.up) * Quaternion.Euler(0f, 0f, rollDeg);

                if (car.Wheelsets != null)
                {
                    for (int w = 0; w < car.Wheelsets.Length; w++)
                    {
                        if (car.Wheelsets[w] != null)
                            car.Wheelsets[w].localRotation = Quaternion.Euler(_wheelAngle, 0f, 0f);
                    }
                }
            }
        }

        private void UpdateHeadlightGlow()
        {
            if (HeadlightRenderer == null || _headlightMpb == null) return;
            float intensity = CurrentState == TrainLifecycleState.WaitingAtStation
                ? 1.4f
                : (CurrentState == TrainLifecycleState.Approaching || CurrentState == TrainLifecycleState.Departing
                    ? 4.2f + Mathf.Sin(Time.time * 5.5f) * 0.6f
                    : 3.4f);
            _headlightMpb.SetColor(EmissionColorId, new Color(1.0f, 0.94f, 0.80f) * intensity);
            HeadlightRenderer.SetPropertyBlock(_headlightMpb);
        }

        public Vector3 GetLocomotiveWorldPosition()
        {
            if (Cars != null && Cars.Length > 0 && Cars[0].Root != null)
                return Cars[0].Root.position;
            return transform.position;
        }

        public Vector3 GetLocomotiveForward()
        {
            if (Cars != null && Cars.Length > 0 && Cars[0].Root != null)
                return Cars[0].Root.forward;
            return transform.forward;
        }

        public float GetEtaSeconds()
        {
            if (Track == null) return 0f;
            if (CurrentState == TrainLifecycleState.WaitingAtStation) return DwellRemaining;
            float dist = Track.ForwardDistance(HeadDistance, Track.StationStopDistance);
            float avgSpd = Mathf.Max(5f, CurrentState == TrainLifecycleState.Approaching ? CurrentSpeed * 0.6f : CruiseSpeed * 0.88f);
            return dist / avgSpd;
        }

        public string GetHudStatusLine()
        {
            int kmh = Mathf.RoundToInt(CurrentSpeed * 3.6f);
            switch (CurrentState)
            {
                case TrainLifecycleState.WaitingAtStation:
                    return $"PF{PlatformNumber}  {TrainName}  [BOARDING — Departs in {Mathf.CeilToInt(DwellRemaining)}s]";
                case TrainLifecycleState.Approaching:
                    return $"PF{PlatformNumber}  {TrainName}  [ARRIVING ({kmh} km/h) — ETA {Mathf.CeilToInt(GetEtaSeconds())}s]";
                case TrainLifecycleState.Departing:
                    return $"PF{PlatformNumber}  {TrainName}  [DEPARTING ({kmh} km/h)]";
                default:
                    return $"PF{PlatformNumber}  {TrainName}  [ON LOOP ({kmh} km/h) — Next ETA {Mathf.CeilToInt(GetEtaSeconds())}s]";
            }
        }
    }
}
