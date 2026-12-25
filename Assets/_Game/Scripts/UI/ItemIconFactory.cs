using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;

namespace ChaiThela.UI
{
    /// <summary>
    /// Crisp procedural 64x64 tinted item thumbnail sprites for the Minecraft-style
    /// Thela Underside Storage Inventory UI — zero blank text-only slots!
    /// </summary>
    public static class ItemIconFactory
    {
        private static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();

        public static Sprite GetIcon(string key)
        {
            if (_cache.TryGetValue(key, out var s) && s != null) return s;

            Color primary, secondary;
            int shape; // 0=bottle, 1=tin, 2=root, 3=pods, 4=kulhad, 5=glass, 6=papercup
            switch (key)
            {
                case "Milk": primary = GamePalette.ChaiMilk; secondary = GamePalette.PlasticBlue; shape = 0; break;
                case "ChaiPatti": primary = GamePalette.AgedTeak; secondary = GamePalette.ChaiPattiDark; shape = 1; break;
                case "Sugar": primary = GamePalette.WallCream; secondary = GamePalette.SteelDark; shape = 1; break;
                case "Gud": primary = GamePalette.Saffron; secondary = GamePalette.AgedTeak; shape = 2; break;
                case "Adrak": primary = GamePalette.AdrakTan; secondary = GamePalette.DarkWood; shape = 2; break;
                case "Elaichi": primary = GamePalette.ElaichiGreen; secondary = GamePalette.MintFresh; shape = 3; break;
                case "KaliMirch": primary = GamePalette.SteelDark; secondary = GamePalette.PepperDark; shape = 3; break;
                case "Kulhad": primary = GamePalette.TerracottaCup; secondary = GamePalette.ChaiBrew; shape = 4; break;
                case "CuttingGlass": primary = GamePalette.GlassTint; secondary = GamePalette.ChaiBrew; shape = 5; break;
                default: primary = GamePalette.UiParchment; secondary = GamePalette.Vermilion; shape = 6; break;
            }

            int sz = 64;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color clear = new Color(0, 0, 0, 0);
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                    tex.SetPixel(x, y, clear);

            // Soft circular badge backing
            DrawDisc(tex, 32, 32, 27, new Color(GamePalette.UiEspresso.r, GamePalette.UiEspresso.g, GamePalette.UiEspresso.b, 0.14f));

            if (shape == 0) // Milk bottle
            {
                DrawRect(tex, 20, 10, 44, 40, primary);
                DrawRect(tex, 24, 40, 40, 50, primary);
                DrawRect(tex, 22, 49, 42, 54, secondary);
                DrawRect(tex, 22, 22, 42, 30, secondary);
            }
            else if (shape == 1) // Spice dabba tin
            {
                DrawRect(tex, 16, 12, 48, 42, primary);
                DrawRect(tex, 14, 41, 50, 48, secondary);
                DrawDisc(tex, 32, 48, 7, GamePalette.Brass);
                DrawRect(tex, 20, 22, 44, 32, secondary);
            }
            else if (shape == 2) // Knobby ginger root
            {
                DrawDisc(tex, 26, 28, 12, primary);
                DrawDisc(tex, 38, 34, 10, primary);
                DrawDisc(tex, 34, 22, 9, primary);
                DrawDisc(tex, 22, 38, 7, secondary);
            }
            else if (shape == 3) // Pods / peppercorns cluster
            {
                DrawDisc(tex, 22, 26, 8, primary);
                DrawDisc(tex, 38, 24, 8, secondary);
                DrawDisc(tex, 30, 40, 8, primary);
                DrawDisc(tex, 42, 38, 6, primary);
            }
            else // Cups (Kulhad / Cutting / Paper)
            {
                for (int y = 12; y <= 46; y++)
                {
                    float t = (y - 12f) / 34f;
                    int halfW = Mathf.RoundToInt(Mathf.Lerp(shape == 5 ? 11f : 12f, shape == 4 ? 19f : 17f, t));
                    for (int x = 32 - halfW; x <= 32 + halfW; x++)
                    {
                        Color c = (y > 41) ? GamePalette.OutlineInk : ((shape == 6 && y > 24 && y < 32) ? secondary : primary);
                        tex.SetPixel(x, y, c);
                    }
                }
                DrawRect(tex, 16, 42, 48, 46, secondary);
            }

            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f));
            _cache[key] = sp;
            return sp;
        }

        private static void DrawDisc(Texture2D tex, int cx, int cy, int r, Color col)
        {
            int sz = tex.width;
            for (int y = Mathf.Max(0, cy - r); y <= Mathf.Min(sz - 1, cy + r); y++)
                for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(sz - 1, cx + r); x++)
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r)
                        tex.SetPixel(x, y, col);
        }

        private static void DrawRect(Texture2D tex, int x0, int y0, int x1, int y1, Color col)
        {
            int sz = tex.width;
            for (int y = Mathf.Max(0, y0); y <= Mathf.Min(sz - 1, y1); y++)
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(sz - 1, x1); x++)
                    tex.SetPixel(x, y, col);
        }
    }
}
