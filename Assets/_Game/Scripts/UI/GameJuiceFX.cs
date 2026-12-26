using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ChaiThela.Core;
using ChaiThela.Audio;
using ChaiThela.Gameplay;

namespace ChaiThela.UI
{
    /// <summary>
    /// AAA-Indie Game Juice Director for Aakhiri Chai:
    /// - Pooled Gold Sparkle Bursts + Brass Coin Fountains (SpawnCoinFountain)
    /// - Micro-Hitstop (Hitstop) + Additive Delta Camera Shake + FOV Punch
    /// - Warm Marigold / Brass / Crimson Screen-Edge Vignette Pulses (PulseEdgeFlash)
    /// - Escalating Chai Combo Streak HUD Badge (GARAM -> KADAK -> USTAD STREAK!)
    /// - Pooled Floating Popups (zero GC spikes during rush hour)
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

        private readonly List<FloatBadge> _popups = new List<FloatBadge>(16);
        private readonly Stack<FloatBadge> _pool = new Stack<FloatBadge>(16);
        private RectTransform _popupLayer;

        private ParticleSystem[] _sparklePool;
        private int _sparkleIdx;
        private ParticleSystem[] _coinPool;
        private int _coinIdx;

        private float _shakeTime;
        private float _shakeAmp;
        private Transform _camTransform;
        private Vector3 _lastShakeOffset;

        private Coroutine _hitstopRoutine;
        private Image _vignetteImg;
        private float _flashAge, _flashDur, _flashMaxAlpha;

        public int ComboCount { get; private set; }
        public float ComboWindowSeconds = 28f;
        private float _comboTimer;
        private RectTransform _comboBadgeRt;
        private Text _comboBadgeText;
        private Image _comboBadgeBg;
        private float _comboPopAge = 1f;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnDisable()
        {
            if (_hitstopRoutine != null) { Time.timeScale = 1f; _hitstopRoutine = null; }
        }

        private void OnDestroy()
        {
            if (_camTransform != null && _lastShakeOffset != Vector3.zero)
            {
                _camTransform.localPosition -= _lastShakeOffset;
                _lastShakeOffset = Vector3.zero;
            }
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            BuildVfxPools();
            EnsurePopupLayer();
            var cam = Camera.main;
            if (cam != null) _camTransform = cam.transform;
        }

        private void BuildVfxPools()
        {
            _sparklePool = new ParticleSystem[4];
            for (int i = 0; i < _sparklePool.Length; i++)
                _sparklePool[i] = CreateSparklePS($"JuiceSparkle_{i}");

            _coinPool = new ParticleSystem[2];
            for (int i = 0; i < _coinPool.Length; i++)
                _coinPool[i] = CreateCoinFountainPS($"JuiceCoins_{i}");
        }

