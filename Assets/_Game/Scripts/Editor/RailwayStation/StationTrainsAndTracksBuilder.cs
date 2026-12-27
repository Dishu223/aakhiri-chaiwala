#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using ChaiThela.RailwayStation.Runtime;

namespace ChaiThela.EditorTools.RailwayStation
{
    /// <summary>
    /// v3 Circular-Track & Dynamic Articulated Train System Builder:
    /// - Builds 3 concentric closed stadium track loops (1.43km..1.57km circuits) bending north (+Z)
    /// - Builds Track 4 static yard siding with buffer stop at X = +88m (Track 2 buffer stop removed!)
    /// - Fixes OHE Boom 2 span (centerZ = 20.70, sizeZ = 21.40), moves OHE & signal stanchions off platforms,
    ///   raises CatenaryWireY = 7.10f, and terminates catenary cleanly at FOB faces (X = ±28 ± 2.2m)
    /// - Builds 3 fully functional DynamicRailwayTrain GameObjects (Rajdhani Express, Deccan Passenger,
    ///   Chai Junction Shuttle) with articulated non-static meshes persisted in ChaiJunction_TrainMeshes.asset
    /// - Builds 3 live RailwaySignalController signal gantries synced to each train!
    /// </summary>
    public static class StationTrainsAndTracksBuilder
    {
        public static readonly float[] TrackZs = { 2.40f, 7.40f, 24.20f, 29.20f };
        public const float GaugeHalf = 0.838f; // 1.676m Indian Broad Gauge
        public const float RailTopY  = 0.572f;
        public const float ContactWireY = 5.45f;
        public const float CatenaryWireY = 7.10f; // Raised to clear FOB deck & truss!
        public const float HalfStraight = 200f;
        public const float LoopCenterZ = 124.20f;

        public const string TrainMeshAssetPath = StationMaterialBank.RootDir + "/ChaiJunction_TrainMeshes.asset";

        public static void Build(StationMeshBatcher b, StationMaterialBank m, Transform stationRoot)
        {
            var trainsRoot = new GameObject("Station_DynamicTrains");
            trainsRoot.transform.SetParent(stationRoot, false);

            // ─── 1. THREE CONCENTRIC CIRCULAR STADIUM TRACK LOOPS ────────────
            var spline1 = CreateLoopSpline(trainsRoot.transform, "TrackLoop_PF1_UpExpress",   1, TrackZs[0], false, 206f);
            var spline2 = CreateLoopSpline(trainsRoot.transform, "TrackLoop_PF2_DownPass",    2, TrackZs[1], true,  194f);
            var spline3 = CreateLoopSpline(trainsRoot.transform, "TrackLoop_PF3_ShuttleLoop", 3, TrackZs[2], true,  194f);

            BuildCircularTrackMesh(b, m, spline1);
            BuildCircularTrackMesh(b, m, spline2);
            BuildCircularTrackMesh(b, m, spline3);

            // ─── 2. TRACK 4 STATIC YARD SIDING (Z = 29.20m) + BUFFER STOP ────
            BuildStraightYardSiding(b, m, TrackZs[3], -110f, 88f);
            BuildBufferStop(b, m, 88f, TrackZs[3]);

            // ─── 3. QA-FIXED OHE PORTALS & CATENARY (ZERO FLOATING / ZERO FOB CLIP) ──
            BuildOheAndCatenary(b, m);

            // ─── 4. THREE DYNAMIC ARTICULATED TRAINS ─────────────────────────
            Mesh trainAssetAnchor = null;
            var train1 = BuildDynamicTrain(
                trainsRoot.transform, m, spline1, ref trainAssetAnchor,
                "12951 Rajdhani Express", 1, isWap7Lhb: true, coachCount: 4,
                TrainLifecycleState.WaitingAtStation, 206f, dwellDuration: 42f, initialDwell: 22f, cruiseSpeed: 21f);

            var train2 = BuildDynamicTrain(
                trainsRoot.transform, m, spline2, ref trainAssetAnchor,
                "11007 Deccan Passenger", 2, isWap7Lhb: false, coachCount: 4,
                TrainLifecycleState.Approaching, spline2.WrapDistance(194f - 110f), dwellDuration: 46f, initialDwell: 46f, cruiseSpeed: 17.5f);

            var train3 = BuildDynamicTrain(
                trainsRoot.transform, m, spline3, ref trainAssetAnchor,
                "51420 Chai Jn. Shuttle", 3, isWap7Lhb: true, coachCount: 3,
                TrainLifecycleState.Cruising, spline3.WrapDistance(194f - 520f), dwellDuration: 36f, initialDwell: 36f, cruiseSpeed: 19f);

            AssetDatabase.SaveAssets();

            // ─── 5. LIVE SIGNAL GANTRIES SYNCED TO EACH TRAIN ────────────────
            BuildLiveSignalGantry(b, m, trainsRoot.transform,  76f, TrackZs[0], train1, "Signal_PF1_Starter");
            BuildLiveSignalGantry(b, m, trainsRoot.transform, -76f, TrackZs[1], train2, "Signal_PF2_Starter");
            BuildLiveSignalGantry(b, m, trainsRoot.transform, -76f, TrackZs[2], train3, "Signal_PF3_Starter");
        }

