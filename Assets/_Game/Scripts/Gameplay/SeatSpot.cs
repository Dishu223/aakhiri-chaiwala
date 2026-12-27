using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Marks a Plastic Stool, Folding Chair, or Bench as a valid customer seat.
    /// Strict single-occupant + 0.85m proximity exclusion guarantees 2 people NEVER sit on the same spot
    /// (even if two stools/chairs are placed right next to or on top of each other).
    /// </summary>
    public class SeatSpot : MonoBehaviour
    {
        public static readonly List<SeatSpot> AllSeats = new List<SeatSpot>();

        public float SeatHeight = 0.42f;
        public CustomerAgent Occupant { get; private set; }
        public bool IsAvailable => Occupant == null && IsValidlyPlaced() && !HasNearbyOccupiedSeat(null);

        private void OnEnable()
        {
            if (!AllSeats.Contains(this)) AllSeats.Add(this);
        }

        private void OnDisable()
        {
            if (Occupant != null) Occupant.KnockOffSeat(transform.position);
            AllSeats.Remove(this);
            Occupant = null;
        }

        public bool IsValidlyPlaced()
        {
            var g = GetComponent<GrabbableItem>();
            if (g != null && g.IsHeld) return false;
            if (Vector3.Dot(transform.up, Vector3.up) < 0.85f) return false;
            if (transform.position.y > 0.38f || transform.position.y < -0.15f) return false;
            return true;
        }

        /// <summary>
        /// Prevents 2 customers from sitting on top of each other if two SeatSpots overlap or sit within 0.85m.
        /// </summary>
        public bool HasNearbyOccupiedSeat(CustomerAgent requester)
        {
            Vector2 myXZ = new Vector2(transform.position.x, transform.position.z);
            for (int i = 0; i < AllSeats.Count; i++)
            {
                var other = AllSeats[i];
                if (other == null || other == this) continue;
                if (other.Occupant == null || other.Occupant == requester) continue;
                Vector2 otherXZ = new Vector2(other.transform.position.x, other.transform.position.z);
                if (Vector2.Distance(myXZ, otherXZ) < 0.85f)
                    return true;
            }
            return false;
        }

        public bool TryClaim(CustomerAgent cust)
        {
            if (cust == null || !IsValidlyPlaced()) return false;
            if (Occupant != null && Occupant != cust) return false;
            if (HasNearbyOccupiedSeat(cust)) return false;
            Occupant = cust;
            return true;
        }

        public void Release(CustomerAgent cust)
        {
            if (Occupant == cust) Occupant = null;
        }

        public void ForceEvictOccupant(Vector3 fromPos)
        {
            if (Occupant == null) return;
            var victim = Occupant;
            Occupant = null;
            victim.KnockOffSeat(fromPos);
        }

        public Vector3 GetSitWorldPos() => transform.position + Vector3.up * SeatHeight;

        public static SeatSpot FindNearestFree(Vector3 nearPos, float maxDist, CustomerAgent requester = null)
        {
            SeatSpot best = null;
            float bestD = maxDist;
            for (int i = 0; i < AllSeats.Count; i++)
            {
                var s = AllSeats[i];
                if (s == null || s.Occupant != null || !s.IsValidlyPlaced() || s.HasNearbyOccupiedSeat(requester))
                    continue;
                float d = Vector3.Distance(s.transform.position, nearPos);
                if (d < bestD)
                {
                    bestD = d;
                    best = s;
                }
            }
            return best;
        }
    }
}