        private ParticleSystem CreateSparklePS(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false; main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.78f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.13f);
            main.gravityModifier = 0.65f;
            main.startColor = GamePalette.Marigold;
            var em = ps.emission;
            em.rateOverTime = 0;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.16f;
            var pr = ps.GetComponent<ParticleSystemRenderer>();
            pr.material = ParticleTextureFactory.GetFireflyAdditiveMaterial();
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;
            return ps;
        }

        private ParticleSystem CreateCoinFountainPS(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false; main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.05f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.0f, 3.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.11f);
            main.gravityModifier = 2.1f;
            main.startColor = GamePalette.DiwaliWarm;
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
            var em = ps.emission;
            em.rateOverTime = 0;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 24f;
            sh.radius = 0.08f;
            var pr = ps.GetComponent<ParticleSystemRenderer>();
            pr.material = ParticleTextureFactory.GetCoinMaterial();
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;
            return ps;
        }

        private void EnsurePopupLayer()
        {
            if (_popupLayer != null) return;
            Canvas canvas = PrototypeUIController.Instance != null
                ? PrototypeUIController.Instance.GetComponentInParent<Canvas>()
                : null;
            if (canvas == null) canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;
            var go = new GameObject("JuicePopupLayer", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            _popupLayer = go.GetComponent<RectTransform>();
            _popupLayer.anchorMin = Vector2.zero; _popupLayer.anchorMax = Vector2.one;
            _popupLayer.offsetMin = Vector2.zero; _popupLayer.offsetMax = Vector2.zero;
        }

        private void EnsureVignetteOverlay()
        {
            EnsurePopupLayer();
            if (_vignetteImg != null || _popupLayer == null) return;
            var go = new GameObject("JuiceEdgeVignette", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_popupLayer, false);
            go.transform.SetAsFirstSibling();
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            _vignetteImg = go.GetComponent<Image>();
            _vignetteImg.sprite = UIThemeFactory.GetVignetteSprite(128);
            _vignetteImg.color = new Color(1f, 0.8f, 0.3f, 0f);
            _vignetteImg.raycastTarget = false;
        }

        private void EnsureComboBadge()
        {
            EnsurePopupLayer();
            if (_comboBadgeRt != null || _popupLayer == null) return;
            _comboBadgeRt = UIThemeFactory.CreatePanel(
                "ComboStreakBadge", _popupLayer, GamePalette.UiEspresso,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -72f), new Vector2(210f, 36f), withShadow: true, radius: 14);
            _comboBadgeBg = _comboBadgeRt.GetComponent<Image>();
            UIThemeFactory.AddBrassBorder(_comboBadgeRt, GamePalette.UiBrass, 2.2f, 14);
            _comboBadgeText = UIThemeFactory.CreateText("ComboText", _comboBadgeRt, "2× GARAM!", 15, GamePalette.UiEspresso, TextAnchor.MiddleCenter, FontStyle.Bold);
            _comboBadgeRt.gameObject.SetActive(false);
        }

        private FloatBadge RentBadge()
        {
            while (_pool.Count > 0)
            {
                var reused = _pool.Pop();
                if (reused.Rt != null)
                {
                    reused.Rt.gameObject.SetActive(true);
                    reused.Rt.SetAsLastSibling();
                    return reused;
                }
            }
            var go = new GameObject("FloatPopup", typeof(RectTransform), typeof(Text), typeof(CanvasGroup));
            go.transform.SetParent(_popupLayer, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(320, 52);
            var t = go.GetComponent<Text>();
            t.font = UIThemeFactory.GetFont();
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0.08f, 0.04f, 0.02f, 0.85f);
            sh.effectDistance = new Vector2(1.5f, -2f);
            return new FloatBadge { Rt = rt, Txt = t, Group = go.GetComponent<CanvasGroup>() };
        }

        public void SpawnFloatingText(string text, Color color, Vector2? offsetFromCenter = null, int fontSize = 24)
        {
            EnsurePopupLayer();
            if (_popupLayer == null) return;
            var badge = RentBadge();
            Vector2 start = offsetFromCenter ?? new Vector2(Random.Range(-70f, 70f), Random.Range(20f, 65f));
            badge.Rt.anchoredPosition = start;
            badge.Rt.localScale = Vector3.one;
            badge.Txt.text = text;
            badge.Txt.fontSize = fontSize;
            badge.Txt.color = color;
            badge.Group.alpha = 1f;
            badge.StartPos = start;
            badge.Age = 0f;
            badge.Duration = 1.2f;
            _popups.Add(badge);
        }

        public void BurstGoldAt(Vector3 worldPos)
        {
            if (_sparklePool == null || _sparklePool.Length == 0) return;
            var ps = _sparklePool[_sparkleIdx];
            _sparkleIdx = (_sparkleIdx + 1) % _sparklePool.Length;
            if (ps == null) return;
            ps.transform.position = worldPos;
            ps.Play();
        }

        public void SpawnCoinFountain(Vector3 worldPos, int coinCount = 12)
        {
            if (_coinPool == null || _coinPool.Length == 0) return;
            var ps = _coinPool[_coinIdx];
            _coinIdx = (_coinIdx + 1) % _coinPool.Length;
            if (ps == null) return;
            ps.transform.position = worldPos;
            ps.Emit(coinCount);
        }

        public void Shake(float amplitude = 0.045f, float duration = 0.16f)
        {
            if (_camTransform == null && Camera.main != null) _camTransform = Camera.main.transform;
            _shakeAmp = Mathf.Max(_shakeAmp, amplitude);
            _shakeTime = Mathf.Max(_shakeTime, duration);
        }

        public void Hitstop(float duration = 0.042f, float scale = 0.08f)
        {
            if (_hitstopRoutine != null) StopCoroutine(_hitstopRoutine);
            _hitstopRoutine = StartCoroutine(HitstopRoutine(duration, scale));
        }

        private IEnumerator HitstopRoutine(float dur, float scale)
        {
            float prev = Time.timeScale;
            Time.timeScale = Mathf.Clamp(scale, 0.02f, 1f);
            yield return new WaitForSecondsRealtime(Mathf.Clamp(dur, 0.01f, 0.10f));
            Time.timeScale = prev > 0.05f ? prev : 1f;
            _hitstopRoutine = null;
        }

        public void PulseEdgeFlash(Color color, float maxAlpha = 0.32f, float duration = 0.34f)
        {
            EnsureVignetteOverlay();
            if (_vignetteImg == null) return;
            color.a = maxAlpha;
            _vignetteImg.color = color;
            _flashMaxAlpha = maxAlpha;
            _flashDur = Mathf.Max(0.08f, duration);
            _flashAge = 0f;
        }

        public void RegisterServe(bool isPerfect, Vector3 worldPos)
        {
            ComboCount++;
            _comboTimer = ComboWindowSeconds;
            _comboPopAge = 0f;
            EnsureComboBadge();

            Color accent = ComboCount >= 5 ? GamePalette.Saffron
                         : ComboCount >= 3 ? GamePalette.Marigold
                         : GamePalette.UiBrass;

            if (_comboBadgeText != null)
            {
                string rank = ComboCount >= 5 ? "USTAD STREAK!" : ComboCount >= 3 ? "KADAK!" : "GARAM!";
                _comboBadgeText.text = $"{ComboCount}×  {rank}";
            }
            if (_comboBadgeBg != null) _comboBadgeBg.color = accent;
            if (_comboBadgeRt != null) _comboBadgeRt.gameObject.SetActive(ComboCount >= 2);

            ProceduralAudioBank.Instance?.PlayComboChime(ComboCount);
            BurstGoldAt(worldPos);
            SpawnCoinFountain(worldPos, isPerfect ? 14 : 7);

            if (isPerfect)
            {
                Hitstop(ComboCount >= 4 ? 0.048f : 0.036f, 0.08f);
                PlayerController.Instance?.PunchFov(Mathf.Min(5.0f, 2.5f + ComboCount * 0.45f));
                PulseEdgeFlash(accent, ComboCount >= 4 ? 0.34f : 0.24f, 0.36f);
                Shake(Mathf.Min(0.055f, 0.03f + ComboCount * 0.005f), 0.15f);
            }
            else if (ComboCount >= 2)
            {
                PlayerController.Instance?.PunchFov(1.6f);
                PulseEdgeFlash(GamePalette.UiBrass, 0.14f, 0.24f);
            }
        }

        public void ResetCombo()
        {
            ComboCount = 0;
            _comboTimer = 0f;
            if (_comboBadgeRt != null) _comboBadgeRt.gameObject.SetActive(false);
        }

        private void LateUpdate()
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
                    float pop = u < 0.14f ? Mathf.Lerp(0.45f, 1.26f, u / 0.14f) : Mathf.Lerp(1.26f, 1.0f, Mathf.Clamp01((u - 0.14f) / 0.2f));
                    p.Rt.localScale = Vector3.one * pop;
                }
                if (p.Group != null)
                    p.Group.alpha = u < 0.65f ? 1f : Mathf.Lerp(1f, 0f, (u - 0.65f) / 0.35f);

                if (p.Age >= p.Duration)
                {
                    if (p.Rt != null) { p.Rt.gameObject.SetActive(false); _pool.Push(p); }
                    _popups.RemoveAt(i);
                }
                else _popups[i] = p;
            }

            if (_vignetteImg != null && _flashDur > 0f && _flashAge < _flashDur)
            {
                _flashAge += dt;
                float a = Mathf.Lerp(_flashMaxAlpha, 0f, Mathf.Clamp01(_flashAge / _flashDur));
                var c = _vignetteImg.color; c.a = a;
                _vignetteImg.color = c;
            }

            if (ComboCount > 0)
            {
                _comboTimer -= dt;
                if (_comboTimer <= 0f) ResetCombo();
                else if (_comboBadgeRt != null && _comboPopAge < 0.35f)
                {
                    _comboPopAge += dt;
                    float u = _comboPopAge / 0.35f;
                    float s = 1f + Mathf.Sin(u * Mathf.PI) * 0.22f * (1f - u);
                    _comboBadgeRt.localScale = Vector3.one * s;
                }
            }

            if (_camTransform != null)
            {
                if (_lastShakeOffset != Vector3.zero)
                {
                    _camTransform.localPosition -= _lastShakeOffset;
                    _lastShakeOffset = Vector3.zero;
                }
                if (_shakeTime > 0f)
                {
                    _shakeTime -= dt;
                    if (_shakeTime > 0f)
                    {
                        _lastShakeOffset = Random.insideUnitSphere * _shakeAmp * Mathf.Clamp01(_shakeTime / 0.18f);
                        _camTransform.localPosition += _lastShakeOffset;
                    }
                    else _shakeAmp = 0f;
                }
            }
        }
    }
}
