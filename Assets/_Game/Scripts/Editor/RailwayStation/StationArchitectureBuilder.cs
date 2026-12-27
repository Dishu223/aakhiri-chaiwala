#if UNITY_EDITOR
using UnityEngine;
using ChaiThela.RailwayStation.Runtime;

namespace ChaiThela.EditorTools.RailwayStation
{
    /// <summary>
    /// v3 QA-Verified & 10x Expanded Station Architecture Builder:
    /// - 900m x 650m world footprint (X in [-450,+450], Z in [-220,+430])
    /// - 180m platforms (X in [-90,+90]) with 6 smooth 7.1-deg end ramps
    /// - ZERO canopy/FOB/stair overlaps: canopies split into 3 segments leaving [-31,-15] and [+15,+31] open
    /// - Flush FOB deck (top = 6.20m), open stair portals on inner truss, relocated piers, smooth stair ramp colliders & guardrails
    /// - Open Concourse archway (5.8m clearance) + 9-deg entrance ramp + Master 960m x 700m ground collider
    /// - Infield farmland, Chai Town grid, 2 elevated water tanks, E-W highway, N-S bypass with level crossing, 360-deg dusk hills
    /// - Populates runtime StationWalkwayGraph for seamless player & NPC navigation across all platforms!
    /// </summary>
    public static class StationArchitectureBuilder
    {
        public const float PlatformY = 0.95f;
        public const float FobDeckY  = 6.20f;
        public const float PlatformHalfLen = 90f; // 180m platforms!

        public static void Build(StationMeshBatcher b, StationMaterialBank m, Transform colliderRoot, StationWalkwayGraph walkGraph)
        {
            // ─── 1. 10x MASTER GROUND & FORECOURT ─────────────────────────────
            b.AddDisplacedGroundApron(m.AsphaltRoad, -450f, 450f, -220f, 430f, 0f, segsX: 72, segsZ: 52, amp: 0.045f, uvScale: 0.04f);
            AddBoxCollider(colliderRoot, "Col_MasterGround", new Vector3(0f, -0.50f, 105f), new Vector3(960f, 1.0f, 700f));

            // Forecourt red-sandstone arrival plaza
            b.AddBox(m.SandstoneTrim, new Vector3(0f, 0.03f, -25.5f), new Vector3(110f, 0.06f, 18f), Quaternion.identity, 0.25f, false);

            // ─── 2. THREE 180m PLATFORMS + END RAMPS + COLLIDERS ─────────────
            BuildPlatformSlab(b, m, colliderRoot, "PF1",  -5.0f, 10.0f, PlatformHalfLen, true,  true);
            BuildPlatformSlab(b, m, colliderRoot, "PF23", 15.8f, 12.0f, PlatformHalfLen, true,  true);
            BuildPlatformSlab(b, m, colliderRoot, "PF4",  36.2f,  9.2f, PlatformHalfLen, true,  false);

            // ─── 3. SEGMENTED PLATFORM CANOPIES (ZERO FOB / STAIR OVERLAP!) ──
            // Leave [-31, -15] and [+15, +31] completely open for both FOBs + staircases
            BuildSegmentedCanopy(b, m, -5.0f,  9.2f, new[] { (-80f, -31f), (-15f, 15f), (31f, 80f) });
            BuildSegmentedCanopy(b, m, 15.8f, 11.0f, new[] { (-80f, -31f), (-15f, 15f), (31f, 80f) });
            BuildSegmentedCanopy(b, m, 36.2f,  7.6f, new[] { (-70f, -31f), (-15f, 15f), (31f, 70f) });

            // ─── 4. HERITAGE INDO-SARACENIC MAIN BUILDING + OPEN CONCOURSE ───
            BuildMainHeritageBuilding(b, m, colliderRoot);

            // ─── 5. TWO QA-VERIFIED FOOT OVER BRIDGES (X = -28m & +28m) ──────
            BuildFootOverBridge(b, m, colliderRoot, -28f, stairDirX: +1f, tag: "West");
            BuildFootOverBridge(b, m, colliderRoot,  28f, stairDirX: -1f, tag: "East");

            // ─── 6. 10x EXPANDED SURROUNDING WORLD ───────────────────────────
            Build10xSurroundingWorld(b, m);

            // ─── 7. RUNTIME WALKWAY GRAPH FOR PLAYERS & NPCs ─────────────────
            if (walkGraph != null)
                BuildWalkwayGraph(walkGraph);
        }