        private static CircularTrackSpline CreateLoopSpline(Transform parent, string name, int pf, float trackZ, bool reverse, float stopDist)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sp = go.AddComponent<CircularTrackSpline>();
            sp.TrackLabel = name;
            sp.PlatformNumber = pf;
            sp.HalfStraightLength = HalfStraight;
            sp.StationTrackZ = trackZ;
            sp.LoopCenterZ = LoopCenterZ;
            sp.RailTopY = RailTopY;
            sp.ReverseDirection = reverse;
            sp.StationStopDistance = stopDist;
            return sp;
        }

        private static void BuildCircularTrackMesh(StationMeshBatcher b, StationMaterialBank m, CircularTrackSpline sp)
        {
            // Detailed displaced ballast inside the station straight (-200..+200)
            b.AddDisplacedBallastBed(m.GraniteBallast, sp.StationTrackZ, -HalfStraight, HalfStraight, 3.9f, 2.7f, 0.34f, segsX: 140, segsZ: 8, amp: 0.036f, uvScale: 0.55f);

            // Continuous ballast, sleepers & twin broad-gauge rails around the full ~1.5km stadium loop!
            float total = sp.TotalLength;
            float segStep = 6.0f;
            int segs = Mathf.RoundToInt(total / segStep);
            float actualStep = total / segs;

            for (int i = 0; i < segs; i++)
            {
                float d0 = i * actualStep;
                float d1 = (i + 1) * actualStep;
                sp.Evaluate(d0, out Vector3 p0, out Vector3 t0);
                sp.Evaluate(d1, out Vector3 p1, out _);
                Vector3 mid = (p0 + p1) * 0.5f;
                Vector3 dir = (p1 - p0);
                float len = dir.magnitude;
                if (len < 0.01f) continue;
                dir /= len;
                Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
                Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;

                // Outer loop ballast ribbon (outside the displaced station straight)
                bool onStationStraight = (mid.z < 40f && Mathf.Abs(mid.x) < HalfStraight - 2f);
                if (!onStationStraight)
                    b.AddBox(m.GraniteBallast, new Vector3(mid.x, 0.16f, mid.z), new Vector3(3.4f, 0.32f, len + 0.15f), rot, 0.35f, false);

                // Twin broad-gauge steel rails
                b.AddBox(m.SteelRail, mid + right * (-GaugeHalf) + Vector3.down * 0.08f, new Vector3(0.08f, 0.16f, len + 0.08f), rot, 0.5f, false);
                b.AddBox(m.SteelRail, mid + right * ( GaugeHalf) + Vector3.down * 0.08f, new Vector3(0.08f, 0.16f, len + 0.08f), rot, 0.5f, false);

                // Concrete sleepers (denser near station, lighter on outer curve)
                int sleepersPerSeg = onStationStraight ? 6 : 3;
                for (int k = 0; k < sleepersPerSeg; k++)
                {
                    float frac = (k + 0.5f) / sleepersPerSeg;
                    Vector3 spPos = Vector3.Lerp(p0, p1, frac);
                    b.AddBox(m.ConcreteSleeper, new Vector3(spPos.x, 0.36f, spPos.z), new Vector3(2.55f, 0.14f, 0.24f), rot, 0.8f, false);
                }
            }
        }

