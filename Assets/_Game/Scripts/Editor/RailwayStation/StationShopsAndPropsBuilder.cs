#if UNITY_EDITOR
using UnityEngine;

namespace ChaiThela.EditorTools.RailwayStation
{
    /// <summary>
    /// v3 QA-Verified Shops & Props Builder:
    /// - All kiosks, offices, benches & Chai Bays shifted clear of staircases and canopy columns
    /// - Emits clean obstacle BoxColliders under obstacleColRoot so players & NPCs never walk through shops/benches/autos
    /// - Skips ceiling fans & tube lights inside FOB open-sky gaps |x| in [15, 31]
    /// </summary>
    public static class StationShopsAndPropsBuilder
    {
        private const float PY = StationArchitectureBuilder.PlatformY;

        public static void Build(StationMeshBatcher b, StationMaterialBank m, Transform obstacleColRoot)
        {
            // ─── PLATFORM 1 SHOPS & PRIME BAY (Z = -10..0m) ──────────────────
            BuildStationmasterOffice(b, m, obstacleColRoot, -44f, -8.2f);
            BuildWheelerBookstall(b, m, obstacleColRoot, -10.0f, -7.8f, facingPlusZ: true);
            BuildChaiThelaPrimeBay(b, m, 4.5f, -6.5f); // Cleared off X=0 canopy column!
            BuildIrctcKiosk(b, m, obstacleColRoot, 10.0f, -7.8f, facingPlusZ: true);
            BuildWaterPiao(b, m, obstacleColRoot, -56f, -8.0f);
            BuildWaterPiao(b, m, obstacleColRoot,  44f, -8.0f);

            // ─── PLATFORM 2/3 ISLAND SHOPS & PRIME BAY (Z = +9.8..+21.8m) ────
            BuildWheelerBookstall(b, m, obstacleColRoot, -10.0f, 15.8f, facingPlusZ: true);
            BuildChaiThelaPrimeBay(b, m, 4.5f, 15.8f); // Cleared off X=0 canopy column!
            BuildIrctcKiosk(b, m, obstacleColRoot, 10.0f, 15.8f, facingPlusZ: false);
            BuildWaterPiao(b, m, obstacleColRoot, -46f, 15.8f);
            BuildWaterPiao(b, m, obstacleColRoot,  46f, 15.8f);

            // ─── STATION NAMEBOARDS AT BOTH ENDS OF 180m PLATFORMS ───────────
            foreach (float xEnd in new[] { -84f, 84f })
            {
                BuildStationNameboard(b, m, obstacleColRoot, xEnd, -5.0f);
                BuildStationNameboard(b, m, obstacleColRoot, xEnd, 15.8f);
                BuildStationNameboard(b, m, obstacleColRoot, xEnd, 36.2f);
            }

            // ─── BENCHES (Shifted off ±22 stair landings to ±34!) ────────────
            float[] benchXs = { -68f, -52f, -34f, -4f, 34f, 52f, 68f };
            for (int i = 0; i < benchXs.Length; i++)
            {
                float bx = benchXs[i];
                BuildPlatformBench(b, m, obstacleColRoot, bx, -7.8f, 0f);
                BuildPlatformBench(b, m, obstacleColRoot, bx, 14.4f, 180f);
                BuildPlatformBench(b, m, obstacleColRoot, bx, 17.2f, 0f);
                if (i % 2 == 0) BuildPlatformBench(b, m, obstacleColRoot, bx, 38.2f, 180f);
            }

            // Twin-bin Dustbins & Planters (strictly outside FOB stair zones)
            float[] propXs = { -74f, -58f, -38f, -6f, 38f, 58f, 74f };
            for (int i = 0; i < propXs.Length; i++)
            {
                float px = propXs[i];
                BuildTwinDustbin(b, m, px, -5.8f);
                BuildTwinDustbin(b, m, px, 15.8f);
                BuildPlanter(b, m, obstacleColRoot, px + 3.2f, -8.5f);
                BuildPlanter(b, m, obstacleColRoot, px + 3.2f, 15.8f);
            }

            // Luggage Trolleys
            BuildLuggageTrolley(b, m, -76f, -3.5f, 18f);
            BuildLuggageTrolley(b, m,  72f, -3.8f, -12f);
            BuildLuggageTrolley(b, m, -75f, 14.2f, 8f);
            BuildLuggageTrolley(b, m,  75f, 17.4f, -22f);

            // Platform Edge Safety Bollards every 18m
            for (float x = -78f; x <= 78f; x += 18f)
            {
                BuildBollard(b, m, x, -1.35f);
                BuildBollard(b, m, x, 11.15f);
                BuildBollard(b, m, x, 20.45f);
            }

            // ─── HANGING CANOPY MICRO-PROPS (SKIP FOB OPEN GAPS |x| in [15,31]) ─
            for (float x = -75f; x <= 75f; x += 10f)
            {
                if (Mathf.Abs(x) >= 14.5f && Mathf.Abs(x) <= 31.5f) continue;
                BuildCeilingFan(b, m, x, PY + 4.35f, -5.0f);
                BuildCeilingFan(b, m, x, PY + 4.35f, 15.8f);
                if (Mathf.Abs(x) <= 65f) BuildCeilingFan(b, m, x, PY + 4.35f, 36.2f);

                float lx = x + 4.5f;
                if (Mathf.Abs(lx) < 14.5f || Mathf.Abs(lx) > 31.5f)
                {
                    BuildTubeLight(b, m, lx, PY + 4.45f, -3.2f);
                    BuildTubeLight(b, m, lx, PY + 4.45f, 13.4f);
                    BuildTubeLight(b, m, lx, PY + 4.45f, 18.2f);
                }
            }

            // Hanging LED Coach Position Boards
            for (float x = -65f; x <= 65f; x += 20f)
            {
                if (Mathf.Abs(x) >= 14.5f && Mathf.Abs(x) <= 31.5f) continue;
                BuildLedCoachBoard(b, m, x, PY + 3.85f, -1.2f);
                BuildLedCoachBoard(b, m, x, PY + 3.85f, 11.0f);
                BuildLedCoachBoard(b, m, x, PY + 3.85f, 20.6f);
            }

            // Double-Sided Heritage Hanging Clocks
            foreach (float cx in new[] { -48f, 0f, 48f })
            {
                BuildHangingClock(b, m, cx, PY + 3.95f, -5.0f);
                BuildHangingClock(b, m, cx, PY + 3.95f, 15.8f);
            }
            BuildHangingClock(b, m, 0f, PY + 3.95f, 36.2f);

            // Heritage Lamp Posts on uncovered 180m platform ends
            foreach (float lx in new[] { -86f, -81f, 81f, 86f })
            {
                BuildHeritageLampPost(b, m, lx, -5.0f);
                BuildHeritageLampPost(b, m, lx, 15.8f);
                BuildHeritageLampPost(b, m, lx, 36.2f);
            }

            // ─── 4 EMPTY PARKED AUTO-RICKSHAWS IN FORECOURT ──────────────────
            BuildParkedAutoRickshaw(b, m, obstacleColRoot, new Vector3(16f, 0f, -29.5f), 108f);
            BuildParkedAutoRickshaw(b, m, obstacleColRoot, new Vector3(21f, 0f, -29.5f), 104f);
            BuildParkedAutoRickshaw(b, m, obstacleColRoot, new Vector3(26f, 0f, -29.5f), 112f);
            BuildParkedAutoRickshaw(b, m, obstacleColRoot, new Vector3(31f, 0f, -29.5f), 98f);
        }

