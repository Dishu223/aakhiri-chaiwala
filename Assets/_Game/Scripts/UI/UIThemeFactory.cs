using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ChaiThela.Core;

namespace ChaiThela.UI
{
    /// <summary>
    /// Procedural sprite, grain texture, icon, and theme factory for the handcrafted "Chai Dusk" UI.
    /// Zero flat Unity default boxes, zero purple/neon AI-slop gradients, zero blurry Outline smudges —
    /// crisp 9-sliced parchment-grain cards, true anti-aliased bevelled brass frames, tactile keycaps,
    /// and charming street-stall icons baked procedurally at runtime.
    /// </summary>
    public static class UIThemeFactory
    {
        private static readonly Dictionary<int, Sprite> _cardCache = new Dictionary<int, Sprite>();
        private static readonly Dictionary<int, Sprite> _borderCache = new Dictionary<int, Sprite>();
        private static Sprite _pillSprite;
        private static Sprite _trackSprite;
        private static Sprite _keycapSprite;
        private static Sprite _circleSprite;
        private static Sprite _ringReticleSprite;
        private static Sprite _pointerDownSprite;
        private static Sprite _whiteSprite;

        // Procedural charming iconography
        private static Sprite _cupIcon;
        private static Sprite _steamIcon;
        private static Sprite _clockIcon;
        private static Sprite _broomIcon;
        private static Sprite _sparkleIcon;
        private static Sprite _coinIcon;
        private static Sprite _signalIcon;
        private static Sprite _batteryIcon;
        private static Sprite _checkIcon;
        private static Sprite _closeIcon;

        private static Font _uiFont;

        public static Font GetFont()
        {
            if (_uiFont != null) return _uiFont;
            // Try warm clean humanist sans fonts first on Windows/Desktop, fallback cleanly to LegacyRuntime
            _uiFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Bahnschrift", "Segoe UI", "Trebuchet MS", "Candara", "Arial" }, 24);
            if (_uiFont == null)
                _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return _uiFont;
        }

        public static Sprite GetWhiteSprite()
        {
            if (_whiteSprite != null) return _whiteSprite;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var cols = new Color[16];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            return _whiteSprite;
        }

        public static Sprite GetRoundedCardSprite(int radius = 14)
        {
            radius = Mathf.Clamp(radius, 4, 32);
            if (_cardCache.TryGetValue(radius, out var cached) && cached != null)
                return cached;

            var sp = BuildTactileCardSprite(96, 96, radius, grainAmount: 0.045f, gradTopBoost: 0.07f, gradBottomShade: 0.075f, innerLip: true);
            _cardCache[radius] = sp;
            return sp;
        }

