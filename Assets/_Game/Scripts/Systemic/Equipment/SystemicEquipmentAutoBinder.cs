using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using ChaiThela.Core;
using ChaiThela.Gameplay;

namespace ChaiThela.Systemic
{
    /// <summary>
    /// Runs automatically on every scene load to guarantee 100% end-to-end interactability for
    /// Fridges, Cold-Drink Coolers, Glass Display Cases, LPG Cylinders, Stoves, Cash Boxes,
    /// Drawers, Dustbins, Water Taps, Umbrellas/Awnings, and decorative stall props!
    /// Never binds visual-only FBX meshes nested inside VisualModel containers or inactive
    /// primitive placeholders, so every prop has exactly ONE clean root pickup/interaction.
    /// </summary>
    public static class SystemicEquipmentAutoBinder
    {
        private static bool _sceneHookRegistered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnAfterSceneLoad()
        {
            BindAllInActiveScene();
            if (!_sceneHookRegistered)
            {
                SceneManager.sceneLoaded += OnSceneLoaded;
                _sceneHookRegistered = true;
            }
        }

        private static void OnSceneLoaded(Scene _, LoadSceneMode __) => BindAllInActiveScene();

        private static bool IsVisualChildOrPlaceholder(Transform t)
        {
            // Never bind BlenderAssetIntegrator visual-only containers or their child FBX meshes
            Transform cur = t;
            while (cur != null)
            {
                if (cur.name == "VisualModel" || cur.name.StartsWith("VisualModel", StringComparison.Ordinal))
                    return true;
                cur = cur.parent;
            }

            // Never bind inactive primitive placeholders nested under a BlenderAssetSlot root (e.g. StoveBody)
            if (!t.gameObject.activeInHierarchy &&
                t.GetComponent<BlenderAssetSlot>() == null &&
                t.GetComponentInParent<BlenderAssetSlot>(true) != null)
            {
                return true;
            }

            return false;
        }