        private static void BuildStraightYardSiding(StationMeshBatcher b, StationMaterialBank m, float z, float xMin, float xMax)
        {
            b.AddDisplacedBallastBed(m.GraniteBallast, z, xMin, xMax, 3.8f, 2.6f, 0.34f, segsX: 70, segsZ: 6, amp: 0.032f, uvScale: 0.55f);
            float len = xMax - xMin;
            float midX = (xMin + xMax) * 0.5f;
            b.AddBox(m.SteelRail, new Vector3(midX, RailTopY - 0.08f, z - GaugeHalf), new Vector3(len, 0.16f, 0.08f), Quaternion.identity, 0.5f, false);
            b.AddBox(m.SteelRail, new Vector3(midX, RailTopY - 0.08f, z + GaugeHalf), new Vector3(len, 0.16f, 0.08f), Quaternion.identity, 0.5f, false);
            for (float x = xMin + 0.5f; x <= xMax - 0.5f; x += 1.15f)
                b.AddBox(m.ConcreteSleeper, new Vector3(x, 0.36f, z), new Vector3(0.24f, 0.14f, 2.55f), Quaternion.identity, 0.8f, false);
        }

        private static void BuildBufferStop(StationMeshBatcher b, StationMaterialBank m, float x, float z)
        {
            b.AddBox(m.Wap7Red, new Vector3(x, RailTopY + 0.72f, z), new Vector3(0.32f, 0.55f, 2.2f));
            b.AddBox(m.StructuralSteel, new Vector3(x + 0.8f, RailTopY + 0.36f, z - 0.8f), new Vector3(1.6f, 0.18f, 0.18f), Quaternion.Euler(0f, 0f, -25f));
            b.AddBox(m.StructuralSteel, new Vector3(x + 0.8f, RailTopY + 0.36f, z + 0.8f), new Vector3(1.6f, 0.18f, 0.18f), Quaternion.Euler(0f, 0f, -25f));
        }

        private static void BuildOheAndCatenary(StationMeshBatcher b, StationMaterialBank m)
        {
            // QA-FIXED OHE stanchions strictly off platforms (Z = 0.25, 9.55, 22.05, 31.35)
            // Boom 1 spans 0.25..9.55 (center 4.90, size 9.70)
            // Boom 2 spans 9.55..31.35 (center 20.45, size 22.20) — ZERO floating ends!
            float[] portalXs = { -160f, -120f, -86f, -54f, -34f, -12f, 12f, 34f, 54f, 86f, 120f, 160f };
            float[] stanchionZs = { 0.25f, 9.55f, 22.05f, 31.35f };

            foreach (float px in portalXs)
            {
                foreach (float sz in stanchionZs)
                    b.AddBox(m.StructuralSteel, new Vector3(px, 3.85f, sz), new Vector3(0.24f, 7.70f, 0.24f));

                b.AddBox(m.StructuralSteel, new Vector3(px, CatenaryWireY + 0.28f, 4.90f),  new Vector3(0.22f, 0.32f, 9.80f));
                b.AddBox(m.StructuralSteel, new Vector3(px, CatenaryWireY + 0.28f, 20.45f), new Vector3(0.22f, 0.32f, 22.20f));
            }

            // Catenary & Contact wires: split around FOB faces (X = -28 ± 2.2m and +28 ± 2.2m) so wires never pierce FOB interior!
            (float x0, float x1)[] wireSpans = {
                (-160f, -120f), (-120f, -86f), (-86f, -54f), (-54f, -30.3f),
                (-25.7f, -12f), (-12f, 12f), (12f, 25.7f),
                (30.3f, 54f), (54f, 86f), (86f, 120f), (120f, 160f)
            };

            foreach (float tz in TrackZs)
            {
                foreach (var sp in wireSpans)
                {
                    b.AddSaggingWire(m.StructuralSteel, new Vector3(sp.x0, ContactWireY, tz),  new Vector3(sp.x1, ContactWireY, tz),  0.05f, 0.018f, 6, false);
                    b.AddSaggingWire(m.StructuralSteel, new Vector3(sp.x0, CatenaryWireY, tz), new Vector3(sp.x1, CatenaryWireY, tz), 0.32f, 0.016f, 6, false);
                }
            }
        }