        private static void BuildPlatformSlab(
            StationMeshBatcher b, StationMaterialBank m, Transform colRoot,
            string tag, float centerZ, float widthZ, float halfLenX, bool southTactile, bool northTactile)
        {
            float fullLen = halfLenX * 2f;
            b.AddBox(m.ConcreteDeck, new Vector3(0f, PlatformY * 0.5f, centerZ), new Vector3(fullLen, PlatformY, widthZ), Quaternion.identity, 0.25f);
            b.AddBox(m.TerrazzoTile, new Vector3(0f, PlatformY + 0.01f, centerZ), new Vector3(fullLen - 0.6f, 0.02f, widthZ - 0.6f), Quaternion.identity, 0.35f, false);

            // Safety yellow tactile strips along track edges
            if (northTactile)
                b.AddBox(m.TactileYellow, new Vector3(0f, PlatformY + 0.022f, centerZ + widthZ * 0.5f - 0.65f), new Vector3(fullLen - 0.8f, 0.015f, 0.42f), Quaternion.identity, 0.8f, false);
            if (southTactile && tag != "PF1")
                b.AddBox(m.TactileYellow, new Vector3(0f, PlatformY + 0.022f, centerZ - widthZ * 0.5f + 0.65f), new Vector3(fullLen - 0.8f, 0.015f, 0.42f), Quaternion.identity, 0.8f, false);

            // Exact flush top collider (top = PlatformY)
            AddBoxCollider(colRoot, $"Col_{tag}_Deck", new Vector3(0f, PlatformY * 0.5f, centerZ), new Vector3(fullLen, PlatformY, widthZ));

            // Smooth 7.1-deg platform end ramps at -halfLenX and +halfLenX so player/NPC can walk off ends cleanly!
            float rampLen = 7.6f;
            float rampDiag = Mathf.Sqrt(rampLen * rampLen + PlatformY * PlatformY);
            float rampPitch = Mathf.Atan2(PlatformY, rampLen) * Mathf.Rad2Deg;
            foreach (float side in new[] { -1f, 1f })
            {
                float rx = side * (halfLenX + rampLen * 0.5f);
                Quaternion rot = Quaternion.Euler(0f, 0f, side > 0f ? -rampPitch : rampPitch);
                b.AddBox(m.ConcreteDeck, new Vector3(rx, PlatformY * 0.5f - 0.12f, centerZ), new Vector3(rampDiag, 0.24f, widthZ * 0.85f), rot, 0.3f);
                AddOrientedBoxCollider(colRoot, $"Col_{tag}_EndRamp_{(side < 0f ? "W" : "E")}",
                    new Vector3(rx, PlatformY * 0.5f - 0.12f, centerZ), new Vector3(rampDiag + 0.25f, 0.24f, widthZ * 0.85f), rot);
            }
        }

        private static void BuildSegmentedCanopy(StationMeshBatcher b, StationMaterialBank m, float centerZ, float widthZ, (float x0, float x1)[] segments)
        {
            float roofY = PlatformY + 4.75f;
            float halfW = widthZ * 0.5f;

            foreach (var seg in segments)
            {
                float segLen = seg.x1 - seg.x0;
                float segMid = (seg.x0 + seg.x1) * 0.5f;
                int segsX = Mathf.Max(8, Mathf.RoundToInt(segLen * 0.45f));

                // Double-pitched corrugated shelter roof + central skylight ribbon
                b.AddCorrugatedCanopySheet(m.CorrugatedRoof, new Vector3(segMid, roofY + 0.22f, centerZ - halfW * 0.52f), segLen, halfW * 0.96f,  8.5f, segsX, 6, 0.45f);
                b.AddCorrugatedCanopySheet(m.CorrugatedRoof, new Vector3(segMid, roofY + 0.22f, centerZ + halfW * 0.52f), segLen, halfW * 0.96f, -8.5f, segsX, 6, 0.45f);
                b.AddBox(m.SkylightGlass, new Vector3(segMid, roofY + 0.58f, centerZ), new Vector3(segLen - 0.4f, 0.08f, 1.35f), Quaternion.identity, 0.4f, false);

                // Longitudinal purlin beams
                b.AddBox(m.CastIronGreen, new Vector3(segMid, roofY - 0.15f, centerZ), new Vector3(segLen, 0.22f, 0.24f));

                // Heritage cast-iron fluted columns every 10m (strictly skipping FOB/stair keep-out |x| in [15.5, 29.5])
                for (float x = Mathf.Ceil(seg.x0 / 10f) * 10f; x <= seg.x1 - 1.0f; x += 10f)
                {
                    if (Mathf.Abs(x) >= 15.5f && Mathf.Abs(x) <= 29.5f) continue;
                    b.AddFlutedColumn(m.CastIronGreen, new Vector3(x, PlatformY, centerZ), 4.65f, 0.22f, 0.16f, 10);
                    b.AddStrut(m.CastIronGreen, new Vector3(x, PlatformY + 3.4f, centerZ), new Vector3(x, roofY + 0.15f, centerZ - halfW * 0.72f), 0.11f);
                    b.AddStrut(m.CastIronGreen, new Vector3(x, PlatformY + 3.4f, centerZ), new Vector3(x, roofY + 0.15f, centerZ + halfW * 0.72f), 0.11f);
                }
            }
        }