        private static bool HasAncestorNameContaining(Transform t, string keyword)
        {
            Transform p = t.parent;
            while (p != null)
            {
                if (p.name.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
                p = p.parent;
            }
            return false;
        }

        public static void BindAllInActiveScene()
        {
            var all = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                var t = all[i];
                if (t == null) continue;
                if (IsVisualChildOrPlaceholder(t)) continue;

                string n = t.name.ToLowerInvariant();

                // 1. Mini-Fridge / Cold-Drink Cooler
                if ((n.Contains("minifridge") || n.Contains("fridge") || n.Contains("cooler")) &&
                    !n.Contains("slot") && !n.Contains("snap") && !n.Contains("door") && !n.Contains("chassis") &&
                    !HasAncestorNameContaining(t, "fridge") && !HasAncestorNameContaining(t, "cooler"))
                {
                    bool isCooler = n.Contains("cooler");
                    BindHingedAppliance(t.gameObject, isCooler ? VesselArchetype.ColdDrinkCooler : VesselArchetype.MiniFridge,
                        isCooler ? "Cold-Drink Cooler Door" : "Mini-Fridge Door",
                        new[] { "door", "glass", "lid", "front" }, new Vector3(0f, -105f, 0f), chills: true);
                }
                // 2. Glass Display Case
                else if (n.Contains("displaycase") && !n.Contains("slot") && !n.Contains("door") && !n.Contains("chassis") &&
                         !HasAncestorNameContaining(t, "displaycase"))
                {
                    BindHingedAppliance(t.gameObject, VesselArchetype.GlassDisplayCase,
                        "Display Case Flap",
                        new[] { "door", "flap", "lid", "glass" }, new Vector3(-80f, 0f, 0f), chills: false);
                }
                // 3. LPG Gas Cylinder — whole tank right-clickable for hose + pickable with [R]
                else if ((n.Contains("lpg") || n.Contains("gascylinder") || (n.Contains("cylinder") && n.Contains("gas"))) &&
                         !n.Contains("hose") && !n.Contains("valve") &&
                         !HasAncestorNameContaining(t, "lpg") && !HasAncestorNameContaining(t, "gascylinder"))
                {
                    EnsureRootEncapsulatingBoxCollider(t.gameObject, new Vector3(0.32f, 0.58f, 0.32f));
                    if (t.GetComponent<LPGCylinderConnector>() == null)
                        t.gameObject.AddComponent<LPGCylinderConnector>();
                    EnsurePickable(t.gameObject, "LPG Gas Cylinder", ItemSizeTier.Large, ProductCategory.General);
                }
                // 4. Gas Stoves (1-burner, 2-burner, 4-burner) — root ONLY, never child meshes or StoveBody!
                else if (n.Contains("stove") &&
                         !n.Contains("body") && !n.Contains("inlet") && !n.Contains("flame") &&
                         !n.Contains("knob") && !n.Contains("burner_auto") &&
                         !HasAncestorNameContaining(t, "stove"))
                {
                    BindGasStoveBurners(t.gameObject, n);
                    string stoveLabel = n.Contains("4") ? "4-Burner Gas Stove"
                                      : n.Contains("2") ? "2-Burner Gas Stove"
                                      : "1-Burner Gas Stove";
                    EnsurePickable(t.gameObject, stoveLabel, n.Contains("4") ? ItemSizeTier.ExtraLarge : ItemSizeTier.Large, ProductCategory.CookwareAndKettle);
                }
                // 4b. Blender / Mixer appliance (grinds Cold Coffee / Shikanji / Spice Paste!)
                else if ((n.Contains("blender") || n.Contains("mixer")) &&
                         !HasAncestorNameContaining(t, "blender") && !HasAncestorNameContaining(t, "mixer") &&
                         t.GetComponent<MixerAppliance>() == null)
                {
                    EnsureRootEncapsulatingBoxCollider(t.gameObject, new Vector3(0.20f, 0.34f, 0.20f));
                    t.gameObject.AddComponent<MixerAppliance>();
                    EnsurePickable(t.gameObject, "Mixer Grinder", ItemSizeTier.Medium, ProductCategory.General);
                }
                // 4c. Tiffin Box (3-tier insulated carrier with stacked food slots!)
                else if (n.Contains("tiffin") && !n.Contains("slot") && !HasAncestorNameContaining(t, "tiffin"))
                {
                    var tUc = t.GetComponent<UniversalContainer>();
                    if (tUc != null) { tUc.IsInsulatedOrWarmingCase = true; EnsurePlateOrTraySlots(tUc, isTiffin: true); }
                }
                // 5. Cash Box / Drawer / Water Tap / Dustbin / Umbrella / Awning / Garland / Counter Cloth
                else if (!n.Contains("slot") && !n.Contains("snap") &&
                         t.GetComponent<IInteractable>() == null && t.GetComponentInParent<IInteractable>() == null)
                {
                    if ((n.Contains("cashbox") || n.Contains("galla")) &&
                        !HasAncestorNameContaining(t, "cashbox") && !HasAncestorNameContaining(t, "galla"))
                        BindEquipment(t.gameObject, EquipmentKind.CashBox, "Cash Box (Galla)");
                    else if (n.Contains("drawer") && !HasAncestorNameContaining(t, "drawer"))
                        BindEquipment(t.gameObject, EquipmentKind.Drawer, "Counter Drawer");
                    else if ((n.Contains("watertap") || n.Contains("water_tap") || n.Contains("_tap") || n.StartsWith("tap_", StringComparison.Ordinal)) &&
                             !HasAncestorNameContaining(t, "watertap"))
                        BindEquipment(t.gameObject, EquipmentKind.WaterTap, "Water Tap");
                    else if ((n.Contains("dustbin") || n.Contains("trash")) &&
                             !HasAncestorNameContaining(t, "dustbin") && !HasAncestorNameContaining(t, "trash"))
                        BindEquipment(t.gameObject, EquipmentKind.Dustbin, "Dustbin");
                    else if ((n.Contains("umbrella") || n.Contains("awning") || n.Contains("canopy_thela")) &&
                             !HasAncestorNameContaining(t, "umbrella") && !HasAncestorNameContaining(t, "awning"))
                        BindEquipment(t.gameObject, EquipmentKind.Awning, "Stall Awning");
                    else if (n.Contains("garland") || n.Contains("nimbu") || n.Contains("counterrunner"))
                        BindEquipment(t.gameObject, EquipmentKind.Decoration, t.name.Replace("_", " "));
                }
            }

            // Second pass: ensure all SteelPlate / CompartmentPlate / ServingTray have multi-bay PlateFoodBay SnapShelfSlots
            // and KetliThermos has heat retention enabled!
            var allContainers = UnityEngine.Object.FindObjectsByType<UniversalContainer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allContainers.Length; i++)
            {
                var uc = allContainers[i];
                if (uc == null) continue;
                if (uc.Archetype == VesselArchetype.SteelPlate ||
                    uc.Archetype == VesselArchetype.CompartmentPlate ||
                    uc.Archetype == VesselArchetype.ServingTray)
                {
                    EnsurePlateOrTraySlots(uc, isTiffin: false);
                }
                else if (uc.Archetype == VesselArchetype.KetliThermos)
                {
                    uc.IsInsulatedOrWarmingCase = true;
                    uc.HasLid = true;
                }
            }
        }

