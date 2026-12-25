using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ChaiThela.Core;

namespace ChaiThela.UI
{
    /// <summary>
    /// Centralized Game Juice system:
    /// - Floating bouncy money/action popups (+₹25, +₹10 TIP!, KADAK!, Crushed!)
    /// - Subtle camera micro-shake on hits, mortar crushes, boil-overs, and big tips
    /// - Gold coin & sparkle 3D particle bursts!
    /// </summary>
    public class GameJuiceFX : MonoBehaviour
    {
        public static GameJuiceFX Instance { get; private set; }

        private struct FloatBadge
        {
            public RectTransform Rt;
            public Text Txt;
            public CanvasGroup Group;
            public Vector2 StartPos;
            public float Age;
            public float Duration;
        }

        private readonly List<FloatBadge> _popups = new List<FloatBadge>();
        private RectTransform _popupLayer;
        private ParticleSystem _sparkleBurst;
        private float _shakeTime;
        private float _shakeAmp;
        private Transform _camTransform;
        private Vector3 _camBaseLocalPos;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            BuildSparkleBurst();
            EnsurePopupLayer();
            var cam = Camera.main;
            if (cam != null)
            {
                _camTransform = cam.transform;
                _camBaseLocalPos = _camTransform.localPosition;
            }
        }

        private void BuildSparkleBurst()
        {
            var go = new GameObject("JuiceSparkleBurst");
            go.transform.SetParent(transform, false);
            _sparkleBurst = go.AddComponent<ParticleSystem>();
            var main = _sparkleBurst.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
            main.gravityModifier = 0.7f;
            main.startColor = GamePalette.Marigold;
            var em = _sparkleBurst.emission;
            em.rateOverTime = 0;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });
            var sh = _sparkleBurst.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.18f;
            _sparkleBurst.GetComponent<ParticleSystemRenderer>().material = ParticleTextureFactory.GetSpiceDustMaterial();
        }

        private void EnsurePopupLayer()
        {
            if (_popupLayer != null) return;
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;
            var go = new GameObject("JuicePopupLayer", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            _popupLayer = go.GetComponent<RectTransform>();
            _popupLayer.anchorMin = Vector2.zero;
            _popupLayer.anchorMax = Vector2.one;
            _popupLayer.offsetMin = Vector2.zero;
            _popupLayer.offsetMax = Vector2.zero;
        }

        public void SpawnFloatingText(string text, Color color, Vector2? offsetFromCenter = null, int fontSize = 24)
        {
            EnsurePopupLayer();
            if (_popupLayer == null) return;

            var go = new GameObject("FloatPopup", typeof(RectTransform), typeof(Text), typeof(CanvasGroup));
            go.transform.SetParent(_popupLayer, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            Vector2 start = offsetFromCenter ?? new Vector2(Random.Range(-70f, 70f), Random.Range(20f, 65f));
            rt.anchoredPosition = start;
            rt.sizeDelta = new Vector2(280, 48);

            var t = go.GetComponent<Text>();
            t.font = UIThemeFactory.GetFont();
            t.text = text;
            t.fontSize = fontSize;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = color;
            t.raycastTarget = false;

            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0.08f, 0.04f, 0.02f, 0.85f);
            sh.effectDistance = new Vector2(1.5f, -2f);

            _popups.Add(new FloatBadge
            {
                Rt = rt,
                Txt = t,
                Group = go.GetComponent<CanvasGroup>(),
                StartPos = start,
                Age = 0f,
                Duration = 1.15f
            });
        }

        public void BurstGoldAt(Vector3 worldPos)
        {
            if (_sparkleBurst == null) return;
            _sparkleBurst.transform.position = worldPos;
            _sparkleBurst.Play();
        }

        public void Shake(float amplitude = 0.045f, float duration = 0.16f)
        {
            _shakeAmp = Mathf.Max(_shakeAmp, amplitude);
            _shakeTime = Mathf.Max(_shakeTime, duration);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                var p = _popups[i];
                p.Age += dt;
                float u = Mathf.Clamp01(p.Age / p.Duration);
                if (p.Rt != null)
                {
                    float rise = (1f - Mathf.Pow(1f - u, 3f)) * 96f;
                    p.Rt.anchoredPosition = p.StartPos + new Vector2(0f, rise);
                    float pop = u < 0.14f ? Mathf.Lerp(0.45f, 1.24f, u / 0.14f) : Mathf.Lerp(1.24f, 1.0f, Mathf.Clamp01((u - 0.14f) / 0.2f));
                    p.Rt.localScale = Vector3.one * pop;
                }
                if (p.Group != null)
                    p.Group.alpha = u < 0.65f ? 1f : Mathf.Lerp(1f, 0f, (u - 0.65f) / 0.35f);

                if (p.Age >= p.Duration)
                {
                    if (p.Rt != null) Destroy(p.Rt.gameObject);
                    _popups.RemoveAt(i);
                }
                else
                {
                    _popups[i] = p;
                }
            }

            if (_camTransform != null)
            {
                if (_shakeTime > 0f)
                {
                    _shakeTime -= dt;
                    Vector3 j = Random.insideUnitSphere * _shakeAmp * Mathf.Clamp01(_shakeTime / 0.18f);
                    _camTransform.localPosition = _camBaseLocalPos + j;
                    if (_shakeTime <= 0f)
                    {
                        _shakeAmp = 0f;
                        _camTransform.localPosition = _camBaseLocalPos;
                    }
                }
            }
        }
    }
}
