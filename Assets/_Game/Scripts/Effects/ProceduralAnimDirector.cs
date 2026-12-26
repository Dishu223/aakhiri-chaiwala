using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.Effects
{
    /// <summary>
    /// Lightweight, zero-GC procedural animation helper powering all P0/selected FP animations:
    /// FP-01 (Pour Tilt), FP-04 (Mortar Crush), FP-05 (Lighter Spark), FP-06 (Channi Strain),
    /// FP-07 (Channi Smack), FP-09 (Patila Stir), FP-11 (Cup Snap Bounce),
    /// FP-12 (Broom Sweep), FP-13 (Broom Bonk Swing), FP-14 (Hose Recoil).
    /// </summary>
    public class ProceduralAnimDirector : MonoBehaviour
    {
        public static ProceduralAnimDirector Instance { get; private set; }

        private readonly Dictionary<Transform, Coroutine> _active = new Dictionary<Transform, Coroutine>();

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

        private void Run(Transform target, IEnumerator routine)
        {
            if (target == null) return;
            if (_active.TryGetValue(target, out var prev) && prev != null)
                StopCoroutine(prev);
            _active[target] = StartCoroutine(routine);
        }

        // FP-01: Pour Liquid (tilt-in -> pour hold -> recover)
        public static void PlayPourTilt(Transform heldObj, float duration = 0.65f)
        {
            if (heldObj == null) return;
            Ensure().Run(heldObj, PourTiltRoutine(heldObj, duration));
        }

        private static IEnumerator PourTiltRoutine(Transform t, float dur)
        {
            Quaternion startRot = t.localRotation;
            Quaternion tiltRot = startRot * Quaternion.Euler(36f, 0f, -28f);
            float inT = 0.22f, outT = 0.20f, holdT = Mathf.Max(0.1f, dur - inT - outT);
            for (float e = 0f; e < inT; e += Time.deltaTime)
            {
                if (t == null) yield break;
                t.localRotation = Quaternion.Slerp(startRot, tiltRot, Mathf.SmoothStep(0f, 1f, e / inT));
                yield return null;
            }
            for (float e = 0f; e < holdT; e += Time.deltaTime)
            {
                if (t == null) yield break;
                t.localRotation = tiltRot * Quaternion.Euler(Mathf.Sin(e * 18f) * 2.5f, 0f, 0f);
                yield return null;
            }
            for (float e = 0f; e < outT; e += Time.deltaTime)
            {
                if (t == null) yield break;
                t.localRotation = Quaternion.Slerp(tiltRot, startRot, Mathf.SmoothStep(0f, 1f, e / outT));
                yield return null;
            }
            if (t != null) t.localRotation = startRot;
        }

        // FP-04: Mortar & Pestle Crush (raise -> impact squash -> rebound)
        public static void PlayMortarCrush(Transform pestle)
        {
            if (pestle == null) return;
            Ensure().Run(pestle, MortarCrushRoutine(pestle));
        }

        private static IEnumerator MortarCrushRoutine(Transform t)
        {
            Vector3 basePos = t.localPosition;
            Vector3 baseScale = t.localScale;
            for (float e = 0f; e < 0.14f; e += Time.deltaTime)
            {
                if (t == null) yield break;
                t.localPosition = basePos + Vector3.up * (0.055f * (e / 0.14f));
                yield return null;
            }
            for (float e = 0f; e < 0.08f; e += Time.deltaTime)
            {
                if (t == null) yield break;
                float u = e / 0.08f;
                t.localPosition = Vector3.Lerp(basePos + Vector3.up * 0.055f, basePos - Vector3.up * 0.015f, u);
                t.localScale = new Vector3(baseScale.x * (1f + 0.12f * u), baseScale.y * (1f - 0.12f * u), baseScale.z * (1f + 0.12f * u));
                yield return null;
            }
            for (float e = 0f; e < 0.16f; e += Time.deltaTime)
            {
                if (t == null) yield break;
                float u = Mathf.SmoothStep(0f, 1f, e / 0.16f);
                t.localPosition = Vector3.Lerp(basePos - Vector3.up * 0.015f, basePos, u);
                t.localScale = Vector3.Lerp(t.localScale, baseScale, u);
                yield return null;
            }
            if (t != null) { t.localPosition = basePos; t.localScale = baseScale; }
        }

        // FP-05: Lighter Spark Recoil + amber spark flash
        public static void PlayLighterSpark(Transform lighter, Vector3 sparkWorldPos)
        {
            if (lighter != null)
                Ensure().Run(lighter, RecoilRoutine(lighter, new Vector3(-18f, 0f, 0f), 0.24f));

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
            Ensure().Run(channi, ShakeRoutine(channi, 0.008f, duration));
        }

        // FP-07: Channi Rim Smack (2 rapid downward taps)
        public static void PlayChanniSmack(Transform channi)
        {
            if (channi == null) return;
            Ensure().Run(channi, DoubleTapRoutine(channi));
        }

        // FP-09: Patila elliptical stir swirl
        public static void PlayStirSwirl(Transform tool, float duration = 0.8f)
        {
            if (tool == null) return;
            Ensure().Run(tool, SwirlRoutine(tool, duration));
        }

        // FP-11: Cup Stack Snap-Bounce settle (1.12x -> 1.0x)
        public static void PlaySnapBounce(Transform target)
        {
            if (target == null) return;
            Ensure().Run(target, SnapBounceRoutine(target));
        }

        // FP-12: Broom Sweep left-right arc
        public static void PlayBroomSweep(Transform broom)
        {
            if (broom == null) return;
            Ensure().Run(broom, RecoilRoutine(broom, new Vector3(0f, 0f, 22f), 0.42f));
        }

        // FP-13: Broom Swing Attack (windup -> whip -> settle)
        public static void PlayBroomSwing(Transform broom)
        {
            if (broom == null) return;
            Ensure().Run(broom, RecoilRoutine(broom, new Vector3(28f, -45f, 18f), 0.34f));
        }

        // FP-14: Hose continuous recoil jitter
        public static void ApplyHoseRecoil(Transform hose)
        {
            if (hose == null) return;
            hose.localPosition += new Vector3(
                Mathf.Sin(Time.time * 42f) * 0.0012f,
                Mathf.Cos(Time.time * 36f) * 0.0012f, 0f);
        }

        private static IEnumerator RecoilRoutine(Transform t, Vector3 punchEuler, float dur)
        {
            Quaternion start = t.localRotation;
            Quaternion target = start * Quaternion.Euler(punchEuler);
            float half = dur * 0.4f;
            for (float e = 0f; e < half; e += Time.deltaTime)
            {
                if (t == null) yield break;
                t.localRotation = Quaternion.Slerp(start, target, e / half);
                yield return null;
            }
            for (float e = 0f; e < dur - half; e += Time.deltaTime)
            {
                if (t == null) yield break;
                t.localRotation = Quaternion.Slerp(target, start, Mathf.SmoothStep(0f, 1f, e / (dur - half)));
                yield return null;
            }
            if (t != null) t.localRotation = start;
        }

        private static IEnumerator ShakeRoutine(Transform t, float amp, float dur)
        {
            Vector3 start = t.localPosition;
            for (float e = 0f; e < dur; e += Time.deltaTime)
            {
                if (t == null) yield break;
                t.localPosition = start + new Vector3(Mathf.Sin(e * 48f) * amp, Mathf.Cos(e * 40f) * amp * 0.5f, 0f);
                yield return null;
            }
            if (t != null) t.localPosition = start;
        }

        private static IEnumerator DoubleTapRoutine(Transform t)
        {
            Vector3 start = t.localPosition;
            for (int tap = 0; tap < 2; tap++)
            {
                for (float e = 0f; e < 0.08f; e += Time.deltaTime)
                {
                    if (t == null) yield break;
                    t.localPosition = start - Vector3.up * (0.04f * (e / 0.08f));
                    yield return null;
                }
                for (float e = 0f; e < 0.10f; e += Time.deltaTime)
                {
                    if (t == null) yield break;
                    t.localPosition = Vector3.Lerp(start - Vector3.up * 0.04f, start, e / 0.10f);
                    yield return null;
                }
            }
            if (t != null) t.localPosition = start;
        }

        private static IEnumerator SwirlRoutine(Transform t, float dur)
        {
            Vector3 start = t.localPosition;
            for (float e = 0f; e < dur; e += Time.deltaTime)
            {
                if (t == null) yield break;
                float ang = (e / dur) * Mathf.PI * 4f;
                t.localPosition = start + new Vector3(Mathf.Cos(ang) * 0.032f, 0f, Mathf.Sin(ang) * 0.024f);
                yield return null;
            }
            if (t != null) t.localPosition = start;
        }

        private static IEnumerator SnapBounceRoutine(Transform t)
        {
            Vector3 baseScale = t.localScale;
            for (float e = 0f; e < 0.10f; e += Time.deltaTime)
            {
                if (t == null) yield break;
                float u = e / 0.10f;
                t.localScale = baseScale * Mathf.Lerp(0.88f, 1.12f, u);
                yield return null;
            }
            for (float e = 0f; e < 0.14f; e += Time.deltaTime)
            {
                if (t == null) yield break;
                t.localScale = baseScale * Mathf.Lerp(1.12f, 1.0f, Mathf.SmoothStep(0f, 1f, e / 0.14f));
                yield return null;
            }
            if (t != null) t.localScale = baseScale;
        }

        private readonly Dictionary<Transform, Vector3> _baseScales = new Dictionary<Transform, Vector3>();

        public static void PlaySquashStretch(Transform target, float strength = 0.16f, float duration = 0.24f)
        {
            if (target == null) return;
            var dir = Ensure();
            if (!dir._baseScales.TryGetValue(target, out Vector3 baseScale) || baseScale == Vector3.zero)
            {
                baseScale = target.localScale;
                dir._baseScales[target] = baseScale;
            }
            dir.Run(target, SquashStretchRoutine(target, baseScale, strength, duration));
        }

        private static System.Collections.IEnumerator SquashStretchRoutine(Transform t, Vector3 baseScale, float strength, float dur)
        {
            for (float e = 0f; e < dur; e += Time.unscaledDeltaTime)
            {
                if (t == null) yield break;
                float u = e / dur;
                float wave = Mathf.Cos(u * Mathf.PI * 2.5f) * Mathf.Exp(-u * 4.5f) * strength;
                float sy = Mathf.Max(0.75f, 1f + wave);
                float sxz = 1f / Mathf.Sqrt(sy);
                t.localScale = new Vector3(baseScale.x * sxz, baseScale.y * sy, baseScale.z * sxz);
                yield return null;
            }
            if (t != null) t.localScale = baseScale;
        }
    }
}