        private static void BindHingedAppliance(
            GameObject root, VesselArchetype archetype, string doorLabel,
            string[] doorKeywords, Vector3 openEulerDelta, bool chills)
        {
            if (root.GetComponentInChildren<HingedApplianceDoor>(true) != null) return;

            var uc = root.GetComponent<UniversalContainer>();
            if (uc != null)
            {
                uc.Archetype = archetype;
                uc.HasLid = true;
            }

            // Find door pivot (either Uc.LidPivot or matching child by keyword)
            Transform doorPivot = (uc != null && uc.LidPivot != null) ? uc.LidPivot : FindChildByKeywords(root.transform, doorKeywords);

            // Compute local bounds before disabling the doorway-blocking solid root BoxCollider
            Bounds localBounds = ComputeLocalBounds(root);
            // Detect whether the door is on the -Z face (App_MiniFridge / App_ColdDrinkCooler) or +Z face!
            bool doorAtMinZ = doorPivot != null
                ? (root.transform.InverseTransformPoint(doorPivot.position).z <= localBounds.center.z)
                : true;
            var rootCols = root.GetComponents<Collider>();
            bool disabledRootSolid = false;
            for (int ri = 0; ri < rootCols.Length; ri++)
            {
                if (rootCols[ri] != null && !rootCols[ri].isTrigger)
                {
                    rootCols[ri].enabled = false;
                    disabledRootSolid = true;
                }
            }
            if (disabledRootSolid)
                BuildHollowChassisColliders(root.transform, localBounds, doorAtMinZ);

            if (doorPivot != null)
            {
                bool hasClickableDoorCol = false;
                var cols = doorPivot.GetComponentsInChildren<Collider>(true);
                for (int ci = 0; ci < cols.Length; ci++)
                {
                    if (cols[ci] != null && cols[ci].enabled && !cols[ci].isTrigger)
                    {
                        hasClickableDoorCol = true;
                        break;
                    }
                }
                if (!hasClickableDoorCol)
                {
                    var bc = doorPivot.gameObject.AddComponent<BoxCollider>();
                    Bounds db = ComputeLocalBounds(doorPivot.gameObject);
                    bc.center = db.size.sqrMagnitude > 0.0001f ? db.center : Vector3.zero;
                    bc.size = Vector3.Max(db.size, new Vector3(0.32f, 0.42f, 0.08f));
                }
                var door = doorPivot.gameObject.AddComponent<HingedApplianceDoor>();
                door.Bind(uc, doorPivot, openEulerDelta, Vector3.zero, EquipmentMotionKind.HingeY, doorLabel);
                door.InteriorLight = root.GetComponentInChildren<Light>(true);
            }
            else
            {
                // Fallback: create a dedicated front-face door collider & interactable
                var proxyGo = new GameObject("Appliance_DoorInteractable");
                proxyGo.transform.SetParent(root.transform, false);
                proxyGo.transform.localPosition = new Vector3(localBounds.center.x, localBounds.center.y, doorAtMinZ ? localBounds.min.z : localBounds.max.z);
                var bc = proxyGo.AddComponent<BoxCollider>();
                bc.size = new Vector3(Mathf.Max(0.35f, localBounds.size.x), Mathf.Max(0.40f, localBounds.size.y), 0.06f);
                var door = proxyGo.AddComponent<HingedApplianceDoor>();
                door.Bind(uc, proxyGo.transform, openEulerDelta, Vector3.zero, EquipmentMotionKind.HingeY, doorLabel);
            }

            // Ensure at least one interior ChillerInterior SnapShelfSlot exists if fridge/cooler has none
            if (chills && root.GetComponentsInChildren<SnapShelfSlot>(true).Length == 0)
            {
                var slotGo = new GameObject("FridgeSlot_AutoShelf");
                slotGo.transform.SetParent(root.transform, false);
                slotGo.transform.localPosition = new Vector3(localBounds.center.x, localBounds.min.y + localBounds.size.y * 0.38f, localBounds.center.z);
                var sc = slotGo.AddComponent<BoxCollider>();
                sc.isTrigger = true;
                sc.size = new Vector3(Mathf.Max(0.30f, localBounds.size.x * 0.78f), 0.24f, Mathf.Max(0.30f, localBounds.size.z * 0.80f));
                var slot = slotGo.AddComponent<SnapShelfSlot>();
                slot.SlotLabel = "Fridge Shelf";
                slot.AcceptanceMode = SlotAcceptanceMode.ChillerInterior;
                slot.SetsRefrigeratedState = true;
                slot.SheltersFromRain = true;
                slot.ParentAppliance = uc;
            }
            EnsurePickable(root, uc != null ? uc.DisplayName : root.name.Replace("_", " "), ItemSizeTier.ExtraLarge, ProductCategory.DisplayCase);
        }