        private static DynamicRailwayTrain BuildDynamicTrain(
            Transform parent, StationMaterialBank m, CircularTrackSpline spline, ref Mesh assetAnchor,
            string trainName, int platformNum, bool isWap7Lhb, int coachCount,
            TrainLifecycleState initState, float initDist, float dwellDuration, float initialDwell, float cruiseSpeed)
        {
            var trainGo = new GameObject($"Train_PF{platformNum}_{trainName.Replace(" ", "_")}");
            trainGo.transform.SetParent(parent, false);

            var ctrl = trainGo.AddComponent<DynamicRailwayTrain>();
            ctrl.TrainName = trainName;
            ctrl.PlatformNumber = platformNum;
            ctrl.Track = spline;
            ctrl.InitialState = initState;
            ctrl.InitialDistanceOnTrack = initDist;
            ctrl.DwellDuration = dwellDuration;
            ctrl.InitialDwellRemaining = initialDwell;
            ctrl.CruiseSpeed = cruiseSpeed;

            var cars = new List<DynamicRailwayTrain.ArticulatedCar>();
            float cursorOffset = 0f;

            // Locomotive (length 19.6m, center at +9.8m behind head)
            float locoLen = 19.6f;
            var locoGo = new GameObject("Locomotive");
            locoGo.transform.SetParent(trainGo.transform, false);
            var locoWheels = new List<Transform>();
            Renderer headlightRend = BuildLocomotiveCar(locoGo.transform, m, ref assetAnchor, isWap7Lhb, $"PF{platformNum}_Loco", locoWheels);
            ctrl.HeadlightRenderer = headlightRend;

            cars.Add(new DynamicRailwayTrain.ArticulatedCar
            {
                Root = locoGo.transform,
                CenterOffsetBehindHead = locoLen * 0.5f,
                BogieHalfSpan = 6.2f,
                Wheelsets = locoWheels.ToArray()
            });
            cursorOffset += locoLen + 0.9f;

            // Articulated Passenger Coaches (length 21.8m each)
            float coachLen = 21.8f;
            for (int c = 0; c < coachCount; c++)
            {
                var coachGo = new GameObject($"Coach_{c + 1:00}");
                coachGo.transform.SetParent(trainGo.transform, false);
                var wheels = new List<Transform>();
                BuildCoachCar(coachGo.transform, m, ref assetAnchor, isWap7Lhb, $"PF{platformNum}_C{c + 1}", wheels);

                cars.Add(new DynamicRailwayTrain.ArticulatedCar
                {
                    Root = coachGo.transform,
                    CenterOffsetBehindHead = cursorOffset + coachLen * 0.5f,
                    BogieHalfSpan = 7.4f,
                    Wheelsets = wheels.ToArray()
                });
                cursorOffset += coachLen + 0.85f;
            }

            ctrl.Cars = cars.ToArray();
            return ctrl;
        }

