using UnityEngine;

namespace ChaiThela.Domain
{
    /// <summary>
    /// Step 2.24 Scalable Cup-Based Volume &amp; Capacity System.
    /// Everything in Aakhiri Chai is derived from 1 Base Cup (= 150 ml Cutting Glass):
    ///   - Paper Cup      = 0.85 cups  (127.5 ml)
    ///   - Cutting Glass  = 1.00 cup   (150.0 ml)
    ///   - Kulhad         = 1.10 cups  (165.0 ml)
    ///   - Patila         = 5.00 cups  (750.0 ml)
    ///   - Milk/Water Jug = 5.00 cups  (750.0 ml)
    /// Add future vessels (Kettle, Thermos, Bucket, Small/Large Patila) by adding a single entry here
    /// or overriding capacity in a ScriptableObject profile — zero hardcoded ml magic numbers!
    /// </summary>
    public static class ChaiVolumeUnits
    {
        public const float BaseCupMl = 150.0f;

        // Default capacities expressed strictly in Cup units
        public const float PaperCupCapacityCups = 0.85f;
        public const float CuttingGlassCapacityCups = 1.00f;
        public const float KulhadCapacityCups = 1.10f;
        public const float PatilaCapacityCups = 5.00f;
        public const float JugCapacityCups = 5.00f;

        // Transfer rates
        public const float TapPourAmountCups = 1.00f;          // [E] tap = exactly 1 cup
        public const float HoldPourCupsPerSecond = 1.25f;      // Hold [LMB] = smooth continuous pour

        public static float CupsToMl(float cups) => Mathf.Max(0f, cups) * BaseCupMl;
        public static float MlToCups(float ml) => Mathf.Max(0f, ml) / BaseCupMl;

        public static float GetCupCapacity(CupType type)
        {
            return type switch
            {
                CupType.Paper => PaperCupCapacityCups,
                CupType.CuttingGlass => CuttingGlassCapacityCups,
                CupType.Kulhad => KulhadCapacityCups,
                _ => CuttingGlassCapacityCups
            };
        }

        public static float GetCupCapacityMl(CupType type) => CupsToMl(GetCupCapacity(type));

        /// <summary>
        /// Zero-overflow transfer helper in Cup units:
        /// returns the exact amount actually transferred without exceeding source stock or target headroom.
        /// </summary>
        public static float ComputeSafeTransferCups(float requestedCups, float sourceAvailableCups, float targetRemainingCups)
        {
            return Mathf.Max(0f, Mathf.Min(requestedCups, Mathf.Min(sourceAvailableCups, targetRemainingCups)));
        }

        public static string FormatCups(float cups)
        {
            if (Mathf.Abs(cups - Mathf.Round(cups)) < 0.05f)
                return $"{Mathf.RoundToInt(cups)} cup{(Mathf.RoundToInt(cups) == 1 ? "" : "s")}";
            return $"{cups:F1} cups";
        }
    }
}
