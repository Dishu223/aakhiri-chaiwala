using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.Effects
{
    /// <summary>
    /// High-quality, rest-pose-safe procedural micro-animation director powering tactile actions in Aakhiri Chai:
    /// - True rest-pose caching WITH parent-change abort guard (Step 2.21 fix: placing a jug/patila/channi
    ///   on a table mid-pour cancels the coroutine cleanly instead of teleporting it to hand local coordinates!)
    /// - Contextual arc-and-settle choreography:
    ///   * PlayPatilaPourOverCup: smoothly arcs above target cup rim, tilts cleanly to pour chai, eases back
    ///   * PlayChanniEmptyOverBin: arcs over dustbin mouth, flips upside-down, crisp double thak-thak tap, eases back
    ///   * PlayMortarCrush(pestle, strikes): fast rhythmic up-and-down pounding with impact squash &amp; rebound
    /// - Plus FP-01 (Pour Tilt), FP-05 (Lighter Spark), FP-06 (Channi Strain), FP-07 (Channi Smack),
    ///   FP-09 (Patila Stir), FP-11 (Cup Snap Bounce), FP-12 (Broom Sweep), FP-13 (Broom Swing), FP-14 (Hose Recoil).
    /// </summary>
    public class ProceduralAnimDirector : MonoBehaviour
    {
        public static ProceduralAnimDirector Instance { get; private set; }

        private struct RestPose
        {
            public Transform Parent;
            public Vector3 LocalPos;
            public Quaternion LocalRot;
            public Vector3 LocalScale;
        }

        private readonly Dictionary<Transform, Coroutine> _active = new Dictionary<Transform, Coroutine>();
        private readonly Dictionary<Transform, RestPose> _restPoses = new Dictionary<Transform, RestPose>();

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private static ProceduralAnimDirector Ensure()
        {
            if (Instance == null)
            {
                var go = new GameObject("ProceduralAnimDirector");
                Instance = go.AddComponent<ProceduralAnimDirector>();
            }
            return Instance;
        }

        /// <summary>Stops any active animation and clears cached rest pose (safe to call on drop/place/reparent).</summary>
        public static void ResetRestPose(Transform target)
        {
            if (Instance == null || target == null) return;
            if (Instance._active.TryGetValue(target, out var prev) && prev != null)
                Instance.StopCoroutine(prev);
            Instance._active.Remove(target);
            Instance._restPoses.Remove(target);
        }

        private static bool IsPoseValid(Transform t, RestPose pose)
        {
            return t != null && t.parent == pose.Parent;
        }

        private void CancelActivePose(Transform target, RestPose pose)
        {
            if (target == null)
            {
                _active.Remove(target);
                _restPoses.Remove(target);
                return;
            }
            // Only remove if this coroutine's rest pose is still the one registered
            if (_restPoses.TryGetValue(target, out var current) && current.Parent == pose.Parent)
                _restPoses.Remove(target);
            _active.Remove(target);
        }

        private RestPose CaptureOrGetRest(Transform target)
        {
            if (_restPoses.TryGetValue(target, out var pose) && pose.Parent == target.parent)
                return pose;

            pose = new RestPose
            {
                Parent = target.parent,
                LocalPos = target.localPosition,
                LocalRot = target.localRotation,
                LocalScale = target.localScale
            };
            _restPoses[target] = pose;
            return pose;
        }

        private void RestoreRest(Transform target, RestPose pose)
        {
            if (target == null)
            {
                _active.Remove(target);
                _restPoses.Remove(target);
                return;
            }
            // CRITICAL: Never snap back to old hand-space coordinates if the object was reparented (placed/dropped/thrown)!
            if (target.parent == pose.Parent)
            {
                target.localPosition = pose.LocalPos;
                target.localRotation = pose.LocalRot;
                target.localScale = pose.LocalScale;
            }
            _restPoses.Remove(target);
            _active.Remove(target);
        }

        private void Run(Transform target, IEnumerator routine, bool restoreBeforeRestart = true)
        {
            if (target == null) return;
            if (_active.TryGetValue(target, out var prev) && prev != null)
            {
                StopCoroutine(prev);
                if (restoreBeforeRestart && _restPoses.TryGetValue(target, out var saved) && saved.Parent == target.parent)
                {
                    target.localPosition = saved.LocalPos;
                    target.localRotation = saved.LocalRot;
                    target.localScale = saved.LocalScale;
                }
            }
            _active[target] = StartCoroutine(routine);
        }

        // Smooth easing helpers
        private static float EaseOutCubic(float u) { float t = 1f - Mathf.Clamp01(u); return 1f - t * t * t; }
        private static float EaseInQuad(float u) { float t = Mathf.Clamp01(u); return t * t; }
        private static float EaseInOutCubic(float u)
        {
            float t = Mathf.Clamp01(u);
            return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
        }

        private static float GetHandMirrorSign(RestPose rest)
        {
            return rest.LocalPos.x < -0.02f ? -1f : 1f;
        }

        private static Quaternion ComputeMirroredTiltLocalRot(RestPose rest, Vector3 pourDirWorld, float tiltDeg)
        {
            Vector3 flatDir = new Vector3(pourDirWorld.x, 0f, pourDirWorld.z);
            if (flatDir.sqrMagnitude < 1e-5f)
            {
                Camera cam = Camera.main;
                Vector3 fwd = cam != null ? cam.transform.forward : Vector3.forward;
                Vector3 right = cam != null ? cam.transform.right : Vector3.right;
                float handSign = GetHandMirrorSign(rest);
                flatDir = (fwd * 0.85f - right * (0.55f * handSign));
                flatDir.y = 0f;
            }
            if (flatDir.sqrMagnitude < 1e-5f) flatDir = Vector3.forward;
            flatDir.Normalize();

            Vector3 tiltAxisWorld = Vector3.Cross(Vector3.up, flatDir).normalized;
            Quaternion parentWorldRot = rest.Parent != null ? rest.Parent.rotation : Quaternion.identity;
            Quaternion startWorldRot = parentWorldRot * rest.LocalRot;
            Quaternion tiltedWorldRot = Quaternion.AngleAxis(tiltDeg, tiltAxisWorld) * startWorldRot;
            return Quaternion.Inverse(parentWorldRot) * tiltedWorldRot;
        }

        // FP-01: Pour Liquid in-place (hand-mirrored forward & inward tilt -> hold -> recover)
        public static void PlayPourTilt(Transform heldObj, float duration = 0.85f)
        {
            if (heldObj == null) return;
            var dir = Ensure();
            RestPose rest = dir.CaptureOrGetRest(heldObj);
            dir.Run(heldObj, dir.PourTiltRoutine(heldObj, rest, duration));
        }

        private IEnumerator PourTiltRoutine(Transform t, RestPose rest, float dur)
        {
            dur = Mathf.Max(0.75f, dur);
            Quaternion startRot = rest.LocalRot;

            Camera cam = Camera.main;
            Vector3 fwd = cam != null ? cam.transform.forward : Vector3.forward;
            Vector3 right = cam != null ? cam.transform.right : Vector3.right;
            float handSign = GetHandMirrorSign(rest);
            Vector3 pourDirWorld = fwd * 0.82f - right * (0.58f * handSign);
            Quaternion tiltRot = ComputeMirroredTiltLocalRot(rest, pourDirWorld, 48f);

            float inT = dur * 0.30f;
            float outT = dur * 0.30f;
            float holdT = Mathf.Max(0.18f, dur - inT - outT);

            for (float e = 0f; e < inT; e += Time.deltaTime)
            {
                if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
                t.localRotation = Quaternion.Slerp(startRot, tiltRot, EaseOutCubic(e / inT));
                yield return null;
            }
            for (float e = 0f; e < holdT; e += Time.deltaTime)
            {
                if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
                t.localRotation = tiltRot * Quaternion.Euler(Mathf.Sin(e * 12f) * 1.8f, 0f, 0f);
                yield return null;
            }
            for (float e = 0f; e < outT; e += Time.deltaTime)
            {
                if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
                t.localRotation = Quaternion.Slerp(tiltRot, startRot, EaseInOutCubic(e / outT));
                yield return null;
            }
            RestoreRest(t, rest);
        }

        public static void PlayLiquidPourOverTarget(Transform source, Transform target, float duration = 1.05f, Action onPourPeak = null)
        {
            PlayPatilaPourOverCup(source, target, duration, onPourPeak);
        }

        public static void PlayPatilaPourOverCup(Transform patila, Transform cup, float duration = 1.35f, Action onPourPeak = null)
        {
            if (patila == null) return;
            if (cup == null)
            {
                PlayPourTilt(patila, duration);
                return;
            }
            var dir = Ensure();
            RestPose rest = dir.CaptureOrGetRest(patila);
            dir.Run(patila, dir.PatilaPourOverCupRoutine(patila, cup, rest, duration, onPourPeak));
        }

        private IEnumerator PatilaPourOverCupRoutine(Transform t, Transform cup, RestPose rest, float dur, Action onPourPeak)
        {
            Transform parent = rest.Parent;
            dur = Mathf.Max(1.05f, dur);
            float inT = dur * 0.31f;
            float outT = dur * 0.31f;
            float holdT = Mathf.Max(0.32f, dur - inT - outT);
            Quaternion startRot = rest.LocalRot;

            Vector3 restWorldPos = parent != null ? parent.TransformPoint(rest.LocalPos) : rest.LocalPos;
            Vector3 cupWorldAtStart = cup != null ? cup.position : restWorldPos;
            Vector3 toTarget = cupWorldAtStart - restWorldPos;
            toTarget.y = 0f;

            if (toTarget.sqrMagnitude < 0.0025f)
            {
                Camera cam = Camera.main;
                Vector3 fwd = cam != null ? cam.transform.forward : Vector3.forward;
                Vector3 right = cam != null ? cam.transform.right : Vector3.right;
                float handSign = GetHandMirrorSign(rest);
                toTarget = fwd * 0.78f - right * (0.62f * handSign);
                toTarget.y = 0f;
            }
            Vector3 pourDirWorld = toTarget.normalized;
            Quaternion tiltRot = ComputeMirroredTiltLocalRot(rest, pourDirWorld, 50f);

            Vector3 CupPourLocalPos()
            {
                Vector3 cupWorld = cup != null ? cup.position : t.position;
                Vector3 hoverWorld = cupWorld + Vector3.up * 0.22f - pourDirWorld * 0.065f;
                return parent != null ? parent.InverseTransformPoint(hoverWorld) : hoverWorld;
            }

            // 1. Arc smoothly up & over the target while tilting cleanly toward it
            for (float e = 0f; e < inT; e += Time.deltaTime)
            {
                if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
                float u = EaseOutCubic(e / inT);
                Vector3 targetLocal = CupPourLocalPos();
                Vector3 pos = Vector3.Lerp(rest.LocalPos, targetLocal, u);
                pos.y += Mathf.Sin(u * Mathf.PI) * 0.055f;
                t.localPosition = pos;
                t.localRotation = Quaternion.Slerp(startRot, tiltRot, u * 0.88f);
                yield return null;
            }

            if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
            onPourPeak?.Invoke();
            if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }

            // 2. Smooth pouring tilt hold with subtle natural wrist tremor
            for (float e = 0f; e < holdT; e += Time.deltaTime)
            {
                if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
                t.localPosition = CupPourLocalPos();
                float micro = Mathf.Sin(e * 14f) * 1.8f;
                t.localRotation = tiltRot * Quaternion.Euler(micro, 0f, 0f);
                yield return null;
            }

            if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
            // 3. Ease right back to rest pose in hand/on burner
            Vector3 returnFromPos = t.localPosition;
            Quaternion returnFromRot = t.localRotation;
            for (float e = 0f; e < outT; e += Time.deltaTime)
            {
                if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
                float u = EaseInOutCubic(e / outT);
                Vector3 pos = Vector3.Lerp(returnFromPos, rest.LocalPos, u);
                pos.y += Mathf.Sin(u * Mathf.PI) * 0.04f;
                t.localPosition = pos;
                t.localRotation = Quaternion.Slerp(returnFromRot, startRot, u);
                yield return null;
            }

            RestoreRest(t, rest);
        }

        // Contextual Channi -> Dustbin Empty: arcs over bin mouth, tilts upside-down, crisp double thak-thak tap!
        public static void PlayChanniEmptyOverBin(Transform channi, Transform bin, Action onDumpBeat = null)
        {
            if (channi == null) return;
            if (bin == null)
            {
                PlayChanniSmack(channi);
                return;
            }
            var dir = Ensure();
            RestPose rest = dir.CaptureOrGetRest(channi);
            dir.Run(channi, dir.ChanniEmptyOverBinRoutine(channi, bin, rest, onDumpBeat));
        }

        private IEnumerator ChanniEmptyOverBinRoutine(Transform t, Transform bin, RestPose rest, Action onDumpBeat)
        {
            Transform parent = rest.Parent;
            Vector3 BinMouthLocalPos()
            {
                Vector3 mouthWorld = t.position;
                if (bin != null)
                {
                    float topY = bin.position.y + 0.58f;
                    var col = bin.GetComponentInChildren<Collider>();
                    if (col != null)
                    {
                        topY = col.bounds.max.y;
                        mouthWorld = new Vector3(col.bounds.center.x, topY + 0.14f, col.bounds.center.z);
                    }
                    else
                    {
                        var rend = bin.GetComponentInChildren<Renderer>();
                        if (rend != null)
                        {
                            topY = rend.bounds.max.y;
                            mouthWorld = new Vector3(rend.bounds.center.x, topY + 0.14f, rend.bounds.center.z);
                        }
                        else
                        {
                            mouthWorld = new Vector3(bin.position.x, topY + 0.14f, bin.position.z);
                        }
                    }
                }
                return parent != null ? parent.InverseTransformPoint(mouthWorld) : mouthWorld;
            }

            Quaternion startRot = rest.LocalRot;
            Quaternion flipRot = startRot * Quaternion.Euler(162f, 0f, 14f);

            // 1. Arc to dustbin mouth while rotating upside-down
            const float moveInT = 0.42f;
            for (float e = 0f; e < moveInT; e += Time.deltaTime)
            {
                if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
                float u = EaseOutCubic(e / moveInT);
                Vector3 pos = Vector3.Lerp(rest.LocalPos, BinMouthLocalPos(), u);
                pos.y += Mathf.Sin(u * Mathf.PI) * 0.09f;
                t.localPosition = pos;
                t.localRotation = Quaternion.Slerp(startRot, flipRot, u);
                yield return null;
            }

            // 2. Two crisp *thak-thak* wrist taps to knock out spent leaves!
            if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
            onDumpBeat?.Invoke();
            if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
            for (int tap = 0; tap < 2; tap++)
            {
                Vector3 baseTapPos = BinMouthLocalPos();
                for (float e = 0f; e < 0.11f; e += Time.deltaTime)
                {
                    if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
                    float u = EaseInQuad(e / 0.11f);
                    t.localPosition = baseTapPos - Vector3.up * (0.028f * u);
                    yield return null;
                }
                for (float e = 0f; e < 0.15f; e += Time.deltaTime)
                {
                    if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
                    float u = EaseOutCubic(e / 0.15f);
                    t.localPosition = Vector3.Lerp(baseTapPos - Vector3.up * 0.028f, baseTapPos, u);
                    yield return null;
                }
            }

            if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
            // 3. Smoothly return back to hand/rest pose
            Vector3 fromPos = t.localPosition;
            Quaternion fromRot = t.localRotation;
            const float moveOutT = 0.42f;
            for (float e = 0f; e < moveOutT; e += Time.deltaTime)
            {
                if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
                float u = EaseInOutCubic(e / moveOutT);
                Vector3 pos = Vector3.Lerp(fromPos, rest.LocalPos, u);
                pos.y += Mathf.Sin(u * Mathf.PI) * 0.06f;
                t.localPosition = pos;
                t.localRotation = Quaternion.Slerp(fromRot, startRot, u);
                yield return null;
            }

            RestoreRest(t, rest);
        }

        // FP-04: Mortar & Pestle fast rhythmic crushing
        public static void PlayMortarCrush(Transform pestle, int strikes = 1)
        {
            if (pestle == null) return;
            int clamped = Mathf.Clamp(strikes, 1, 5);
            var dir = Ensure();
            RestPose rest = dir.CaptureOrGetRest(pestle);
            dir.Run(pestle, dir.MortarCrushRoutine(pestle, rest, clamped));
        }

        private IEnumerator MortarCrushRoutine(Transform t, RestPose rest, int strikes)
        {
            Vector3 basePos = rest.LocalPos;
            Quaternion baseRot = rest.LocalRot;
            Vector3 baseScale = rest.LocalScale;

            for (int s = 0; s < strikes; s++)
            {
                float liftH = s == strikes - 1 ? 0.068f : 0.052f;
                float upT = 0.095f;
                float downT = 0.055f;
                float recT = 0.085f;
                float twist = (s % 2 == 0 ? 1f : -1f) * 8f;

                for (float e = 0f; e < upT; e += Time.deltaTime)
                {
                    if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
                    float u = EaseOutCubic(e / upT);
                    t.localPosition = basePos + Vector3.up * (liftH * u);
                    t.localRotation = baseRot * Quaternion.Euler(-5f * u, twist * u, 0f);
                    t.localScale = baseScale;
                    yield return null;
                }
                for (float e = 0f; e < downT; e += Time.deltaTime)
                {
                    if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
                    float u = EaseInQuad(e / downT);
                    t.localPosition = Vector3.Lerp(basePos + Vector3.up * liftH, basePos - Vector3.up * 0.016f, u);
                    t.localRotation = baseRot * Quaternion.Euler(Mathf.Lerp(-5f, 4f, u), twist * (1f - u), 0f);
                    t.localScale = new Vector3(
                        baseScale.x * (1f + 0.10f * u),
                        baseScale.y * (1f - 0.10f * u),
                        baseScale.z * (1f + 0.10f * u));
                    yield return null;
                }
                for (float e = 0f; e < recT; e += Time.deltaTime)
                {
                    if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
                    float u = EaseOutCubic(e / recT);
                    t.localPosition = Vector3.Lerp(basePos - Vector3.up * 0.016f, basePos, u);
                    t.localRotation = Quaternion.Slerp(baseRot * Quaternion.Euler(4f, 0f, 0f), baseRot, u);
                    t.localScale = Vector3.Lerp(
                        new Vector3(baseScale.x * 1.10f, baseScale.y * 0.90f, baseScale.z * 1.10f),
                        baseScale, u);
                    yield return null;
                }
            }

            RestoreRest(t, rest);
        }

        // FP-05: Lighter Spark Recoil + amber spark flash
        public static void PlayLighterSpark(Transform lighter, Vector3 sparkWorldPos)
        {
            if (lighter != null)
            {
                var dir = Ensure();
                RestPose rest = dir.CaptureOrGetRest(lighter);
                dir.Run(lighter, dir.RecoilRoutine(lighter, rest, new Vector3(-18f, 0f, 0f), 0.24f));
            }

            var sparkGo = new GameObject("LighterSpark");
            sparkGo.transform.position = sparkWorldPos;
            var l = sparkGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.72f, 0.22f);
            l.range = 0.85f;
            l.intensity = 1.6f;
            Destroy(sparkGo, 0.11f);
        }

        // FP-06: Channi Strain gentle tremble
        public static void PlayChanniStrain(Transform channi, float duration = 0.55f)
        {
            if (channi == null) return;
            var dir = Ensure();
            RestPose rest = dir.CaptureOrGetRest(channi);
            dir.Run(channi, dir.ShakeRoutine(channi, rest, 0.006f, duration));
        }

        // FP-07: Channi Rim Smack (2 rapid downward taps)
        public static void PlayChanniSmack(Transform channi)
        {
            if (channi == null) return;
            var dir = Ensure();
            RestPose rest = dir.CaptureOrGetRest(channi);
            dir.Run(channi, dir.DoubleTapRoutine(channi, rest));
        }

        // FP-09: Patila elliptical stir swirl
        public static void PlayStirSwirl(Transform tool, float duration = 0.8f)
        {
            if (tool == null) return;
            var dir = Ensure();
            RestPose rest = dir.CaptureOrGetRest(tool);
            dir.Run(tool, dir.SwirlRoutine(tool, rest, duration));
        }

        // Rest-pose-safe squash & stretch (volume-preserving damped elastic pop)
        public static void PlaySquashStretch(Transform target, float strength = 0.16f, float duration = 0.24f)
        {
            if (target == null) return;
            var dir = Ensure();
            RestPose rest = dir.CaptureOrGetRest(target);
            dir.Run(target, dir.SquashStretchRoutine(target, rest, Mathf.Clamp(strength, 0.01f, 0.55f), Mathf.Max(0.06f, duration)));
        }

        private IEnumerator SquashStretchRoutine(Transform t, RestPose rest, float strength, float dur)
        {
            Vector3 baseScale = rest.LocalScale;
            for (float e = 0f; e < dur; e += Time.unscaledDeltaTime)
            {
                if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
                float u = Mathf.Clamp01(e / dur);
                float wave = Mathf.Cos(u * Mathf.PI * 2.5f) * Mathf.Exp(-u * 4.5f) * strength;
                float sy = Mathf.Max(0.55f, 1f + wave);
                float sxz = Mathf.Sqrt(1f / sy);
                t.localScale = new Vector3(baseScale.x * sxz, baseScale.y * sy, baseScale.z * sxz);
                yield return null;
            }
            RestoreRest(t, rest);
        }

        // FP-11: Cup Stack Snap-Bounce settle
        public static void PlaySnapBounce(Transform target)
        {
            if (target == null) return;
            var dir = Ensure();
            RestPose rest = dir.CaptureOrGetRest(target);
            dir.Run(target, dir.SnapBounceRoutine(target, rest));
        }

        // FP-12: Broom Sweep left-right arc
        public static void PlayBroomSweep(Transform broom)
        {
            if (broom == null) return;
            var dir = Ensure();
            RestPose rest = dir.CaptureOrGetRest(broom);
            dir.Run(broom, dir.RecoilRoutine(broom, rest, new Vector3(0f, 0f, 22f), 0.42f));
        }

        // FP-13: Broom Swing Attack
        public static void PlayBroomSwing(Transform broom)
        {
            if (broom == null) return;
            var dir = Ensure();
            RestPose rest = dir.CaptureOrGetRest(broom);
            dir.Run(broom, dir.RecoilRoutine(broom, rest, new Vector3(28f, -45f, 18f), 0.34f));
        }

        // FP-14: Hose continuous recoil jitter
        public static void ApplyHoseRecoil(Transform hose)
        {
            if (hose == null) return;
            var dir = Ensure();
            RestPose rest = dir.CaptureOrGetRest(hose);
            hose.localPosition = rest.LocalPos + new Vector3(
                Mathf.Sin(Time.time * 42f) * 0.0012f,
                Mathf.Cos(Time.time * 36f) * 0.0012f, 0f);
        }

        private IEnumerator RecoilRoutine(Transform t, RestPose rest, Vector3 punchEuler, float dur)
        {
            Quaternion start = rest.LocalRot;
            Quaternion target = start * Quaternion.Euler(punchEuler);
            float half = dur * 0.38f;
            for (float e = 0f; e < half; e += Time.deltaTime)
            {
                if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
                t.localRotation = Quaternion.Slerp(start, target, EaseOutCubic(e / half));
                yield return null;
            }
            for (float e = 0f; e < dur - half; e += Time.deltaTime)
            {
                if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
                t.localRotation = Quaternion.Slerp(target, start, EaseInOutCubic(e / (dur - half)));
                yield return null;
            }
            RestoreRest(t, rest);
        }

        private IEnumerator ShakeRoutine(Transform t, RestPose rest, float amp, float dur)
        {
            Vector3 start = rest.LocalPos;
            for (float e = 0f; e < dur; e += Time.deltaTime)
            {
                if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
                t.localPosition = start + new Vector3(Mathf.Sin(e * 46f) * amp, Mathf.Cos(e * 38f) * amp * 0.5f, 0f);
                yield return null;
            }
            RestoreRest(t, rest);
        }

        private IEnumerator DoubleTapRoutine(Transform t, RestPose rest)
        {
            Vector3 start = rest.LocalPos;
            for (int tap = 0; tap < 2; tap++)
            {
                for (float e = 0f; e < 0.065f; e += Time.deltaTime)
                {
                    if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
                    t.localPosition = start - Vector3.up * (0.042f * EaseInQuad(e / 0.065f));
                    yield return null;
                }
                for (float e = 0f; e < 0.095f; e += Time.deltaTime)
                {
                    if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
                    t.localPosition = Vector3.Lerp(start - Vector3.up * 0.042f, start, EaseOutCubic(e / 0.095f));
                    yield return null;
                }
            }
            RestoreRest(t, rest);
        }

        private IEnumerator SwirlRoutine(Transform t, RestPose rest, float dur)
        {
            Vector3 start = rest.LocalPos;
            for (float e = 0f; e < dur; e += Time.deltaTime)
            {
                if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
                float ang = (e / dur) * Mathf.PI * 4f;
                t.localPosition = start + new Vector3(Mathf.Cos(ang) * 0.032f, 0f, Mathf.Sin(ang) * 0.024f);
                yield return null;
            }
            RestoreRest(t, rest);
        }

        private IEnumerator SnapBounceRoutine(Transform t, RestPose rest)
        {
            Vector3 baseScale = rest.LocalScale;
            for (float e = 0f; e < 0.08f; e += Time.deltaTime)
            {
                if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
                float u = EaseOutCubic(e / 0.08f);
                t.localScale = baseScale * Mathf.Lerp(0.92f, 1.09f, u);
                yield return null;
            }
            for (float e = 0f; e < 0.13f; e += Time.deltaTime)
            {
                if (!IsPoseValid(t, rest)) { CancelActivePose(t, rest); yield break; }
                t.localScale = baseScale * Mathf.Lerp(1.09f, 1.0f, EaseInOutCubic(e / 0.13f));
                yield return null;
            }
            RestoreRest(t, rest);
        }
    }
}
