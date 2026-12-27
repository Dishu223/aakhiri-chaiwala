using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ChaiThela.EditorTools
{
    /// <summary>
    /// Step 2.21 Living Chauraha Map Overhaul Editor Tool.
    /// Populates a rich, lively Indian neighborhood around the existing Thela without moving,
    /// modifying, or blocking the Thela, stove, stools, or playable area!
    /// Menu: Chai Thela -> 2. Environment & Prefabs -> Overhaul Living Chauraha Map (Keep Thela Safe)
    /// </summary>
    public static class LivingChaurahaMapOverhaulEditor
    {
        private const string RootName = "LivingChauraha_Overhaul";
        private static readonly Dictionary<string, Material> _matCache = new Dictionary<string, Material>();

        // Playable Thela safe zone centered around (-9.5, 0, 10.5) — updated dynamically if Thela root is found!
        private static Vector3 _safeCenter = new Vector3(-9.5f, 0f, 10.5f);
        private const float SafeRadiusX = 5.6f;
        private const float SafeRadiusZ = 5.4f;

        [MenuItem("Chai Thela/2. Environment & Prefabs/Overhaul Living Chauraha Map (Keep Thela Safe)", false, 35)]
        public static void BuildLivingMap()
        {
            _matCache.Clear();

            // Remove previous overhaul cleanly if re-running
            GameObject existing = GameObject.Find(RootName);
            if (existing != null)
                Undo.DestroyObjectImmediate(existing);

            GameObject thelaObj = DetectThelaSafeZone();
            // Sample EXACT old floor height from ChaiThela_Tier1's resting Y (or World_IndianChauraha ground) BEFORE removing the old map!
            float groundY = DetectExactBaseGroundY(thelaObj);

            // Completely remove older map root(s) cleanly (undoable with Ctrl+Z) while keeping ChaiThela_Tier1 & gameplay untouched
            RemoveOldMapRoots();

            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Overhaul Living Chauraha Map");

            // Create clean organizational sub-groups
            var roadsGrp = NewGroup("01_Roads_And_Footpaths", root.transform);
            var buildingsGrp = NewGroup("02_Neighborhood_Buildings", root.transform);
            var foliageGrp = NewGroup("03_Trees_And_Foliage", root.transform);
            var propsGrp = NewGroup("04_Street_Props_And_Vehicles", root.transform);
            var wiresGrp = NewGroup("05_Lamps_Poles_And_Wires", root.transform);
            var skylineGrp = NewGroup("06_Distant_Skyline", root.transform);

            Vector3 c = new Vector3(_safeCenter.x, groundY, _safeCenter.z);

            BuildRoadNetworkAndSidewalks(roadsGrp, c);
            BuildNeighborhoodBuildings(buildingsGrp, c);
            BuildFoliageAndTrees(foliageGrp, c);
            BuildStreetPropsAndVehicles(propsGrp, c);
            BuildLampsPolesAndWires(wiresGrp, c);
            BuildDistantSkyline(skylineGrp, c);

            MarkStaticRecursive(root);
            BakeNavMeshSafe(root);
            Selection.activeGameObject = root;
            SceneView.RepaintAll();
            Debug.Log($"[LivingChauraha] Overhaul complete around safe zone ({c.x:F1}, {c.y:F2}, {c.z:F1}). Your Thela and props were left untouched!");
        }

        [MenuItem("Chai Thela/2. Environment & Prefabs/Clear Living Chauraha Overhaul", false, 36)]
        public static void ClearLivingMap()
        {
            GameObject existing = GameObject.Find(RootName);
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing);
                Debug.Log("[LivingChauraha] Removed LivingChauraha_Overhaul.");
            }
            else
            {
                Debug.Log("[LivingChauraha] No overhaul root found to clear.");
            }
        }

        [MenuItem("Chai Thela/2. Environment & Prefabs/Bake NavMesh for Customers", false, 37)]
        public static void BakeNavMeshMenu()
        {
            GameObject root = GameObject.Find(RootName);
            BakeNavMeshSafe(root);
        }

        private static void BakeNavMeshSafe(GameObject root)
        {
            // Support Unity.AI.Navigation.NavMeshSurface via reflection (zero hard compile dependency!)
            System.Type surfType = System.Type.GetType("Unity.AI.Navigation.NavMeshSurface, Unity.AI.Navigation");
            if (surfType != null)
            {
                Component surf = null;
                if (root != null) surf = root.GetComponent(surfType);
                if (surf == null)
                {
#if UNITY_6000_4_OR_NEWER
                    var found = Object.FindObjectsByType(surfType);
#else
                    var found = Object.FindObjectsByType(surfType, FindObjectsSortMode.None);
#endif
                    if (found != null && found.Length > 0) surf = found[0] as Component;
                }
                if (surf == null && root != null)
                    surf = root.AddComponent(surfType);

                if (surf != null)
                {
                    var buildMethod = surfType.GetMethod("BuildNavMesh");
                    if (buildMethod != null)
                    {
                        buildMethod.Invoke(surf, null);
                        Debug.Log("[LivingChauraha] Baked NavMeshSurface so customers can walk to your Thela!");
                        return;
                    }
                }
            }

            // Fallback: legacy UnityEditor.AI.NavMeshBuilder.BuildNavMesh()
            System.Type builderType = System.Type.GetType("UnityEditor.AI.NavMeshBuilder, UnityEditor");
            if (builderType != null)
            {
                var m = builderType.GetMethod("BuildNavMesh", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                if (m != null)
                {
                    m.Invoke(null, null);
                    Debug.Log("[LivingChauraha] Baked legacy NavMesh so customers can walk to your Thela!");
                    return;
                }
            }
            Debug.LogWarning("[LivingChauraha] Could not auto-bake NavMesh. Open Window -> AI -> Navigation and click Bake so customers walk to your Thela.");
        }

        private static GameObject DetectThelaSafeZone()
        {
            GameObject thela = GameObject.Find("ChaiThela_Tier1");
            if (thela == null) thela = GameObject.Find("Thela_Root");
            if (thela == null) thela = GameObject.Find("ChaiThela");
            if (thela == null) thela = GameObject.Find("Thela");
            if (thela == null) thela = GameObject.Find("ThelaCart");
            if (thela != null)
                _safeCenter = new Vector3(thela.transform.position.x, 0f, thela.transform.position.z);
            else
                _safeCenter = new Vector3(-9.5f, 0f, 10.5f);
            return thela;
        }

        private static float DetectExactBaseGroundY(GameObject thelaObj)
        {
            // 1. Primary truth: exact top surface of the largest flat ground collider under World_IndianChauraha
            GameObject oldWorld = GameObject.Find("World_IndianChauraha");
            if (oldWorld != null)
            {
                float bestTopY = float.NaN;
                float bestArea = 0f;
                var cols = oldWorld.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++)
                {
                    var col = cols[i];
                    if (col == null) continue;
                    Vector3 sz = col.bounds.size;
                    float area = sz.x * sz.z;
                    if (area > bestArea && sz.y < 1.0f)
                    {
                        bestArea = area;
                        bestTopY = col.bounds.max.y;
                    }
                }
                if (!float.IsNaN(bestTopY))
                    return bestTopY;
            }

            // 2. Fallback: exact world Y where ChaiThela_Tier1 sits (never raycasts onto cart roof!)
            if (thelaObj != null)
                return thelaObj.transform.position.y;

            return 0f;
        }

        private static void RemoveOldMapRoots()
        {
            string[] oldNames = { "World_IndianChauraha", "ChaurahaEnvironmentPack" };
            for (int i = 0; i < oldNames.Length; i++)
            {
                GameObject old = GameObject.Find(oldNames[i]);
                if (old != null)
                {
                    Undo.DestroyObjectImmediate(old);
                    Debug.Log($"[LivingChauraha] Removed old map root: {oldNames[i]}");
                }
            }
        }

        private static bool IsInsideSafeZone(Vector3 worldPos, float pad = 0f)
        {
            float dx = Mathf.Abs(worldPos.x - _safeCenter.x);
            float dz = Mathf.Abs(worldPos.z - _safeCenter.z);
            return dx < (SafeRadiusX + pad) && dz < (SafeRadiusZ + pad);
        }

        private static Transform NewGroup(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        // ==================== 1. ROADS, CROSSING & FOOTPATHS ====================
        private static void BuildRoadNetworkAndSidewalks(Transform parent, Vector3 c)
        {
            Material asphalt = GetTexturedMat("Asphalt", BuildAsphaltTexture(), new Vector2(12f, 12f), 0.18f);
            Material sidewalk = GetTexturedMat("Sidewalk", BuildPaverTexture(new Color(0.70f, 0.66f, 0.58f), new Color(0.54f, 0.50f, 0.44f)), new Vector2(8f, 8f), 0.14f);
            Material paintYellow = GetMat("RoadYellow", new Color(0.95f, 0.77f, 0.20f), 0.18f);
            Material paintWhite = GetMat("RoadWhite", new Color(0.92f, 0.91f, 0.88f), 0.16f);
            Material curbRed = GetMat("CurbRed", new Color(0.76f, 0.23f, 0.20f), 0.18f);
            Material earth = GetTexturedMat("OuterGroundPlaza", BuildPaverTexture(new Color(0.66f, 0.58f, 0.47f), new Color(0.46f, 0.40f, 0.33f)), new Vector2(36f, 36f), 0.14f);

            // Solid ground base whose TOP surface is EXACTLY at c.y (matching ChaiThela_Tier1 & old World_IndianChauraha floor!)
            MakeBox("OuterGroundPlane", parent, new Vector3(c.x, c.y - 0.10f, c.z), new Vector3(145f, 0.20f, 145f), earth, true);

            // Two crossing asphalt roads sitting flush just above the ground plane (top at c.y + 0.010f / 0.012f)
            float roadZCenter = c.z - 10.6f;   // Main East-West road in front of the Thela
            float roadXCenter = c.x + 11.2f;  // Cross North-South road to the right of the Thela

            MakeBox("Road_EW", parent, new Vector3(c.x, c.y - 0.005f, roadZCenter), new Vector3(96f, 0.03f, 8.2f), asphalt, true);
            MakeBox("Road_NS", parent, new Vector3(roadXCenter, c.y - 0.003f, c.z), new Vector3(8.2f, 0.03f, 96f), asphalt, true);

            // Dashed yellow centerlines
            for (float x = -42f; x <= 42f; x += 4.2f)
            {
                if (Mathf.Abs((c.x + x) - roadXCenter) < 6.8f) continue;
                MakeBox("DashEW", parent, new Vector3(c.x + x, c.y + 0.015f, roadZCenter), new Vector3(2.1f, 0.01f, 0.18f), paintYellow, false);
            }
            for (float z = -42f; z <= 42f; z += 4.2f)
            {
                if (Mathf.Abs((c.z + z) - roadZCenter) < 6.8f) continue;
                MakeBox("DashNS", parent, new Vector3(roadXCenter, c.y + 0.015f, c.z + z), new Vector3(0.18f, 0.01f, 2.1f), paintYellow, false);
            }

            // Zebra crossings on all 4 approaches to the intersection
            for (int i = -3; i <= 3; i++)
            {
                float off = i * 1.05f;
                MakeBox("Zebra_W", parent, new Vector3(roadXCenter - 5.4f, c.y + 0.016f, roadZCenter + off), new Vector3(2.2f, 0.01f, 0.45f), paintWhite, false);
                MakeBox("Zebra_E", parent, new Vector3(roadXCenter + 5.4f, c.y + 0.016f, roadZCenter + off), new Vector3(2.2f, 0.01f, 0.45f), paintWhite, false);
                MakeBox("Zebra_N", parent, new Vector3(roadXCenter + off, c.y + 0.016f, roadZCenter + 5.4f), new Vector3(0.45f, 0.01f, 2.2f), paintWhite, false);
                MakeBox("Zebra_S", parent, new Vector3(roadXCenter + off, c.y + 0.016f, roadZCenter - 5.4f), new Vector3(0.45f, 0.01f, 2.2f), paintWhite, false);
            }

            // Sidewalk aprons flanking the roads (leaving the Thela plaza clean and flush)
            MakeBox("Sidewalk_SE", parent, new Vector3(roadXCenter + 12f, c.y + 0.06f, roadZCenter - 12f), new Vector3(16f, 0.12f, 16f), sidewalk, true);
            MakeBox("Sidewalk_NE", parent, new Vector3(roadXCenter + 12f, c.y + 0.06f, roadZCenter + 14f), new Vector3(16f, 0.12f, 20f), sidewalk, true);
            MakeBox("Sidewalk_SW", parent, new Vector3(roadXCenter - 19f, c.y + 0.06f, roadZCenter - 12f), new Vector3(30f, 0.12f, 16f), sidewalk, true);

            // Alternating red/white curb blocks along the front road edge facing the Thela
            for (int i = -16; i <= 10; i++)
            {
                float x = c.x + i * 1.15f;
                if (Mathf.Abs(x - roadXCenter) < 4.5f) continue;
                Material cm = (i % 2 == 0) ? curbRed : paintWhite;
                MakeBox("CurbBlock", parent, new Vector3(x, c.y + 0.07f, roadZCenter + 4.25f), new Vector3(1.12f, 0.14f, 0.24f), cm, true);
            }
            for (int i = -16; i <= 14; i++)
            {
                float x = c.x + i * 1.15f;
                if (Mathf.Abs(x - roadXCenter) < 4.5f) continue;
                Material cm = (i % 2 == 0) ? curbRed : paintWhite;
                MakeBox("CurbBlockS", parent, new Vector3(x, c.y + 0.07f, roadZCenter - 4.25f), new Vector3(1.12f, 0.14f, 0.24f), cm, true);
            }
        }

        // ==================== 2. NEIGHBORHOOD BUILDINGS ====================
        private static void BuildNeighborhoodBuildings(Transform parent, Vector3 c)
        {
            Color[] wallPalette =
            {
                new Color(0.89f, 0.69f, 0.45f), // Warm ochre
                new Color(0.86f, 0.56f, 0.45f), // Terracotta plaster
                new Color(0.93f, 0.86f, 0.72f), // Cream stucco
                new Color(0.68f, 0.79f, 0.76f), // Vintage mint
                new Color(0.87f, 0.67f, 0.65f), // Dusty rose
                new Color(0.75f, 0.72f, 0.66f), // Warm concrete
                new Color(0.91f, 0.78f, 0.38f), // Marigold yellow
                new Color(0.60f, 0.71f, 0.82f), // Pastel blue
            };
            Color[] awningPalette =
            {
                new Color(0.76f, 0.22f, 0.18f), // Sindoor red
                new Color(0.16f, 0.48f, 0.32f), // Bazaar green
                new Color(0.90f, 0.54f, 0.14f), // Saffron orange
                new Color(0.14f, 0.44f, 0.58f), // Peacock teal
                new Color(0.55f, 0.25f, 0.48f), // Royal plum
            };

            // Behind the Thela (North side) — framing the vista behind the player's back & sides
            float bz = c.z + 13.5f;
            BuildShopBuilding(parent, "Bldg_N1_Kirana", new Vector3(c.x - 16f, c.y, bz), 0f, 7.6f, 9.6f, 6.2f, 3, wallPalette[0], awningPalette[0]);
            BuildShopBuilding(parent, "Bldg_N2_SweetShop", new Vector3(c.x - 7.8f, c.y, bz + 1.2f), 0f, 7.8f, 6.8f, 6.0f, 2, wallPalette[2], awningPalette[2]);
            BuildShopBuilding(parent, "Bldg_N3_Tailor", new Vector3(c.x + 0.6f, c.y, bz + 0.8f), 0f, 7.2f, 11.4f, 6.2f, 3, wallPalette[3], awningPalette[1]);
            BuildShopBuilding(parent, "Bldg_N4_CornerBakery", new Vector3(c.x + 21.5f, c.y, bz - 1.5f), 90f, 8.8f, 10.2f, 6.8f, 3, wallPalette[1], awningPalette[3]);

            // Across the main road (South side) — main view straight ahead when facing customers!
            float sz = c.z - 21.2f;
            BuildShopBuilding(parent, "Bldg_S1_Medical", new Vector3(c.x - 18f, c.y, sz), 180f, 8.2f, 8.8f, 6.4f, 3, wallPalette[3], awningPalette[1]);
            BuildShopBuilding(parent, "Bldg_S2_Stationery", new Vector3(c.x - 9.0f, c.y, sz + 0.6f), 180f, 8.4f, 12.2f, 6.8f, 4, wallPalette[4], awningPalette[0]);
            BuildShopBuilding(parent, "Bldg_S3_MobileRepair", new Vector3(c.x + 0.2f, c.y, sz), 180f, 7.8f, 9.4f, 6.4f, 3, wallPalette[6], awningPalette[3]);
            BuildShopBuilding(parent, "Bldg_S4_Hardware", new Vector3(c.x + 21.5f, c.y, sz + 1.5f), -90f, 8.6f, 10.6f, 6.6f, 3, wallPalette[5], awningPalette[2]);

            // West side flank (Left side)
            float wx = c.x - 20.5f;
            BuildShopBuilding(parent, "Bldg_W1_AutoParts", new Vector3(wx, c.y, c.z + 4.5f), -90f, 8.4f, 7.6f, 6.2f, 2, wallPalette[1], awningPalette[3]);
            BuildShopBuilding(parent, "Bldg_W2_CycleShop", new Vector3(wx - 0.8f, c.y, c.z - 4.0f), -90f, 7.4f, 9.8f, 6.4f, 3, wallPalette[7], awningPalette[4]);

            // East side across the cross-road (Right side)
            float ex = c.x + 22.8f;
            BuildShopBuilding(parent, "Bldg_E1_Dairy", new Vector3(ex, c.y, c.z + 3.5f), 90f, 8.2f, 7.2f, 6.2f, 2, wallPalette[2], awningPalette[0]);
            BuildShopBuilding(parent, "Bldg_E2_Barber", new Vector3(ex + 0.6f, c.y, c.z - 5.2f), 90f, 7.8f, 11.2f, 6.6f, 3, wallPalette[0], awningPalette[1]);

            // Second-row taller background apartments for genuine neighborhood depth
            BuildShopBuilding(parent, "Bldg_Bg_1", new Vector3(c.x - 14f, c.y, bz + 12f), 0f, 10f, 15.2f, 8f, 5, wallPalette[5], awningPalette[3]);
            BuildShopBuilding(parent, "Bldg_Bg_2", new Vector3(c.x + 4f, c.y, bz + 13f), 0f, 11f, 13.6f, 8f, 4, wallPalette[4], awningPalette[2]);
            BuildShopBuilding(parent, "Bldg_Bg_3", new Vector3(c.x - 14f, c.y, sz - 12f), 180f, 10.5f, 14.4f, 8f, 4, wallPalette[7], awningPalette[0]);
            BuildShopBuilding(parent, "Bldg_Bg_4", new Vector3(c.x + 2f, c.y, sz - 13f), 180f, 11.2f, 16.0f, 8f, 5, wallPalette[0], awningPalette[1]);
        }

        private static void BuildShopBuilding(
            Transform parent, string name, Vector3 pos, float yawDeg,
            float width, float height, float depth, int floors, Color wallColor, Color awningColor)
        {
            var bldg = new GameObject(name);
            bldg.transform.SetParent(parent, false);
            bldg.transform.position = pos;
            bldg.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            Material wall = GetMat($"Wall_{name}", wallColor, 0.10f);
            Material trim = GetMat("Trim_Cream", new Color(0.95f, 0.92f, 0.85f), 0.14f);
            Material shutter = GetMat("ShopShutter", new Color(0.28f, 0.31f, 0.35f), 0.35f);
            Material awning = GetMat($"Awning_{name}", awningColor, 0.16f);
            Material winDark = GetMat("WindowDark", new Color(0.14f, 0.18f, 0.23f), 0.72f);
            Material winWarm = GetMat("WindowWarmLit", new Color(0.98f, 0.82f, 0.45f), 0.45f, true, new Color(0.95f, 0.65f, 0.22f) * 0.65f);
            Material rail = GetMat("BalconyIron", new Color(0.18f, 0.19f, 0.21f), 0.45f);
            Material tank = GetMat("SintexTank", new Color(0.15f, 0.16f, 0.18f), 0.35f);

            // Main block
            MakeBox("Body", bldg.transform, new Vector3(0f, height * 0.5f, 0f), new Vector3(width, height, depth), wall, true);

            // Roof parapet rim
            MakeBox("ParapetF", bldg.transform, new Vector3(0f, height + 0.38f, -depth * 0.5f + 0.15f), new Vector3(width + 0.16f, 0.76f, 0.28f), trim, false);
            MakeBox("ParapetB", bldg.transform, new Vector3(0f, height + 0.38f, depth * 0.5f - 0.15f), new Vector3(width + 0.16f, 0.76f, 0.28f), trim, false);
            MakeBox("ParapetL", bldg.transform, new Vector3(-width * 0.5f + 0.15f, height + 0.38f, 0f), new Vector3(0.28f, 0.76f, depth), trim, false);
            MakeBox("ParapetR", bldg.transform, new Vector3(width * 0.5f - 0.15f, height + 0.38f, 0f), new Vector3(0.28f, 0.76f, depth), trim, false);

            // Ground-floor shop shutters & colorful awning on front (-Z local)
            float frontZ = -depth * 0.5f;
            int shops = width >= 8f ? 2 : 1;
            float sw = (width - 1.2f) / shops;
            for (int s = 0; s < shops; s++)
            {
                float sx = -width * 0.5f + 0.6f + sw * (s + 0.5f);
                MakeBox($"Shutter_{s}", bldg.transform, new Vector3(sx, 1.45f, frontZ - 0.04f), new Vector3(sw - 0.5f, 2.7f, 0.12f), shutter, false);
                MakeBox($"Sign_{s}", bldg.transform, new Vector3(sx, 3.15f, frontZ - 0.12f), new Vector3(sw - 0.3f, 0.62f, 0.14f), trim, false);
            }
            var awn = MakeBox("Awning", bldg.transform, new Vector3(0f, 2.72f, frontZ - 0.72f), new Vector3(width - 0.4f, 0.08f, 1.45f), awning, false);
            awn.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);

            // Upper floor balconies & windows
            int upperFloors = Mathf.Max(1, floors - 1);
            float floorH = (height - 3.3f) / upperFloors;
            int winCols = Mathf.Clamp(Mathf.FloorToInt(width / 2.2f), 2, 4);
            for (int f = 0; f < upperFloors; f++)
            {
                float fy = 3.45f + f * floorH + floorH * 0.48f;
                // Slab ledge
                MakeBox($"Ledge_{f}", bldg.transform, new Vector3(0f, 3.45f + f * floorH, frontZ - 0.25f), new Vector3(width + 0.2f, 0.18f, 0.55f), trim, false);

                // Occasional balcony on first upper floor
                if (f == 0 && width >= 7.5f)
                {
                    MakeBox("BalconyFloor", bldg.transform, new Vector3(0f, 3.55f, frontZ - 0.55f), new Vector3(width * 0.62f, 0.14f, 1.05f), trim, false);
                    MakeBox("BalconyRail", bldg.transform, new Vector3(0f, 4.32f, frontZ - 1.02f), new Vector3(width * 0.62f, 0.08f, 0.08f), rail, false);
                }

                for (int w = 0; w < winCols; w++)
                {
                    float wx = Mathf.Lerp(-width * 0.34f, width * 0.34f, winCols == 1 ? 0.5f : w / (float)(winCols - 1));
                    bool lit = ((w + f + name.Length) % 3 == 0);
                    MakeBox($"Win_{f}_{w}", bldg.transform, new Vector3(wx, fy, frontZ - 0.04f), new Vector3(1.1f, 1.35f, 0.10f), lit ? winWarm : winDark, false);
                    MakeBox($"WinFrame_{f}_{w}", bldg.transform, new Vector3(wx, fy + 0.72f, frontZ - 0.10f), new Vector3(1.32f, 0.14f, 0.22f), trim, false);
                }
            }

            // Rooftop Sintex water tank for unmistakable Indian neighborhood silhouette
            float tankX = (name.GetHashCode() % 2 == 0 ? 1f : -1f) * (width * 0.26f);
            MakeCyl("WaterTank", bldg.transform, new Vector3(tankX, height + 0.95f, depth * 0.15f), new Vector3(1.25f, 0.72f, 1.25f), tank);
            MakeBox("TankStand", bldg.transform, new Vector3(tankX, height + 0.22f, depth * 0.15f), new Vector3(1.35f, 0.45f, 1.35f), trim, false);
        }

        // ==================== 3. TREES & FOLIAGE ====================
        private static void BuildFoliageAndTrees(Transform parent, Vector3 c)
        {
            Vector3[] treeSpots =
            {
                c + new Vector3(-13.8f, 0f, -4.8f),
                c + new Vector3(-2.6f, 0f, -4.5f),
                c + new Vector3(5.2f, 0f, -4.8f),
                c + new Vector3(16.8f, 0f, -4.6f),
                c + new Vector3(16.6f, 0f, 6.2f),
                c + new Vector3(16.5f, 0f, 14.5f),
                c + new Vector3(-16.5f, 0f, 9.5f),
                c + new Vector3(-15.5f, 0f, -15.2f),
                c + new Vector3(3.8f, 0f, -15.5f),
                c + new Vector3(17.5f, 0f, -15.8f),
                c + new Vector3(-23.0f, 0f, 11.2f),
                c + new Vector3(26.2f, 0f, 9.8f),
                c + new Vector3(-11.5f, 0f, 18.8f),
                c + new Vector3(4.5f, 0f, 19.2f),
            };

            Color[] leafColors =
            {
                new Color(0.22f, 0.42f, 0.18f), // Deep neem green
                new Color(0.30f, 0.50f, 0.20f), // Peepal sunlit leaf
                new Color(0.26f, 0.45f, 0.23f), // Lush canopy olive
                new Color(0.36f, 0.54f, 0.22f), // Bright golden foliage
            };

            for (int i = 0; i < treeSpots.Length; i++)
            {
                Vector3 p = treeSpots[i];
                if (IsInsideSafeZone(p, 0.8f)) continue;
                float scale = 0.85f + (i % 4) * 0.18f;
                BuildOrganicTree(parent, $"Tree_{i}", p, scale, leafColors[i % leafColors.Length], i * 37f);
            }

            // Flowering bougainvillea & corner shrubs
            Vector3[] bushSpots =
            {
                c + new Vector3(-14.2f, 0f, -3.5f),
                c + new Vector3(-12.8f, 0f, -4.6f),
                c + new Vector3(-3.4f, 0f, -4.3f),
                c + new Vector3(4.6f, 0f, -4.2f),
                c + new Vector3(16.2f, 0f, -3.5f),
                c + new Vector3(16.4f, 0f, 7.2f),
                c + new Vector3(-16.2f, 0f, 7.5f),
                c + new Vector3(-14.6f, 0f, -14.8f),
                c + new Vector3(5.0f, 0f, -14.8f),
            };
            Color flowerPink = new Color(0.84f, 0.22f, 0.48f);
            Color flowerOrange = new Color(0.95f, 0.58f, 0.12f);
            for (int i = 0; i < bushSpots.Length; i++)
            {
                if (IsInsideSafeZone(bushSpots[i], 0.4f)) continue;
                BuildShrub(parent, $"Shrub_{i}", bushSpots[i], leafColors[(i + 1) % leafColors.Length], i % 2 == 0 ? flowerPink : flowerOrange);
            }
        }

        private static void BuildOrganicTree(Transform parent, string name, Vector3 pos, float scale, Color leafCol, float seedRot)
        {
            var t = new GameObject(name);
            t.transform.SetParent(parent, false);
            t.transform.position = pos;
            t.transform.rotation = Quaternion.Euler(0f, seedRot, 0f);

            Material bark = GetMat("TreeBark", new Color(0.32f, 0.23f, 0.16f), 0.08f);
            Material brick = GetMat("PlanterBrick", new Color(0.68f, 0.34f, 0.22f), 0.12f);
            Material leafMain = GetMat($"Leaf_{name}", leafCol, 0.10f);
            Material leafHi = GetMat($"LeafHi_{name}", Color.Lerp(leafCol, new Color(0.55f, 0.68f, 0.25f), 0.38f), 0.12f);

            // Round brick chabutra tree planter base
            MakeCyl("BrickGuard", t.transform, new Vector3(0f, 0.22f * scale, 0f), new Vector3(1.65f * scale, 0.22f * scale, 1.65f * scale), brick);

            // Main trunk + slight angled branches
            MakeCyl("Trunk", t.transform, new Vector3(0f, 1.65f * scale, 0f), new Vector3(0.42f * scale, 1.55f * scale, 0.42f * scale), bark);
            var b1 = MakeCyl("Branch1", t.transform, new Vector3(0.42f * scale, 2.75f * scale, 0.12f * scale), new Vector3(0.20f * scale, 0.85f * scale, 0.20f * scale), bark);
            b1.transform.localRotation = Quaternion.Euler(0f, 0f, -34f);
            var b2 = MakeCyl("Branch2", t.transform, new Vector3(-0.36f * scale, 2.85f * scale, -0.18f * scale), new Vector3(0.18f * scale, 0.78f * scale, 0.18f * scale), bark);
            b2.transform.localRotation = Quaternion.Euler(22f, 0f, 28f);

            // Layered organic foliage puffs (smooth spheres stretched into wide shady canopies)
            MakeSphere("Canopy_Core", t.transform, new Vector3(0f, 4.1f * scale, 0f), new Vector3(3.6f * scale, 2.4f * scale, 3.4f * scale), leafMain);
            MakeSphere("Canopy_L", t.transform, new Vector3(-1.35f * scale, 3.6f * scale, 0.55f * scale), new Vector3(2.4f * scale, 1.8f * scale, 2.2f * scale), leafHi);
            MakeSphere("Canopy_R", t.transform, new Vector3(1.38f * scale, 3.7f * scale, -0.45f * scale), new Vector3(2.5f * scale, 1.9f * scale, 2.3f * scale), leafMain);
            MakeSphere("Canopy_F", t.transform, new Vector3(0.25f * scale, 3.85f * scale, 1.25f * scale), new Vector3(2.2f * scale, 1.7f * scale, 2.1f * scale), leafHi);
            MakeSphere("Canopy_Top", t.transform, new Vector3(-0.22f * scale, 5.15f * scale, -0.15f * scale), new Vector3(2.3f * scale, 1.55f * scale, 2.2f * scale), leafHi);
        }

        private static void BuildShrub(Transform parent, string name, Vector3 pos, Color leafCol, Color flowerCol)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.position = pos;

            Material leaf = GetMat($"ShrubLeaf_{name}", leafCol, 0.10f);
            Material flower = GetMat($"Flower_{name}", flowerCol, 0.18f);

            MakeSphere("BushMain", g.transform, new Vector3(0f, 0.45f, 0f), new Vector3(1.25f, 0.85f, 1.05f), leaf);
            MakeSphere("BushSide", g.transform, new Vector3(0.55f, 0.35f, 0.18f), new Vector3(0.85f, 0.65f, 0.78f), leaf);
            MakeSphere("Bloom1", g.transform, new Vector3(-0.22f, 0.75f, 0.25f), new Vector3(0.32f, 0.26f, 0.32f), flower);
            MakeSphere("Bloom2", g.transform, new Vector3(0.35f, 0.62f, -0.18f), new Vector3(0.28f, 0.22f, 0.28f), flower);
            MakeSphere("Bloom3", g.transform, new Vector3(0.68f, 0.48f, 0.22f), new Vector3(0.24f, 0.20f, 0.24f), flower);
        }

        // ==================== 4. STREET PROPS & VEHICLES ====================
        private static void BuildStreetPropsAndVehicles(Transform parent, Vector3 c)
        {
            float roadZ = c.z - 10.6f;

            // Classic Green/Yellow Auto-Rickshaws parked neatly on the curbs
            BuildAutoRickshaw(parent, "Auto_1", new Vector3(c.x - 10.2f, c.y + 0.02f, roadZ - 2.35f), 8f);
            BuildAutoRickshaw(parent, "Auto_2", new Vector3(c.x + 2.8f, c.y + 0.02f, roadZ + 2.45f), 182f);

            // Parked scooters along the sidewalks
            BuildScooter(parent, "Scooter_1", new Vector3(c.x - 13.8f, c.y + 0.12f, roadZ + 5.1f), 42f, new Color(0.82f, 0.24f, 0.20f));
            BuildScooter(parent, "Scooter_2", new Vector3(c.x + 17.5f, c.y + 0.12f, roadZ + 5.8f), -55f, new Color(0.22f, 0.56f, 0.78f));
            BuildScooter(parent, "Scooter_3", new Vector3(c.x - 4.2f, c.y + 0.12f, roadZ - 5.2f), 135f, new Color(0.92f, 0.88f, 0.76f));

            // Roadside wooden benches & stacked crates outside the playable area
            BuildBench(parent, "Bench_1", new Vector3(c.x + 16.5f, c.y + 0.12f, c.z - 0.5f), -90f);
            BuildBench(parent, "Bench_2", new Vector3(c.x - 15.8f, c.y + 0.12f, c.z + 1.8f), 90f);

            // Painted safety bollards along corners
            Material bollardY = GetMat("BollardYellow", new Color(0.95f, 0.76f, 0.15f), 0.22f);
            Material bollardB = GetMat("BollardBlack", new Color(0.16f, 0.17f, 0.19f), 0.22f);
            Vector3[] bollards =
            {
                new Vector3(c.x + 6.4f, c.y + 0.12f, roadZ + 4.9f),
                new Vector3(c.x + 6.4f, c.y + 0.12f, roadZ - 4.9f),
                new Vector3(c.x + 16.0f, c.y + 0.12f, roadZ + 4.9f),
                new Vector3(c.x + 16.0f, c.y + 0.12f, roadZ - 4.9f),
            };
            for (int i = 0; i < bollards.Length; i++)
            {
                MakeCyl($"Bollard_{i}", parent, bollards[i] + Vector3.up * 0.35f, new Vector3(0.22f, 0.35f, 0.22f), bollardY);
                MakeCyl($"BollardCap_{i}", parent, bollards[i] + Vector3.up * 0.62f, new Vector3(0.23f, 0.08f, 0.23f), bollardB);
            }
        }

        private static void BuildAutoRickshaw(Transform parent, string name, Vector3 pos, float yawDeg)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            g.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            Material green = GetMat("AutoGreen", new Color(0.10f, 0.44f, 0.22f), 0.38f);
            Material yellow = GetMat("AutoYellow", new Color(0.95f, 0.78f, 0.12f), 0.42f);
            Material dark = GetMat("AutoDark", new Color(0.14f, 0.15f, 0.17f), 0.25f);
            Material glass = GetMat("AutoGlass", new Color(0.68f, 0.84f, 0.90f), 0.82f);

            MakeBox("Chassis", g.transform, new Vector3(0f, 0.52f, 0f), new Vector3(1.28f, 0.62f, 2.35f), green, true);
            MakeBox("Roof", g.transform, new Vector3(0f, 1.56f, -0.05f), new Vector3(1.30f, 0.16f, 2.05f), yellow, false);
            MakeBox("UpperBody", g.transform, new Vector3(0f, 1.08f, -0.45f), new Vector3(1.26f, 0.82f, 1.25f), yellow, false);
            MakeBox("Windshield", g.transform, new Vector3(0f, 1.16f, 0.82f), new Vector3(1.06f, 0.58f, 0.08f), glass, false);
            // 3 Wheels
            var wF = MakeCyl("WheelF", g.transform, new Vector3(0f, 0.22f, 0.96f), new Vector3(0.44f, 0.09f, 0.44f), dark);
            wF.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var wL = MakeCyl("WheelL", g.transform, new Vector3(-0.66f, 0.22f, -0.78f), new Vector3(0.44f, 0.09f, 0.44f), dark);
            wL.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var wR = MakeCyl("WheelR", g.transform, new Vector3(0.66f, 0.22f, -0.78f), new Vector3(0.44f, 0.09f, 0.44f), dark);
            wR.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        private static void BuildScooter(Transform parent, string name, Vector3 pos, float yawDeg, Color bodyCol)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            g.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            Material body = GetMat($"Scooter_{name}", bodyCol, 0.46f);
            Material dark = GetMat("ScooterDark", new Color(0.16f, 0.17f, 0.18f), 0.28f);

            MakeBox("Deck", g.transform, new Vector3(0f, 0.42f, 0f), new Vector3(0.42f, 0.36f, 1.48f), body, true);
            MakeBox("Seat", g.transform, new Vector3(0f, 0.66f, -0.22f), new Vector3(0.36f, 0.14f, 0.72f), dark, false);
            MakeBox("Stem", g.transform, new Vector3(0f, 0.80f, 0.56f), new Vector3(0.30f, 0.52f, 0.18f), body, false);
            MakeBox("Handlebar", g.transform, new Vector3(0f, 1.06f, 0.52f), new Vector3(0.68f, 0.07f, 0.08f), dark, false);
            var w1 = MakeCyl("WheelF", g.transform, new Vector3(0f, 0.20f, 0.56f), new Vector3(0.38f, 0.08f, 0.38f), dark);
            w1.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var w2 = MakeCyl("WheelB", g.transform, new Vector3(0f, 0.20f, -0.54f), new Vector3(0.38f, 0.08f, 0.38f), dark);
            w2.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        private static void BuildBench(Transform parent, string name, Vector3 pos, float yawDeg)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            g.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            Material wood = GetMat("BenchWood", new Color(0.52f, 0.33f, 0.18f), 0.14f);
            Material iron = GetMat("BenchIron", new Color(0.18f, 0.19f, 0.21f), 0.42f);

            MakeBox("Seat", g.transform, new Vector3(0f, 0.44f, 0f), new Vector3(1.85f, 0.08f, 0.48f), wood, true);
            MakeBox("Back", g.transform, new Vector3(0f, 0.82f, -0.20f), new Vector3(1.85f, 0.34f, 0.07f), wood, false);
            MakeBox("LegL", g.transform, new Vector3(-0.78f, 0.22f, 0f), new Vector3(0.10f, 0.44f, 0.46f), iron, false);
            MakeBox("LegR", g.transform, new Vector3(0.78f, 0.22f, 0f), new Vector3(0.10f, 0.44f, 0.46f), iron, false);
        }

        // ==================== 5. STREET LAMPS, POLES & WIRES ====================
        private static void BuildLampsPolesAndWires(Transform parent, Vector3 c)
        {
            float roadZ = c.z - 10.6f;
            Material poleMat = GetMat("PoleSteel", new Color(0.24f, 0.26f, 0.29f), 0.40f);
            Material bulbMat = GetMat("LampGlow", new Color(1.0f, 0.88f, 0.56f), 0.2f, true, new Color(1.0f, 0.78f, 0.32f) * 1.35f);
            Material wireMat = GetMat("PowerWire", new Color(0.08f, 0.09f, 0.10f), 0.1f);

            Vector3[] lampSpots =
            {
                new Vector3(c.x - 16f, c.y + 0.12f, roadZ + 4.4f),
                new Vector3(c.x - 6.2f, c.y + 0.12f, roadZ + 4.4f),
                new Vector3(c.x + 6.2f, c.y + 0.12f, roadZ + 4.4f),
                new Vector3(c.x + 16.4f, c.y + 0.12f, roadZ + 4.4f),
                new Vector3(c.x - 10.5f, c.y + 0.12f, roadZ - 4.4f),
                new Vector3(c.x + 2.5f, c.y + 0.12f, roadZ - 4.4f),
                new Vector3(c.x + 16.4f, c.y + 0.12f, roadZ - 4.4f),
            };

            for (int i = 0; i < lampSpots.Length; i++)
            {
                var p = lampSpots[i];
                var l = new GameObject($"StreetLamp_{i}");
                l.transform.SetParent(parent, false);
                l.transform.position = p;
                MakeCyl("Pole", l.transform, new Vector3(0f, 2.8f, 0f), new Vector3(0.16f, 2.8f, 0.16f), poleMat);
                float armDir = p.z > roadZ ? -1f : 1f;
                MakeBox("Arm", l.transform, new Vector3(0f, 5.55f, armDir * 0.65f), new Vector3(0.12f, 0.10f, 1.35f), poleMat, false);
                MakeSphere("Globe", l.transform, new Vector3(0f, 5.42f, armDir * 1.25f), new Vector3(0.32f, 0.22f, 0.32f), bulbMat);

                // Add a few warm real lights (kept low count for crisp DX12 performance)
                if (i == 1 || i == 2 || i == 5)
                {
                    var lightGo = new GameObject("WarmPool");
                    lightGo.transform.SetParent(l.transform, false);
                    lightGo.transform.localPosition = new Vector3(0f, 5.2f, armDir * 1.25f);
                    var lt = lightGo.AddComponent<Light>();
                    lt.type = LightType.Point;
                    lt.color = new Color(1.0f, 0.82f, 0.50f);
                    lt.range = 12f;
                    lt.intensity = 2.4f;
                }
            }

            // Overhead utility wires spanning across the crossroads
            ConnectWire(parent, new Vector3(c.x - 16f, c.y + 5.7f, roadZ + 4.4f), new Vector3(c.x - 6.2f, c.y + 5.7f, roadZ + 4.4f), wireMat);
            ConnectWire(parent, new Vector3(c.x - 6.2f, c.y + 5.7f, roadZ + 4.4f), new Vector3(c.x + 6.2f, c.y + 5.7f, roadZ + 4.4f), wireMat);
            ConnectWire(parent, new Vector3(c.x + 6.2f, c.y + 5.7f, roadZ + 4.4f), new Vector3(c.x + 16.4f, c.y + 5.7f, roadZ + 4.4f), wireMat);
            ConnectWire(parent, new Vector3(c.x + 6.2f, c.y + 5.7f, roadZ + 4.4f), new Vector3(c.x + 16.4f, c.y + 5.7f, roadZ - 4.4f), wireMat);
        }

        private static void ConnectWire(Transform parent, Vector3 a, Vector3 b, Material mat)
        {
            var go = new GameObject("OverheadWire");
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = mat;
            lr.startWidth = 0.035f;
            lr.endWidth = 0.035f;
            lr.positionCount = 9;
            lr.useWorldSpace = true;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                Vector3 p = Vector3.Lerp(a, b, t);
                p.y -= Mathf.Sin(t * Mathf.PI) * 0.48f;
                lr.SetPosition(i, p);
            }
        }

        // ==================== 6. DISTANT SKYLINE RING ====================
        private static void BuildDistantSkyline(Transform parent, Vector3 c)
        {
            Material hazyA = GetMat("Skyline_A", new Color(0.76f, 0.72f, 0.68f), 0.05f);
            Material hazyB = GetMat("Skyline_B", new Color(0.69f, 0.71f, 0.75f), 0.05f);
            Material hazyC = GetMat("Skyline_C", new Color(0.80f, 0.74f, 0.66f), 0.05f);
            Material[] mats = { hazyA, hazyB, hazyC };

            const int count = 24;
            for (int i = 0; i < count; i++)
            {
                float ang = (i / (float)count) * Mathf.PI * 2f;
                float dist = 48f + (i % 3) * 8f;
                float w = 10f + (i % 4) * 3.5f;
                float h = 14f + (i % 5) * 5.2f;
                float d = 10f + (i % 3) * 2.5f;
                Vector3 pos = new Vector3(c.x + Mathf.Cos(ang) * dist, c.y + h * 0.5f, c.z + Mathf.Sin(ang) * dist);
                var block = MakeBox($"Skyline_{i}", parent, pos, new Vector3(w, h, d), mats[i % mats.Length], false);
                block.transform.rotation = Quaternion.Euler(0f, -ang * Mathf.Rad2Deg, 0f);
            }
        }

        // ==================== HELPERS ====================
        private static Texture2D BuildPaverTexture(Color tileBase, Color mortarCol)
        {
            const int S = 256;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "Tex_BazaarPavers", wrapMode = TextureWrapMode.Repeat };
            const int rows = 4;
            const int cols = 4;
            int cellH = S / rows;
            int cellW = S / cols;

            for (int y = 0; y < S; y++)
            {
                int r = y / cellH;
                int yIn = y % cellH;
                int xShift = (r % 2 == 0) ? 0 : (cellW / 2);
                for (int x = 0; x < S; x++)
                {
                    int xs = (x + xShift) % S;
                    int c = xs / cellW;
                    int xIn = xs % cellW;

                    bool isMortar = yIn < 3 || xIn < 3;
                    if (isMortar)
                    {
                        tex.SetPixel(x, y, mortarCol);
                        continue;
                    }
                    float tileHash = Mathf.Abs(Mathf.Sin((r * 13.7f + c * 29.3f) * 4.1f)) % 1f;
                    float grain = (Mathf.PerlinNoise(x * 0.14f, y * 0.14f) - 0.5f) * 0.08f;
                    Color tc = Color.Lerp(tileBase * 0.90f, tileBase * 1.07f, tileHash);
                    tc = new Color(Mathf.Clamp01(tc.r + grain), Mathf.Clamp01(tc.g + grain), Mathf.Clamp01(tc.b + grain), 1f);
                    tex.SetPixel(x, y, tc);
                }
            }
            tex.Apply(true);
            return tex;
        }

        private static Texture2D BuildAsphaltTexture()
        {
            const int S = 256;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "Tex_RoadAsphalt", wrapMode = TextureWrapMode.Repeat };
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float n1 = Mathf.PerlinNoise(x * 0.18f, y * 0.18f);
                float n2 = Mathf.PerlinNoise(x * 0.55f + 11f, y * 0.55f + 7f);
                float v = Mathf.Lerp(0.17f, 0.25f, n1 * 0.65f + n2 * 0.35f);
                tex.SetPixel(x, y, new Color(v, v + 0.006f, v + 0.015f, 1f));
            }
            tex.Apply(true);
            return tex;
        }

        private static Material GetTexturedMat(string key, Texture2D tex, Vector2 tiling, float smoothness)
        {
            var m = GetMat(key, Color.white, smoothness);
            if (m.HasProperty("_BaseMap"))
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", tiling);
            }
            if (m.HasProperty("_MainTex"))
            {
                m.SetTexture("_MainTex", tex);
                m.SetTextureScale("_MainTex", tiling);
            }
            return m;
        }

        private static Material GetMat(string key, Color color, float smoothness, bool emissive = false, Color emissionColor = default)
        {
            if (_matCache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (sh == null) sh = Shader.Find("Standard");
            if (sh == null) sh = Shader.Find("Sprites/Default");

            var m = new Material(sh) { name = $"Mat_LC_{key}" };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (emissive && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emissionColor);
            }
            _matCache[key] = m;
            return m;
        }

        private static GameObject MakeBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            if (r != null) r.sharedMaterial = mat;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            return go;
        }

        private static GameObject MakeCyl(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            if (r != null) r.sharedMaterial = mat;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            return go;
        }

        private static GameObject MakeSphere(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            if (r != null) r.sharedMaterial = mat;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            return go;
        }

        private static void MarkStaticRecursive(GameObject root)
        {
            var trs = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < trs.Length; i++)
            {
                var go = trs[i].gameObject;
                if (go.GetComponent<Light>() != null || go.GetComponent<LineRenderer>() != null) continue;
                StaticEditorFlags flags = StaticEditorFlags.BatchingStatic;
                if (go.name == "OuterGroundPlane" || go.name.StartsWith("Road_") || go.name.StartsWith("Sidewalk_"))
                    flags |= StaticEditorFlags.NavigationStatic;
                GameObjectUtility.SetStaticEditorFlags(go, flags);
            }
        }
    }
}