        private static void AddObstacleCollider(Transform root, string name, Vector3 center, Vector3 size, float yawDeg = 0f)
        {
            if (root == null) return;
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = center;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
        }

        private static void BuildWheelerBookstall(StationMeshBatcher b, StationMaterialBank m, Transform colRoot, float x, float z, bool facingPlusZ)
        {
            float s = facingPlusZ ? 1f : -1f;
            b.AddBox(m.WheelerBlue, new Vector3(x, PY + 1.35f, z), new Vector3(4.6f, 2.70f, 2.4f), Quaternion.identity, 0.5f);
            b.AddBox(m.SandstoneTrim, new Vector3(x, PY + 2.82f, z), new Vector3(5.0f, 0.24f, 2.8f));
            b.AddBox(m.WarmLampGlow, new Vector3(x, PY + 1.85f, z + s * 1.18f), new Vector3(3.6f, 1.05f, 0.12f), Quaternion.identity, 1f, false);
            b.AddBox(m.DarkWood,     new Vector3(x, PY + 0.92f, z + s * 1.32f), new Vector3(4.2f, 0.14f, 0.52f));
            Material[] bookMats = { m.Wap7Red, m.AutoYellow, m.IcfCream, m.IrctcTerracotta, m.AutoGreen };
            for (int i = 0; i < 10; i++)
                b.AddBox(bookMats[i % bookMats.Length], new Vector3(x - 1.8f + i * 0.40f, PY + 1.12f, z + s * 1.32f), new Vector3(0.28f, 0.30f, 0.16f));
            AddObstacleCollider(colRoot, $"Obs_Wheeler_{x:F0}", new Vector3(x, PY + 1.4f, z), new Vector3(4.8f, 2.8f, 2.8f));
        }

