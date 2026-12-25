using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Gameplay;

namespace ChaiThela.Advanced
{
    /// <summary>
    /// Procedural builder for the flagship 3.20m W x 1.16m D x 2.48m H stylized Indian
    /// Advanced Multi-Shelf Food Thela. Completely self-contained under ChaiThela.Advanced.
    /// </summary>
    public static class AdvancedThelaBuilder
    {
        public const float TotalWidth = 3.20f;   // X: -1.60 .. +1.60
        public const float TotalDepth = 1.16f;   // Z: -0.58 .. +0.58
        public const float TotalHeight = 2.48f;  // Y:  0.00 .. +2.48
        public const float WheelRadius = 0.28f;

        private const float CabinetWidth = 2.72f;   // X: -1.36 .. +1.36
        private const float CabinetDepth = 0.88f;   // Z: -0.44 .. +0.44
        private const float CabinetBottomY = 0.36f;
        private const float CabinetTopY = 0.90f;
        private const float DeckBottomY = 0.90f;
        private const float DeckHeight = 0.045f;
        private const float DeckTopY = DeckBottomY + DeckHeight; // 0.945m
        private const float CanopyBaseY = 2.20f;

        public static AdvancedThelaController BuildAdvancedThela(Vector3 position, float yaw = 0f)
        {
            var root = new GameObject("AdvancedFoodThela");
            root.transform.position = position;
            root.transform.eulerAngles = new Vector3(0f, yaw, 0f);

            var ctrl = root.AddComponent<AdvancedThelaController>();
            ctrl.WheelRadius = WheelRadius;

            // Core stylized palette materials
            var teakMat = GamePalette.MakeToon("Mat_AdvTeak", GamePalette.AgedTeak, 0.20f, 0.08f, 0.0038f);
            var darkWoodMat = GamePalette.MakeToon("Mat_AdvDarkWood", GamePalette.DarkWood, 0.16f, 0.08f, 0.0036f);
            var royalTealMat = GamePalette.MakeToon("Mat_AdvRoyalTeal", GamePalette.RoyalTeal, 0.22f, 0.12f, 0.0036f);
            var brassMat = GamePalette.MakeToon("Mat_AdvBrass", GamePalette.Brass, 0.34f, 0.48f, 0.0024f);
            var steelMat = GamePalette.MakeToon("Mat_AdvSteel", GamePalette.Steel, 0.28f, 0.36f, 0.0028f);
            var steelDarkMat = GamePalette.MakeToon("Mat_AdvSteelDark", GamePalette.SteelDark, 0.18f, 0.24f, 0.0026f);
            var ironMat = GamePalette.MakeToon("Mat_AdvIron", new Color(0.18f, 0.18f, 0.21f), 0.14f, 0.22f, 0.0028f);
            var rubberMat = GamePalette.MakeToon("Mat_AdvRubber", new Color(0.12f, 0.12f, 0.13f), 0.08f, 0.06f, 0.0018f);
            var glassMat = MakeCleanGlassMat("Mat_AdvShelfGlass", new Color(0.76f, 0.90f, 0.94f, 0.26f));
            var bulbMat = GamePalette.MakeToon("Mat_AdvWarmBulb", GamePalette.WarmBulbGlow, 0.20f, 0.10f, 0f, GamePalette.WarmBulbGlow * 1.85f);
            var ledStripMat = GamePalette.MakeToon("Mat_AdvShelfLed", GamePalette.WarmBulbGlow, 0.12f, 0.10f, 0f, GamePalette.WarmBulbGlow * 1.25f);

            // 1. Heavy undercarriage, 10-spoke wheels (0.28m radius), axles, mudguards & side push handles
            BuildRunningGearAndHandles(root.transform, ctrl, ironMat, teakMat, brassMat, rubberMat);

            // 2. Recessed hollow underside storage compartment + dual slatted doors + interior props
            BuildUndersideStorageCabinet(root.transform, ctrl, teakMat, darkWoodMat, royalTealMat, brassMat, ironMat, steelMat);

            // 3. Dual-zone stainless steel main deck + front hinged customer service ledge
            BuildMainDeckAndServiceLedge(root.transform, steelMat, steelDarkMat, teakMat, brassMat, ironMat);

            // 4. Corner canopy posts, wood/teal wing walls, brass corner gussets, splashback & utensil hook rail
            BuildFrameWallsAndUtensils(root.transform, ctrl, teakMat, darkWoodMat, royalTealMat, brassMat, steelMat, ironMat);

            // 5. Left Zone: Modular stove bay anchor + resting rack
            var stoveAnchor = new GameObject("StoveBayAnchor").transform;
            stoveAnchor.SetParent(root.transform, false);
            stoveAnchor.localPosition = new Vector3(-0.76f, DeckTopY, -0.02f);
            ctrl.StoveBayAnchor = stoveAnchor;

            BuildSideRestingRack(root.transform, steelMat, brassMat);

            // 6. Right Zone: 3-tier glass/brass display shelf frame holding 6 FoodCaseSlots!
            BuildThreeTierDisplayShelves(root.transform, ctrl, brassMat, steelMat, ironMat, glassMat, ledStripMat);

            // 7. Solid double-thick vermilion/saffron arched roof canopy (_OutlineWidth = 0), garland, signboard & warm bulbs!
            BuildCanopyGarlandSignAndLights(root.transform, ctrl, brassMat, darkWoodMat, royalTealMat, ironMat, bulbMat);

            // 8. Starter Showpiece Loadout: 3-Burner Stove (Patila + Kadhai + PressureCooker) & 2 Cases (Samosa + Poha)
            ctrl.UpgradeStove(BuyableStoveTier.ThreeBurner, chargeCash: false);
            if (ctrl.ActiveStove != null)
            {
                ctrl.ActiveStove.PlaceCookware(0, CookwareType.Patila);
                ctrl.ActiveStove.PlaceCookware(1, CookwareType.Kadhai);
                ctrl.ActiveStove.PlaceCookware(2, CookwareType.PressureCooker);
                // Gently ignite left burner so stall greets the player with living blue flame & soft steam!
                ctrl.ActiveStove.SetBurnerOn(0, true);
            }

            if (ctrl.ShelfSlots.Count >= 2)
            {
                ctrl.PlaceCaseInSlot(ctrl.ShelfSlots[0], DisplayCaseKind.Samosa, chargeCash: false);
                ctrl.PlaceCaseInSlot(ctrl.ShelfSlots[1], DisplayCaseKind.Poha, chargeCash: false);
            }

            ctrl.CaptureDoorBaseRotations();
            ctrl.SetLightsOn(true);

            return ctrl;
        }

        private static void BuildRunningGearAndHandles(
            Transform root, AdvancedThelaController ctrl,
            Material ironMat, Material woodMat, Material brassMat, Material rubberMat)
        {
            var gear = new GameObject("RunningGear").transform;
            gear.SetParent(root, false);

            // Twin solid steel longitudinal chassis rails beneath cabinet
            for (int sz = -1; sz <= 1; sz += 2)
            {
                ProceduralMeshFactory.MakePrimitive($"ChassisRail_{sz}", PrimitiveType.Cube, ironMat, gear,
                    new Vector3(0f, CabinetBottomY - 0.030f, sz * 0.34f), Vector3.zero,
                    new Vector3(CabinetWidth + 0.14f, 0.056f, 0.065f));
            }
            // Cross chassis struts
            for (int i = -1; i <= 1; i++)
            {
                ProceduralMeshFactory.MakePrimitive($"ChassisCross_{i}", PrimitiveType.Cube, ironMat, gear,
                    new Vector3(i * 1.12f, CabinetBottomY - 0.030f, 0f), Vector3.zero,
                    new Vector3(0.065f, 0.052f, 0.72f));
            }

            // Left & right axles (X = ±1.12, Y = WheelRadius = 0.28m) + 4 heavy 10-spoke wheels!
            float[] axleXs = { -1.12f, 1.12f };
            float wheelZ = 0.51f; // Tire width 0.064m -> outer face 0.542m (cleanly inside 1.16m D!)

            foreach (float ax in axleXs)
            {
                // Solid steel axle shaft running cleanly side-to-side (rotated to point along Z!)
                ProceduralMeshFactory.MakePrimitive($"Axle_{ax:F1}", PrimitiveType.Cylinder, ironMat, gear,
                    new Vector3(ax, WheelRadius, 0f), new Vector3(90f, 0f, 0f),
                    new Vector3(0.044f, wheelZ + 0.05f, 0.044f));

                // Axle riser brackets bolted up to chassis rails
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    ProceduralMeshFactory.MakePrimitive($"AxleBracket_{ax:F1}_{sz}", PrimitiveType.Cube, ironMat, gear,
                        new Vector3(ax, WheelRadius + 0.038f, sz * 0.34f), Vector3.zero,
                        new Vector3(0.088f, 0.072f, 0.082f));

                    // Build heavy 10-spoke iron/wood wheel centered flush on ground (y = 0.28m)
                    var wheel = BuildTenSpokeWheel($"Wheel_{ax:F1}_{sz}", gear,
                        new Vector3(ax, WheelRadius, sz * wheelZ), WheelRadius, rubberMat, woodMat, ironMat, brassMat);
                    ctrl.Wheels.Add(wheel.transform);

                    // Curved iron mudguard fender arching above each wheel
                    BuildWheelMudguard($"Mudguard_{ax:F1}_{sz}", gear,
                        new Vector3(ax, WheelRadius, sz * wheelZ), WheelRadius + 0.048f, ironMat, brassMat);
                }
            }

