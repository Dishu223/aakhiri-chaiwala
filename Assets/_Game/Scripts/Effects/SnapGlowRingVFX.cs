using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;

namespace ChaiThela.Effects
{
    /// <summary>
    /// Renders an eye-catching pulsing additive Marigold glow ring on the active magnetic shelf slot
    /// plus a crisp expanding confirmation ring pulse whenever an item snaps cleanly into place!
    /// </summary>
    public class SnapGlowRingVFX : MonoBehaviour
    {
        public static SnapGlowRingVFX Instance { get; private set; }

        private Transform _hoverRing;
        private Material _hoverMat;

        private struct PulseRing
        {
            public Transform Tr;
            public Material Mat;
            public Color BaseCol;
            public float Age;
            public float Dur;
            public float BaseScale;
        }
        private readonly List<PulseRing> _pulses = new List<PulseRing>(6);

        private static SnapGlowRingVFX Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("_SnapGlowRingVFX");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<SnapGlowRingVFX>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _hoverRing = CreateRingQuad("HoverSnapRing", out _hoverMat);
            _hoverRing.gameObject.SetActive(false);
        }

        private Transform CreateRingQuad(string name, out Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            mat = new Material(ParticleTextureFactory.GetRingGlowAdditiveMaterial());
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        public static void ShowHoverRing(Vector3 worldPos, float diameter, Color color)
        {
            var inst = Ensure();
            inst._hoverRing.gameObject.SetActive(true);
            inst._hoverRing.position = worldPos + Vector3.up * 0.012f;
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 7f) * 0.08f;
            inst._hoverRing.localScale = Vector3.one * (diameter * pulse);
            if (inst._hoverMat != null && inst._hoverMat.HasProperty("_BaseColor"))
            {
                color.a = 0.72f + Mathf.Sin(Time.unscaledTime * 7f) * 0.18f;
                inst._hoverMat.SetColor("_BaseColor", color);
            }
        }

        public static void HideHoverRing()
        {
            if (Instance != null && Instance._hoverRing != null && Instance._hoverRing.gameObject.activeSelf)
                Instance._hoverRing.gameObject.SetActive(false);
        }

        public static void PlaySnapLockPulse(Vector3 worldPos, Color color, float baseDiameter = 0.28f)
        {
            var inst = Ensure();
            var tr = inst.CreateRingQuad("SnapLockPulse", out var mat);
            tr.position = worldPos + Vector3.up * 0.015f;
            tr.localScale = Vector3.one * baseDiameter;
            inst._pulses.Add(new PulseRing { Tr = tr, Mat = mat, BaseCol = color, Age = 0f, Dur = 0.30f, BaseScale = baseDiameter });
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = _pulses.Count - 1; i >= 0; i--)
            {
                var p = _pulses[i];
                p.Age += dt;
                float u = Mathf.Clamp01(p.Age / p.Dur);
                if (p.Tr != null)
                {
                    p.Tr.localScale = Vector3.one * Mathf.Lerp(p.BaseScale, p.BaseScale * 2.25f, 1f - (1f - u) * (1f - u));
                    var c = p.BaseCol; c.a = Mathf.Lerp(0.95f, 0f, u);
                    if (p.Mat != null && p.Mat.HasProperty("_BaseColor")) p.Mat.SetColor("_BaseColor", c);
                }
                if (u >= 1f)
                {
                    if (p.Tr != null) Destroy(p.Tr.gameObject);
                    if (p.Mat != null) Destroy(p.Mat);
                    _pulses.RemoveAt(i);
                }
                else _pulses[i] = p;
            }
        }
    }
}
