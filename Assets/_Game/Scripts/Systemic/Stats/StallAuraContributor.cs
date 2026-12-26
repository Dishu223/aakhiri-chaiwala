using UnityEngine;

namespace ChaiThela.Systemic
{
    /// <summary>
    /// Attach to any passive aura prop on or near the cart:
    /// Parle-G Biscuit Jar, Cold-Drink Cooler, Fairy Lights, Marigold Garland,
    /// Transistor Radio, UPI Soundbox, Custom Signboard, etc.
    /// Automatically boosts Patience (wait times), Tips, Reputation, and Footfall!
    /// </summary>
    public class StallAuraContributor : MonoBehaviour
    {
        public string PropName = "Parle-G Biscuit Jar";
        public bool IsActive = true;

        [Header("Attribute Bonuses (Additive)")]
        [Tooltip("+0.15 = +15% longer customer wait patience.")]
        public float PatienceBonus = 0.15f;
        [Tooltip("+0.10 = +10% tip multiplier.")]
        public float TipBonus = 0.08f;
        [Tooltip("+0.10 = +10% faster reputation gain.")]
        public float ReputationBonus = 0.05f;
        [Tooltip("+0.15 = +15% passerby attraction / footfall.")]
        public float FootfallBonus = 0.10f;

        [Header("Optional Self-Serve Impulse")]
        public bool AllowsCustomerSelfServe = false;
        public int SelfServePriceINR = 5;

        private void OnEnable() => StallAuraStats.Instance?.Register(this);
        private void OnDisable() => StallAuraStats.Instance?.Unregister(this);
    }
}