        private static Renderer BuildLocomotiveCar(
            Transform parent, StationMaterialBank m, ref Mesh assetAnchor, bool isWap7, string prefix, List<Transform> wheelsets)
        {
            // Local coordinates: +Z is forward travel direction, Y=0 is RailTopY!
            var b = new StationMeshBatcher();
            Material bodyMat = isWap7 ? m.Wap7White : m.Wdm3aOrange;
            Material stripeMat = isWap7 ? m.Wap7Red : m.IcfCream;

            b.AddBox(m.TrainUnderframe, new Vector3(0f, 0.82f, 0f), new Vector3(2.96f, 0.58f, 18.8f));
            b.AddBeveledBox(bodyMat,   new Vector3(0f, 2.38f, 0f), new Vector3(3.04f, 2.55f, 18.4f), 0.10f, 2, default, 0.35f);
            b.AddBox(stripeMat,        new Vector3(0f, 1.92f, 0f), new Vector3(3.08f, 0.44f, 18.46f));
            b.AddBox(m.StructuralSteel,new Vector3(0f, 3.78f, 0f), new Vector3(2.55f, 0.28f, 16.5f));

            // Front & rear windshields + cowcatcher
            b.AddBox(m.TrainWindowGlow, new Vector3(0f, 2.75f,  9.22f), new Vector3(2.15f, 0.82f, 0.10f), Quaternion.identity, 1f, false);
            b.AddBox(m.TrainWindowGlow, new Vector3(0f, 2.75f, -9.22f), new Vector3(2.15f, 0.82f, 0.10f), Quaternion.identity, 1f, false);
            b.AddBox(m.Wap7Red,         new Vector3(0f, 0.42f,  9.55f), new Vector3(2.65f, 0.46f, 0.55f));

            // Raised pantograph on electric WAP-7
            if (isWap7)
            {
                b.AddStrut(m.Wap7Red, new Vector3(-0.4f, 3.92f, 5.2f), new Vector3(-0.4f, 4.92f, 4.4f), 0.06f);
                b.AddStrut(m.Wap7Red, new Vector3( 0.4f, 3.92f, 5.2f), new Vector3( 0.4f, 4.92f, 4.4f), 0.06f);
                b.AddBox(m.StructuralSteel, new Vector3(0f, 4.92f, 4.4f), new Vector3(1.75f, 0.06f, 0.12f));
            }

            b.BuildAndSaveDynamicPart(parent, TrainMeshAssetPath, ref assetAnchor, prefix, markStatic: false);

            // Rotating wheelsets
            foreach (float wz in new[] { -6.8f, -5.0f, 5.0f, 6.8f })
                wheelsets.Add(CreateWheelset(parent, m, ref assetAnchor, wz, $"{prefix}_W{wz:F0}"));

            // Dedicated live headlight renderer for MaterialPropertyBlock pulsing
            var hlGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hlGo.name = "Headlight_Live";
            hlGo.transform.SetParent(parent, false);
            hlGo.transform.localPosition = new Vector3(0f, 2.15f, 9.28f);
            hlGo.transform.localScale = new Vector3(0.68f, 0.36f, 0.14f);
            Object.DestroyImmediate(hlGo.GetComponent<Collider>());
            var hlRend = hlGo.GetComponent<MeshRenderer>();
            hlRend.sharedMaterial = m.HeadlightGlow;
            return hlRend;
        }