        private static void BuildMainHeritageBuilding(StationMeshBatcher b, StationMaterialBank m, Transform colRoot)
        {
            float bZ = -14.2f;
            float bDepth = 8.4f;
            float bH = 9.2f;

            // Split Main Building into West Wing, East Wing, and Central Concourse Archway (X in [-5.8, +5.8] OPEN!)
            b.AddBeveledBox(m.HeritageBrick, new Vector3(-34.9f, bH * 0.5f, bZ), new Vector3(58.2f, bH, bDepth), 0.12f, 2, default, 0.25f);
            b.AddBeveledBox(m.HeritageBrick, new Vector3( 34.9f, bH * 0.5f, bZ), new Vector3(58.2f, bH, bDepth), 0.12f, 2, default, 0.25f);

            // Upper Lintel over the 11.6m wide open Concourse Portal (clear floor-to-lintel headroom = 5.8m!)
            float lintelBot = PlatformY + 5.80f;
            float lintelH = bH - lintelBot;
            b.AddBeveledBox(m.HeritageBrick, new Vector3(0f, lintelBot + lintelH * 0.5f, bZ), new Vector3(11.6f, lintelH, bDepth), 0.10f, 2, default, 0.25f);
            b.AddArchRibbon(m.SandstoneTrim, new Vector3(0f, lintelBot - 0.1f, bZ), 5.6f, bDepth + 0.3f, 0.35f, 14);

            // Sandstone molded cornice along full 128m facade
            b.AddMoldedCornice(m.SandstoneTrim, new Vector3(0f, bH + 0.35f, bZ - bDepth * 0.5f - 0.15f), 128.8f, 0.85f, 0.65f, Quaternion.identity);
            b.AddMoldedCornice(m.SandstoneTrim, new Vector3(0f, bH + 0.35f, bZ + bDepth * 0.5f + 0.15f), 128.8f, 0.85f, 0.65f, Quaternion.identity);

            // Walkable Concourse Floor slab + smooth 9-deg entrance ramp from forecourt (Y=0 -> Y=0.95m)
            b.AddBox(m.TerrazzoTile, new Vector3(0f, PlatformY * 0.5f, bZ), new Vector3(12.2f, PlatformY, bDepth + 1.2f), Quaternion.identity, 0.35f);
            AddBoxCollider(colRoot, "Col_MainBuilding_West",   new Vector3(-34.9f, bH * 0.5f, bZ), new Vector3(58.2f, bH, bDepth));
            AddBoxCollider(colRoot, "Col_MainBuilding_East",   new Vector3( 34.9f, bH * 0.5f, bZ), new Vector3(58.2f, bH, bDepth));
            AddBoxCollider(colRoot, "Col_MainBuilding_Lintel", new Vector3(0f, lintelBot + lintelH * 0.5f, bZ), new Vector3(11.6f, lintelH, bDepth));
            AddBoxCollider(colRoot, "Col_ConcourseFloor",      new Vector3(0f, PlatformY * 0.5f, bZ), new Vector3(12.2f, PlatformY, bDepth + 1.2f));

            // Smooth 9-deg forecourt ramp into the concourse archway
            float rampLen = 6.0f;
            float rampPitch = Mathf.Atan2(PlatformY, rampLen) * Mathf.Rad2Deg;
            float rampDiag = Mathf.Sqrt(rampLen * rampLen + PlatformY * PlatformY);
            Vector3 rampCenter = new Vector3(0f, PlatformY * 0.5f - 0.12f, bZ - bDepth * 0.5f - rampLen * 0.5f);
            Quaternion rampRot = Quaternion.Euler(-rampPitch, 0f, 0f);
            b.AddBox(m.SandstoneTrim, rampCenter, new Vector3(11.2f, 0.24f, rampDiag), rampRot, 0.3f);
            AddOrientedBoxCollider(colRoot, "Col_ConcourseRamp", rampCenter, new Vector3(11.2f, 0.24f, rampDiag + 0.3f), rampRot);

            // Widened Grand Portico Columns (at X = ±5.8f, ±9.5f — never blocking archway!)
            foreach (float cx in new[] { -9.5f, -5.8f, 5.8f, 9.5f })
                b.AddFlutedColumn(m.SandstoneTrim, new Vector3(cx, 0f, bZ - bDepth * 0.5f - 2.2f), 7.2f, 0.42f, 0.34f, 12);
            b.AddBox(m.SandstoneTrim, new Vector3(0f, 7.55f, bZ - bDepth * 0.5f - 1.2f), new Vector3(21.5f, 0.70f, 3.2f));

            // Glowing Heritage Windows along West & East Wings
            for (float wx = -58f; wx <= 58f; wx += 7.5f)
            {
                if (Mathf.Abs(wx) < 8.5f) continue;
                b.AddBox(m.TrainWindowGlow, new Vector3(wx, 4.6f, bZ - bDepth * 0.5f - 0.08f), new Vector3(2.4f, 3.2f, 0.12f), Quaternion.identity, 1f, false);
                b.AddBox(m.TrainWindowGlow, new Vector3(wx, 4.6f, bZ + bDepth * 0.5f + 0.08f), new Vector3(2.4f, 3.2f, 0.12f), Quaternion.identity, 1f, false);
            }

            // Iconic Central Clock Tower & Golden Onion Dome
            b.AddBeveledBox(m.HeritageBrick, new Vector3(0f, bH + 4.8f, bZ), new Vector3(8.4f, 9.6f, 8.4f), 0.12f, 2, default, 0.25f);
            b.AddSignPanel(m.ClockFace, new Vector3(0f, bH + 5.6f, bZ - 4.28f), new Vector3(3.1f, 3.1f, 0.15f), Quaternion.identity, false);
            b.AddSignPanel(m.ClockFace, new Vector3(0f, bH + 5.6f, bZ + 4.28f), new Vector3(3.1f, 3.1f, 0.15f), Quaternion.identity, false);
            Vector2[] domeProfile = {
                new Vector2(3.6f, 0.0f), new Vector2(4.0f, 1.4f), new Vector2(3.3f, 3.2f),
                new Vector2(1.8f, 4.8f), new Vector2(0.45f, 6.2f), new Vector2(0.05f, 7.2f)
            };
            b.AddSubdividedLatheDome(m.BrassGold, new Vector3(0f, bH + 9.6f, bZ), domeProfile, 24);

            // 4 Side Chhatri Pavilions
            foreach (float cx in new[] { -36f, -18f, 18f, 36f })
            {
                b.AddBox(m.SandstoneTrim, new Vector3(cx, bH + 1.4f, bZ), new Vector3(3.4f, 2.8f, 3.4f));
                Vector2[] miniDome = { new Vector2(1.8f, 0f), new Vector2(2.0f, 0.8f), new Vector2(1.1f, 1.9f), new Vector2(0.06f, 2.8f) };
                b.AddLatheDome(m.HeritageBrick, new Vector3(cx, bH + 2.8f, bZ), miniDome, 14);
            }
        }

