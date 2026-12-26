using System.Collections;
using UnityEngine;
using ChaiThela.Domain;
using ChaiThela.Gameplay;

namespace ChaiThela.Systemic
{
    /// <summary>
    /// Automatically bridges ALL existing legacy gameplay items (Patila, Jugs, Dabbe, Mortar,
    /// Cup Dispensers, Serving Tray, Spoon, Stoves, Display Cases, Sprint 1 counter gadgets)
    /// into the new Systemic PlaceableItem + ProductCategory + GrabbableItem framework.
    /// Result: Every existing item can be picked up ([E] or [R] on stations) and magnetically
    /// snapped into shelves or placed onto any new Tier 1-4 cart!
    /// </summary>
    public class SystemicItemBridge : MonoBehaviour
    {
        public static SystemicItemBridge Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (FindAnyObjectByType<SystemicItemBridge>() != null) return;
            var go = new GameObject("SystemicItemBridge");
            go.AddComponent<SystemicItemBridge>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private IEnumerator Start()
        {
            // Wait 1 frame so Sprint1SceneBootstrap counter props are also spawned
            yield return null;
            UpgradeAllSceneItems();
        }

        public static void UpgradeAllSceneItems()
        {
            // 1. All Ingredient Dabbe (can be scooped with [E], picked up & moved to shelves with [R]!)
            var dabbe = FindObjectsByType<IngredientDabba>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < dabbe.Length; i++)
            {
                var d = dabbe[i];
                if (d == null) continue;
                EnsurePlaceable(d.gameObject, $"dabba_{d.Ingredient.ToString().ToLowerInvariant()}",
                    ProductCategory.DabbaAndCup, ItemSizeTier.Small, 0.85f, new Vector2(0.15f, 0.15f),
                    ensureGrabbable: true, displayName: d.DisplayName, toolKind: ToolKind.None);
            }

            // 2. All Mortar & Pestles
            var mortars = FindObjectsByType<MortarPestle>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < mortars.Length; i++)
            {
                if (mortars[i] == null) continue;
                EnsurePlaceable(mortars[i].gameObject, "mortar_pestle",
                    ProductCategory.DabbaAndCup, ItemSizeTier.Small, 1.8f, new Vector2(0.15f, 0.15f),
                    ensureGrabbable: true, displayName: "Mortar & Pestle", toolKind: ToolKind.None);
            }