        private static void BuildCoachCar(
            Transform parent, StationMaterialBank m, ref Mesh assetAnchor, bool isLhb, string prefix, List<Transform> wheelsets)
        {
            var b = new StationMeshBatcher();
            Material bodyMat = isLhb ? m.Wap7Red : m.IcfBlue;
            Material stripeMat = isLhb ? m.LhbSilver : m.IcfCream;

            b.AddBox(m.TrainUnderframe, new Vector3(0f, 0.78f, 0f), new Vector3(2.94f, 0.52f, 21.4f));
            b.AddBeveledBox(bodyMat,    new Vector3(0f, 2.34f, 0f), new Vector3(3.04f, 2.62f, 21.4f), 0.09f, 2, default, 0.35f);
            b.AddBox(stripeMat,         new Vector3(0f, 1.88f, 0f), new Vector3(3.08f, 0.42f, 21.44f));
            b.AddBox(m.LhbSilver,       new Vector3(0f, 3.74f, 0f), new Vector3(2.84f, 0.24f, 21.2f));

            // Glowing passenger windows on both sides
            for (float wz = -8.4f; wz <= 8.4f; wz += 2.1f)
            {
                b.AddBox(m.TrainWindowGlow, new Vector3( 1.54f, 2.48f, wz), new Vector3(0.06f, 0.88f, 1.35f), Quaternion.identity, 1f, false);
                b.AddBox(m.TrainWindowGlow, new Vector3(-1.54f, 2.48f, wz), new Vector3(0.06f, 0.88f, 1.35f), Quaternion.identity, 1f, false);
            }

            b.BuildAndSaveDynamicPart(parent, TrainMeshAssetPath, ref assetAnchor, prefix, markStatic: false);

            foreach (float wz in new[] { -8.0f, -6.4f, 6.4f, 8.0f })
                wheelsets.Add(CreateWheelset(parent, m, ref assetAnchor, wz, $"{prefix}_W{wz:F0}"));
        }

        private static Transform CreateWheelset(Transform parent, StationMaterialBank m, ref Mesh assetAnchor, float localZ, string prefix)
        {
            var wGo = new GameObject(prefix);
            wGo.transform.SetParent(parent, false);
            wGo.transform.localPosition = new Vector3(0f, 0.52f, localZ);

            var wb = new StationMeshBatcher();
            wb.AddCylinder(m.TrainUnderframe, new Vector3(-0.92f, 0f, 0f), new Vector3(-0.76f, 0f, 0f), 0.50f, 0.50f, 10);
            wb.AddCylinder(m.TrainUnderframe, new Vector3( 0.76f, 0f, 0f), new Vector3( 0.92f, 0f, 0f), 0.50f, 0.50f, 10);
            wb.AddCylinder(m.StructuralSteel, new Vector3(-0.80f, 0f, 0f), new Vector3( 0.80f, 0f, 0f), 0.09f, 0.09f, 8);
            wb.BuildAndSaveDynamicPart(wGo.transform, TrainMeshAssetPath, ref assetAnchor, prefix, markStatic: false);
            return wGo.transform;
        }

        private static void BuildLiveSignalGantry(
            StationMeshBatcher b, StationMaterialBank m, Transform parent,
            float x, float trackZ, DynamicRailwayTrain linkedTrain, string name)
        {
            // Place mast off platform edge cleanly
            float mastZ = trackZ < 5f ? 0.25f : (trackZ < 15f ? 9.55f : 22.05f);
            b.AddBox(m.StructuralSteel, new Vector3(x, 3.2f, mastZ), new Vector3(0.26f, 6.4f, 0.26f));
            b.AddBox(m.TrainUnderframe, new Vector3(x, 5.4f, mastZ), new Vector3(0.45f, 1.55f, 0.52f));

            var sigGo = new GameObject(name);
            sigGo.transform.SetParent(parent, false);
            sigGo.transform.position = new Vector3(x, 5.4f, mastZ);

            var ctrl = sigGo.AddComponent<RailwaySignalController>();
            ctrl.LinkedTrain = linkedTrain;
            ctrl.RedLens    = CreateLens(sigGo.transform, "Red",    new Vector3(0f,  0.42f, 0f), m.SignalRed);
            ctrl.YellowLens = CreateLens(sigGo.transform, "Yellow", new Vector3(0f,  0.00f, 0f), m.SignalYellow);
            ctrl.GreenLens  = CreateLens(sigGo.transform, "Green",  new Vector3(0f, -0.42f, 0f), m.SignalGreen);
        }

        private static Renderer CreateLens(Transform parent, string name, Vector3 localPos, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = $"Lens_{name}";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(0.54f, 0.26f, 0.26f);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            return r;
        }
    }
}
#endif