        private static void BuildFootOverBridge(StationMeshBatcher b, StationMaterialBank m, Transform colRoot, float xCenter, float stairDirX, string tag)
        {
            float zMin = -8.5f;
            float zMax = 39.0f;
            float spanZ = zMax - zMin;
            float midZ = (zMin + zMax) * 0.5f;
            float deckW = 4.20f;
            float halfW = deckW * 0.5f;
            float trussH = 3.00f; // >= 2.68m clear headroom!

            // 1. Flush Deck Slab (top = exactly 6.20f) + Exact Flush Collider
            b.AddBox(m.ConcreteDeck, new Vector3(xCenter, FobDeckY - 0.14f, midZ), new Vector3(deckW, 0.28f, spanZ), Quaternion.identity, 0.4f);
            AddBoxCollider(colRoot, $"Col_FOB_{tag}_Deck", new Vector3(xCenter, FobDeckY - 0.15f, midZ), new Vector3(deckW, 0.30f, spanZ));

            // 2. Relocated Support Piers (cleared off stair Zs {-5.0, 15.8, 36.2}!)
            float[] pierZs = { -8.2f, 11.6f, 20.0f, 32.6f, 38.6f };
            foreach (float pz in pierZs)
            {
                b.AddBox(m.StructuralSteel, new Vector3(xCenter - 1.75f, FobDeckY * 0.5f, pz), new Vector3(0.42f, FobDeckY, 0.42f));
                b.AddBox(m.StructuralSteel, new Vector3(xCenter + 1.75f, FobDeckY * 0.5f, pz), new Vector3(0.42f, FobDeckY, 0.42f));
            }

            // 3. Pratt Steel Side Trusses — Outer side continuous, Inner stair-side has 2.5m OPEN PORTALS at stair Zs!
            float[] stairZs = { -5.0f, 15.8f, 36.2f };
            float bay = 2.5f;
            foreach (float sideSign in new[] { -1f, 1f })
            {
                float tx = xCenter + sideSign * halfW;
                bool isStairSide = Mathf.Approximately(sideSign, Mathf.Sign(stairDirX));

                // Top chord continuous (forms 2.86m open portal lintel over stair openings)
                b.AddBox(m.StructuralSteel, new Vector3(tx, FobDeckY + trussH, midZ), new Vector3(0.16f, 0.18f, spanZ));

                for (float z = zMin; z < zMax - 0.1f; z += bay)
                {
                    float zNext = Mathf.Min(z + bay, zMax);
                    float zMid = (z + zNext) * 0.5f;

                    bool inStairOpening = false;
                    if (isStairSide)
                    {
                        for (int s = 0; s < stairZs.Length; s++)
                        {
                            if (Mathf.Abs(zMid - stairZs[s]) < 1.35f) { inStairOpening = true; break; }
                        }
                    }

                    // Vertical posts at bay edges (skip posts directly inside stair opening)
                    bool postBlocked = false;
                    if (isStairSide)
                    {
                        for (int s = 0; s < stairZs.Length; s++)
                            if (Mathf.Abs(z - stairZs[s]) < 1.15f) { postBlocked = true; break; }
                    }
                    if (!postBlocked)
                        b.AddBox(m.StructuralSteel, new Vector3(tx, FobDeckY + trussH * 0.5f, z), new Vector3(0.14f, trussH, 0.14f));

                    if (!inStairOpening)
                    {
                        b.AddBox(m.StructuralSteel, new Vector3(tx, FobDeckY + 0.12f, zMid), new Vector3(0.14f, 0.14f, zNext - z));
                        b.AddBox(m.StructuralSteel, new Vector3(tx, FobDeckY + 1.05f, zMid), new Vector3(0.10f, 0.10f, zNext - z));
                        b.AddStrut(m.StructuralSteel, new Vector3(tx, FobDeckY + 0.15f, z), new Vector3(tx, FobDeckY + trussH - 0.1f, zNext), 0.08f);
                        b.AddStrut(m.StructuralSteel, new Vector3(tx, FobDeckY + trussH - 0.1f, z), new Vector3(tx, FobDeckY + 0.15f, zNext), 0.08f);
                    }
                }
            }

            // 4. Barrel-Vault Corrugated FOB Roof
            b.AddArchRibbon(m.CorrugatedRoof, new Vector3(xCenter, FobDeckY + trussH - 0.05f, midZ), halfW + 0.25f, spanZ + 0.6f, 0.10f, 10);

            // 5. FOB Guardrail Colliders (continuous outer + 4 segmented inner walls leaving 2.40m openings at stairs!)
            float outerX = xCenter - Mathf.Sign(stairDirX) * (halfW + 0.08f);
            float innerX = xCenter + Mathf.Sign(stairDirX) * (halfW + 0.08f);
            AddBoxCollider(colRoot, $"Col_FOB_{tag}_RailOuter", new Vector3(outerX, FobDeckY + 0.65f, midZ), new Vector3(0.18f, 1.30f, spanZ));

            float[] segBounds = { zMin, -6.20f, -3.80f, 14.60f, 17.00f, 35.00f, 37.40f, zMax };
            for (int i = 0; i < segBounds.Length; i += 2)
            {
                float a = segBounds[i], c = segBounds[i + 1];
                if (c - a > 0.25f)
                    AddBoxCollider(colRoot, $"Col_FOB_{tag}_RailInner_{i / 2}", new Vector3(innerX, FobDeckY + 0.65f, (a + c) * 0.5f), new Vector3(0.18f, 1.30f, c - a));
            }

            // 6. Flush Staircases (PF1, PF2/3, PF4) with Smooth Ramp Colliders + Side Handrails!
            for (int i = 0; i < stairZs.Length; i++)
                BuildFlushStaircase(b, m, colRoot, xCenter, stairDirX, stairZs[i], $"{tag}_PF{i + 1}");
        }