        private static void BuildHollowChassisColliders(Transform root, Bounds b, bool doorAtMinZ)
        {
            if (root.Find("Chassis_HollowColliders") != null) return;
            var host = new GameObject("Chassis_HollowColliders");
            host.transform.SetParent(root, false);
            float t = 0.04f;
            float sideDepth = Mathf.Max(0.02f, b.size.z - t * 1.5f);
            float backZ = doorAtMinZ ? (b.max.z - t * 0.5f) : (b.min.z + t * 0.5f);
            float sideCenterZ = doorAtMinZ ? (b.center.z + t * 0.75f) : (b.center.z - t * 0.75f);
            AddWall(host.transform, "Back",   new Vector3(b.center.x, b.center.y, backZ), new Vector3(b.size.x, b.size.y, t));
            AddWall(host.transform, "Bottom", new Vector3(b.center.x, b.min.y + t * 0.5f, sideCenterZ), new Vector3(b.size.x, t, sideDepth));
            AddWall(host.transform, "Top",    new Vector3(b.center.x, b.max.y - t * 0.5f, sideCenterZ), new Vector3(b.size.x, t, sideDepth));
            AddWall(host.transform, "Left",   new Vector3(b.min.x + t * 0.5f, b.center.y, sideCenterZ), new Vector3(t, b.size.y, sideDepth));
            AddWall(host.transform, "Right",  new Vector3(b.max.x - t * 0.5f, b.center.y, sideCenterZ), new Vector3(t, b.size.y, sideDepth));
        }

        private static void AddWall(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = Vector3.Max(size, Vector3.one * 0.02f);
        }

        private static void BindEquipment(GameObject go, EquipmentKind kind, string label)
        {
            EnsureEncapsulatingBoxCollider(go, new Vector3(0.30f, 0.25f, 0.30f));
            var eq = go.AddComponent<EquipmentInteractable>();
            eq.Kind = kind;
            eq.DisplayName = label;
        }

        private static void EnsureEncapsulatingBoxCollider(GameObject go, Vector3 fallbackSize)
        {
            if (go.GetComponentInChildren<Collider>(true) != null) return;
            Bounds b = ComputeLocalBounds(go);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = b.size.sqrMagnitude > 0.0001f ? b.center : new Vector3(0f, fallbackSize.y * 0.5f, 0f);
            bc.size = b.size.sqrMagnitude > 0.0001f ? b.size : fallbackSize;
        }