        private static void BuildIrctcKiosk(StationMeshBatcher b, StationMaterialBank m, Transform colRoot, float x, float z, bool facingPlusZ)
        {
            float s = facingPlusZ ? 1f : -1f;
            b.AddBox(m.IrctcTerracotta, new Vector3(x, PY + 1.40f, z), new Vector3(5.2f, 2.80f, 2.6f), Quaternion.identity, 0.45f);
            b.AddBox(m.IcfCream,        new Vector3(x, PY + 2.55f, z), new Vector3(5.4f, 0.55f, 2.8f));
            b.AddBox(m.WarmLampGlow,    new Vector3(x, PY + 1.65f, z + s * 1.28f), new Vector3(4.0f, 1.05f, 0.12f), Quaternion.identity, 1f, false);
            b.AddBox(m.LhbSilver,       new Vector3(x, PY + 0.96f, z + s * 1.42f), new Vector3(4.4f, 0.12f, 0.56f));
            AddObstacleCollider(colRoot, $"Obs_IRCTC_{x:F0}", new Vector3(x, PY + 1.4f, z), new Vector3(5.4f, 2.8f, 3.0f));
        }

        private static void BuildChaiThelaPrimeBay(StationMeshBatcher b, StationMaterialBank m, float x, float z)
        {
            float w = 5.0f, d = 3.6f;
            b.AddBox(m.PrimeBayGold, new Vector3(x, PY + 0.015f, z - d * 0.5f), new Vector3(w, 0.03f, 0.12f), Quaternion.identity, 1f, false);
            b.AddBox(m.PrimeBayGold, new Vector3(x, PY + 0.015f, z + d * 0.5f), new Vector3(w, 0.03f, 0.12f), Quaternion.identity, 1f, false);
            b.AddBox(m.PrimeBayGold, new Vector3(x - w * 0.5f, PY + 0.015f, z), new Vector3(0.12f, 0.03f, d), Quaternion.identity, 1f, false);
            b.AddBox(m.PrimeBayGold, new Vector3(x + w * 0.5f, PY + 0.015f, z), new Vector3(0.12f, 0.03f, d), Quaternion.identity, 1f, false);
            b.AddBox(m.CastIronGreen, new Vector3(x - w * 0.46f, PY + 0.55f, z - d * 0.44f), new Vector3(0.28f, 1.10f, 0.28f));
            b.AddBox(m.BrassGold,     new Vector3(x - w * 0.46f, PY + 1.12f, z - d * 0.44f), new Vector3(0.32f, 0.08f, 0.32f));
        }

        private static void BuildStationmasterOffice(StationMeshBatcher b, StationMaterialBank m, Transform colRoot, float x, float z)
        {
            b.AddBox(m.CreamPlaster,    new Vector3(x, PY + 1.75f, z), new Vector3(6.8f, 3.50f, 3.0f), Quaternion.identity, 0.4f);
            b.AddBox(m.HeritageBrick,   new Vector3(x, PY + 3.65f, z), new Vector3(7.2f, 0.45f, 3.4f));
            b.AddBox(m.TrainWindowGlow, new Vector3(x - 1.4f, PY + 1.95f, z + 1.52f), new Vector3(2.2f, 1.35f, 0.10f), Quaternion.identity, 1f, false);
            b.AddBox(m.DarkWood,        new Vector3(x + 1.8f, PY + 1.15f, z + 1.52f), new Vector3(1.15f, 2.30f, 0.12f));
            b.AddBox(m.BrassGold,       new Vector3(x, PY + 3.15f, z + 1.54f), new Vector3(2.8f, 0.32f, 0.08f));
            AddObstacleCollider(colRoot, "Obs_StationmasterOffice", new Vector3(x, PY + 1.8f, z), new Vector3(7.0f, 3.6f, 3.2f));
        }

