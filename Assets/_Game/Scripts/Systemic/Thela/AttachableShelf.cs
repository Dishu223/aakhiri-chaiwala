using UnityEngine;

namespace ChaiThela.Systemic
{
    /// <summary>
    /// Modular Single Big Shelf or Multi-Tier Small Shelf attached to a ThelaFrameBay.
    /// Tracks occupied slots and exclusive DisplayCase lockouts so nothing ever overlaps!
    /// </summary>
    public class AttachableShelf : MonoBehaviour
    {
        public string ShelfId = "shelf_small_riser";
        public string DisplayName = "Small Steel Shelf";
        public float ShelfWeightKg = 2.5f;
        public SnapShelfSlot[] Slots;

        private void Awake()
        {
            if (Slots == null || Slots.Length == 0)
                Slots = GetComponentsInChildren<SnapShelfSlot>(true);
        }

        public bool HasAnyOccupiedSlots()
        {
            if (Slots == null) return false;
            for (int i = 0; i < Slots.Length; i++)
                if (Slots[i] != null && !Slots[i].IsEmpty) return true;
            return false;
        }

        public bool HasExclusiveOccupant()
        {
            if (Slots == null) return false;
            for (int i = 0; i < Slots.Length; i++)
                if (Slots[i] != null && Slots[i].ExclusiveForDisplayCase && !Slots[i].IsEmpty) return true;
            return false;
        }

        public float ComputeTotalWeightKg()
        {
            float total = ShelfWeightKg;
            if (Slots == null) return total;
            for (int i = 0; i < Slots.Length; i++)
            {
                if (Slots[i] != null && !Slots[i].IsEmpty)
                    total += Slots[i].Occupant.GetTotalWeightKg();
            }
            return total;
        }
    }
}