            // Side push handles with ribbed rubber grips (both ends: X = ±1.60 -> ±1.78)
            for (int side = -1; side <= 1; side += 2)
            {
                var hRoot = new GameObject(side < 0 ? "PushHandle_Left" : "PushHandle_Right").transform;
                hRoot.SetParent(root, false);
                hRoot.localPosition = new Vector3(side * (TotalWidth * 0.5f), DeckBottomY + 0.02f, 0f);

                // Dual wrought-iron angled support arms
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    ProceduralMeshFactory.MakePrimitive($"Arm_{sz}", PrimitiveType.Cube, ironMat, hRoot,
                        new Vector3(side * 0.085f, 0.01f, sz * 0.30f),
                        new Vector3(0f, 0f, side * -12f),
                        new Vector3(0.18f, 0.030f, 0.030f));
                    // Brass collar mounting plate
                    ProceduralMeshFactory.MakePrimitive($"Flange_{sz}", PrimitiveType.Cube, brassMat, hRoot,
                        new Vector3(side * 0.008f, 0f, sz * 0.30f), Vector3.zero,
                        new Vector3(0.022f, 0.068f, 0.068f));
                }

                // Horizontal tubular crossbar with rubber grip sleeve
                ProceduralMeshFactory.MakePrimitive("CrossBar", PrimitiveType.Cylinder, ironMat, hRoot,
                    new Vector3(side * 0.165f, 0.028f, 0f), new Vector3(90f, 0f, 0f),
                    new Vector3(0.032f, 0.33f, 0.032f));
                ProceduralMeshFactory.MakePrimitive("RubberGrip", PrimitiveType.Cylinder, rubberMat, hRoot,
                    new Vector3(side * 0.165f, 0.028f, 0f), new Vector3(90f, 0f, 0f),
                    new Vector3(0.044f, 0.21f, 0.044f));

                // Ribbed brass end caps
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    ProceduralMeshFactory.MakePrimitive($"GripCap_{sz}", PrimitiveType.Sphere, brassMat, hRoot,
                        new Vector3(side * 0.165f, 0.028f, sz * 0.33f), Vector3.zero,
                        new Vector3(0.042f, 0.042f, 0.042f));
                }

                // Generous interactable collider on handles for easy [E] push/park
                var col = hRoot.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(side * 0.13f, 0.028f, 0f);
                col.size = new Vector3(0.18f, 0.20f, 0.72f);