        private static void BuildFlushStaircase(
            StationMeshBatcher b, StationMaterialBank m, Transform colRoot,
            float xCenter, float dirX, float stairZ, string tag)
        {
            float runX = 9.20f;
            float riseY = FobDeckY - PlatformY; // 5.25m -> 29.71 deg slope!
            float stairW = 2.20f;
            float sgn = Mathf.Sign(dirX);

            Vector3 topStart = new Vector3(xCenter + sgn * 2.10f, FobDeckY, stairZ);
            Vector3 botEnd   = new Vector3(xCenter + sgn * (2.10f + runX), PlatformY, stairZ);
            Vector3 mid      = (topStart + botEnd) * 0.5f;

            float slopeLen = Mathf.Sqrt(runX * runX + riseY * riseY);
            float pitchDeg = Mathf.Atan2(riseY, runX) * Mathf.Rad2Deg;
            Quaternion slopeRot = Quaternion.Euler(0f, 0f, sgn > 0f ? -pitchDeg : pitchDeg);

            // Visual stair stringers + 24 crisp steps + handrails
            b.AddBox(m.StructuralSteel, mid + new Vector3(0f, -0.18f, -stairW * 0.48f), new Vector3(slopeLen, 0.24f, 0.14f), slopeRot);
            b.AddBox(m.StructuralSteel, mid + new Vector3(0f, -0.18f,  stairW * 0.48f), new Vector3(slopeLen, 0.24f, 0.14f), slopeRot);

            int steps = 24;
            float tread = runX / steps;
            float riser = riseY / steps;
            for (int i = 0; i < steps; i++)
            {
                float t = (i + 0.5f) / steps;
                Vector3 sp = Vector3.Lerp(topStart, botEnd, t);
                b.AddBox(m.ConcreteDeck, new Vector3(sp.x, sp.y - riser * 0.5f, stairZ), new Vector3(tread + 0.04f, riser, stairW - 0.12f), Quaternion.identity, 0.6f);
            }

            // Visual handrails
            b.AddBox(m.StructuralSteel, mid + new Vector3(0f, 0.92f, -stairW * 0.50f), new Vector3(slopeLen, 0.08f, 0.08f), slopeRot);
            b.AddBox(m.StructuralSteel, mid + new Vector3(0f, 0.92f,  stairW * 0.50f), new Vector3(slopeLen, 0.08f, 0.08f), slopeRot);

            // Smooth tilted ramp collider (zero stair-snagging for CharacterController!) + side guardrail colliders
            AddOrientedBoxCollider(colRoot, $"Col_StairRamp_{tag}", mid + Vector3.down * 0.12f, new Vector3(slopeLen + 0.24f, 0.24f, stairW), slopeRot);
            AddOrientedBoxCollider(colRoot, $"Col_StairRailL_{tag}", mid + new Vector3(0f, 0.65f, -stairW * 0.52f), new Vector3(slopeLen, 1.25f, 0.16f), slopeRot);
            AddOrientedBoxCollider(colRoot, $"Col_StairRailR_{tag}", mid + new Vector3(0f, 0.65f,  stairW * 0.52f), new Vector3(slopeLen, 1.25f, 0.16f), slopeRot);
        }

