using UnityEngine;

namespace ChaiThela.RailwayStation.Runtime
{
    /// <summary>
    /// Analytical closed stadium-loop railway track spline:
    /// - South straight through the station: Z = StationTrackZ, X in [-HalfStraightLength, +HalfStraightLength]
    /// - East semicircle: centered at (+HalfStraightLength, RailTopY, LoopCenterZ) with radius R
    /// - North return straight: Z = LoopCenterZ + R, X in [+HalfStraightLength, -HalfStraightLength]
    /// - West semicircle: centered at (-HalfStraightLength, RailTopY, LoopCenterZ) with radius R
    /// </summary>
    public class CircularTrackSpline : MonoBehaviour
    {
        [Header("Stadium Loop Geometry (Meters)")]
        public string TrackLabel = "PF1 Up-Express";
        public int PlatformNumber = 1;
        public float HalfStraightLength = 200f;
        public float StationTrackZ = 2.40f;
        public float LoopCenterZ = 124.20f;
        public float RailTopY = 0.572f;
        public bool ReverseDirection = false;

        /// <summary>Distance along the loop where the train head stops at the station platform.</summary>
        public float StationStopDistance = 200f;

        public float Radius => Mathf.Max(20f, LoopCenterZ - StationTrackZ);
        public float StraightLength => HalfStraightLength * 2f;
        public float ArcLength => Mathf.PI * Radius;
        public float TotalLength => StraightLength * 2f + ArcLength * 2f;

        public float WrapDistance(float d)
        {
            float len = TotalLength;
            if (len <= 0.001f) return 0f;
            float r = d % len;
            return r < 0f ? r + len : r;
        }

        /// <summary>Positive forward distance along travel direction from 'fromDist' to 'toDist'.</summary>
        public float ForwardDistance(float fromDist, float toDist)
        {
            float len = TotalLength;
            float a = WrapDistance(fromDist);
            float b = WrapDistance(toDist);
            float diff = b - a;
            if (diff < 0f) diff += len;
            return diff;
        }

        /// <summary>
        /// Evaluates world position and unit forward tangent at travel distance 'dist'.
        /// Travel distance always increases in the train's forward direction.
        /// </summary>
        public void Evaluate(float dist, out Vector3 position, out Vector3 tangent)
        {
            float len = TotalLength;
            float s = WrapDistance(dist);
            if (ReverseDirection)
                s = WrapDistance(len - s);

            EvaluateCounterClockwise(s, out position, out tangent);
            if (ReverseDirection)
                tangent = -tangent;
        }

        private void EvaluateCounterClockwise(float s, out Vector3 pos, out Vector3 tan)
        {
            float L = StraightLength;
            float R = Radius;
            float A = ArcLength;
            float y = RailTopY;

            // Segment 0: South station straight (-HalfStraight -> +HalfStraight along +X)
            if (s < L)
            {
                float x = -HalfStraightLength + s;
                pos = new Vector3(x, y, StationTrackZ);
                tan = Vector3.right;
                return;
            }
            s -= L;

            // Segment 1: East semicircle (angle -pi/2 -> +pi/2)
            if (s < A)
            {
                float theta = -Mathf.PI * 0.5f + (s / R);
                float cx = HalfStraightLength;
                float cz = LoopCenterZ;
                pos = new Vector3(cx + Mathf.Cos(theta) * R, y, cz + Mathf.Sin(theta) * R);
                tan = new Vector3(-Mathf.Sin(theta), 0f, Mathf.Cos(theta)).normalized;
                return;
            }
            s -= A;

            // Segment 2: North return straight (+HalfStraight -> -HalfStraight along -X)
            if (s < L)
            {
                float x = HalfStraightLength - s;
                pos = new Vector3(x, y, LoopCenterZ + R);
                tan = Vector3.left;
                return;
            }
            s -= L;

            // Segment 3: West semicircle (angle +pi/2 -> +3pi/2)
            {
                float theta = Mathf.PI * 0.5f + (s / R);
                float cx = -HalfStraightLength;
                float cz = LoopCenterZ;
                pos = new Vector3(cx + Mathf.Cos(theta) * R, y, cz + Mathf.Sin(theta) * R);
                tan = new Vector3(-Mathf.Sin(theta), 0f, Mathf.Cos(theta)).normalized;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = PlatformNumber == 1 ? new Color(1f, 0.55f, 0.15f)
                        : PlatformNumber == 2 ? new Color(0.25f, 0.85f, 1f)
                        : new Color(0.45f, 1f, 0.45f);
            int steps = 120;
            float total = TotalLength;
            Evaluate(0f, out Vector3 prev, out _);
            for (int i = 1; i <= steps; i++)
            {
                Evaluate(total * i / steps, out Vector3 cur, out _);
                Gizmos.DrawLine(prev + Vector3.up * 0.3f, cur + Vector3.up * 0.3f);
                prev = cur;
            }
            Evaluate(StationStopDistance, out Vector3 stopPos, out _);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(stopPos + Vector3.up * 1.2f, 1.8f);
        }
    }
}