        private static void BuildWaterPiao(StationMeshBatcher b, StationMaterialBank m, Transform colRoot, float x, float z)
        {
            b.AddBox(m.ConcreteDeck, new Vector3(x, PY + 0.55f, z), new Vector3(3.2f, 1.10f, 1.15f));
            b.AddBox(m.LhbSilver,    new Vector3(x, PY + 1.12f, z), new Vector3(3.0f, 0.08f, 0.95f));
            b.AddBox(m.WheelerBlue,  new Vector3(x, PY + 1.75f, z - 0.45f), new Vector3(3.2f, 1.35f, 0.22f));
            for (int t = 0; t < 4; t++)
                b.AddCylinder(m.BrassGold, new Vector3(x - 1.05f + t * 0.70f, PY + 1.52f, z - 0.34f),
                    new Vector3(x - 1.05f + t * 0.70f, PY + 1.46f, z - 0.12f), 0.03f, 0.025f, 6);
            b.AddBox(m.CorrugatedRoof, new Vector3(x, PY + 2.65f, z), new Vector3(3.6f, 0.12f, 1.65f), Quaternion.Euler(10f, 0f, 0f));
            AddObstacleCollider(colRoot, $"Obs_WaterPiao_{x:F0}", new Vector3(x, PY + 1.3f, z), new Vector3(3.3f, 2.6f, 1.3f));
        }

        private static void BuildStationNameboard(StationMeshBatcher b, StationMaterialBank m, Transform colRoot, float x, float z)
        {
            b.AddBox(m.ConcreteDeck, new Vector3(x - 1.8f, PY + 1.35f, z), new Vector3(0.28f, 2.70f, 0.28f));
            b.AddBox(m.ConcreteDeck, new Vector3(x + 1.8f, PY + 1.35f, z), new Vector3(0.28f, 2.70f, 0.28f));
            b.AddBox(m.ConcreteDeck, new Vector3(x, PY + 2.05f, z), new Vector3(4.3f, 1.35f, 0.20f));
            b.AddSignPanel(m.StationNameboard, new Vector3(x, PY + 2.05f, z), new Vector3(4.2f, 1.25f, 0.24f), Quaternion.identity);
            AddObstacleCollider(colRoot, $"Obs_Nameboard_{x:F0}_{z:F0}", new Vector3(x, PY + 1.4f, z), new Vector3(4.3f, 2.8f, 0.45f));
        }

        private static void BuildPlatformBench(StationMeshBatcher b, StationMaterialBank m, Transform colRoot, float x, float z, float yawDeg)
        {
            Quaternion rot = Quaternion.Euler(0f, yawDeg, 0f);
            Vector3 c = new Vector3(x, PY, z);
            foreach (float lx in new[] { -0.95f, 0.95f })
                b.AddBox(m.CastIronGreen, c + rot * new Vector3(lx, 0.24f, 0f), new Vector3(0.08f, 0.48f, 0.56f), rot);
            b.AddBox(m.DarkWood, c + rot * new Vector3(0f, 0.48f,  0.04f), new Vector3(2.20f, 0.07f, 0.48f), rot);
            b.AddBox(m.DarkWood, c + rot * new Vector3(0f, 0.84f, -0.22f), new Vector3(2.20f, 0.36f, 0.07f), rot);
            AddObstacleCollider(colRoot, $"Obs_Bench_{x:F0}_{z:F0}", new Vector3(x, PY + 0.50f, z), new Vector3(2.25f, 1.0f, 0.62f), yawDeg);
        }

        private static void BuildTwinDustbin(StationMeshBatcher b, StationMaterialBank m, float x, float z)
        {
            b.AddCylinder(m.WheelerBlue, new Vector3(x - 0.26f, PY, z), new Vector3(x - 0.26f, PY + 0.78f, z), 0.19f, 0.22f, 10);
            b.AddCylinder(m.AutoGreen,   new Vector3(x + 0.26f, PY, z), new Vector3(x + 0.26f, PY + 0.78f, z), 0.19f, 0.22f, 10);
        }

        private static void BuildPlanter(StationMeshBatcher b, StationMaterialBank m, Transform colRoot, float x, float z)
        {
            b.AddCylinder(m.TerracottaPot, new Vector3(x, PY, z), new Vector3(x, PY + 0.62f, z), 0.34f, 0.46f, 10);
            b.AddCylinder(m.FoliageGreen,  new Vector3(x, PY + 0.55f, z), new Vector3(x, PY + 1.55f, z), 0.48f, 0.12f, 8);
            AddObstacleCollider(colRoot, $"Obs_Planter_{x:F0}", new Vector3(x, PY + 0.65f, z), new Vector3(0.95f, 1.30f, 0.95f));
        }

        private static void BuildLuggageTrolley(StationMeshBatcher b, StationMaterialBank m, float x, float z, float yaw)
        {
            Quaternion r = Quaternion.Euler(0, yaw, 0);
            Vector3 c = new Vector3(x, PY, z);
            b.AddBox(m.Wap7Red, c + r * new Vector3(0f, 0.36f, 0f), new Vector3(1.65f, 0.10f, 0.92f), r);
            b.AddBox(m.Wap7Red, c + r * new Vector3(-0.78f, 0.85f, 0f), new Vector3(0.08f, 0.95f, 0.92f), r);
        }

