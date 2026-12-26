using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.Systemic
{
    /// <summary>
    /// Open flat placement surface (e.g., Thela open deck, side-wing extensions, or the top of a big plate
    /// where you can freely place small chutney katoris alongside poha/bread pakoda!).
    /// Zero forced slot restrictions — anything within MaxAllowedSize fits anywhere physically clear.
    /// </summary>
    public class FreePlaceSurface : MonoBehaviour
    {
        public string SurfaceName = "Thela Open Deck";
        public ItemSizeTier MaxAllowedSize = ItemSizeTier.ExtraLarge;
        [Tooltip("Half-extents in local X/Z of the usable flat area.")]
        public Vector2 SurfaceHalfExtents = new Vector2(0.90f, 0.44f);
        public float SurfaceTopLocalY = 0f;
        public bool SheltersFromRain = false;

        private readonly List<PlaceableItem> _placedItems = new List<PlaceableItem>();
        public IReadOnlyList<PlaceableItem> PlacedItems => _placedItems;

        public bool CanPlace(PlaceableItem item, Vector3 worldPos)
        {
            if (item == null || item.SizeTier > MaxAllowedSize) return false;
            Vector3 local = transform.InverseTransformPoint(worldPos);
            float halfX = item.FootprintMeters.x * 0.5f;
            float halfZ = item.FootprintMeters.y * 0.5f;
            return Mathf.Abs(local.x) + halfX <= SurfaceHalfExtents.x + 0.04f &&
                   Mathf.Abs(local.z) + halfZ <= SurfaceHalfExtents.y + 0.04f;
        }

        public bool PlaceItem(PlaceableItem item, Vector3 worldPos, Quaternion worldRot)
        {
            if (!CanPlace(item, worldPos)) return false;

            DetachFromPrevious(item);
            Vector3 local = transform.InverseTransformPoint(worldPos);
            local.y = SurfaceTopLocalY;

            item.transform.SetParent(transform, true);
            item.transform.localPosition = local;
            item.transform.rotation = worldRot;
            item.CurrentFreeSurface = this;

            if (!_placedItems.Contains(item))
                _placedItems.Add(item);

            var uc = item.GetComponent<UniversalContainer>();
            if (uc != null && SheltersFromRain)
                uc.IsShelteredFromRain = true;

            NotifyParentThelaWeightChanged();
            return true;
        }

        public void RemoveItem(PlaceableItem item)
        {
            if (item == null) return;
            _placedItems.Remove(item);
            if (item.CurrentFreeSurface == this)
                item.CurrentFreeSurface = null;
            NotifyParentThelaWeightChanged();
        }

        public float ComputeTotalWeightKg()
        {
            float sum = 0f;
            for (int i = _placedItems.Count - 1; i >= 0; i--)
            {
                if (_placedItems[i] == null) { _placedItems.RemoveAt(i); continue; }
                sum += _placedItems[i].GetTotalWeightKg();
            }
            return sum;
        }

        private void DetachFromPrevious(PlaceableItem item)
        {
            if (item.CurrentFreeSurface != null && item.CurrentFreeSurface != this)
                item.CurrentFreeSurface.RemoveItem(item);
            if (item.CurrentShelfSlot != null)
                item.CurrentShelfSlot.ClearSlot();
        }

        private void NotifyParentThelaWeightChanged()
        {
            var ctrl = GetComponentInParent<ThelaLoadAndWobbleController>();
            if (ctrl != null) ctrl.RecalculateLoad();
        }
    }
}
