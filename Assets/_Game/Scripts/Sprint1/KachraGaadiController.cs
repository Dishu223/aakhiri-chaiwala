using UnityEngine;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.UI;
using ChaiThela.World;

namespace ChaiThela.Sprint1
{
    /// <summary>
    /// #41: Daily morning (~7:00 AM) municipal Kachra Gaadi waste van.
    /// Rolls cleanly down the road lane, honks once, auto-clears stall trash/spills
    /// (via CleaningSystem / MessSpot cleanup), and awards +₹25 Swachh Bonus!
    /// </summary>
    public class KachraGaadiController : MonoBehaviour
    {
        public const int SwachhBonusINR = 25;

        [Header("Route Settings")]
        [SerializeField] private Vector3 startPoint = new Vector3(-28f, 0.0f, -3.5f);
        [SerializeField] private Vector3 stallStopXRef = Vector3.zero;
        [SerializeField] private Vector3 endPoint = new Vector3(28f, 0.0f, -3.5f);
        [SerializeField] private float driveSpeed = 7.5f;
        [SerializeField] private float triggerHour = 7.0f;

        public bool IsDriving { get; private set; }
        public int CleanupsCompleted { get; private set; }

        private bool _hasHonkedAndCleaned;
        private int _lastRunDay = -1;

        private void Awake()
        {
            if (Core.BlenderAssetIntegrator.TryAttachByKey(gameObject, "KachraGaadi", Vector3.zero, Vector3.zero, 2.1f, true, true) == null
                && GetComponentInChildren<Renderer>() == null)
                BuildFallbackVanVisual();
            gameObject.SetActive(true);
            transform.position = startPoint;
        }

        private void Update()
        {
            var tc = TimeCycleController.Instance;
            if (!IsDriving && tc != null)
            {
                if (tc.CurrentDay != _lastRunDay && tc.Hours >= triggerHour && tc.Hours < triggerHour + 0.5f)
                {
                    _lastRunDay = tc.CurrentDay;
                    TriggerMorningRun();
                }
            }

            if (!IsDriving) return;

            transform.position = Vector3.MoveTowards(transform.position, endPoint, driveSpeed * Time.deltaTime);
            Vector3 dir = endPoint - startPoint;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(dir.normalized);

            float midDist = Mathf.Abs(transform.position.x - stallStopXRef.x);
            if (!_hasHonkedAndCleaned && midDist < 2.2f)
            {
                _hasHonkedAndCleaned = true;
                ExecuteCleanupAndBonus();
            }

            if (Vector3.Distance(transform.position, endPoint) < 0.25f)
            {
                IsDriving = false;
                transform.position = startPoint;
            }
        }

        public void TriggerMorningRun()
        {
            IsDriving = true;
            _hasHonkedAndCleaned = false;
            transform.position = startPoint;
            EconomyDomain.Instance?.RaiseToast("Kachra Gaadi aa rahi hai! (Morning Municipal Van)", GamePalette.UiSage);
        }

        private void ExecuteCleanupAndBonus()
        {
            ProceduralAudioBank.Instance?.PlayHorn();
            SpeechBubble.Show(transform, "Swachh Bharat! +₹25 Bonus!", 3.2f, 2.3f);

            int cleared = ClearAllStallMesses();
            CleanupsCompleted++;

            if (EconomyDomain.Instance != null)
            {
                EconomyDomain.Instance.SetCleanliness(100f);
                EconomyDomain.Instance.RecordSale(SwachhBonusINR, 0, "Swachh Bonus");
                EconomyDomain.Instance.RaiseToast(
                    cleared > 0
                        ? $"Kachra Gaadi cleared {cleared} mess(es) · +₹{SwachhBonusINR} Swachh Bonus!"
                        : $"Spotless stall! +₹{SwachhBonusINR} Swachh Bonus!",
                    GamePalette.UiSage);
            }
        }

        private int ClearAllStallMesses()
        {
            var cleaning = CleaningSystem.Instance;
            int count = cleaning != null ? cleaning.ActiveMessCount : 0;
            if (cleaning != null)
            {
                cleaning.ClearAllMesses();
                return count;
            }
            var spots = FindObjectsByType<MessSpot>(FindObjectsSortMode.None);
            for (int i = 0; i < spots.Length; i++)
                if (spots[i] != null) Destroy(spots[i].gameObject);
            return spots.Length;
        }

        private void BuildFallbackVanVisual()
        {
            var greenMat = GamePalette.MakeToon("Mat_KachraGreen", GamePalette.MintFresh, 0.2f, 0.12f, 0.004f);
            var whiteMat = GamePalette.MakeToon("Mat_KachraCab", GamePalette.SugarCream, 0.2f, 0.16f, 0.004f);
            var wheelMat = GamePalette.MakeToon("Mat_KachraWheel", GamePalette.OutlineInk, 0.05f, 0.08f, 0.002f);

            var bed = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bed.name = "VanBed";
            bed.transform.SetParent(transform, false);
            bed.transform.localPosition = new Vector3(0f, 1.05f, -0.55f);
            bed.transform.localScale = new Vector3(1.85f, 1.25f, 2.65f);
            bed.GetComponent<Renderer>().sharedMaterial = greenMat;

            var cab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cab.name = "VanCab";
            cab.transform.SetParent(transform, false);
            cab.transform.localPosition = new Vector3(0f, 1.0f, 1.25f);
            cab.transform.localScale = new Vector3(1.75f, 1.35f, 1.15f);
            cab.GetComponent<Renderer>().sharedMaterial = whiteMat;

            Vector3[] wheelPos =
            {
                new Vector3(-0.85f, 0.35f, 1.1f),
                new Vector3(0.85f, 0.35f, 1.1f),
                new Vector3(-0.85f, 0.35f, -1.1f),
                new Vector3(0.85f, 0.35f, -1.1f)
            };
            for (int i = 0; i < wheelPos.Length; i++)
            {
                var w = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                w.name = $"Wheel_{i}";
                w.transform.SetParent(transform, false);
                w.transform.localPosition = wheelPos[i];
                w.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                w.transform.localScale = new Vector3(0.68f, 0.14f, 0.68f);
                w.GetComponent<Renderer>().sharedMaterial = wheelMat;
                Destroy(w.GetComponent<Collider>());
            }
        }
    }
}