        private static Transform FindChildByKeywords(Transform root, string[] keywords)
        {
            var children = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i] == root) continue;
                string cn = children[i].name.ToLowerInvariant();
                for (int k = 0; k < keywords.Length; k++)
                    if (cn.Contains(keywords[k])) return children[i];
            }
            return null;
        }

        private static void EnsureRootEncapsulatingBoxCollider(GameObject go, Vector3 fallbackSize)
        {
            if (go.GetComponent<BoxCollider>() != null) return;
            Bounds b = ComputeLocalBounds(go);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = b.size.sqrMagnitude > 0.0001f ? b.center : new Vector3(0f, fallbackSize.y * 0.5f, 0f);
            bc.size = b.size.sqrMagnitude > 0.0001f ? Vector3.Max(b.size, fallbackSize * 0.8f) : fallbackSize;
        }

        private static void EnsurePickable(GameObject go, string label, ItemSizeTier tier, ProductCategory cat)
        {
            if (go.GetComponent<Rigidbody>() == null)
            {
                var rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = true;
            }
            if (go.GetComponent<GrabbableItem>() == null)
            {
                var g = go.AddComponent<GrabbableItem>();
                g.DisplayName = label;
                g.Kind = ChaiThela.Domain.ToolKind.Furniture;
            }
            var pl = go.GetComponent<PlaceableItem>();
            if (pl == null)
            {
                pl = go.AddComponent<PlaceableItem>();
                var visualModel = go.transform.Find("VisualModel");
                if (visualModel != null) pl.VisualRoot = visualModel;
                pl.ItemId = label;
                pl.SizeTier = tier;
                pl.Category = cat;
                pl.CaptureVisualBase();
                pl.CaptureOriginalScale();
            }
        }

        private static void BindGasStoveBurners(GameObject stoveGo, string lowerName)
        {
            var multi = stoveGo.GetComponent<ChaiThela.Advanced.MultiBurnerStove>();
            if (multi != null)
            {
                for (int i = 0; i < multi.BurnerCount; i++)
                {
                    var bs = multi.GetBurner(i);
                    if (bs == null || bs.CookwareAnchor == null) continue;
                    AttachBurnerSnapComponents(bs.CookwareAnchor.gameObject, $"Burner {i + 1}", bs.IsOn);
                }
                return;
            }

            if (stoveGo.GetComponentsInChildren<SnapShelfSlot>(true).Length > 0) return;

            // Reuse existing Snap_BurnerCenter on starter 1-burner stoves so child cookware (e.g. ChaiPatila) never skews burner height
            var existingAnchor = stoveGo.transform.Find("Snap_BurnerCenter");
            if (existingAnchor != null)
            {
                AttachBurnerSnapComponents(existingAnchor.gameObject, "Burner 1 Grate", false);
                return;
            }

            EnsureRootEncapsulatingBoxCollider(stoveGo, new Vector3(0.56f, 0.10f, 0.48f));
            Bounds b = ComputeLocalBounds(stoveGo);
            bool isFourBurner = lowerName.Contains("4") || lowerName.Contains("four") || (b.size.x > 0.45f && b.size.z > 0.40f);
            bool isTwoBurner = !isFourBurner && (lowerName.Contains("2") || lowerName.Contains("two") || b.size.x > 0.42f);

            Vector3[] offsets;
            if (isFourBurner)
            {
                float dx = Mathf.Max(0.11f, b.size.x * 0.24f);
                float dz = Mathf.Max(0.10f, b.size.z * 0.23f);
                float topY = b.max.y + 0.005f;
                offsets = new[]
                {
                    new Vector3(b.center.x - dx, topY, b.center.z - dz),
                    new Vector3(b.center.x + dx, topY, b.center.z - dz),
                    new Vector3(b.center.x - dx, topY, b.center.z + dz),
                    new Vector3(b.center.x + dx, topY, b.center.z + dz)
                };
            }
            else if (isTwoBurner)
            {
                float dx = Mathf.Max(0.12f, b.size.x * 0.24f);
                float topY = b.max.y + 0.005f;
                offsets = new[]
                {
                    new Vector3(b.center.x - dx, topY, b.center.z),
                    new Vector3(b.center.x + dx, topY, b.center.z)
                };
            }
            else
            {
                offsets = new[] { new Vector3(b.center.x, b.max.y + 0.005f, b.center.z) };
            }

            for (int i = 0; i < offsets.Length; i++)
            {
                var bGo = new GameObject($"Burner_Auto_{i + 1}");
                bGo.transform.SetParent(stoveGo.transform, false);
                bGo.transform.localPosition = offsets[i];
                AttachBurnerSnapComponents(bGo, $"Burner {i + 1} Grate", false);
            }
        }

        private static void AttachBurnerSnapComponents(GameObject go, string label, bool startLit)
        {
            var burner = go.GetComponent<ModularGasBurner>() ?? go.AddComponent<ModularGasBurner>();
            burner.BurnerName = label;
            if (startLit) { burner.IsConnectedToCylinder = true; burner.GasState = BurnerGasState.Lit; }

            var mount = go.GetComponent<BurnerMountSlot>() ?? go.AddComponent<BurnerMountSlot>();
            mount.LinkedBurner = burner;
            mount.MountPoint = go.transform;

            if (go.GetComponent<BoxCollider>() == null)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.isTrigger = true;
                bc.size = new Vector3(0.20f, 0.06f, 0.20f);
            }

            var slot = go.GetComponent<SnapShelfSlot>() ?? go.AddComponent<SnapShelfSlot>();
            slot.SlotLabel = label;
            slot.AcceptanceMode = SlotAcceptanceMode.StoveBurnerGrate;
            slot.MaxAllowedSize = ItemSizeTier.Large;
            slot.LinkedBurner = burner;
        }

        private static void EnsurePlateOrTraySlots(UniversalContainer uc, bool isTiffin)
        {
            if (uc.GetComponentsInChildren<SnapShelfSlot>(true).Length > 0) return;
            Bounds b = ComputeLocalBounds(uc.gameObject);
            float topY = b.size.sqrMagnitude > 0.0001f ? b.max.y + 0.004f : 0.02f;
            float sx = Mathf.Max(0.20f, b.size.x);
            float sz = Mathf.Max(0.18f, b.size.z);

            Vector3[] bays;
            if (isTiffin)
            {
                bays = new[]
                {
                    new Vector3(b.center.x, b.min.y + b.size.y * 0.30f, b.center.z),
                    new Vector3(b.center.x, b.min.y + b.size.y * 0.65f, b.center.z)
                };
            }
            else if (uc.Archetype == VesselArchetype.ServingTray)
            {
                float dx = sx * 0.30f;
                float dz = sz * 0.22f;
                bays = new[]
                {
                    new Vector3(b.center.x - dx, topY, b.center.z - dz),
                    new Vector3(b.center.x,      topY, b.center.z - dz),
                    new Vector3(b.center.x + dx, topY, b.center.z - dz),
                    new Vector3(b.center.x - dx, topY, b.center.z + dz),
                    new Vector3(b.center.x,      topY, b.center.z + dz),
                    new Vector3(b.center.x + dx, topY, b.center.z + dz)
                };
            }
            else
            {
                float dx = sx * 0.24f;
                float dz = sz * 0.22f;
                bays = new[]
                {
                    new Vector3(b.center.x - dx * 0.7f, topY, b.center.z - dz * 0.3f),
                    new Vector3(b.center.x + dx * 0.8f, topY, b.center.z + dz * 0.7f),
                    new Vector3(b.center.x + dx * 0.8f, topY, b.center.z - dz * 0.7f),
                    new Vector3(b.center.x - dx * 0.7f, topY, b.center.z + dz * 0.7f)
                };
            }

            for (int i = 0; i < bays.Length; i++)
            {
                var bayGo = new GameObject($"PlateBay_{i + 1}");
                bayGo.transform.SetParent(uc.transform, false);
                bayGo.transform.localPosition = bays[i];
                var sc = bayGo.AddComponent<BoxCollider>();
                sc.isTrigger = true;
                sc.size = new Vector3(0.09f, 0.05f, 0.09f);
                var slot = bayGo.AddComponent<SnapShelfSlot>();
                slot.SlotLabel = $"{uc.DisplayName} Slot {i + 1}";
                slot.AcceptanceMode = SlotAcceptanceMode.PlateFoodBay;
                slot.MaxAllowedSize = ItemSizeTier.Small;
                slot.SheltersFromRain = true;
                slot.ParentAppliance = uc;
            }
        }

        private static Bounds ComputeLocalBounds(GameObject go)
        {
            var mfs = go.GetComponentsInChildren<MeshFilter>(false);
            bool has = false;
            Bounds localB = default;
            for (int i = 0; i < mfs.Length; i++)
            {
                var mf = mfs[i];
                if (mf == null || mf.sharedMesh == null) continue;
                // Exclude nested separate interactable/grabbable children (e.g. Prop_ChaiPatila sitting on Prop_Stove_Gas)
                if (mf.transform != go.transform)
                {
                    var parentGrab = mf.GetComponentInParent<GrabbableItem>();
                    if (parentGrab != null && parentGrab.gameObject != go) continue;
                    var parentPlace = mf.GetComponentInParent<PlaceableItem>();
                    if (parentPlace != null && parentPlace.gameObject != go) continue;
                }
                Bounds mb = mf.sharedMesh.bounds;
                Vector3 c = mb.center;
                Vector3 e = mb.extents;
                for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 worldPt = mf.transform.TransformPoint(new Vector3(c.x + e.x * sx, c.y + e.y * sy, c.z + e.z * sz));
                    Vector3 localPt = go.transform.InverseTransformPoint(worldPt);
                    if (!has) { localB = new Bounds(localPt, Vector3.zero); has = true; }
                    else localB.Encapsulate(localPt);
                }
            }
            if (has) return localB;
            return new Bounds(Vector3.zero, Vector3.zero);
        }
    }
}
