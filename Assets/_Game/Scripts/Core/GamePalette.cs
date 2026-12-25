using UnityEngine;

namespace ChaiThela.Core
{
    /// <summary>
    /// Single source of truth for the "Chai Dusk" stylized cartoony Indian street palette.
    /// Every world material, fog tint, particle, light, and UI card derives from here.
    /// </summary>
    public static class GamePalette
    {
        // World & Architecture
        public static readonly Color RoadAsphalt     = Hex("#4B464E");
        public static readonly Color RoadLine        = Hex("#F0DFB8");
        public static readonly Color Sidewalk        = Hex("#9A8C7A");
        public static readonly Color CurbYellow      = Hex("#E4A830");
        public static readonly Color CurbDark        = Hex("#36333D");
        public static readonly Color WallCream       = Hex("#E9D7B8");
        public static readonly Color WallOchre       = Hex("#D98E4F");
        public static readonly Color WallTeal        = Hex("#4C8288");
        public static readonly Color WallTerracotta  = Hex("#C5684C");
        public static readonly Color WallMint        = Hex("#93B3A1");
        public static readonly Color WallIndigo      = Hex("#4D5B7A");
        public static readonly Color FoliageGreen    = Hex("#4F8A4D");
        public static readonly Color FoliageLight    = Hex("#6DA85C");
        public static readonly Color BarkBrown       = Hex("#5B4333");

        // Thela & Props
        public static readonly Color AgedTeak        = Hex("#7C4E35");
        public static readonly Color DarkWood        = Hex("#523426");
        public static readonly Color Vermilion       = Hex("#D94E32");
        public static readonly Color RoyalTeal       = Hex("#2C6E75");
        public static readonly Color Marigold        = Hex("#FFB830");
        public static readonly Color Saffron         = Hex("#F28627");
        public static readonly Color MintFresh       = Hex("#4F9A5A");
        public static readonly Color Steel           = Hex("#C3C9D0");
        public static readonly Color SteelDark       = Hex("#6B727E");
        public static readonly Color Brass           = Hex("#CFA459");
        public static readonly Color TerracottaCup   = Hex("#B55A3C");
        public static readonly Color CylinderRed     = Hex("#C6332D");
        public static readonly Color PlasticBlue     = Hex("#2F6FA8");
        public static readonly Color ChaiBrew        = Hex("#9D6238");
        public static readonly Color ChaiPerfect     = Hex("#C0793B");
        public static readonly Color ChaiMilk        = Hex("#F5EEDC");
        public static readonly Color ChaiWater       = Hex("#8EC5D6");
        public static readonly Color ChaiPattiDark   = Hex("#3B281E");
        public static readonly Color SugarCream      = Hex("#F7F2E8");
        public static readonly Color AdrakTan        = Hex("#C49D6A");
        public static readonly Color ElaichiGreen    = Hex("#7AA365");
        public static readonly Color PepperDark      = Hex("#2D292A");
        public static readonly Color FlameBlue       = Hex("#3BA8FF");
        public static readonly Color FlameOrange     = Hex("#FF8B2E");
        public static readonly Color GlassTint       = Hex("#B9DCE0");
        public static readonly Color RopeTan         = Hex("#C2A06B");
        public static readonly Color HoseGreen       = Hex("#3C8D55");

        // Characters
        public static readonly Color SkinWarmA       = Hex("#C9926B");
        public static readonly Color SkinWarmB       = Hex("#B57C56");
        public static readonly Color SkinWarmC       = Hex("#D9A882");
        public static readonly Color HairDark        = Hex("#2B2223");
        public static readonly Color KurtaCream      = Hex("#EFE4CC");
        public static readonly Color ShirtSky        = Hex("#6993B5");
        public static readonly Color SareeMagenta    = Hex("#B94462");
        public static readonly Color HoodieMustard   = Hex("#D49B34");
        public static readonly Color TrousersSlate   = Hex("#3F4454");

        // Lighting & Shading
        public static readonly Color ShadowIndigo    = Hex("#3E4266");
        public static readonly Color OutlineInk      = Hex("#2A2635");
        public static readonly Color WarmBulbGlow    = Hex("#FFCE6B");
        public static readonly Color DiwaliWarm      = Hex("#FFD166");
        public static readonly Color DiwaliCoral     = Hex("#FF6E4A");
        public static readonly Color DiwaliMint      = Hex("#6EE7B7");

        // UI ("Chai Dusk" parchment & brass — zero AI-slop neon!)
        public static readonly Color UiParchment     = Hex("#F6EAD4");
        public static readonly Color UiParchmentDark = Hex("#E5D1B0");
        public static readonly Color UiEspresso      = Hex("#2A1E1A");
        public static readonly Color UiEspressoSoft  = Hex("#46332C");
        public static readonly Color UiBrass         = Hex("#D99B2B");
        public static readonly Color UiVermilion     = Hex("#D0492E");
        public static readonly Color UiSage          = Hex("#3E8B5B");
        public static readonly Color UiSlate         = Hex("#232635");
        public static readonly Color UiMutedText     = Hex("#735E52");

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
                return c;
            return Color.magenta;
        }

        private static Shader _toonShader;
        public static Shader GetToonShader()
        {
            if (_toonShader == null)
                _toonShader = Shader.Find("ChaiDusk/Toon");
            if (_toonShader == null)
                _toonShader = Shader.Find("Universal Render Pipeline/Lit");
            return _toonShader;
        }

        public static Material MakeToon(string name, Color baseColor, float rimStrength = 0.22f, float specStrength = 0.1f, float outlineWidth = 0.0038f, Color? emission = null)
        {
            Shader s = GetToonShader();
            var mat = new Material(s) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_ShadowTint")) mat.SetColor("_ShadowTint", ShadowIndigo);
            if (mat.HasProperty("_RimColor")) mat.SetColor("_RimColor", WarmBulbGlow);
            if (mat.HasProperty("_RimStrength")) mat.SetFloat("_RimStrength", rimStrength);
            if (mat.HasProperty("_SpecStrength")) mat.SetFloat("_SpecStrength", specStrength);
            if (mat.HasProperty("_OutlineColor")) mat.SetColor("_OutlineColor", OutlineInk);
            if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", outlineWidth);
            if (emission.HasValue && mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", emission.Value);
            return mat;
        }

        public static Material MakeLitTransparent(string name, Color color)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            var mat = new Material(s) { name = name };
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return mat;
        }
    }
}