        private static void Build10xSurroundingWorld(StationMeshBatcher b, StationMaterialBank m)
        {
            // 1. East-West Highway (south of station at Z = -72m, 900m long!)
            b.AddBox(m.AsphaltRoad, new Vector3(0f, 0.04f, -72f), new Vector3(900f, 0.08f, 16f), Quaternion.identity, 0.08f, false);
            for (float x = -430f; x <= 430f; x += 22f)
                b.AddBox(m.TactileYellow, new Vector3(x, 0.09f, -72f), new Vector3(8f, 0.02f, 0.28f), Quaternion.identity, 1f, false);

            // 2. North-South Bypass Road at X = -270m with Railway Level-Crossing Gate Posts
            b.AddBox(m.AsphaltRoad, new Vector3(-270f, 0.04f, 95f), new Vector3(14f, 0.08f, 620f), Quaternion.identity, 0.08f, false);
            foreach (float gz in new[] { -2.5f, 34.0f, 218f, 252f })
            {
                b.AddBox(m.AutoYellow, new Vector3(-278f, 1.4f, gz), new Vector3(0.45f, 2.8f, 0.45f));
                b.AddBox(m.Wap7Red,    new Vector3(-262f, 1.4f, gz), new Vector3(0.45f, 2.8f, 0.45f));
            }

            // 3. Infield Agricultural Plots & Canal inside the Stadium Track Loops (X in [-170, +170], Z in [56, 194])
            for (int row = 0; row < 3; row++)
            for (int col = -3; col <= 3; col++)
            {
                float fx = col * 44f;
                float fz = 74f + row * 48f;
                Material fieldMat = (row + col) % 2 == 0 ? m.FoliageGreen : m.SandstoneTrim;
                b.AddBox(fieldMat, new Vector3(fx, 0.06f, fz), new Vector3(38f, 0.12f, 40f), Quaternion.identity, 0.06f, false);
            }
            // Rural Brick Village Cluster in Infield
            for (int i = 0; i < 10; i++)
            {
                float vx = -110f + i * 24f;
                float vz = 124f + ((i % 2 == 0) ? -12f : 14f);
                b.AddBox(m.CreamPlaster, new Vector3(vx, 2.4f, vz), new Vector3(9.5f, 4.8f, 7.5f), Quaternion.identity, 0.25f);
                b.AddBox(m.HeritageBrick, new Vector3(vx, 5.1f, vz), new Vector3(10.0f, 0.55f, 8.0f));
                b.AddBox(m.WarmLampGlow, new Vector3(vx, 2.6f, vz - 3.82f), new Vector3(2.0f, 1.4f, 0.10f), Quaternion.identity, 1f, false);
            }

            // 4. Two Iconic Indian Elevated Municipal Water Tanks (Overhead Reservoirs)
            BuildElevatedWaterTank(b, m, -155f, -58f);
            BuildElevatedWaterTank(b, m,  185f, 145f);

            // 5. Expanded Chai Town Grid (South of E-W Highway) + Outer Dusk Skyline Ring
            var rng = new System.Random(2026);
            for (int i = 0; i < 48; i++)
            {
                float bx = Mathf.Lerp(-360f, 360f, (float)rng.NextDouble());
                float bz = Mathf.Lerp(-195f, -92f, (float)rng.NextDouble());
                if (Mathf.Abs(bx + 270f) < 18f) continue;
                float bw = Mathf.Lerp(10f, 22f, (float)rng.NextDouble());
                float bd = Mathf.Lerp(10f, 20f, (float)rng.NextDouble());
                float bh = Mathf.Lerp(7f, 26f, (float)rng.NextDouble());
                b.AddBox(m.SkylineSilhouette, new Vector3(bx, bh * 0.5f, bz), new Vector3(bw, bh, bd), Quaternion.identity, 0.2f);
                if (bh > 11f)
                    b.AddBox(m.TrainWindowGlow, new Vector3(bx, bh * 0.65f, bz + bd * 0.5f + 0.08f), new Vector3(bw * 0.55f, 1.6f, 0.12f), Quaternion.identity, 1f, false);
            }

            // 6. North & East/West Outer Skyline Silhouettes + 360-deg Distant Dusk Hills
            for (int i = 0; i < 36; i++)
            {
                float angle = i * (360f / 36f) * Mathf.Deg2Rad;
                float dist = 395f + (i % 3) * 32f;
                float hx = Mathf.Cos(angle) * dist;
                float hz = 105f + Mathf.Sin(angle) * (dist * 0.78f);
                float hw = 85f + (i % 4) * 28f;
                float hh = 22f + (i % 5) * 11f;
                b.AddTrapezoid(m.SkylineSilhouette, new Vector3(hx, 0f, hz), hw, 52f, 18f, hh, 0.05f);
            }
        }

