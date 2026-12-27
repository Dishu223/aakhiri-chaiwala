using UnityEngine;

namespace ChaiThela.RailwayStation.Runtime
{
    /// <summary>
    /// Drives Indian Railways 3-aspect signal lamps (Red / Yellow / Green) from a live DynamicRailwayTrain.
    /// - WaitingAtStation (early dwell): RED (Danger / Hold)
    /// - WaitingAtStation (final 8s) or Approaching: YELLOW (Caution / Prepare)
    /// - Departing or Cruising clear: GREEN (Proceed)
    /// </summary>
    public class RailwaySignalController : MonoBehaviour
    {
        public DynamicRailwayTrain LinkedTrain;
        public Renderer RedLens;
        public Renderer YellowLens;
        public Renderer GreenLens;

        private MaterialPropertyBlock _mpbRed;
        private MaterialPropertyBlock _mpbYellow;
        private MaterialPropertyBlock _mpbGreen;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            _mpbRed = new MaterialPropertyBlock();
            _mpbYellow = new MaterialPropertyBlock();
            _mpbGreen = new MaterialPropertyBlock();
        }

        private void Update()
        {
            if (LinkedTrain == null) return;

            bool red = false, yellow = false, green = false;
            switch (LinkedTrain.CurrentState)
            {
                case TrainLifecycleState.WaitingAtStation:
                    if (LinkedTrain.DwellRemaining <= 8f) yellow = true;
                    else red = true;
                    break;
                case TrainLifecycleState.Approaching:
                    yellow = true;
                    break;
                default:
                    green = true;
                    break;
            }

            ApplyLens(RedLens, _mpbRed, new Color(1.0f, 0.14f, 0.10f), red);
            ApplyLens(YellowLens, _mpbYellow, new Color(1.0f, 0.80f, 0.10f), yellow);
            ApplyLens(GreenLens, _mpbGreen, new Color(0.14f, 1.0f, 0.34f), green);
        }

        private static void ApplyLens(Renderer r, MaterialPropertyBlock mpb, Color litColor, bool isLit)
        {
            if (r == null || mpb == null) return;
            Color dim = litColor * 0.14f;
            dim.a = 1f;
            mpb.SetColor(BaseColorId, isLit ? litColor : dim);
            mpb.SetColor(EmissionColorId, isLit ? litColor * 5.2f : Color.black);
            r.SetPropertyBlock(mpb);
        }
    }
}
