using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Domain;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Magnetic snap anchor for relevant surfaces:
    /// - Broom leaning slot on the side of the Thela
    /// - Water pipe coil slot near the rear leg
    /// - Burner grate slot for snapping the ChaiPatila dead-center!
    /// </summary>
    public class SnapAnchor : MonoBehaviour
    {
        public static readonly List<SnapAnchor> All = new List<SnapAnchor>();

        public ToolKind AcceptedKind = ToolKind.Broom;
        public string Label = "Thela Side Hook";
        public float SnapRadius = 0.65f;

        private void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
        }

        private void OnDisable()
        {
            All.Remove(this);
        }

        public static SnapAnchor FindBest(Vector3 point, ToolKind kind)
        {
            SnapAnchor best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < All.Count; i++)
            {
                var a = All[i];
                if (a == null || a.AcceptedKind != kind) continue;
                float d = Vector3.Distance(point, a.transform.position);
                if (d <= a.SnapRadius && d < bestD)
                {
                    bestD = d;
                    best = a;
                }
            }
            return best;
        }
    }
}
