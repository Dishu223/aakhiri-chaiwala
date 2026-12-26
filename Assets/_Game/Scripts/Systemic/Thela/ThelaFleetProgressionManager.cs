using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.UI;

namespace ChaiThela.Systemic
{
    public enum FleetCartId
    {
        Tier1_WoodenCrate  = 0,
        Tier2_Workhorse    = 1,
        Tier4_CycleExpress = 2,
        Tier3_BrassFlagship = 3
    }

    /// <summary>
    /// Manages Aakhiri Chai's 4-Tier Modular Cart Fleet progression:
    /// - Starts the player on Tier 1 (Wooden Crate Cart) with starter cash.
    /// - Lets the player buy & switch to Tier 2 (₹500), Tier 4 Cycle Express (₹1,200),
    ///   and Tier 3 Royal Brass Flagship (₹2,500) directly inside the [B] Thela Workshop!
    /// - Cleanly migrates all placed equipment, ThelaController.Instance, customer targets,
    ///   and cleaning/delivery anchors onto the newly equipped cart!
    /// </summary>
    public class ThelaFleetProgressionManager : MonoBehaviour
    {
        public static ThelaFleetProgressionManager Instance { get; private set; }

        [System.Serializable]
        public class FleetEntry
        {
            public FleetCartId Id;
            public string DisplayName;
            public int PriceINR;
            public int BayCount;
            public float BaseMaxKg;
            public GameObject CartRoot;
            public bool IsOwned;
        }

        public List<FleetEntry> Fleet = new List<FleetEntry>();
        public FleetCartId ActiveCartId = FleetCartId.Tier1_WoodenCrate;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            // Ensure only the active cart is visible at start
            for (int i = 0; i < Fleet.Count; i++)
            {
                var f = Fleet[i];
                if (f == null || f.CartRoot == null) continue;
                bool active = f.Id == ActiveCartId;
                if (f.CartRoot.activeSelf != active)
                    f.CartRoot.SetActive(active);
            }
        }

        public FleetEntry GetEntry(FleetCartId id)
        {
            for (int i = 0; i < Fleet.Count; i++)
                if (Fleet[i] != null && Fleet[i].Id == id) return Fleet[i];
            return null;
        }

        public bool IsOwned(FleetCartId id)
        {
            var e = GetEntry(id);
            return e != null && e.IsOwned;
        }

        public bool TryBuyOrEquipCart(FleetCartId targetId)
        {
            var target = GetEntry(targetId);
            if (target == null || target.CartRoot == null)
            {
                EconomyDomain.Instance?.RaiseToast("Cart model not found in Fleet Pool!", GamePalette.UiVermilion);
                return false;
            }

            if (ActiveCartId == targetId)
            {
                EconomyDomain.Instance?.RaiseToast($"Already using {target.DisplayName}!", GamePalette.UiBrass);
                return true;
            }

            if (!target.IsOwned)
            {
                if (EconomyDomain.Instance != null && !EconomyDomain.Instance.TrySpend(target.PriceINR, target.DisplayName))
                {
                    ProceduralAudioBank.Instance?.PlayBad();
                    GameJuiceFX.Instance?.PulseEdgeFlash(GamePalette.UiVermilion, 0.25f, 0.28f);
                    return false;
                }
                target.IsOwned = true;
            }

            SwitchToCart(target);
            return true;
        }