        private static void BuildElevatedWaterTank(StationMeshBatcher b, StationMaterialBank m, float x, float z)
        {
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                Vector3 p0 = new Vector3(x + Mathf.Cos(a) * 4.5f, 0f, z + Mathf.Sin(a) * 4.5f);
                Vector3 p1 = new Vector3(x + Mathf.Cos(a) * 3.8f, 18f, z + Mathf.Sin(a) * 3.8f);
                b.AddCylinder(m.ConcreteDeck, p0, p1, 0.42f, 0.36f, 8);
            }
            b.AddCylinder(m.ConcreteDeck, new Vector3(x, 18f, z), new Vector3(x, 25f, z), 5.6f, 6.4f, 16);
            b.AddCylinder(m.HeritageBrick, new Vector3(x, 25f, z), new Vector3(x, 26.8f, z), 6.5f, 1.2f, 16);
        }

        private static void BuildWalkwayGraph(StationWalkwayGraph g)
        {
            g.Nodes.Clear();
            // Forecourt & Concourse
            int forecourt = g.AddNode("Forecourt_Center", new Vector3(0f, 0.05f, -26f), 0);
            int concourse = g.AddNode("Concourse_Portal", new Vector3(0f, PlatformY, -14.2f), 0);
            g.Connect(forecourt, concourse);

            // PF1 nodes
            int pf1WEnd = g.AddNode("PF1_WestEnd", new Vector3(-86f, PlatformY, -5.0f), 1);
            int pf1WSt  = g.AddNode("PF1_WestStairBot", new Vector3(-16.7f, PlatformY, -5.0f), 1);
            int pf1Mid  = g.AddNode("PF1_Center", new Vector3(0f, PlatformY, -5.0f), 1);
            int pf1ESt  = g.AddNode("PF1_EastStairBot", new Vector3(16.7f, PlatformY, -5.0f), 1);
            int pf1EEnd = g.AddNode("PF1_EastEnd", new Vector3(86f, PlatformY, -5.0f), 1);
            g.Connect(concourse, pf1Mid);
            g.Connect(pf1WEnd, pf1WSt); g.Connect(pf1WSt, pf1Mid); g.Connect(pf1Mid, pf1ESt); g.Connect(pf1ESt, pf1EEnd);

            // PF2/3 nodes
            int pf2WEnd = g.AddNode("PF23_WestEnd", new Vector3(-86f, PlatformY, 15.8f), 2);
            int pf2WSt  = g.AddNode("PF23_WestStairBot", new Vector3(-16.7f, PlatformY, 15.8f), 2);
            int pf2Mid  = g.AddNode("PF23_Center", new Vector3(0f, PlatformY, 15.8f), 2);
            int pf2ESt  = g.AddNode("PF23_EastStairBot", new Vector3(16.7f, PlatformY, 15.8f), 2);
            int pf2EEnd = g.AddNode("PF23_EastEnd", new Vector3(86f, PlatformY, 15.8f), 2);
            g.Connect(pf2WEnd, pf2WSt); g.Connect(pf2WSt, pf2Mid); g.Connect(pf2Mid, pf2ESt); g.Connect(pf2ESt, pf2EEnd);

            // PF4 nodes
            int pf4WEnd = g.AddNode("PF4_WestEnd", new Vector3(-86f, PlatformY, 36.2f), 4);
            int pf4WSt  = g.AddNode("PF4_WestStairBot", new Vector3(-16.7f, PlatformY, 36.2f), 4);
            int pf4Mid  = g.AddNode("PF4_Center", new Vector3(0f, PlatformY, 36.2f), 4);
            int pf4ESt  = g.AddNode("PF4_EastStairBot", new Vector3(16.7f, PlatformY, 36.2f), 4);
            int pf4EEnd = g.AddNode("PF4_EastEnd", new Vector3(86f, PlatformY, 36.2f), 4);
            g.Connect(pf4WEnd, pf4WSt); g.Connect(pf4WSt, pf4Mid); g.Connect(pf4Mid, pf4ESt); g.Connect(pf4ESt, pf4EEnd);

            // West FOB deck nodes (X = -28m)
            int wFob1 = g.AddNode("FOB_West_PF1",  new Vector3(-28f, FobDeckY, -5.0f), 10);
            int wFob2 = g.AddNode("FOB_West_PF23", new Vector3(-28f, FobDeckY, 15.8f), 10);
            int wFob4 = g.AddNode("FOB_West_PF4",  new Vector3(-28f, FobDeckY, 36.2f), 10);
            g.Connect(wFob1, wFob2); g.Connect(wFob2, wFob4);
            g.Connect(pf1WSt, wFob1); g.Connect(pf2WSt, wFob2); g.Connect(pf4WSt, wFob4);

            // East FOB deck nodes (X = +28m)
            int eFob1 = g.AddNode("FOB_East_PF1",  new Vector3(28f, FobDeckY, -5.0f), 10);
            int eFob2 = g.AddNode("FOB_East_PF23", new Vector3(28f, FobDeckY, 15.8f), 10);
            int eFob4 = g.AddNode("FOB_East_PF4",  new Vector3(28f, FobDeckY, 36.2f), 10);
            g.Connect(eFob1, eFob2); g.Connect(eFob2, eFob4);
            g.Connect(pf1ESt, eFob1); g.Connect(pf2ESt, eFob2); g.Connect(pf4ESt, eFob4);
        }

        private static void AddBoxCollider(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
        }

        private static void AddOrientedBoxCollider(Transform parent, string name, Vector3 center, Vector3 size, Quaternion rot)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.rotation = rot;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
        }
    }
}
#endif
