using UnityEngine;
using UnityEngine.UI;
using ChaiThela.Core;

namespace ChaiThela.UI
{
    /// <summary>
    /// Crisp billboard world-space speech bubble above NPCs, Chowkidar, and dogs.
    /// Styled in "Chai Dusk" parchment/espresso/brass — zero raw default boxes!
    /// </summary>
    public class SpeechBubble : MonoBehaviour
    {
        private Canvas _canvas;
        private Text _text;
        private CanvasGroup _cg;
        private Camera _cachedCam;
        private float _timer;
        private float _duration;

        public static SpeechBubble Show(Transform target, string message, float duration = 3.2f, float yOffset = 2.08f)
        {
            if (target == null || string.IsNullOrEmpty(message)) return null;
            var existing = target.GetComponentInChildren<SpeechBubble>();
            if (existing != null)
            {
                existing.Display(message, duration);
                return existing;
            }
            var go = new GameObject("SpeechBubble");
            go.transform.SetParent(target, false);
            go.transform.localPosition = new Vector3(0f, yOffset, 0f);
            var sb = go.AddComponent<SpeechBubble>();
            sb.Build();
            sb.Display(message, duration);
            return sb;
        }

        private void Build()
        {
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            _canvas.sortingOrder = 150;
            var rt = GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(300f, 76f);
            rt.localScale = Vector3.one * 0.0042f;
            _cg = gameObject.AddComponent<CanvasGroup>();

            var card = UIThemeFactory.CreatePanel("BubbleBg", transform,
                new Color(GamePalette.UiParchment.r, GamePalette.UiParchment.g, GamePalette.UiParchment.b, 0.96f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, true, 14);
            UIThemeFactory.AddBrassBorder(card, GamePalette.UiBrass, 2.0f, 14);

            _text = UIThemeFactory.CreateText("Msg", card, "", 19, GamePalette.UiEspresso, TextAnchor.MiddleCenter, FontStyle.Bold);
            _text.resizeTextForBestFit = true;
            _text.resizeTextMinSize = 12;
            _text.resizeTextMaxSize = 19;
            _text.verticalOverflow = VerticalWrapMode.Truncate;
            _text.rectTransform.offsetMin = new Vector2(12f, 8f);
            _text.rectTransform.offsetMax = new Vector2(-12f, -8f);
        }

        public void Display(string message, float duration)
        {
            if (_text != null) _text.text = message;
            _duration = Mathf.Max(0.8f, duration);
            _timer = _duration;
            if (_cg != null) _cg.alpha = 0f;
            gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            if (_cachedCam == null) _cachedCam = Camera.main;
            if (_cachedCam != null)
            {
                Vector3 toCam = transform.position - _cachedCam.transform.position;
                transform.rotation = Quaternion.LookRotation(toCam);
                float dist = toCam.magnitude;
                float baseScale = Mathf.Clamp(0.0042f * (dist / 4.2f), 0.0032f, 0.0060f);

                // VFX-06: Spring overshoot pop-in (0 -> 1.14 -> 1.0) + gentle float bob + pop-out!
                float age = _duration - _timer;
                float pop = 1f;
                if (age < 0.26f)
                {
                    float u = Mathf.Clamp01(age / 0.26f);
                    pop = u < 0.65f ? Mathf.Lerp(0f, 1.14f, u / 0.65f) : Mathf.Lerp(1.14f, 1.0f, (u - 0.65f) / 0.35f);
                }
                else if (_timer < 0.16f)
                {
                    pop = Mathf.Clamp01(_timer / 0.16f);
                }
                transform.localScale = Vector3.one * (baseScale * pop);
            }

            if (_timer > 0f)
            {
                _timer -= Time.deltaTime;
                if (_cg != null)
                {
                    float fadeIn = Mathf.Clamp01((_duration - _timer) / 0.14f);
                    float fadeOut = Mathf.Clamp01(_timer / 0.35f);
                    _cg.alpha = Mathf.Min(fadeIn, fadeOut);
                }
                if (_timer <= 0f)
                    Destroy(gameObject);
            }
        }
    }
}