        private void SwitchToCart(FleetEntry next)
        {
            var prev = GetEntry(ActiveCartId);
            GameObject oldCart = prev != null ? prev.CartRoot : null;
            GameObject newCart = next.CartRoot;

            Vector3 stallPos = oldCart != null ? oldCart.transform.position : newCart.transform.position;
            Quaternion stallRot = oldCart != null ? oldCart.transform.rotation : newCart.transform.rotation;

            // Close workshop cleanly on old cart before swapping
            if (oldCart != null)
            {
                var oldWs = oldCart.GetComponent<ThelaWorkshopController>();
                if (oldWs != null && oldWs.IsOpen) oldWs.CloseWorkshop();
            }

            // Collect movable cooking & gameplay props parented to old cart so nothing is lost!
            var migratedItems = new List<Transform>();
            if (oldCart != null)
            {
                var allPlaceables = oldCart.GetComponentsInChildren<PlaceableItem>(true);
                for (int i = 0; i < allPlaceables.Length; i++)
                {
                    var p = allPlaceables[i];
                    if (p == null) continue;
                    // Detach from old shelf slots cleanly before reparenting
                    if (p.CurrentShelfSlot != null) p.CurrentShelfSlot.DetachItem();
                    // Only migrate top-level items (skip children of another PlaceableItem, like Patila on Stove)
                    if (p.transform.parent != null && p.transform.parent.GetComponentInParent<PlaceableItem>() != null)
                        continue;
                    migratedItems.Add(p.transform);
                }
            }

            // Activate new cart at exact stall position & rotation
            newCart.transform.position = stallPos;
            newCart.transform.rotation = stallRot;
            newCart.SetActive(true);

            // Find deck surface height on new cart
            float newDeckY = 0.95f;
            var deck = newCart.GetComponentInChildren<FreePlaceSurface>(true);
            if (deck != null)
                newDeckY = newCart.transform.InverseTransformPoint(deck.transform.position).y + deck.SurfaceTopLocalY;

            // Arrange migrated items cleanly across the new cart's open deck
            for (int i = 0; i < migratedItems.Count; i++)
            {
                var item = migratedItems[i];
                if (item == null) continue;
                Vector3 oldLocal = oldCart != null ? oldCart.transform.InverseTransformPoint(item.position) : Vector3.zero;
                oldLocal.x = Mathf.Clamp(oldLocal.x, -0.78f, 0.78f);
                oldLocal.z = Mathf.Clamp(oldLocal.z, -0.26f, 0.30f);
                oldLocal.y = newDeckY;
                item.SetParent(newCart.transform, false);
                item.localPosition = oldLocal;
                var rb = item.GetComponent<Rigidbody>();
                if (rb != null) rb.isKinematic = true;
            }

            if (oldCart != null && oldCart != newCart)
                oldCart.SetActive(false);

            ActiveCartId = next.Id;

            // Re-wire ThelaController, AmbientNpcSpawner, CleaningSystem, DeliveryRider!
            var newTc = newCart.GetComponent<ThelaController>();
            if (newTc != null)
            {
                newTc.RegisterAsActiveInstance();
                if (AmbientNpcSpawner.Instance != null) AmbientNpcSpawner.Instance.Stall = newTc;
                if (CleaningSystem.Instance != null) CleaningSystem.Instance.StallCenter = newTc.transform;
                var rider = FindAnyObjectByType<DeliveryRider>();
                if (rider != null) rider.DropOffAnchor = newTc.transform;
            }

            var newLoad = newCart.GetComponent<ThelaLoadAndWobbleController>();
            if (newLoad != null) newLoad.RecalculateLoad();

            // Big celebratory VFX + audio!
            ProceduralAudioBank.Instance?.PlayPerfect();
            ProceduralAudioBank.Instance?.PlayCashCascade();
            Vector3 burstPos = stallPos + Vector3.up * 1.45f;
            GameJuiceFX.Instance?.BurstGoldAt(burstPos);
            GameJuiceFX.Instance?.SpawnCoinFountain(burstPos, 16);
            GameJuiceFX.Instance?.PulseEdgeFlash(GamePalette.Marigold, 0.30f, 0.38f);
            GameJuiceFX.Instance?.SpawnFloatingText($"NEW CART: {next.DisplayName}!", GamePalette.Marigold, new Vector2(0, 80), 26);
            EconomyDomain.Instance?.RaiseToast($"Equipped {next.DisplayName}! Press [B] to customize its {next.BayCount} Frame Bays!", GamePalette.Marigold);
        }
    }
}