                var pushComp = hRoot.gameObject.AddComponent<AdvancedPushHandle>();
                pushComp.Owner = ctrl;
            }
        }

        private static GameObject BuildTenSpokeWheel(
            string name, Transform parent, Vector3 localPos, float radius,
            Material tireMat, Material woodMat, Material ironMat, Material brassMat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            // Orient wheel axle along Z (cylinder axis rotated 90° around X!)
            // Outer heavy iron-banded rubber tread ring
            ProceduralMeshFactory.MakePrimitive("Tire", PrimitiveType.Cylinder, tireMat, root.transform,
                Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(radius * 2f, 0.032f, radius * 2f));
            // Classic aged-teak wooden inner felloe rim
            ProceduralMeshFactory.MakePrimitive("WoodRim", PrimitiveType.Cylinder, woodMat, root.transform,
                Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(radius * 1.72f, 0.036f, radius * 1.72f));
            // Cut-out illusion center disc (smaller dark hub well) + solid brass-capped hub
            ProceduralMeshFactory.MakePrimitive("RimInnerBand", PrimitiveType.Cylinder, ironMat, root.transform,
                Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(radius * 1.50f, 0.039f, radius * 1.50f));
            ProceduralMeshFactory.MakePrimitive("Hub", PrimitiveType.Cylinder, ironMat, root.transform,
                Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(radius * 0.34f, 0.056f, radius * 0.34f));
            ProceduralMeshFactory.MakePrimitive("BrassHubCap", PrimitiveType.Cylinder, brassMat, root.transform,
                Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(radius * 0.20f, 0.068f, radius * 0.20f));

            // 10 crisp radial iron/wood spokes (36° apart!)
            for (int i = 0; i < 10; i++)
            {
                float ang = i * 36f;
                Material sm = (i % 2 == 0) ? woodMat : brassMat;
                ProceduralMeshFactory.MakePrimitive($"Spoke_{i}", PrimitiveType.Cube, sm, root.transform,
                    Vector3.zero, new Vector3(0f, 0f, ang),
                    new Vector3(0.020f, radius * 1.52f, 0.044f));
            }

            return root;
        }

        private static void BuildWheelMudguard(
            string name, Transform parent, Vector3 wheelCenter, float arcRadius, Material ironMat, Material brassMat)
        {
            var mg = new GameObject(name).transform;
            mg.SetParent(parent, false);
            mg.localPosition = wheelCenter;

            // Segmented curved arch fender across upper 120° of wheel
            int segs = 5;
            for (int i = 0; i < segs; i++)
            {
                float frac = (i + 0.5f) / segs;
                float deg = Mathf.Lerp(-52f, 52f, frac);
                float rad = deg * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Sin(rad) * arcRadius, Mathf.Cos(rad) * arcRadius, 0f);
                ProceduralMeshFactory.MakePrimitive($"Seg_{i}", PrimitiveType.Cube, ironMat, mg,
                    pos, new Vector3(0f, 0f, -deg), new Vector3(0.115f, 0.014f, 0.092f));
            }
            // Side brass trim studs on fender ends
            ProceduralMeshFactory.MakePrimitive("FenderLip_L", PrimitiveType.Cube, brassMat, mg,
                new Vector3(-Mathf.Sin(52f * Mathf.Deg2Rad) * arcRadius, Mathf.Cos(52f * Mathf.Deg2Rad) * arcRadius, 0f),
                new Vector3(0f, 0f, 52f), new Vector3(0.018f, 0.018f, 0.096f));
            ProceduralMeshFactory.MakePrimitive("FenderLip_R", PrimitiveType.Cube, brassMat, mg,
                new Vector3(Mathf.Sin(52f * Mathf.Deg2Rad) * arcRadius, Mathf.Cos(52f * Mathf.Deg2Rad) * arcRadius, 0f),
                new Vector3(0f, 0f, -52f), new Vector3(0.018f, 0.018f, 0.096f));
        }

        private static void BuildUndersideStorageCabinet(
            Transform root, AdvancedThelaController ctrl,
            Material teakMat, Material darkWoodMat, Material royalTealMat,
            Material brassMat, Material ironMat, Material steelMat)
        {
            var cab = new GameObject("UndersideStorageCompartment").transform;
            cab.SetParent(root, false);

            float wallT = 0.036f;
            float cabH = CabinetTopY - CabinetBottomY; // 0.54m
            float cabMidY = CabinetBottomY + cabH * 0.5f;
            float halfW = CabinetWidth * 0.5f; // 1.36m
            float halfD = CabinetDepth * 0.5f; // 0.44m

            // Floor slab & ceiling slab (solid bottom/top enclosure!)
            ProceduralMeshFactory.MakePrimitive("CabFloor", PrimitiveType.Cube, darkWoodMat, cab,
                new Vector3(0f, CabinetBottomY + wallT * 0.5f, 0f), Vector3.zero,
                new Vector3(CabinetWidth, wallT, CabinetDepth), keepCollider: true);
            ProceduralMeshFactory.MakePrimitive("CabCeiling", PrimitiveType.Cube, darkWoodMat, cab,
                new Vector3(0f, CabinetTopY - wallT * 0.5f, 0f), Vector3.zero,
                new Vector3(CabinetWidth, wallT, CabinetDepth));

            // Customer-facing front wall (+Z) with framed royal-teal decorative panels & slats!
            ProceduralMeshFactory.MakePrimitive("FrontWall", PrimitiveType.Cube, teakMat, cab,
                new Vector3(0f, cabMidY, halfD - wallT * 0.5f), Vector3.zero,
                new Vector3(CabinetWidth, cabH, wallT), keepCollider: true);

            // 3 framed royal-teal wainscoting panels across customer front skirt!
            for (int p = -1; p <= 1; p++)
            {
                float px = p * 0.86f;
                ProceduralMeshFactory.MakePrimitive($"FrontPanelFrame_{p}", PrimitiveType.Cube, darkWoodMat, cab,
                    new Vector3(px, cabMidY, halfD + 0.008f), Vector3.zero,
                    new Vector3(0.76f, cabH - 0.10f, 0.018f));
                ProceduralMeshFactory.MakePrimitive($"FrontPanelTeal_{p}", PrimitiveType.Cube, royalTealMat, cab,
                    new Vector3(px, cabMidY, halfD + 0.016f), Vector3.zero,
                    new Vector3(0.68f, cabH - 0.16f, 0.012f));
                // Brass corner rivets on each front panel
                for (int rx = -1; rx <= 1; rx += 2)
                {
                    for (int ry = -1; ry <= 1; ry += 2)
                    {
                        ProceduralMeshFactory.MakePrimitive($"Rivet_{p}_{rx}_{ry}", PrimitiveType.Sphere, brassMat, cab,
                            new Vector3(px + rx * 0.31f, cabMidY + ry * 0.15f, halfD + 0.024f),
                            Vector3.zero, new Vector3(0.020f, 0.020f, 0.014f));
                    }
                }
            }
            // Horizontal brass molding belt along lower & upper customer fascia
            ProceduralMeshFactory.MakePrimitive("FrontBrassBeltTop", PrimitiveType.Cube, brassMat, cab,
                new Vector3(0f, CabinetTopY - 0.024f, halfD + 0.022f), Vector3.zero,
                new Vector3(CabinetWidth + 0.02f, 0.022f, 0.016f));
            ProceduralMeshFactory.MakePrimitive("FrontBrassBeltBot", PrimitiveType.Cube, brassMat, cab,
                new Vector3(0f, CabinetBottomY + 0.024f, halfD + 0.022f), Vector3.zero,
                new Vector3(CabinetWidth + 0.02f, 0.022f, 0.016f));

            // Left & right side walls (X = ±1.36)
            for (int side = -1; side <= 1; side += 2)
            {
                ProceduralMeshFactory.MakePrimitive(side < 0 ? "SideWall_L" : "SideWall_R", PrimitiveType.Cube, teakMat, cab,
                    new Vector3(side * (halfW - wallT * 0.5f), cabMidY, 0f), Vector3.zero,
                    new Vector3(wallT, cabH, CabinetDepth), keepCollider: true);
                ProceduralMeshFactory.MakePrimitive($"SideTealInset_{side}", PrimitiveType.Cube, royalTealMat, cab,
                    new Vector3(side * (halfW + 0.006f), cabMidY, 0f), Vector3.zero,
                    new Vector3(0.012f, cabH - 0.14f, CabinetDepth - 0.16f));
            }

            // Internal horizontal center shelf spanning right dry-storage bay (+X side, leaving left tall bay for LPG cylinder!)
            ProceduralMeshFactory.MakePrimitive("InternalDivider", PrimitiveType.Cube, darkWoodMat, cab,
                new Vector3(-0.34f, cabMidY, 0f), Vector3.zero,
                new Vector3(0.032f, cabH - wallT * 2f, CabinetDepth - 0.08f));
            ProceduralMeshFactory.MakePrimitive("InternalCenterShelf", PrimitiveType.Cube, teakMat, cab,
                new Vector3(0.50f, 0.625f, 0.01f), Vector3.zero,
                new Vector3(1.66f, 0.024f, CabinetDepth - 0.10f));
            ProceduralMeshFactory.MakePrimitive("ShelfBrassLip", PrimitiveType.Cube, brassMat, cab,
                new Vector3(0.50f, 0.630f, -halfD + 0.055f), Vector3.zero,
                new Vector3(1.66f, 0.028f, 0.014f));

            // Interior props (immediately visible when slatted doors swing open!)
            BuildStorageInteriorProps(cab, teakMat, darkWoodMat, brassMat, ironMat, steelMat);

            // Dual slatted wooden doors hinged on outer rear edges (X = ±1.34, Z = -0.445)
            float doorWidth = (CabinetWidth - 0.06f) * 0.5f; // ~1.33m wide per door? Split elegantly into dual 1.32m doors!
            float doorHeight = cabH - 0.05f;
            float doorZ = -halfD - 0.016f;

            // Left door pivot at X = -halfW + 0.03f, door extends inward toward +X
            var leftPivot = new GameObject("LeftDoorPivot").transform;
            leftPivot.SetParent(cab, false);
            leftPivot.localPosition = new Vector3(-halfW + 0.025f, cabMidY, doorZ);
            BuildSlattedCabinetDoor(leftPivot, doorWidth, doorHeight, isLeft: true, teakMat, darkWoodMat, brassMat);
            ctrl.LeftDoorPivot = leftPivot;

            // Right door pivot at X = +halfW - 0.03f, door extends inward toward -X
            var rightPivot = new GameObject("RightDoorPivot").transform;
            rightPivot.SetParent(cab, false);
            rightPivot.localPosition = new Vector3(halfW - 0.025f, cabMidY, doorZ);
            BuildSlattedCabinetDoor(rightPivot, doorWidth, doorHeight, isLeft: false, teakMat, darkWoodMat, brassMat);
            ctrl.RightDoorPivot = rightPivot;

            // Interactable door trigger collider spanning rear doorway so aiming at either door toggles both!
            var doorInteract = new GameObject("StorageDoorsInteract");
            doorInteract.transform.SetParent(cab, false);
            doorInteract.transform.localPosition = new Vector3(0f, cabMidY, doorZ - 0.02f);
            var col = doorInteract.AddComponent<BoxCollider>();
            col.size = new Vector3(CabinetWidth - 0.08f, doorHeight, 0.14f);
            col.isTrigger = false;
            var doorsComp = doorInteract.AddComponent<AdvancedStorageDoors>();
            doorsComp.Owner = ctrl;
        }

        private static void BuildSlattedCabinetDoor(
            Transform pivot, float width, float height, bool isLeft,
            Material teakMat, Material darkWoodMat, Material brassMat)
        {
            float dir = isLeft ? 1f : -1f;
            float centerX = dir * width * 0.5f;
            float stileW = 0.060f;
            float railH = 0.056f;
            float thick = 0.028f;

            // Outer frame stiles & rails
            ProceduralMeshFactory.MakePrimitive("StileOuter", PrimitiveType.Cube, darkWoodMat, pivot,
                new Vector3(dir * stileW * 0.5f, 0f, 0f), Vector3.zero, new Vector3(stileW, height, thick));
            ProceduralMeshFactory.MakePrimitive("StileInner", PrimitiveType.Cube, darkWoodMat, pivot,
                new Vector3(dir * (width - stileW * 0.5f), 0f, 0f), Vector3.zero, new Vector3(stileW, height, thick));
            ProceduralMeshFactory.MakePrimitive("RailTop", PrimitiveType.Cube, darkWoodMat, pivot,
                new Vector3(centerX, height * 0.5f - railH * 0.5f, 0f), Vector3.zero, new Vector3(width - 0.008f, railH, thick));
            ProceduralMeshFactory.MakePrimitive("RailBot", PrimitiveType.Cube, darkWoodMat, pivot,
                new Vector3(centerX, -height * 0.5f + railH * 0.5f, 0f), Vector3.zero, new Vector3(width - 0.008f, railH, thick));

            // 6 horizontal wooden slats with crisp recessed shadow gaps!
            int slats = 6;
            float innerH = height - railH * 2f - 0.01f;
            float slatStep = innerH / slats;
            for (int i = 0; i < slats; i++)
            {
                float sy = -innerH * 0.5f + slatStep * (i + 0.5f);
                ProceduralMeshFactory.MakePrimitive($"Slat_{i}", PrimitiveType.Cube, teakMat, pivot,
                    new Vector3(centerX, sy, 0.002f), Vector3.zero,
                    new Vector3(width - stileW * 2f - 0.008f, slatStep - 0.011f, thick * 0.72f));
            }

            // Twin brass hinge barrels along outer hinge edge
            for (int h = -1; h <= 1; h += 2)
            {
                ProceduralMeshFactory.MakePrimitive($"Hinge_{h}", PrimitiveType.Cylinder, brassMat, pivot,
                    new Vector3(0f, h * (height * 0.30f), -0.014f), Vector3.zero,
                    new Vector3(0.022f, 0.032f, 0.022f));
            }

            // Polished brass pull handle near center meeting seam
            float handleX = dir * (width - 0.095f);
            ProceduralMeshFactory.MakePrimitive("PullBackplate", PrimitiveType.Cube, brassMat, pivot,
                new Vector3(handleX, 0.02f, -0.018f), Vector3.zero, new Vector3(0.028f, 0.110f, 0.008f));
            ProceduralMeshFactory.MakePrimitive("PullGrip", PrimitiveType.Cylinder, brassMat, pivot,
                new Vector3(handleX, 0.02f, -0.040f), Vector3.zero, new Vector3(0.016f, 0.042f, 0.016f));
        }

        private static void BuildStorageInteriorProps(
            Transform cab, Material teakMat, Material darkWoodMat, Material brassMat, Material ironMat, Material steelMat)
        {
            var props = new GameObject("InteriorProps").transform;
            props.SetParent(cab, false);

            // 1. Spare red LPG gas cylinder inside left utility bay!
            var cylMat = GamePalette.MakeToon("Mat_AdvCylinderRed", GamePalette.CylinderRed, 0.24f, 0.28f, 0.0028f);
            var hoseMat = GamePalette.MakeToon("Mat_AdvGasHose", GamePalette.HoseGreen, 0.16f, 0.14f, 0.0018f);
            Mesh cylMesh = ProceduralMeshFactory.CreateGasCylinderMesh();
            var cylObj = ProceduralMeshFactory.MakePart("SpareGasCylinder", cylMesh, cylMat, props,
                new Vector3(-0.88f, CabinetBottomY + 0.036f, 0.02f), Vector3.zero, new Vector3(0.76f, 0.72f, 0.76f));
            var cylCol = cylObj.AddComponent<BoxCollider>();
            cylCol.size = new Vector3(0.32f, 0.56f, 0.32f);
            cylCol.center = new Vector3(0, 0.28f, 0);
            cylObj.AddComponent<AdvancedSimpleInteract>().Init("Spare LPG Cylinder (14.2 kg)", "[E] Check Gas Level", "Gas Cylinder 94% Full · Ready!");
            // Brass valve cap & green regulator hose curving toward stove underside
            ProceduralMeshFactory.MakePrimitive("Regulator", PrimitiveType.Cylinder, brassMat, props,
                new Vector3(-0.88f, CabinetBottomY + 0.455f, 0.02f), Vector3.zero, new Vector3(0.056f, 0.016f, 0.056f));
            ProceduralMeshFactory.MakePrimitive("GasHoseA", PrimitiveType.Cylinder, hoseMat, props,
                new Vector3(-0.80f, CabinetBottomY + 0.46f, 0.12f), new Vector3(68f, 34f, 0f), new Vector3(0.016f, 0.11f, 0.016f));

            // 2. Stacked slatted wooden supply crates (lower right bay!)
            var boxA = GamePalette.MakeToon("Mat_CrateCartonA", GamePalette.Saffron, 0.16f, 0.08f, 0.0018f);
            var boxB = GamePalette.MakeToon("Mat_CrateCartonB", GamePalette.WallCream, 0.16f, 0.08f, 0.0018f);
            BuildSupplyCrate(props, new Vector3(0.18f, CabinetBottomY + 0.036f, 0.02f), new Vector3(0.42f, 0.19f, 0.36f), teakMat, darkWoodMat, boxA);
            BuildSupplyCrate(props, new Vector3(0.68f, CabinetBottomY + 0.036f, 0.04f), new Vector3(0.38f, 0.18f, 0.34f), teakMat, darkWoodMat, boxB);

            // 3. Plump burlap spice sacks tied with tan rope (on internal center shelf!)
            var sackMat = GamePalette.MakeToon("Mat_SpiceSack", GamePalette.Hex("#B39264"), 0.14f, 0.05f, 0.0022f);
            var ropeMat = GamePalette.MakeToon("Mat_SackRope", GamePalette.RopeTan, 0.14f, 0.04f, 0f);
            Vector3[] sackPos = { new Vector3(-0.08f, 0.72f, 0.06f), new Vector3(0.16f, 0.71f, 0.04f) };
            for (int i = 0; i < sackPos.Length; i++)
            {
                var sack = new GameObject($"SpiceSack_{i}").transform;
                sack.SetParent(props, false);
                sack.localPosition = sackPos[i];
                sack.localEulerAngles = new Vector3(0f, i * 28f - 10f, 0f);
                ProceduralMeshFactory.MakePrimitive("Body", PrimitiveType.Sphere, sackMat, sack,
                    Vector3.zero, Vector3.zero, new Vector3(0.18f, 0.16f, 0.16f));
                ProceduralMeshFactory.MakePrimitive("NeckTie", PrimitiveType.Cylinder, ropeMat, sack,
                    new Vector3(0f, 0.075f, 0f), Vector3.zero, new Vector3(0.068f, 0.012f, 0.068f));
                ProceduralMeshFactory.MakePrimitive("TopPouch", PrimitiveType.Sphere, sackMat, sack,
                    new Vector3(0f, 0.098f, 0f), Vector3.zero, new Vector3(0.085f, 0.042f, 0.078f));
            }

            // 4. Locked brass-trimmed cash GALLA box resting squarely on internal shelf!
            var galla = new GameObject("CashGallaBox").transform;
            galla.SetParent(props, false);
            galla.localPosition = new Vector3(0.84f, 0.638f, -0.04f);
            galla.localEulerAngles = new Vector3(0f, -10f, 0f);

            var gallaMat = GamePalette.MakeToon("Mat_GallaTeak", GamePalette.Hex("#472B1C"), 0.20f, 0.14f, 0.0024f);
            ProceduralMeshFactory.MakePrimitive("BoxBody", PrimitiveType.Cube, gallaMat, galla,
                new Vector3(0f, 0.065f, 0f), Vector3.zero, new Vector3(0.32f, 0.13f, 0.22f));
            // Brass corner reinforcement straps
            for (int sx = -1; sx <= 1; sx += 2)
            {
                ProceduralMeshFactory.MakePrimitive($"Strap_{sx}", PrimitiveType.Cube, brassMat, galla,
                    new Vector3(sx * 0.135f, 0.068f, 0f), Vector3.zero, new Vector3(0.018f, 0.138f, 0.228f));
            }
            // Keyhole lock escutcheon facing rear vendor doorway
            ProceduralMeshFactory.MakePrimitive("LockPlate", PrimitiveType.Cube, brassMat, galla,
                new Vector3(0f, 0.088f, -0.114f), Vector3.zero, new Vector3(0.056f, 0.042f, 0.008f));
            ProceduralMeshFactory.MakePrimitive("Keyhole", PrimitiveType.Cylinder, ironMat, galla,
                new Vector3(0f, 0.086f, -0.118f), new Vector3(90f, 0f, 0f), new Vector3(0.014f, 0.004f, 0.014f));
            // Hinged brass carry handle on top lid + full interactivity!
            ProceduralMeshFactory.MakePrimitive("CarryHandle", PrimitiveType.Cube, brassMat, galla,
                new Vector3(0f, 0.144f, 0f), Vector3.zero, new Vector3(0.11f, 0.014f, 0.016f));
            var gallaCol = galla.gameObject.AddComponent<BoxCollider>();
            gallaCol.size = new Vector3(0.34f, 0.18f, 0.26f);
            gallaCol.center = new Vector3(0, 0.08f, 0);
            galla.gameObject.AddComponent<AdvancedReserveInteract>().Init("Cash Galla Box", "[E] Open Reserve & Cash");

            // Extra stacked steel canister on left utility floor next to LPG cylinder
            ProceduralMeshFactory.MakePrimitive("SpareSteelCan", PrimitiveType.Cylinder, steelMat, props,
                new Vector3(-0.56f, CabinetBottomY + 0.14f, 0.08f), Vector3.zero, new Vector3(0.18f, 0.105f, 0.18f));
            ProceduralMeshFactory.MakePrimitive("SpareCanLid", PrimitiveType.Cylinder, brassMat, props,
                new Vector3(-0.56f, CabinetBottomY + 0.246f, 0.08f), Vector3.zero, new Vector3(0.19f, 0.012f, 0.19f));
        }

        private static void BuildSupplyCrate(
            Transform parent, Vector3 bottomCenter, Vector3 size,
            Material woodMat, Material darkWoodMat, Material cargoMat)
        {
            var crate = new GameObject("SupplyCrate").transform;
            crate.SetParent(parent, false);
            crate.localPosition = bottomCenter;

            // Base & corner posts
            ProceduralMeshFactory.MakePrimitive("Base", PrimitiveType.Cube, darkWoodMat, crate,
                new Vector3(0f, 0.012f, 0f), Vector3.zero, new Vector3(size.x, 0.024f, size.z));
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    ProceduralMeshFactory.MakePrimitive($"Post_{sx}_{sz}", PrimitiveType.Cube, darkWoodMat, crate,
                        new Vector3(sx * (size.x * 0.5f - 0.018f), size.y * 0.5f, sz * (size.z * 0.5f - 0.018f)),
                        Vector3.zero, new Vector3(0.032f, size.y, 0.032f));
                }
            }
            // Side slats
            for (int row = 0; row < 2; row++)
            {
                float y = 0.055f + row * 0.072f;
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    ProceduralMeshFactory.MakePrimitive($"SlZ_{row}_{sz}", PrimitiveType.Cube, woodMat, crate,
                        new Vector3(0f, y, sz * (size.z * 0.5f - 0.01f)), Vector3.zero,
                        new Vector3(size.x - 0.01f, 0.044f, 0.016f));
                }
            }
            // Inner tea/spice carton packets peeking inside + interactive crate collider!
            ProceduralMeshFactory.MakePrimitive("InnerCarton", PrimitiveType.Cube, cargoMat, crate,
                new Vector3(0f, size.y * 0.52f, 0f), new Vector3(0f, 8f, 0f),
                new Vector3(size.x - 0.09f, size.y - 0.04f, size.z - 0.09f));
            var crateCol = crate.gameObject.AddComponent<BoxCollider>();
            crateCol.size = size;
            crateCol.center = new Vector3(0f, size.y * 0.5f, 0f);
            crate.gameObject.AddComponent<AdvancedReserveInteract>().Init("Supply Crate", "[E] Open Reserve Inventory");
        }

        private static void BuildMainDeckAndServiceLedge(
            Transform root, Material steelMat, Material steelDarkMat,
            Material teakMat, Material brassMat, Material ironMat)
        {
            var deckRoot = new GameObject("MainSteelDeck").transform;
            deckRoot.SetParent(root, false);

            // Full 3.20m W x 1.12m D stainless-steel countertop slab (solid collider!)
            float deckDepth = 1.12f;
            ProceduralMeshFactory.MakePrimitive("SteelDeckSlab", PrimitiveType.Cube, steelMat, deckRoot,
                new Vector3(0f, DeckBottomY + DeckHeight * 0.5f, 0.02f), Vector3.zero,
                new Vector3(TotalWidth, DeckHeight, deckDepth), keepCollider: true);

            // Dark-steel perimeter fascia skirt wrapping slab
            ProceduralMeshFactory.MakePrimitive("DeckTrimFront", PrimitiveType.Cube, brassMat, deckRoot,
                new Vector3(0f, DeckBottomY + DeckHeight * 0.5f, 0.585f), Vector3.zero,
                new Vector3(TotalWidth + 0.016f, DeckHeight + 0.008f, 0.018f));
            ProceduralMeshFactory.MakePrimitive("DeckTrimRear", PrimitiveType.Cube, steelDarkMat, deckRoot,
                new Vector3(0f, DeckBottomY + DeckHeight * 0.5f, -0.545f), Vector3.zero,
                new Vector3(TotalWidth + 0.016f, DeckHeight + 0.008f, 0.018f));

            // Brass corner gussets on all 4 deck corners
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    float cz = sz > 0 ? 0.58f : -0.54f;
                    ProceduralMeshFactory.MakePrimitive($"DeckGusset_{sx}_{sz}", PrimitiveType.Cube, brassMat, deckRoot,
                        new Vector3(sx * (TotalWidth * 0.5f - 0.02f), DeckBottomY + DeckHeight * 0.5f, cz),
                        Vector3.zero, new Vector3(0.085f, DeckHeight + 0.016f, 0.042f));
                }
            }

            // Dual-zone recessed brass divider strip separating Left Stove Bay & Right Display Zone
            ProceduralMeshFactory.MakePrimitive("ZoneDividerBar", PrimitiveType.Cube, brassMat, deckRoot,
                new Vector3(0.11f, DeckTopY + 0.008f, 0.02f), Vector3.zero,
                new Vector3(0.026f, 0.016f, deckDepth - 0.08f));

            // Hinged front customer service ledge (+Z side: Z = +0.58 .. +0.82)
            var ledge = new GameObject("CustomerServiceLedge").transform;
            ledge.SetParent(deckRoot, false);
            ledge.localPosition = new Vector3(0f, DeckBottomY + 0.010f, 0.70f);
            ProceduralMeshFactory.MakePrimitive("LedgeBoard", PrimitiveType.Cube, teakMat, ledge,
                Vector3.zero, Vector3.zero, new Vector3(2.94f, 0.032f, 0.24f), keepCollider: true);
            ProceduralMeshFactory.MakePrimitive("LedgeBrassEdge", PrimitiveType.Cube, brassMat, ledge,
                new Vector3(0f, 0f, 0.122f), Vector3.zero, new Vector3(2.96f, 0.036f, 0.014f));

            // 4 triangular wrought-iron folding support brackets beneath front service ledge
            float[] bracketXs = { -1.16f, -0.38f, 0.38f, 1.16f };
            for (int i = 0; i < bracketXs.Length; i++)
            {
                ProceduralMeshFactory.MakePrimitive($"LedgeBracket_{i}", PrimitiveType.Cube, ironMat, deckRoot,
                    new Vector3(bracketXs[i], DeckBottomY - 0.068f, 0.65f),
                    new Vector3(-42f, 0f, 0f), new Vector3(0.028f, 0.21f, 0.028f));
            }
        }

        private static void BuildFrameWallsAndUtensils(
            Transform root, AdvancedThelaController ctrl,
            Material teakMat, Material darkWoodMat, Material royalTealMat,
            Material brassMat, Material steelMat, Material ironMat)
        {
            var frame = new GameObject("UpperFrameAndWalls").transform;
            frame.SetParent(root, false);

            float postH = CanopyBaseY - DeckTopY; // 1.255m
            float postMidY = DeckTopY + postH * 0.5f;
            float postX = TotalWidth * 0.5f - 0.045f; // ±1.555m
            float postFrontZ = 0.525f;
            float postRearZ = -0.495f;

            // 4 heavy framed vertical corner posts with brass collars & corner gussets!
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    float pz = sz > 0 ? postFrontZ : postRearZ;
                    ProceduralMeshFactory.MakePrimitive($"CornerPost_{sx}_{sz}", PrimitiveType.Cube, darkWoodMat, frame,
                        new Vector3(sx * postX, postMidY, pz), Vector3.zero,
                        new Vector3(0.066f, postH, 0.066f), keepCollider: true);

                    // Brass bottom shoe collar & top capital collar
                    ProceduralMeshFactory.MakePrimitive($"PostBase_{sx}_{sz}", PrimitiveType.Cube, brassMat, frame,
                        new Vector3(sx * postX, DeckTopY + 0.036f, pz), Vector3.zero, new Vector3(0.082f, 0.072f, 0.082f));
                    ProceduralMeshFactory.MakePrimitive($"PostCap_{sx}_{sz}", PrimitiveType.Cube, brassMat, frame,
                        new Vector3(sx * postX, CanopyBaseY - 0.036f, pz), Vector3.zero, new Vector3(0.082f, 0.072f, 0.082f));

                    // Decorative brass angled corner gusset near canopy beam
                    ProceduralMeshFactory.MakePrimitive($"TopGusset_{sx}_{sz}", PrimitiveType.Cube, brassMat, frame,
                        new Vector3(sx * (postX - 0.09f), CanopyBaseY - 0.11f, pz),
                        new Vector3(0f, 0f, sx * 45f), new Vector3(0.022f, 0.22f, 0.032f));
                }

                // Detailed framed wood/teal decorative side wing walls (lower half so air flows freely!)
                float wallH = 0.62f;
                float wallMidY = DeckTopY + wallH * 0.5f;
                float sideX = sx * postX;
                ProceduralMeshFactory.MakePrimitive($"SideWingFrame_{sx}", PrimitiveType.Cube, teakMat, frame,
                    new Vector3(sideX, wallMidY, 0.015f), Vector3.zero,
                    new Vector3(0.038f, wallH, postFrontZ - postRearZ - 0.04f), keepCollider: true);
                ProceduralMeshFactory.MakePrimitive($"SideWingTeal_{sx}", PrimitiveType.Cube, royalTealMat, frame,
                    new Vector3(sideX + sx * 0.012f, wallMidY, 0.015f), Vector3.zero,
                    new Vector3(0.024f, wallH - 0.12f, postFrontZ - postRearZ - 0.18f));
                ProceduralMeshFactory.MakePrimitive($"SideWingBrassCap_{sx}", PrimitiveType.Cube, brassMat, frame,
                    new Vector3(sideX, DeckTopY + wallH + 0.012f, 0.015f), Vector3.zero,
                    new Vector3(0.062f, 0.024f, postFrontZ - postRearZ));
            }

            // Detailed customer-side (+Z) lower decorative back panel behind stove zone (leaves display bay crystal open!)
            float backH = 0.44f;
            float backMidY = DeckTopY + backH * 0.5f;
            ProceduralMeshFactory.MakePrimitive("StoveBackPanel", PrimitiveType.Cube, teakMat, frame,
                new Vector3(-0.74f, backMidY, postFrontZ), Vector3.zero,
                new Vector3(1.56f, backH, 0.038f), keepCollider: true);
            ProceduralMeshFactory.MakePrimitive("StoveBackTealInset", PrimitiveType.Cube, royalTealMat, frame,
                new Vector3(-0.74f, backMidY, postFrontZ + 0.012f), Vector3.zero,
                new Vector3(1.42f, backH - 0.10f, 0.022f));
            ProceduralMeshFactory.MakePrimitive("StoveBackBrassRail", PrimitiveType.Cube, brassMat, frame,
                new Vector3(-0.74f, DeckTopY + backH + 0.014f, postFrontZ), Vector3.zero,
                new Vector3(1.62f, 0.026f, 0.056f));

            // Upper roof cornice beams linking all 4 posts
            for (int sz = -1; sz <= 1; sz += 2)
            {
                float pz = sz > 0 ? postFrontZ : postRearZ;
                ProceduralMeshFactory.MakePrimitive($"TopBeam_{sz}", PrimitiveType.Cube, darkWoodMat, frame,
                    new Vector3(0f, CanopyBaseY - 0.030f, pz), Vector3.zero,
                    new Vector3(TotalWidth + 0.08f, 0.066f, 0.072f));
            }

            // Hanging overhead utensil hook rail above the stove bay!
            BuildHangingUtensilRail(frame, brassMat, steelMat, ironMat, teakMat);

            // Physical brass canopy light toggle switch mounted on rear-left corner post (easy vendor reach!)
            var swRoot = new GameObject("LightSwitchMount");
            swRoot.transform.SetParent(frame, false);
            swRoot.transform.localPosition = new Vector3(-postX + 0.042f, 1.48f, postRearZ - 0.035f);
            ProceduralMeshFactory.MakePrimitive("SwitchPlate", PrimitiveType.Cube, brassMat, swRoot.transform,
                Vector3.zero, Vector3.zero, new Vector3(0.068f, 0.105f, 0.018f));
            var lever = ProceduralMeshFactory.MakePrimitive("SwitchLever", PrimitiveType.Cube, ironMat, swRoot.transform,
                new Vector3(0f, 0.005f, -0.022f), new Vector3(-28f, 0f, 0f), new Vector3(0.018f, 0.056f, 0.018f));
            var swCol = swRoot.AddComponent<BoxCollider>();
            swCol.size = new Vector3(0.11f, 0.14f, 0.09f);
            var swComp = swRoot.AddComponent<AdvancedLightSwitch>();
            swComp.Owner = ctrl;
            ctrl.LightSwitchLever = lever.transform;
        }

        private static void BuildHangingUtensilRail(
            Transform parent, Material brassMat, Material steelMat, Material ironMat, Material woodMat)
        {
            var rail = new GameObject("UtensilHookRail").transform;
            rail.SetParent(parent, false);
            rail.localPosition = new Vector3(-0.76f, 1.76f, 0.38f);

            // Horizontal brass rail bar + end mounting brackets connected to front beam
            ProceduralMeshFactory.MakePrimitive("RailRod", PrimitiveType.Cylinder, brassMat, rail,
                Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.022f, 0.66f, 0.022f));
            for (int sx = -1; sx <= 1; sx += 2)
            {
                ProceduralMeshFactory.MakePrimitive($"HangerDrop_{sx}", PrimitiveType.Cube, ironMat, rail,
                    new Vector3(sx * 0.56f, 0.21f, 0.08f), new Vector3(20f, 0f, 0f), new Vector3(0.018f, 0.44f, 0.018f));
            }

            // 4 hung sculpted Indian street-kitchen utensils!
            float[] ux = { -0.42f, -0.14f, 0.14f, 0.42f };
            for (int i = 0; i < ux.Length; i++)
            {
                ProceduralMeshFactory.MakePrimitive($"SHook_{i}", PrimitiveType.Cylinder, brassMat, rail,
                    new Vector3(ux[i], -0.025f, 0f), Vector3.zero, new Vector3(0.012f, 0.028f, 0.012f));
            }

            // 1. Deep steel ladle (karchul) — interactable!
            var ladle = new GameObject("Hung_Ladle").transform;
            ladle.SetParent(rail, false);
            ladle.localPosition = new Vector3(ux[0], -0.045f, 0f);
            ProceduralMeshFactory.MakePrimitive("Handle", PrimitiveType.Cube, steelMat, ladle,
                new Vector3(0f, -0.14f, 0f), Vector3.zero, new Vector3(0.014f, 0.28f, 0.006f));
            ProceduralMeshFactory.MakePrimitive("Bowl", PrimitiveType.Sphere, steelMat, ladle,
                new Vector3(0f, -0.29f, 0.022f), Vector3.zero, new Vector3(0.082f, 0.072f, 0.048f));
            var lCol = ladle.gameObject.AddComponent<BoxCollider>();
            lCol.size = new Vector3(0.11f, 0.36f, 0.09f); lCol.center = new Vector3(0f, -0.18f, 0f);
            ladle.gameObject.AddComponent<AdvancedSimpleInteract>().Init("Steel Ladle (Karchul)", "[E] Inspect Ladle", "Steel Karchul · Ready for Kadhai & Chai!");

            // 2. Round tea/frying strainer (chhalni) — interactable!
            var strainer = new GameObject("Hung_Strainer").transform;
            strainer.SetParent(rail, false);
            strainer.localPosition = new Vector3(ux[1], -0.045f, 0f);
            ProceduralMeshFactory.MakePrimitive("Handle", PrimitiveType.Cylinder, woodMat, strainer,
                new Vector3(0f, -0.09f, 0f), Vector3.zero, new Vector3(0.018f, 0.09f, 0.018f));
            ProceduralMeshFactory.MakePrimitive("Rim", PrimitiveType.Cylinder, brassMat, strainer,
                new Vector3(0f, -0.23f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.115f, 0.010f, 0.115f));
            ProceduralMeshFactory.MakePrimitive("MeshDisc", PrimitiveType.Cylinder, steelMat, strainer,
                new Vector3(0f, -0.23f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.094f, 0.012f, 0.094f));
            var sCol = strainer.gameObject.AddComponent<BoxCollider>();
            sCol.size = new Vector3(0.14f, 0.32f, 0.08f); sCol.center = new Vector3(0f, -0.16f, 0f);
            strainer.gameObject.AddComponent<AdvancedSimpleInteract>().Init("Brass Strainer (Chhalni)", "[E] Inspect Strainer", "Fine-mesh Chhalni · Clean & shiny!");

            // 3. Flat slotted turner (palta) — interactable!
            var turner = new GameObject("Hung_Turner").transform;
            turner.SetParent(rail, false);
            turner.localPosition = new Vector3(ux[2], -0.045f, 0f);
            ProceduralMeshFactory.MakePrimitive("Handle", PrimitiveType.Cube, steelMat, turner,
                new Vector3(0f, -0.14f, 0f), Vector3.zero, new Vector3(0.016f, 0.26f, 0.006f));
            ProceduralMeshFactory.MakePrimitive("Blade", PrimitiveType.Cube, steelMat, turner,
                new Vector3(0f, -0.29f, 0f), Vector3.zero, new Vector3(0.072f, 0.088f, 0.005f));
            var tCol = turner.gameObject.AddComponent<BoxCollider>();
            tCol.size = new Vector3(0.11f, 0.36f, 0.08f); tCol.center = new Vector3(0f, -0.18f, 0f);
            turner.gameObject.AddComponent<AdvancedSimpleInteract>().Init("Slotted Turner (Palta)", "[E] Inspect Palta", "Flat Palta · Perfect for Poha & Pakoda!");

            // 4. Curved kitchen tongs (chimta) — interactable!
            var tongs = new GameObject("Hung_Tongs").transform;
            tongs.SetParent(rail, false);
            tongs.localPosition = new Vector3(ux[3], -0.045f, 0f);
            ProceduralMeshFactory.MakePrimitive("LegL", PrimitiveType.Cube, ironMat, tongs,
                new Vector3(-0.016f, -0.15f, 0f), new Vector3(0f, 0f, -5f), new Vector3(0.012f, 0.30f, 0.006f));
            ProceduralMeshFactory.MakePrimitive("LegR", PrimitiveType.Cube, ironMat, tongs,
                new Vector3(0.016f, -0.15f, 0f), new Vector3(0f, 0f, 5f), new Vector3(0.012f, 0.30f, 0.006f));
            ProceduralMeshFactory.MakePrimitive("HingeLoop", PrimitiveType.Sphere, brassMat, tongs,
                Vector3.zero, Vector3.zero, new Vector3(0.028f, 0.022f, 0.016f));
            var tnCol = tongs.gameObject.AddComponent<BoxCollider>();
            tnCol.size = new Vector3(0.09f, 0.34f, 0.08f); tnCol.center = new Vector3(0f, -0.16f, 0f);
            tongs.gameObject.AddComponent<AdvancedSimpleInteract>().Init("Kitchen Tongs (Chimta)", "[E] Inspect Chimta", "Iron Chimta · Ready for hot samosas!");
        }

        private static void BuildSideRestingRack(Transform root, Material steelMat, Material brassMat)
        {
            var rack = new GameObject("StoveRestingRack").transform;
            rack.SetParent(root, false);
            // Tucked cleanly along the rear-right of the left stove bay (never overlaps even 5-burner cooktop!)
            rack.localPosition = new Vector3(-0.76f, DeckTopY, 0.36f);

            ProceduralMeshFactory.MakePrimitive("RackTray", PrimitiveType.Cube, steelMat, rack,
                new Vector3(0f, 0.012f, 0f), Vector3.zero, new Vector3(1.10f, 0.020f, 0.14f));
            ProceduralMeshFactory.MakePrimitive("RackRailFront", PrimitiveType.Cube, brassMat, rack,
                new Vector3(0f, 0.040f, -0.064f), Vector3.zero, new Vector3(1.10f, 0.012f, 0.012f));

            // Cute tiny spice oil cruet & masala dabba resting on the rack!
            var oilBottleMat = GamePalette.MakeToon("Mat_OilCruet", GamePalette.Saffron, 0.22f, 0.50f, 0.0018f);
            ProceduralMeshFactory.MakePrimitive("OilCruet", PrimitiveType.Cylinder, oilBottleMat, rack,
                new Vector3(-0.32f, 0.072f, 0f), Vector3.zero, new Vector3(0.065f, 0.056f, 0.065f));
            ProceduralMeshFactory.MakePrimitive("CruetCap", PrimitiveType.Cylinder, brassMat, rack,
                new Vector3(-0.32f, 0.132f, 0f), Vector3.zero, new Vector3(0.032f, 0.014f, 0.032f));
            ProceduralMeshFactory.MakePrimitive("MasalaTin", PrimitiveType.Cylinder, brassMat, rack,
                new Vector3(0.32f, 0.050f, 0f), Vector3.zero, new Vector3(0.11f, 0.032f, 0.11f));
        }

        private static void BuildThreeTierDisplayShelves(
            Transform root, AdvancedThelaController ctrl,
            Material brassMat, Material steelMat, Material ironMat, Material glassMat, Material ledStripMat)
        {
            var shelfFrame = new GameObject("ThreeTierDisplayFrame").transform;
            shelfFrame.SetParent(root, false);

            // Right zone bounds: X = +0.18 .. +1.48 (width = 1.30m), Z = -0.20 .. +0.26 (depth = 0.46m)
            float minX = 0.18f;
            float maxX = 1.48f;
            float centerX = (minX + maxX) * 0.5f; // +0.83m
            float frameW = maxX - minX;           //  1.30m
            float centerZ = 0.03f;
            float shelfD = 0.42f;
            float topY = 2.02f;

            // 4 vertical brass/iron corner stanchions rising from steel deck
            float stH = topY - DeckTopY;
            float stMidY = DeckTopY + stH * 0.5f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float px = sx < 0 ? minX : maxX;
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    float pz = centerZ + sz * (shelfD * 0.5f);
                    ProceduralMeshFactory.MakePrimitive($"ShelfPost_{sx}_{sz}", PrimitiveType.Cylinder, ironMat, shelfFrame,
                        new Vector3(px, stMidY, pz), Vector3.zero, new Vector3(0.028f, stH * 0.5f, 0.028f));
                    ProceduralMeshFactory.MakePrimitive($"ShelfCollar_{sx}_{sz}", PrimitiveType.Cylinder, brassMat, shelfFrame,
                        new Vector3(px, DeckTopY + 0.024f, pz), Vector3.zero, new Vector3(0.044f, 0.024f, 0.044f));
                    ProceduralMeshFactory.MakePrimitive($"ShelfFinial_{sx}_{sz}", PrimitiveType.Sphere, brassMat, shelfFrame,
                        new Vector3(px, topY + 0.020f, pz), Vector3.zero, new Vector3(0.042f, 0.042f, 0.042f));
                }
            }

            // 3 Horizontal shelves + 6 named FoodCaseSlots (2 per tier!)
            float[] tierYs = { DeckTopY + 0.008f, DeckTopY + 0.365f, DeckTopY + 0.725f };
            string[] tierNames = { "Lower", "Mid", "Upper" };
            float[] slotXs = { 0.505f, 1.155f }; // Crisp spacing for two 0.54m-wide slanted display cases!
            Vector3 caseSize = new Vector3(0.54f, 0.25f, 0.34f);

            int slotIndex = 0;
            for (int t = 0; t < tierYs.Length; t++)
            {
                float sy = tierYs[t];

                // Perimeter brass shelf frame rails
                ProceduralMeshFactory.MakePrimitive($"ShelfFrontRail_{t}", PrimitiveType.Cube, brassMat, shelfFrame,
                    new Vector3(centerX, sy, centerZ + shelfD * 0.5f), Vector3.zero, new Vector3(frameW + 0.02f, 0.022f, 0.022f));
                ProceduralMeshFactory.MakePrimitive($"ShelfRearRail_{t}", PrimitiveType.Cube, brassMat, shelfFrame,
                    new Vector3(centerX, sy, centerZ - shelfD * 0.5f), Vector3.zero, new Vector3(frameW + 0.02f, 0.022f, 0.022f));
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    ProceduralMeshFactory.MakePrimitive($"ShelfSideRail_{t}_{sx}", PrimitiveType.Cube, brassMat, shelfFrame,
                        new Vector3(sx < 0 ? minX : maxX, sy, centerZ), Vector3.zero, new Vector3(0.022f, 0.022f, shelfD));
                }

                // Single clean glass shelf plate on tiers 1 & 2, stainless base tray on tier 0
                Material plateMat = t == 0 ? steelMat : glassMat;
                ProceduralMeshFactory.MakePrimitive($"ShelfPlate_{t}", PrimitiveType.Cube, plateMat, shelfFrame,
                    new Vector3(centerX, sy - 0.002f, centerZ), Vector3.zero,
                    new Vector3(frameW - 0.02f, 0.010f, shelfD - 0.02f), keepCollider: true);

                // Warm subtle under-shelf LED accent bar illuminating tier below!
                if (t > 0)
                {
                    var led = ProceduralMeshFactory.MakePrimitive($"ShelfLed_{t}", PrimitiveType.Cube, ledStripMat, shelfFrame,
                        new Vector3(centerX, sy - 0.014f, centerZ + shelfD * 0.38f), Vector3.zero,
                        new Vector3(frameW - 0.14f, 0.008f, 0.018f));
                    ctrl.BulbRenderers.Add(led.GetComponent<Renderer>());
                }

                // Two FoodCaseSlots on this tier
                for (int c = 0; c < 2; c++)
                {
                    string sideLabel = c == 0 ? "L" : "R";
                    string label = $"{tierNames[t]} Display {sideLabel}";
                    var slotGo = new GameObject($"FoodCaseSlot_{t}_{sideLabel}");
                    slotGo.transform.SetParent(shelfFrame, false);
                    slotGo.transform.localPosition = new Vector3(slotXs[c], sy + 0.004f, centerZ);

                    var slot = slotGo.AddComponent<FoodCaseSlot>();
                    slot.Initialize(ctrl, label, t, slotIndex, caseSize);
                    ctrl.ShelfSlots.Add(slot);
                    slotIndex++;
                }
            }

            // Top crowning brass header frame rail + LED bar lighting the upper tier
            ProceduralMeshFactory.MakePrimitive("TopCrownFront", PrimitiveType.Cube, brassMat, shelfFrame,
                new Vector3(centerX, topY, centerZ + shelfD * 0.5f), Vector3.zero, new Vector3(frameW + 0.02f, 0.022f, 0.022f));
            ProceduralMeshFactory.MakePrimitive("TopCrownRear", PrimitiveType.Cube, brassMat, shelfFrame,
                new Vector3(centerX, topY, centerZ - shelfD * 0.5f), Vector3.zero, new Vector3(frameW + 0.02f, 0.022f, 0.022f));
            var topLed = ProceduralMeshFactory.MakePrimitive("ShelfLed_Top", PrimitiveType.Cube, ledStripMat, shelfFrame,
                new Vector3(centerX, topY - 0.014f, centerZ + shelfD * 0.36f), Vector3.zero,
                new Vector3(frameW - 0.14f, 0.008f, 0.018f));
            ctrl.BulbRenderers.Add(topLed.GetComponent<Renderer>());
        }

        private static void BuildCanopyGarlandSignAndLights(
            Transform root, AdvancedThelaController ctrl,
            Material brassMat, Material darkWoodMat, Material royalTealMat, Material ironMat, Material bulbMat)
        {
            var roof = new GameObject("RoofCanopyAssembly").transform;
            roof.SetParent(root, false);

            // Solid double-thick vermilion/saffron arched canopy mesh (_OutlineWidth = 0 -> ZERO z-fighting!)
            float canopyW = 3.44f;
            float canopyD = 1.44f;
            float archPeak = 0.28f;  // 2.20 + 0.28 = EXACTLY 2.48m total height!
            float thickness = 0.048f;

            Texture2D stripeTex = CreateStripedCanopyTexture();
            Material canopyMat = GamePalette.MakeToon("Mat_AdvCanopyStriped", Color.white, 0.20f, 0.08f, 0f);
            if (canopyMat.HasProperty("_BaseMap")) canopyMat.SetTexture("_BaseMap", stripeTex);
            if (canopyMat.HasProperty("_MainTex")) canopyMat.SetTexture("_MainTex", stripeTex);

            Mesh canopyMesh = CreateSolidArchedCanopyMesh(canopyW, canopyD, archPeak, thickness, 28, 10);
            ProceduralMeshFactory.MakePart("ArchedCanopy", canopyMesh, canopyMat, roof,
                new Vector3(0f, CanopyBaseY, 0.02f), Vector3.zero, Vector3.one);

            // Ornate front & rear brass eave fascia bars
            ProceduralMeshFactory.MakePrimitive("EaveBrassFront", PrimitiveType.Cube, brassMat, roof,
                new Vector3(0f, CanopyBaseY - 0.012f, 0.74f), Vector3.zero, new Vector3(canopyW + 0.02f, 0.024f, 0.026f));
            ProceduralMeshFactory.MakePrimitive("EaveBrassRear", PrimitiveType.Cube, brassMat, roof,
                new Vector3(0f, CanopyBaseY - 0.012f, -0.70f), Vector3.zero, new Vector3(canopyW + 0.02f, 0.024f, 0.026f));

            // Hanging festive marigold garland (toran) draped in 3 gentle catenary swoops across front eave!
            BuildMarigoldGarland(roof, canopyW - 0.16f, CanopyBaseY - 0.028f, 0.745f);

            // Brass-framed signboard centered prominently on front roof face!
            BuildBrassSignboard(roof, brassMat, royalTealMat, darkWoodMat);

            // Warm glowing under-roof bulb bar (brass conduit + 7 Edison bulbs + 3 warm point lights!)
            var lightBar = new GameObject("UnderRoofBulbBar").transform;
            lightBar.SetParent(roof, false);
            lightBar.localPosition = new Vector3(0f, CanopyBaseY + 0.04f, 0.06f);

            ProceduralMeshFactory.MakePrimitive("ConduitRod", PrimitiveType.Cylinder, brassMat, lightBar,
                new Vector3(0f, 0.08f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.022f, 1.44f, 0.022f));

            int bulbCount = 7;
            for (int i = 0; i < bulbCount; i++)
            {
                float x = Mathf.Lerp(-1.32f, 1.32f, i / (float)(bulbCount - 1));
                var bRoot = new GameObject($"Bulb_{i}").transform;
                bRoot.SetParent(lightBar, false);
                bRoot.localPosition = new Vector3(x, 0f, 0f);

                // Drop cord + conical brass shade + glowing filament glass bulb
                ProceduralMeshFactory.MakePrimitive("Cord", PrimitiveType.Cylinder, ironMat, bRoot,
                    new Vector3(0f, 0.04f, 0f), Vector3.zero, new Vector3(0.010f, 0.042f, 0.010f));
                ProceduralMeshFactory.MakePrimitive("Shade", PrimitiveType.Cylinder, brassMat, bRoot,
                    new Vector3(0f, -0.005f, 0f), Vector3.zero, new Vector3(0.095f, 0.018f, 0.095f));
                var bulb = ProceduralMeshFactory.MakePrimitive("FilamentGlass", PrimitiveType.Sphere, bulbMat, bRoot,
                    new Vector3(0f, -0.036f, 0f), Vector3.zero, new Vector3(0.056f, 0.068f, 0.056f));
                ctrl.BulbRenderers.Add(bulb.GetComponent<Renderer>());
            }

            // 3 balanced soft warm PointLights spanning stove & display zones
            float[] lightXs = { -0.92f, 0.02f, 0.92f };
            for (int i = 0; i < lightXs.Length; i++)
            {
                var lGo = new GameObject($"StallWarmLight_{i}");
                lGo.transform.SetParent(lightBar, false);
                lGo.transform.localPosition = new Vector3(lightXs[i], -0.14f, -0.06f);
                var pt = lGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = GamePalette.WarmBulbGlow;
                pt.intensity = 1.25f;
                pt.range = 4.6f;
                pt.shadows = LightShadows.None;
                ctrl.RoofLights.Add(pt);
            }
        }

        private static void BuildMarigoldGarland(Transform parent, float spanWidth, float topY, float frontZ)
        {
            var toran = new GameObject("MarigoldGarland").transform;
            toran.SetParent(parent, false);

            var marigoldMat = GamePalette.MakeToon("Mat_AdvMarigold", GamePalette.Marigold, 0.22f, 0.08f, 0f);
            var saffronMat = GamePalette.MakeToon("Mat_AdvSaffronFlower", GamePalette.Saffron, 0.22f, 0.08f, 0f);
            var leafMat = GamePalette.MakeToon("Mat_AdvMangoLeaf", GamePalette.MintFresh, 0.18f, 0.06f, 0f);
            var lemonMat = GamePalette.MakeToon("Mat_AdvNimbu", GamePalette.Hex("#FFE64D"), 0.22f, 0.14f, 0f);
            var chiliMat = GamePalette.MakeToon("Mat_AdvMirchi", GamePalette.FoliageGreen, 0.18f, 0.12f, 0f);

            int swoops = 3;
            int blossomsPerSwoop = 11;
            float swoopW = spanWidth / swoops;
            for (int s = 0; s < swoops; s++)
            {
                float startX = -spanWidth * 0.5f + s * swoopW;
                for (int b = 0; b <= blossomsPerSwoop; b++)
                {
                    float u = b / (float)blossomsPerSwoop;
                    float x = startX + u * swoopW;
                    float sag = Mathf.Sin(u * Mathf.PI) * 0.135f;
                    Material fMat = (b % 2 == 0) ? marigoldMat : saffronMat;
                    ProceduralMeshFactory.MakePrimitive($"Flower_{s}_{b}", PrimitiveType.Sphere, fMat, toran,
                        new Vector3(x, topY - sag, frontZ), Vector3.zero, new Vector3(0.056f, 0.052f, 0.052f));

                    // Occasional mango leaf accent
                    if (b % 3 == 1)
                    {
                        ProceduralMeshFactory.MakePrimitive($"Leaf_{s}_{b}", PrimitiveType.Cube, leafMat, toran,
                            new Vector3(x, topY - sag - 0.055f, frontZ),
                            new Vector3(0f, 0f, (b % 2 == 0 ? 12f : -12f)),
                            new Vector3(0.028f, 0.072f, 0.008f));
                    }
                }
            }

            // Auspicious Nimbu-Mirchi charm hanging from right front corner eave
            var charm = new GameObject("NimbuMirchiCharm").transform;
            charm.SetParent(toran, false);
            charm.localPosition = new Vector3(spanWidth * 0.5f, topY - 0.04f, frontZ + 0.01f);
            ProceduralMeshFactory.MakePrimitive("Nimbu", PrimitiveType.Sphere, lemonMat, charm,
                new Vector3(0f, -0.05f, 0f), Vector3.zero, new Vector3(0.046f, 0.050f, 0.046f));
            for (int i = 0; i < 3; i++)
            {
                ProceduralMeshFactory.MakePrimitive($"Mirchi_{i}", PrimitiveType.Capsule, chiliMat, charm,
                    new Vector3((i - 1) * 0.014f, -0.12f - i * 0.022f, 0f),
                    new Vector3(0f, 0f, (i - 1) * 18f), new Vector3(0.016f, 0.036f, 0.016f));
            }
        }

        private static void BuildBrassSignboard(Transform parent, Material brassMat, Material tealMat, Material darkWoodMat)
        {
            var sign = new GameObject("BrassSignboard").transform;
            sign.SetParent(parent, false);
            sign.localPosition = new Vector3(0f, CanopyBaseY + 0.095f, 0.775f);

            float sw = 1.48f;
            float sh = 0.28f;

            // Ornate backing plate & brass frame moldings
            ProceduralMeshFactory.MakePrimitive("BackBoard", PrimitiveType.Cube, darkWoodMat, sign,
                new Vector3(0f, 0f, -0.016f), Vector3.zero, new Vector3(sw, sh, 0.024f));
            ProceduralMeshFactory.MakePrimitive("FaceBoard", PrimitiveType.Cube, tealMat, sign,
                new Vector3(0f, 0f, 0.002f), Vector3.zero, new Vector3(sw - 0.06f, sh - 0.06f, 0.016f));

            // Top/bottom/left/right beveled brass border bars
            ProceduralMeshFactory.MakePrimitive("FrameTop", PrimitiveType.Cube, brassMat, sign,
                new Vector3(0f, sh * 0.5f - 0.018f, 0.008f), Vector3.zero, new Vector3(sw + 0.02f, 0.036f, 0.030f));
            ProceduralMeshFactory.MakePrimitive("FrameBot", PrimitiveType.Cube, brassMat, sign,
                new Vector3(0f, -sh * 0.5f + 0.018f, 0.008f), Vector3.zero, new Vector3(sw + 0.02f, 0.036f, 0.030f));
            ProceduralMeshFactory.MakePrimitive("FrameL", PrimitiveType.Cube, brassMat, sign,
                new Vector3(-sw * 0.5f + 0.018f, 0f, 0.008f), Vector3.zero, new Vector3(0.036f, sh + 0.02f, 0.030f));
            ProceduralMeshFactory.MakePrimitive("FrameR", PrimitiveType.Cube, brassMat, sign,
                new Vector3(sw * 0.5f - 0.018f, 0f, 0.008f), Vector3.zero, new Vector3(0.036f, sh + 0.02f, 0.030f));

            // Properly culled World-Space uGUI signboard text (front + rear, NEVER backwards mirrored!)
            BuildSignCanvas(sign, "SignCanvas_Front", new Vector3(0f, 0.004f, 0.020f), new Vector3(0f, 180f, 0f), sw - 0.14f, sh - 0.08f);
            BuildSignCanvas(sign, "SignCanvas_Rear", new Vector3(0f, 0.004f, -0.036f), Vector3.zero, sw - 0.14f, sh - 0.08f);
        }

        private static void BuildSignCanvas(Transform parent, string name, Vector3 localPos, Vector3 localEuler, float widthM, float heightM)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = localEuler;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(680f, 110f);
            rt.localScale = new Vector3(widthM / 680f, heightM / 110f, 0.002f);

            var tGo = new GameObject("Text", typeof(RectTransform), typeof(UnityEngine.UI.Text));
            tGo.transform.SetParent(go.transform, false);
            var trt = tGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            var txt = tGo.GetComponent<UnityEngine.UI.Text>();
            txt.font = UI.UIThemeFactory.GetFont();
            txt.text = "SHAHI CHAI & NASTA";
            txt.fontSize = 54;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = GamePalette.WarmBulbGlow;
            txt.raycastTarget = false;
        }

        private static Mesh CreateSolidArchedCanopyMesh(
            float width, float depth, float archHeight, float thickness, int segsX, int segsZ)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            int row = segsX + 1;
            int vertsPerLayer = (segsX + 1) * (segsZ + 1);

            // Top shell (index 0 .. vertsPerLayer-1)
            for (int z = 0; z <= segsZ; z++)
            {
                float vz = (float)z / segsZ;
                float pz = Mathf.Lerp(-depth * 0.5f, depth * 0.5f, vz);
                float dome = Mathf.Sin(vz * Mathf.PI) * archHeight;
                for (int x = 0; x <= segsX; x++)
                {
                    float vx = (float)x / segsX;
                    float px = Mathf.Lerp(-width * 0.5f, width * 0.5f, vx);
                    verts.Add(new Vector3(px, dome, pz));
                    uvs.Add(new Vector2(vx, vz));
                }
            }

            // Bottom shell offset cleanly down by thickness (index vertsPerLayer .. 2*vertsPerLayer-1)
            for (int i = 0; i < vertsPerLayer; i++)
            {
                verts.Add(verts[i] + Vector3.down * thickness);
                uvs.Add(uvs[i]);
            }

            // Top faces (+Y outward)
            for (int z = 0; z < segsZ; z++)
            {
                for (int x = 0; x < segsX; x++)
                {
                    int i0 = z * row + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + row;
                    int i3 = i2 + 1;
                    tris.Add(i0); tris.Add(i2); tris.Add(i1);
                    tris.Add(i1); tris.Add(i2); tris.Add(i3);
                }
            }

            // Bottom faces (-Y outward)
            for (int z = 0; z < segsZ; z++)
            {
                for (int x = 0; x < segsX; x++)
                {
                    int i0 = vertsPerLayer + z * row + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + row;
                    int i3 = i2 + 1;
                    tris.Add(i0); tris.Add(i1); tris.Add(i2);
                    tris.Add(i1); tris.Add(i3); tris.Add(i2);
                }
            }

            // Stitch solid closed perimeter skirts (rear, front, left gable, right gable!)
            // Rear eave (z = 0, normal -Z)
            for (int x = 0; x < segsX; x++)
            {
                int t0 = x;
                int t1 = x + 1;
                int b0 = vertsPerLayer + t0;
                int b1 = vertsPerLayer + t1;
                tris.Add(b0); tris.Add(t0); tris.Add(t1);
                tris.Add(b0); tris.Add(t1); tris.Add(b1);
            }
            // Front eave (z = segsZ, normal +Z)
            for (int x = 0; x < segsX; x++)
            {
                int t0 = segsZ * row + x;
                int t1 = t0 + 1;
                int b0 = vertsPerLayer + t0;
                int b1 = vertsPerLayer + t1;
                tris.Add(b0); tris.Add(t1); tris.Add(t0);
                tris.Add(b0); tris.Add(b1); tris.Add(t1);
            }
            // Left gable (x = 0, normal -X)
            for (int z = 0; z < segsZ; z++)
            {
                int t0 = z * row;
                int t1 = (z + 1) * row;
                int b0 = vertsPerLayer + t0;
                int b1 = vertsPerLayer + t1;
                tris.Add(b0); tris.Add(t1); tris.Add(t0);
                tris.Add(b0); tris.Add(b1); tris.Add(t1);
            }
            // Right gable (x = segsX, normal +X)
            for (int z = 0; z < segsZ; z++)
            {
                int t0 = z * row + segsX;
                int t1 = (z + 1) * row + segsX;
                int b0 = vertsPerLayer + t0;
                int b1 = vertsPerLayer + t1;
                tris.Add(b0); tris.Add(t0); tris.Add(t1);
                tris.Add(b0); tris.Add(t1); tris.Add(b1);
            }

            var mesh = new Mesh { name = "Mesh_SolidArchedCanopy" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Texture2D CreateStripedCanopyTexture()
        {
            int w = 256;
            int h = 16;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "Tex_CanopyStripes",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            Color vermilion = GamePalette.Vermilion;
            Color saffron = GamePalette.Saffron;
            Color creamStripe = GamePalette.UiParchment;

            int stripes = 12;
            float stripeW = (float)w / stripes;
            for (int x = 0; x < w; x++)
            {
                float local = (x % stripeW) / stripeW;
                int idx = Mathf.FloorToInt(x / stripeW);
                Color c;
                if (local < 0.06f || local > 0.94f)
                    c = creamStripe;
                else
                    c = (idx % 2 == 0) ? vermilion : saffron;

                for (int y = 0; y < h; y++)
                    tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return tex;
        }

        private static Material MakeCleanGlassMat(string name, Color color)
        {
            var mat = GamePalette.MakeLitTransparent(name, new Color(0.80f, 0.92f, 0.96f, 0.14f));
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.12f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.0f);
            if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 0f);
            return mat;
        }
    }
}