        public static Sprite GetBorderFrameSprite(int radius = 14, int thickness = 3)
        {
            radius = Mathf.Clamp(radius, 4, 32);
            thickness = Mathf.Clamp(thickness, 1, 8);
            int key = radius * 100 + thickness;
            if (_borderCache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            int w = 96, h = 96;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float r = radius;
            float t = thickness;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dist = RoundedRectSDF(x + 0.5f, y + 0.5f, w, h, r);
                    // Crisp hollow ring band inside outer contour with subtle vertical metallic sheen
                    float outerAlpha = Mathf.Clamp01(0.6f - dist);
                    float innerAlpha = Mathf.Clamp01(dist + t + 0.4f);
                    float a = outerAlpha * innerAlpha;

                    float v = y / (float)(h - 1);
                    float sheen = Mathf.Lerp(0.86f, 1.0f, v);
                    // Extra subtle bevel catchlight near top edge
                    if (v > 0.72f) sheen += (v - 0.72f) * 0.14f;
                    sheen = Mathf.Clamp01(sheen);

                    tex.SetPixel(x, y, new Color(sheen, sheen, sheen, a));
                }
            }
            tex.Apply();
            int pad = Mathf.Max(radius + 2, thickness + 4);
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(pad, pad, pad, pad));
            _borderCache[key] = sp;
            return sp;
        }

        public static Sprite GetPillSprite()
        {
            if (_pillSprite != null) return _pillSprite;
            _pillSprite = BuildTactileCardSprite(64, 40, 19, grainAmount: 0.03f, gradTopBoost: 0.08f, gradBottomShade: 0.06f, innerLip: true);
            return _pillSprite;
        }

        public static Sprite GetTrackSprite()
        {
            if (_trackSprite != null) return _trackSprite;
            // Recessed groove: darker on top, softly lit on bottom edge
            _trackSprite = BuildTactileCardSprite(64, 32, 10, grainAmount: 0.025f, gradTopBoost: -0.10f, gradBottomShade: -0.02f, innerLip: false);
            return _trackSprite;
        }

        public static Sprite GetKeycapSprite()
        {
            if (_keycapSprite != null) return _keycapSprite;
            int w = 48, h = 48, r = 9;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dist = RoundedRectSDF(x + 0.5f, y + 0.5f, w, h, r);
                    float a = Mathf.Clamp01(0.6f - dist);
                    // Chunky bottom tactile lip simulates physical keycap depth
                    float lipShade = y < 7 ? 0.72f : (y > h - 6 ? 1.0f : Mathf.Lerp(0.90f, 0.99f, (y - 7f) / (h - 13f)));
                    float rim = (dist > -2.2f && y > 6) ? 0.94f : 1f;
                    float g = Mathf.Clamp01(lipShade * rim);
                    tex.SetPixel(x, y, new Color(g, g, g, a));
                }
            }
            tex.Apply();
            _keycapSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(12, 12, 12, 12));
            return _keycapSprite;
        }

        public static Sprite GetCircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;
            int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float r = size * 0.5f - 1f;
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c);
                    float a = Mathf.Clamp01(r - d + 0.5f);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            }
            tex.Apply();
            _circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return _circleSprite;
        }

        public static Sprite GetRingReticleSprite()
        {
            if (_ringReticleSprite != null) return _ringReticleSprite;
            int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c);
                    // Crisp dark outer ring halo + warm white inner ring + center pinpoint dot
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 18f) / 3.0f);
                    float ringShadow = Mathf.Clamp01(1f - Mathf.Abs(d - 18f) / 6.2f);
                    float dot = Mathf.Clamp01(4.2f - d);
                    float dotShadow = Mathf.Clamp01(6.8f - d);

                    float lum = Mathf.Clamp01(ring * 1f + dot * 1f);
                    float alpha = Mathf.Clamp01(Mathf.Max(Mathf.Max(ring, dot), Mathf.Max(ringShadow, dotShadow) * 0.45f));
                    float col = Mathf.Lerp(0.12f, 1f, lum);
                    tex.SetPixel(x, y, new Color(col, col, col, alpha));
                }
            }
            tex.Apply();
            _ringReticleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return _ringReticleSprite;
        }

        public static Sprite GetPointerDownSprite()
        {
            if (_pointerDownSprite != null) return _pointerDownSprite;
            int w = 48, h = 40;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Vector2 a = new Vector2(6f, 34f);
            Vector2 b = new Vector2(42f, 34f);
            Vector2 tip = new Vector2(24f, 6f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = TriangleSDF(p, a, b, tip);
                    float alpha = Mathf.Clamp01(0.9f - d);
                    float sheen = Mathf.Lerp(0.88f, 1.0f, y / (float)(h - 1));
                    // Subtle crisp beveled rim
                    if (d > -2.5f) sheen *= 0.85f;
                    tex.SetPixel(x, y, new Color(sheen, sheen, sheen, alpha));
                }
            }
            tex.Apply();
            _pointerDownSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            return _pointerDownSprite;
        }

        // ==================== CHARMING PROCEDURAL ICONS ====================

        public static Sprite GetCupIconSprite()
        {
            if (_cupIcon != null) return _cupIcon;
            int s = 64;
            var tex = NewTransparentTex(s, s);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = (x + 0.5f) / s;
                    float ny = (y + 0.5f) / s;

                    // Tapered terracotta kulhad cup body
                    float cupHalfW = Mathf.Lerp(0.16f, 0.24f, Mathf.Clamp01((ny - 0.14f) / 0.42f));
                    float cupA = 0f;
                    if (ny >= 0.12f && ny <= 0.58f)
                    {
                        float dx = Mathf.Abs(nx - 0.5f) - cupHalfW;
                        float dy = Mathf.Max(0.12f - ny, ny - 0.58f);
                        float d = Mathf.Max(dx, dy);
                        cupA = Mathf.Clamp01(0.025f - d) * 40f;
                    }
                    // Lip rim at top of kulhad
                    float rimDist = RoundedBoxSDF(new Vector2(nx - 0.5f, ny - 0.57f), new Vector2(0.27f, 0.035f), 0.02f);
                    float rimA = Mathf.Clamp01((0.015f - rimDist) * 50f);
                    // Saucer / coaster base
                    float baseDist = RoundedBoxSDF(new Vector2(nx - 0.5f, ny - 0.11f), new Vector2(0.26f, 0.026f), 0.018f);
                    float baseA = Mathf.Clamp01((0.015f - baseDist) * 50f);

                    // Twin gentle aromatic steam wisps above cup
                    float s1 = SteamWispMask(nx, ny, 0.42f, 0.64f, 0.90f, 0.035f, 18f);
                    float s2 = SteamWispMask(nx, ny, 0.57f, 0.66f, 0.88f, 0.030f, -16f);

                    float a = Mathf.Clamp01(Mathf.Max(Mathf.Max(cupA, rimA), Mathf.Max(baseA, Mathf.Max(s1, s2))));
                    if (a > 0.01f)
                    {
                        float shade = Mathf.Lerp(0.84f, 1.0f, ny);
                        // Slight vertical shadow on right of cup for hand-drawn warmth
                        if (cupA > 0.1f && nx > 0.56f) shade *= 0.90f;
                        tex.SetPixel(x, y, new Color(shade, shade, shade, a));
                    }
                }
            }
            tex.Apply();
            _cupIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
            return _cupIcon;
        }

        public static Sprite GetSteamIconSprite()
        {
            if (_steamIcon != null) return _steamIcon;
            int s = 64;
            var tex = NewTransparentTex(s, s);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = (x + 0.5f) / s;
                    float ny = (y + 0.5f) / s;
                    float s1 = SteamWispMask(nx, ny, 0.30f, 0.14f, 0.84f, 0.045f, 14f);
                    float s2 = SteamWispMask(nx, ny, 0.50f, 0.18f, 0.90f, 0.048f, -15f);
                    float s3 = SteamWispMask(nx, ny, 0.70f, 0.14f, 0.80f, 0.040f, 16f);
                    float a = Mathf.Clamp01(Mathf.Max(s1, Mathf.Max(s2, s3)));
                    if (a > 0.01f) tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            }
            tex.Apply();
            _steamIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
            return _steamIcon;
        }

        public static Sprite GetClockIconSprite()
        {
            if (_clockIcon != null) return _clockIcon;
            int s = 64;
            var tex = NewTransparentTex(s, s);
            Vector2 c = new Vector2(0.5f, 0.5f);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / s, (y + 0.5f) / s);
                    float d = Vector2.Distance(p, c);
                    // Brass outer ring
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.38f) / 0.055f);
                    // Top crown stem
                    float stem = Mathf.Clamp01((0.02f - RoundedBoxSDF(new Vector2(p.x - 0.5f, p.y - 0.90f), new Vector2(0.06f, 0.03f), 0.015f)) * 50f);
                    // Hour hand (up-right ~ 1:30)
                    float h1 = SegmentMask(p, c, c + new Vector2(0.0f, 0.24f), 0.038f);
                    // Minute hand (right-down ~ 4:30)
                    float h2 = SegmentMask(p, c, c + new Vector2(0.18f, -0.09f), 0.034f);
                    // Center pin
                    float pin = Mathf.Clamp01((0.055f - d) * 40f);
                    // Subtle cardinal tick dots
                    float tick = Mathf.Max(
                        Mathf.Max(DotMask(p, c + new Vector2(0, 0.28f), 0.026f), DotMask(p, c + new Vector2(0, -0.28f), 0.026f)),
                        Mathf.Max(DotMask(p, c + new Vector2(0.28f, 0), 0.026f), DotMask(p, c + new Vector2(-0.28f, 0), 0.026f)));

                    float a = Mathf.Clamp01(Mathf.Max(Mathf.Max(ring, stem), Mathf.Max(Mathf.Max(h1, h2), Mathf.Max(pin, tick * 0.7f))));
                    if (a > 0.01f) tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            }
            tex.Apply();
            _clockIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
            return _clockIcon;
        }

        public static Sprite GetBroomIconSprite()
        {
            if (_broomIcon != null) return _broomIcon;
            int s = 64;
            var tex = NewTransparentTex(s, s);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / s, (y + 0.5f) / s);
                    // Tilted jhaadu handle
                    float handle = SegmentMask(p, new Vector2(0.76f, 0.84f), new Vector2(0.46f, 0.42f), 0.042f);
                    // Band knot
                    float knot = SegmentMask(p, new Vector2(0.39f, 0.47f), new Vector2(0.53f, 0.37f), 0.036f);
                    // Fanning bristles
                    float b1 = SegmentMask(p, new Vector2(0.44f, 0.40f), new Vector2(0.18f, 0.16f), 0.048f);
                    float b2 = SegmentMask(p, new Vector2(0.46f, 0.40f), new Vector2(0.28f, 0.13f), 0.046f);
                    float b3 = SegmentMask(p, new Vector2(0.48f, 0.40f), new Vector2(0.38f, 0.12f), 0.044f);
                    // Tiny cleanliness sparkle
                    float sp = Star4Mask(p, new Vector2(0.24f, 0.68f), 0.10f);

                    float a = Mathf.Clamp01(Mathf.Max(Mathf.Max(handle, knot), Mathf.Max(Mathf.Max(b1, b2), Mathf.Max(b3, sp))));
                    if (a > 0.01f) tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            }
            tex.Apply();
            _broomIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
            return _broomIcon;
        }

        public static Sprite GetSparkleIconSprite()
        {
            if (_sparkleIcon != null) return _sparkleIcon;
            int s = 64;
            var tex = NewTransparentTex(s, s);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / s, (y + 0.5f) / s);
                    float main = Star4Mask(p, new Vector2(0.46f, 0.48f), 0.36f);
                    float mini = Star4Mask(p, new Vector2(0.76f, 0.74f), 0.15f);
                    float a = Mathf.Clamp01(Mathf.Max(main, mini));
                    if (a > 0.01f) tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            }
            tex.Apply();
            _sparkleIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
            return _sparkleIcon;
        }

        public static Sprite GetCoinIconSprite()
        {
            if (_coinIcon != null) return _coinIcon;
            int s = 64;
            var tex = NewTransparentTex(s, s);
            Vector2 c = new Vector2(0.5f, 0.5f);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / s, (y + 0.5f) / s);
                    float d = Vector2.Distance(p, c);
                    float disc = Mathf.Clamp01((0.44f - d) * 38f);
                    float innerRing = Mathf.Clamp01(1f - Mathf.Abs(d - 0.34f) / 0.032f);
                    // Crisp embossed diamond motif inside stamped brass coin
                    float diamond = Mathf.Clamp01((0.15f - (Mathf.Abs(p.x - 0.5f) + Mathf.Abs(p.y - 0.5f))) * 45f);
                    if (disc > 0.01f)
                    {
                        float lum = Mathf.Lerp(0.84f, 1.0f, p.y);
                        lum -= innerRing * 0.22f;
                        lum += diamond * 0.12f;
                        lum = Mathf.Clamp01(lum);
                        tex.SetPixel(x, y, new Color(lum, lum, lum, disc));
                    }
                }
            }
            tex.Apply();
            _coinIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
            return _coinIcon;
        }

        public static Sprite GetSignalIconSprite()
        {
            if (_signalIcon != null) return _signalIcon;
            int w = 48, h = 32;
            var tex = NewTransparentTex(w, h);
            float[] heights = { 0.28f, 0.48f, 0.70f, 0.92f };
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w;
                    float ny = (y + 0.5f) / h;
                    float a = 0f;
                    for (int i = 0; i < 4; i++)
                    {
                        float bx = 0.16f + i * 0.23f;
                        float bh = heights[i] * 0.44f;
                        float d = RoundedBoxSDF(new Vector2(nx - bx, ny - (0.08f + bh)), new Vector2(0.068f, bh), 0.025f);
                        a = Mathf.Max(a, Mathf.Clamp01((0.02f - d) * 45f));
                    }
                    if (a > 0.01f) tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            }
            tex.Apply();
            _signalIcon = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            return _signalIcon;
        }

        public static Sprite GetBatteryIconSprite()
        {
            if (_batteryIcon != null) return _batteryIcon;
            int w = 52, h = 28;
            var tex = NewTransparentTex(w, h);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w;
                    float ny = (y + 0.5f) / h;
                    float body = RoundedBoxSDF(new Vector2(nx - 0.44f, ny - 0.5f), new Vector2(0.36f, 0.32f), 0.10f);
                    float outer = Mathf.Clamp01((0.025f - body) * 40f);
                    float hole = Mathf.Clamp01((body + 0.075f) * 40f);
                    float frame = outer * hole;
                    // 88% inner charge bar
                    float fill = Mathf.Clamp01((0.02f - RoundedBoxSDF(new Vector2(nx - 0.38f, ny - 0.5f), new Vector2(0.24f, 0.18f), 0.04f)) * 45f);
                    // Positive terminal nub
                    float nub = Mathf.Clamp01((0.02f - RoundedBoxSDF(new Vector2(nx - 0.88f, ny - 0.5f), new Vector2(0.045f, 0.14f), 0.03f)) * 45f);
                    float a = Mathf.Clamp01(Mathf.Max(Mathf.Max(frame, fill), nub));
                    if (a > 0.01f) tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            }
            tex.Apply();
            _batteryIcon = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            return _batteryIcon;
        }

        public static Sprite GetCheckIconSprite()
        {
            if (_checkIcon != null) return _checkIcon;
            int s = 48;
            var tex = NewTransparentTex(s, s);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / s, (y + 0.5f) / s);
                    float s1 = SegmentMask(p, new Vector2(0.20f, 0.50f), new Vector2(0.42f, 0.28f), 0.085f);
                    float s2 = SegmentMask(p, new Vector2(0.42f, 0.28f), new Vector2(0.80f, 0.72f), 0.085f);
                    float a = Mathf.Clamp01(Mathf.Max(s1, s2));
                    if (a > 0.01f) tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            }
            tex.Apply();
            _checkIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
            return _checkIcon;
        }

        public static Sprite GetCloseIconSprite()
        {
            if (_closeIcon != null) return _closeIcon;
            int s = 48;
            var tex = NewTransparentTex(s, s);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / s, (y + 0.5f) / s);
                    float s1 = SegmentMask(p, new Vector2(0.26f, 0.26f), new Vector2(0.74f, 0.74f), 0.08f);
                    float s2 = SegmentMask(p, new Vector2(0.26f, 0.74f), new Vector2(0.74f, 0.26f), 0.08f);
                    float a = Mathf.Clamp01(Mathf.Max(s1, s2));
                    if (a > 0.01f) tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            }
            tex.Apply();
            _closeIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
            return _closeIcon;
        }

        // ==================== TEXTURE / SDF HELPERS ====================

        private static Texture2D NewTransparentTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var clear = new Color[w * h];
            tex.SetPixels(clear);
            return tex;
        }

        private static Sprite BuildTactileCardSprite(int w, int h, int radius, float grainAmount, float gradTopBoost, float gradBottomShade, bool innerLip)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float dist = RoundedRectSDF(x + 0.5f, y + 0.5f, w, h, radius);
                    float alpha = Mathf.Clamp01(0.6f - dist);

                    // Subtle top-lit vertical gradient so surfaces feel handcrafted & warm, never flat
                    float grad = Mathf.Lerp(1f - gradBottomShade, 1f + gradTopBoost, v);
                    // Organic paper-grain micro fiber noise
                    float n = PaperNoise(x, y);
                    float lum = grad + (n - 0.5f) * grainAmount;

                    // Fine bevelled top lip highlight + subtle lower edge grounding
                    if (innerLip)
                    {
                        if (dist < -1.0f && dist > -3.0f && v > 0.55f)
                            lum += 0.055f * Mathf.Clamp01((v - 0.55f) * 2.2f);
                        else if (dist < -0.5f && dist > -2.5f && v < 0.25f)
                            lum -= 0.05f;
                    }

                    lum = Mathf.Clamp01(lum);
                    tex.SetPixel(x, y, new Color(lum, lum, lum, alpha));
                }
            }
            tex.Apply();
            int pad = Mathf.Clamp(radius + 2, 6, Mathf.Min(w, h) / 2 - 2);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(pad, pad, pad, pad));
        }

        private static float PaperNoise(int x, int y)
        {
            // Smooth blended value hash so paper grain feels organic, not TV static
            float h1 = Hash2D(x, y);
            float h2 = Hash2D(x / 2, y / 2);
            float h3 = Hash2D(x + 17, y / 3 + 11);
            return h1 * 0.42f + h2 * 0.36f + h3 * 0.22f;
        }

        private static float Hash2D(int x, int y)
        {
            int n = x * 374761393 + y * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0x7fffffff) / 2147483647f;
        }

        private static float RoundedRectSDF(float px, float py, float w, float h, float r)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(px - w * 0.5f) - (w * 0.5f - r));
            float dy = Mathf.Max(0f, Mathf.Abs(py - h * 0.5f) - (h * 0.5f - r));
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        private static float RoundedBoxSDF(Vector2 p, Vector2 b, float r)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x) - b.x + r, Mathf.Abs(p.y) - b.y + r);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        }

        private static float TriangleSDF(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
        {
            Vector2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2;
            Vector2 v0 = p - p0, v1 = p - p1, v2 = p - p2;
            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            Vector2 d = Vector2.Min(Vector2.Min(
                new Vector2(pq0.sqrMagnitude, s * (v0.x * e0.y - v0.y * e0.x)),
                new Vector2(pq1.sqrMagnitude, s * (v1.x * e1.y - v1.y * e1.x))),
                new Vector2(pq2.sqrMagnitude, s * (v2.x * e2.y - v2.y * e2.x)));
            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
        }

        private static float SegmentMask(Vector2 p, Vector2 a, Vector2 b, float radius)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
            float d = (pa - ba * h).magnitude;
            return Mathf.Clamp01((radius - d) * 36f);
        }

        private static float DotMask(Vector2 p, Vector2 center, float radius)
        {
            return Mathf.Clamp01((radius - Vector2.Distance(p, center)) * 42f);
        }

        private static float SteamWispMask(float nx, float ny, float baseX, float yMin, float yMax, float width, float freq)
        {
            if (ny < yMin || ny > yMax) return 0f;
            float t = (ny - yMin) / Mathf.Max(0.01f, yMax - yMin);
            float cx = baseX + Mathf.Sin(t * freq * 0.42f) * 0.045f;
            float d = Mathf.Abs(nx - cx);
            float taper = Mathf.Sin(t * Mathf.PI);
            return Mathf.Clamp01((width * (0.45f + 0.7f * taper) - d) * 45f) * Mathf.Clamp01(taper * 1.4f);
        }

        private static float Star4Mask(Vector2 p, Vector2 center, float size)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x - center.x), Mathf.Abs(p.y - center.y)) / size;
            // Pinched diamond curve for warm marigold sparkle star
            float d = Mathf.Pow(Mathf.Max(0.0001f, q.x), 0.55f) + Mathf.Pow(Mathf.Max(0.0001f, q.y), 0.55f);
            return Mathf.Clamp01((1.0f - d) * 8f);
        }

        // ==================== WIDGET BUILDERS ====================

        public static RectTransform CreatePanel(string name, Transform parent, Color bgColor, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, bool withShadow = true, int radius = 14)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.GetComponent<Image>();
            img.sprite = GetRoundedCardSprite(radius);
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            if (withShadow)
                AddSoftDropShadow(rt, -4f, 0.42f);

            return rt;
        }

        public static void AddSoftDropShadow(RectTransform target, float offsetY = -4f, float alpha = 0.42f)
        {
            var shadow = target.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.06f, 0.04f, 0.03f, alpha);
            shadow.effectDistance = new Vector2(0f, offsetY);
        }

        /// <summary>
        /// Replaces blurry Unity Outline with a razor-sharp anti-aliased 9-sliced bevelled brass frame overlay.
        /// </summary>
        public static Image AddBrassBorder(RectTransform target, Color borderColor, float thickness = 2f, int radius = 14)
        {
            int px = Mathf.Clamp(Mathf.RoundToInt(thickness * 1.5f), 2, 6);
            var go = new GameObject("BrassBorder", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(target, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = go.GetComponent<Image>();
            img.sprite = GetBorderFrameSprite(radius, px);
            img.type = Image.Type.Sliced;
            img.color = borderColor;
            img.raycastTarget = false;
            return img;
        }

        public static RectTransform CreateDivider(string name, Transform parent, Color color, Vector2 pos, float width, bool withDiamond = true)
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(width, 10f);

            var line = new GameObject("Line", typeof(RectTransform), typeof(Image));
            line.transform.SetParent(rt, false);
            var lrt = line.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0f, 0.5f);
            lrt.anchorMax = new Vector2(1f, 0.5f);
            lrt.pivot = new Vector2(0.5f, 0.5f);
            lrt.sizeDelta = new Vector2(0f, 1.5f);
            var limg = line.GetComponent<Image>();
            limg.sprite = GetWhiteSprite();
            limg.color = new Color(color.r, color.g, color.b, color.a * 0.55f);
            limg.raycastTarget = false;

            if (withDiamond)
            {
                var gem = new GameObject("Diamond", typeof(RectTransform), typeof(Image));
                gem.transform.SetParent(rt, false);
                var grt = gem.GetComponent<RectTransform>();
                grt.anchorMin = grt.anchorMax = grt.pivot = new Vector2(0.5f, 0.5f);
                grt.sizeDelta = new Vector2(7f, 7f);
                grt.localEulerAngles = new Vector3(0f, 0f, 45f);
                var gimg = gem.GetComponent<Image>();
                gimg.sprite = GetWhiteSprite();
                gimg.color = color;
                gimg.raycastTarget = false;
            }
            return rt;
        }

        public static Image CreateIcon(string name, Transform parent, Sprite sprite, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        public static Text CreateText(string name, Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = GetFont();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return t;
        }

        /// <summary>
        /// Creates a non-stretched fixed-size text rect so anchoredPosition & sizeDelta never explode on parent size.
        /// </summary>
        public static Text CreateFixedText(string name, Transform parent, string text, int size, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 sizeDelta,
            TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var t = CreateText(name, parent, text, size, color, align, style);
            var rt = t.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            return t;
        }

        public static RectTransform CreateKeycapBadge(string name, Transform parent, string keyLabel, Color bg, Color textColor, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, int fontSize = 11)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.GetComponent<Image>();
            img.sprite = GetKeycapSprite();
            img.type = Image.Type.Sliced;
            img.color = bg;
            img.raycastTarget = false;

            var txt = CreateText("Key", rt, keyLabel, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            txt.rectTransform.offsetMin = new Vector2(2f, 3f);
            txt.rectTransform.offsetMax = new Vector2(-2f, -1f);
            return rt;
        }

        public static Button CreateStyledButton(string name, Transform parent, string label, Color bg, Color textColor, Vector2 pos, Vector2 size, int fontSize = 14)
        {
            int radius = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(size.x, size.y) * 0.28f), 7, 14);
            var rt = CreatePanel(name, parent, bg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, false, radius);
            var img = rt.GetComponent<Image>();

            // Crisp tactile rim scaled subtly darker/lighter than bg
            Color rimCol = Color.Lerp(bg, GamePalette.UiEspresso, 0.28f);
            if (bg.r * 0.3f + bg.g * 0.59f + bg.b * 0.11f < 0.32f)
                rimCol = Color.Lerp(bg, GamePalette.UiBrass, 0.45f);
            AddBrassBorder(rt, rimCol, 1.4f, radius);

            var btn = rt.gameObject.AddComponent<Button>();
            btn.navigation = new Navigation { mode = Navigation.Mode.None }; // Prevents Spacebar from triggering buttons while brewing!
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.09f, 1.05f, 0.96f, 1f);
            colors.pressedColor = new Color(0.84f, 0.78f, 0.70f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            btn.targetGraphic = img;

            var txt = CreateText("Label", rt, label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            txt.rectTransform.offsetMin = new Vector2(8, 2);
            txt.rectTransform.offsetMax = new Vector2(-8, -2);
            return btn;
        }

        private static Sprite _vignetteSprite;

        public static Sprite GetVignetteSprite(int size = 128)
        {
            if (_vignetteSprite != null) return _vignetteSprite;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - half) / half;
                    float ny = (y + 0.5f - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.SmoothStep(0.45f, 1.08f, r);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _vignetteSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return _vignetteSprite;
        }
    }
}
