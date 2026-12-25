using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Marks a Plastic Stool, Folding Chair, or Bench as a seat that waiting customers
    /// can claim, walk to, and sit on while enjoying or waiting for their chai!
    /// </summary>
    public class SeatSpot : MonoBehaviour
    {
        public static readonly List<SeatSpot> AllSeats = new List<SeatSpot>();

        public float SeatHeight = 0.42f;
        public CustomerAgent Occupant { get; private set; }
        public bool IsAvailable => Occupant == null;

        private void OnEnable()
        {
            if (!AllSeats.Contains(this)) AllSeats.Add(this);
        }

        private void OnDisable()
        {
            AllSeats.Remove(this);
            Occupant = null;
        }

        public bool TryClaim(CustomerAgent cust)
        {
            if (Occupant != null && Occupant != cust) return false;
            Occupant = cust;
            return true;
        }

        public void Release(CustomerAgent cust)
        {
            if (Occupant == cust) Occupant = null;
        }

        public Vector3 GetSitWorldPos() => transform.position + Vector3.up * SeatHeight;

        public static SeatSpot FindNearestFree(Vector3 nearPos, float maxDist)
        {
            SeatSpot best = null;
            float bestD = maxDist;
            for (int i = 0; i < AllSeats.Count; i++)
            {
                var s = AllSeats[i];
                if (s == null || !s.IsAvailable) continue;
                var g = s.GetComponent<GrabbableItem>();
                if (g != null && g.IsHeld) continue; // don't sit on a stool while player is carrying it!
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