            // 3. All Cup Stack Dispensers
            var cups = FindObjectsByType<CupStackDispenser>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < cups.Length; i++)
            {
                var c = cups[i];
                if (c == null) continue;
                EnsurePlaceable(c.gameObject, $"cupstack_{c.Type.ToString().ToLowerInvariant()}",
                    ProductCategory.DabbaAndCup, ItemSizeTier.Small, 0.6f, new Vector2(0.14f, 0.14f),
                    ensureGrabbable: true, displayName: c.DisplayName, toolKind: ToolKind.None);
            }

            // 4. All Chai Patilas
            var patilas = FindObjectsByType<ChaiPatila>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < patilas.Length; i++)
            {
                if (patilas[i] == null) continue;
                EnsurePlaceable(patilas[i].gameObject, "patila_chai",
                    ProductCategory.CookwareAndKettle, ItemSizeTier.Medium, 1.4f, new Vector2(0.24f, 0.24f),
                    ensureGrabbable: true, displayName: "Chai Patila", toolKind: ToolKind.Patila);
            }

            // 5. All Serving Trays
            var trays = FindObjectsByType<ServingTray>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < trays.Length; i++)
            {
                if (trays[i] == null) continue;
                EnsurePlaceable(trays[i].gameObject, "serving_tray",
                    ProductCategory.General, ItemSizeTier.Medium, 0.7f, new Vector2(0.36f, 0.26f),
                    ensureGrabbable: true, displayName: "Serving Tray", toolKind: ToolKind.ServingTray);
            }

            // 6. All existing GrabbableItems (Jugs, Spoons, Ketli, Storeroom props, Display Cases, etc.)
            var grabbables = FindObjectsByType<GrabbableItem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < grabbables.Length; i++)
            {
                var g = grabbables[i];
                if (g == null) continue;
                // Skip street furniture seats/tables/brooms/pipes from shelf snapping
                if (g.Kind == ToolKind.Furniture || g.Kind == ToolKind.Broom || g.Kind == ToolKind.WaterPipe || g.GetComponent<SeatSpot>() != null)
                    continue;
                if (g.GetComponent<PlaceableItem>() != null) continue;

                ClassifyFromGrabbable(g, out string id, out ProductCategory cat, out ItemSizeTier tier, out float kg, out Vector2 fp);
                EnsurePlaceable(g.gameObject, id, cat, tier, kg, fp, ensureGrabbable: false);
            }

            // 7. Counter gadgets (Cash Note Jar, UPI Soundbox, Brass Bell) -> make movable onto new carts!
            var jars = FindObjectsByType<ChaiThela.Sprint1.CashNoteJar>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < jars.Length; i++)
            {
                if (jars[i] == null) continue;
                EnsurePlaceable(jars[i].gameObject, "cash_note_jar",
                    ProductCategory.DabbaAndCup, ItemSizeTier.Small, 0.9f, new Vector2(0.16f, 0.16f),
                    ensureGrabbable: true, displayName: "Cash Note Jar", toolKind: ToolKind.None);
            }

            var qrs = FindObjectsByType<ChaiThela.Sprint1.UpiSoundbox>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < qrs.Length; i++)
            {
                if (qrs[i] == null) continue;
                EnsurePlaceable(qrs[i].gameObject, "upi_soundbox",
                    ProductCategory.DabbaAndCup, ItemSizeTier.Small, 0.5f, new Vector2(0.14f, 0.10f),
                    ensureGrabbable: true, displayName: "UPI Soundbox", toolKind: ToolKind.None);
            }

            var bells = FindObjectsByType<ChaiThela.Sprint1.BrassBellInteract>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < bells.Length; i++)
            {
                if (bells[i] == null) continue;
                EnsurePlaceable(bells[i].gameObject, "brass_bell",
                    ProductCategory.DabbaAndCup, ItemSizeTier.Tiny, 0.35f, new Vector2(0.10f, 0.10f),
                    ensureGrabbable: true, displayName: "Brass Bell", toolKind: ToolKind.None);
            }

            // 8. Gas Stoves (Prop_Stove_Gas) -> make movable so player can shift stove onto Tier 2/3/4 cart!
            var knobs = FindObjectsByType<GasKnob>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < knobs.Length; i++)
            {
                if (knobs[i] == null || knobs[i].transform.parent == null) continue;
                var stoveGo = knobs[i].transform.parent.gameObject;
                if (stoveGo.GetComponent<PlaceableItem>() != null) continue;
                EnsurePlaceable(stoveGo, "gas_stove_1burner",
                    ProductCategory.CookwareAndKettle, ItemSizeTier.Medium, 3.8f, new Vector2(0.36f, 0.34f),
                    ensureGrabbable: true, displayName: "1-Burner Gas Stove", toolKind: ToolKind.None);
            }
        }

        private static void ClassifyFromGrabbable(GrabbableItem g, out string id, out ProductCategory cat, out ItemSizeTier tier, out float kg, out Vector2 fp)
        {
            string n = (g.name + " " + g.DisplayName).ToLowerInvariant();
            if (g.Kind == ToolKind.MilkJug || g.Kind == ToolKind.WaterJug || n.Contains("jug") || n.Contains("doodh"))
            {
                id = g.Kind == ToolKind.MilkJug ? "milk_jug" : "water_jug";
                cat = ProductCategory.JugAndBottle;
                tier = ItemSizeTier.Small;
                kg = 2.4f;
                fp = new Vector2(0.18f, 0.18f);
            }
            else if (n.Contains("displaycase") || n.Contains("samosa") || n.Contains("case"))
            {
                id = "display_case_" + g.name.ToLowerInvariant();
                cat = ProductCategory.DisplayCase;
                tier = ItemSizeTier.Large;
                kg = 5.5f;
                fp = new Vector2(0.56f, 0.36f);
            }
            else if (n.Contains("ketli") || n.Contains("thermos") || n.Contains("patila") || n.Contains("stove") || n.Contains("tiffin"))
            {
                id = "cookware_" + g.name.ToLowerInvariant();
                cat = ProductCategory.CookwareAndKettle;
                tier = n.Contains("stove") ? ItemSizeTier.Medium : ItemSizeTier.Small;
                kg = n.Contains("stove") ? 4.2f : 1.8f;
                fp = n.Contains("stove") ? new Vector2(0.36f, 0.34f) : new Vector2(0.20f, 0.20f);
            }
            else if (n.Contains("dabba") || n.Contains("ing_") || n.Contains("cup") || n.Contains("plate") || n.Contains("bell") || n.Contains("jar") || n.Contains("upi"))
            {
                id = "dabba_" + g.name.ToLowerInvariant();
                cat = ProductCategory.DabbaAndCup;
                tier = ItemSizeTier.Small;
                kg = 0.8f;
                fp = new Vector2(0.15f, 0.15f);
            }
            else
            {
                id = "item_" + g.name.ToLowerInvariant();
                cat = ProductCategory.General;
                tier = g.Kind == ToolKind.Spoon ? ItemSizeTier.Tiny : ItemSizeTier.Small;
                kg = g.Kind == ToolKind.Spoon ? 0.15f : 0.9f;
                fp = new Vector2(0.16f, 0.16f);
            }
        }

        public static PlaceableItem EnsurePlaceable(GameObject go, string itemId, ProductCategory category, ItemSizeTier size,
            float weightKg, Vector2 footprint, bool ensureGrabbable = false, string displayName = null, ToolKind toolKind = ToolKind.None)
        {
            if (go == null) return null;

            if (ensureGrabbable)
            {
                if (go.GetComponent<Rigidbody>() == null)
                {
                    var rb = go.AddComponent<Rigidbody>();
                    rb.isKinematic = true;
                }
                if (go.GetComponent<GrabbableItem>() == null)
                {
                    var g = go.AddComponent<GrabbableItem>();
                    g.DisplayName = string.IsNullOrEmpty(displayName) ? go.name.Replace("_", " ") : displayName;
                    g.Kind = toolKind;
                    g.HeldLocalPos = new Vector3(0.28f, -0.22f, 0.50f);
                    g.HeldLocalRot = new Vector3(0f, 12f, 0f);
                }
            }

            var p = go.GetComponent<PlaceableItem>();
            if (p == null) p = go.AddComponent<PlaceableItem>();
            p.ItemId = itemId;
            p.Category = category;
            p.SizeTier = size;
            p.EmptyWeightKg = weightKg;
            p.FootprintMeters = footprint;
            p.CaptureVisualBase();
            return p;
        }
    }
}
