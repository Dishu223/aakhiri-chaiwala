using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Marks a Plastic Stool, Folding Chair, or Bench as a valid customer seat.
    /// Strict ground & upright placement checks guarantee customers NEVER sit in midair
    /// or on a tipped/held stool — and knocking a seat out from under someone makes them fall & flee!
    /// Optimized: caches GrabbableItem in Awake() and uses sqrMagnitude in FindNearestFree().
    /// </summary>
    public class SeatSpot : MonoBehaviour
    {
        public static readonly List<SeatSpot> AllSeats = new List<SeatSpot>();

        public float SeatHeight = 0.42f;
        public CustomerAgent Occupant { get; private set; }
        public bool IsAvailable => Occupant == null && IsValidlyPlaced();

        private GrabbableItem _grabbable;

        private void Awake()
        {
            _grabbable = GetComponent<GrabbableItem>();
        }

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
            if (_grabbable != null && _grabbable.IsHeld) return false;
            // Must be upright (not tipped sideways or upside down!)
            if (Vector3.Dot(transform.up, Vector3.up) < 0.85f) return false;
            // Must be resting cleanly near sidewalk/road level (never floating in midair or atop thela!)
            if (transform.position.y > 0.38f || transform.position.y < -0.15f) return false;
            return true;
        }

        public bool TryClaim(CustomerAgent cust)
        {
            if (!IsValidlyPlaced()) return false;
            if (Occupant != null && Occupant != cust) return false;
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

        public static SeatSpot FindNearestFree(Vector3 nearPos, float maxDist)
        {
            SeatSpot best = null;
            float bestDSqr = maxDist * maxDist;
            for (int i = 0; i < AllSeats.Count; i++)
            {
                var s = AllSeats[i];
                if (s == null || !s.IsAvailable) continue;
                float dSqr = (s.transform.position - nearPos).sqrMagnitude;
                if (dSqr < bestDSqr)
                {
                    bestDSqr = dSqr;
                    best = s;
                }
            }
            return best;
        }
    }
}