        private static void BuildBollard(StationMeshBatcher b, StationMaterialBank m, float x, float z)
        {
            b.AddCylinder(m.TrainUnderframe, new Vector3(x, PY, z), new Vector3(x, PY + 0.78f, z), 0.075f, 0.075f, 8);
            b.AddCylinder(m.TactileYellow,   new Vector3(x, PY + 0.52f, z), new Vector3(x, PY + 0.70f, z), 0.080f, 0.080f, 8);
        }

        private static void BuildCeilingFan(StationMeshBatcher b, StationMaterialBank m, float x, float y, float z)
        {
            b.AddCylinder(m.StructuralSteel, new Vector3(x, y + 0.35f, z), new Vector3(x, y - 0.28f, z), 0.025f, 0.025f, 6);
            b.AddCylinder(m.CastIronGreen,   new Vector3(x, y - 0.25f, z), new Vector3(x, y - 0.34f, z), 0.15f, 0.15f, 8);
            for (int k = 0; k < 3; k++)
            {
                Quaternion rot = Quaternion.Euler(0f, k * 120f + 15f, 0f);
                b.AddBox(m.IcfCream, new Vector3(x, y - 0.30f, z) + rot * new Vector3(0.38f, 0f, 0f), new Vector3(0.62f, 0.02f, 0.13f), rot);
            }
        }

        private static void BuildTubeLight(StationMeshBatcher b, StationMaterialBank m, float x, float y, float z)
        {
            b.AddBox(m.StructuralSteel, new Vector3(x, y + 0.06f, z), new Vector3(1.45f, 0.06f, 0.14f));
            b.AddBox(m.WarmLampGlow,    new Vector3(x, y, z), new Vector3(1.38f, 0.05f, 0.08f), Quaternion.identity, 1f, false);
        }

        private static void BuildLedCoachBoard(StationMeshBatcher b, StationMaterialBank m, float x, float y, float z)
        {
            b.AddCylinder(m.StructuralSteel, new Vector3(x, y + 0.70f, z), new Vector3(x, y + 0.22f, z), 0.025f, 0.025f, 6);
            b.AddBox(m.TrainUnderframe, new Vector3(x, y, z), new Vector3(1.48f, 0.44f, 0.16f));
            b.AddSignPanel(m.CoachLED, new Vector3(x, y, z), new Vector3(1.40f, 0.36f, 0.19f), Quaternion.identity, false);
        }

        private static void BuildHangingClock(StationMeshBatcher b, StationMaterialBank m, float x, float y, float z)
        {
            b.AddCylinder(m.CastIronGreen, new Vector3(x, y + 0.85f, z), new Vector3(x, y + 0.32f, z), 0.03f, 0.03f, 6);
            b.AddBox(m.CastIronGreen, new Vector3(x, y, z), new Vector3(0.76f, 0.76f, 0.22f));
            b.AddSignPanel(m.ClockFace, new Vector3(x, y, z), new Vector3(0.68f, 0.68f, 0.25f), Quaternion.identity, false);
        }

        private static void BuildHeritageLampPost(StationMeshBatcher b, StationMaterialBank m, float x, float z)
        {
            b.AddCylinder(m.CastIronGreen, new Vector3(x, PY, z), new Vector3(x, PY + 4.2f, z), 0.12f, 0.07f, 8);
            b.AddBox(m.WarmLampGlow, new Vector3(x, PY + 4.35f, z), new Vector3(0.36f, 0.48f, 0.36f), Quaternion.identity, 1f, false);
        }

        private static void BuildParkedAutoRickshaw(StationMeshBatcher b, StationMaterialBank m, Transform colRoot, Vector3 pos, float yaw)
        {
            Quaternion r = Quaternion.Euler(0f, yaw, 0f);
            b.AddBox(m.AutoGreen,  pos + r * new Vector3(0f, 0.68f, 0f),     new Vector3(1.32f, 0.78f, 2.55f), r);
            b.AddBox(m.AutoYellow, pos + r * new Vector3(0f, 1.38f, -0.10f), new Vector3(1.30f, 0.68f, 2.10f), r);
            b.AddBox(m.TrainUnderframe, pos + r * new Vector3(0f, 1.78f, -0.10f), new Vector3(1.34f, 0.14f, 2.18f), r);
            AddObstacleCollider(colRoot, $"Obs_Auto_{pos.x:F0}", pos + Vector3.up * 0.95f, new Vector3(1.45f, 1.90f, 2.70f), yaw);
        }
    }
}
#endif
