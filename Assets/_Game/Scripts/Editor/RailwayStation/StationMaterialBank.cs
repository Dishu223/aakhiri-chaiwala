#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ChaiThela.EditorTools.RailwayStation
{
    /// <summary>
    /// Procedural PBR Texture & URP 17 Material Library (v2 AAA Upgrade) for Chai Junction:
    /// - Full Albedo + Sobel Tangent-Space Normal + Metallic/Smoothness + Cavity AO maps (DX12-safe)
    /// - ClearCoat enamel sheen on WAP-7, LHB, WDM-3A, ICF & Auto-Rickshaw paint
    /// - Custom URP 17 Transmissive Refractive Glass with interior warm parallax glow
    /// - Custom URP 17 Volumetric Light Beam cones (depth-faded + 3D dust wisps)
    /// - Custom Procedural Golden-Dusk-to-Twilight Skybox material
    /// - Calibrated HDR emissives for ACES Filmic Bloom
    /// </summary>
    public class StationMaterialBank
    {
        public const string RootDir = "Assets/Generated/ChaiJunction";
        public const string TexDir  = RootDir + "/Textures";
        public const string MatDir  = RootDir + "/Materials";

        public Material HeritageBrick, SandstoneTrim, CreamPlaster, TerrazzoTile, ConcreteDeck, TactileYellow;
        public Material AsphaltRoad, GraniteBallast, ConcreteSleeper, SteelRail, DarkWood;
        public Material CastIronGreen, StructuralSteel, CorrugatedRoof, SkylightGlass, BrassGold;
        public Material Wap7White, Wap7Red, LhbSilver, Wdm3aOrange, IcfBlue, IcfCream, TrainUnderframe;
        public Material TrainWindowGlow, WarmLampGlow, HeadlightGlow, HeadlightBeam;
        public Material SignalRed, SignalYellow, SignalGreen;
        public Material AutoGreen, AutoYellow, WheelerBlue, IrctcTerracotta, FoliageGreen, TerracottaPot, MarigoldGlow, PrimeBayGold;
        public Material StationNameboard, ClockFace, CoachLED, SkylineSilhouette;

        // v2 Upgraded Special Materials
        public Material WarmVolumetricBeam, CoolVolumetricBeam, DuskSkyboxMat;

        public void BuildAll()
        {
            EnsureDirs();
            Shader litShader   = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            Shader glassShader = Shader.Find("ChaiJunction/TransmissiveGlass") ?? litShader;
            Shader beamShader  = Shader.Find("ChaiJunction/VolumetricLightBeam") ?? unlitShader;
            Shader skyShader   = Shader.Find("ChaiJunction/DuskSkybox");

            // 1. Procedural Albedo Textures + Extracted Heightfields for PBR Maps
            var rawTerrazzo  = MakeTerrazzoTex(256);
            var rawBrick     = MakeBrickTex(256);
            var rawCorrug    = MakeCorrugatedTex(128);
            var rawBallast   = MakeBallastTex(256);
            var rawTactile   = MakeTactileTex(128);
            var rawAsphalt   = MakeAsphaltTex(256);
            var rawWood      = MakeWoodGrainTex(128);
            var rawSandstone = MakeSandstoneTex(128);

            var hTerrazzo  = StationPBRMapGenerator.ExtractLuminanceHeight(rawTerrazzo);
            var hBrick     = StationPBRMapGenerator.ExtractLuminanceHeight(rawBrick);
            var hCorrug    = StationPBRMapGenerator.ExtractLuminanceHeight(rawCorrug);
            var hBallast   = StationPBRMapGenerator.ExtractLuminanceHeight(rawBallast);
            var hTactile   = StationPBRMapGenerator.ExtractLuminanceHeight(rawTactile);
            var hAsphalt   = StationPBRMapGenerator.ExtractLuminanceHeight(rawAsphalt);
            var hWood      = StationPBRMapGenerator.ExtractLuminanceHeight(rawWood);
            var hSandstone = StationPBRMapGenerator.ExtractLuminanceHeight(rawSandstone);

            var texTerrazzo  = SaveTex("Tex_Terrazzo.png",       rawTerrazzo);
            var texBrick     = SaveTex("Tex_HeritageBrick.png",  rawBrick);
            var texCorrug    = SaveTex("Tex_CorrugatedTin.png",  rawCorrug);
            var texBallast   = SaveTex("Tex_GraniteBallast.png", rawBallast);
            var texTactile   = SaveTex("Tex_TactileYellow.png",  rawTactile);
            var texAsphalt   = SaveTex("Tex_Asphalt.png",        rawAsphalt);
            var texWood      = SaveTex("Tex_DarkWood.png",       rawWood);
            var texSandstone = SaveTex("Tex_Sandstone.png",      rawSandstone);
            var texNameboard = SaveTex("Tex_StationBoard.png",   MakeStationBoardTex(512, 128), TextureWrapMode.Clamp);
            var texClock     = SaveTex("Tex_ClockFace.png",      MakeClockFaceTex(256), TextureWrapMode.Clamp);
            var texLED       = SaveTex("Tex_CoachLED.png",       MakeCoachLedTex(256, 64), TextureWrapMode.Clamp);

            // 2. Generate DX12-Safe Sobel Normal + Metallic/Smoothness + Cavity AO Sets
            var pbrBrick     = StationPBRMapGenerator.GenerateAndPersist(TexDir, "PBR_Brick",     hBrick,     256, 3.2f, 0.00f, 0.18f, 0.16f, 0.90f);
            var pbrTerrazzo  = StationPBRMapGenerator.GenerateAndPersist(TexDir, "PBR_Terrazzo",  hTerrazzo,  256, 1.4f, 0.02f, 0.56f, 0.22f, 0.65f);
            var pbrCorrug    = StationPBRMapGenerator.GenerateAndPersist(TexDir, "PBR_Corrug",    hCorrug,    128, 3.8f, 0.72f, 0.42f, 0.24f, 0.85f);
            var pbrBallast   = StationPBRMapGenerator.GenerateAndPersist(TexDir, "PBR_Ballast",   hBallast,   256, 4.4f, 0.00f, 0.14f, 0.18f, 0.95f);
            var pbrTactile   = StationPBRMapGenerator.GenerateAndPersist(TexDir, "PBR_Tactile",   hTactile,   128, 2.8f, 0.00f, 0.30f, 0.18f, 0.70f);
            var pbrAsphalt   = StationPBRMapGenerator.GenerateAndPersist(TexDir, "PBR_Asphalt",   hAsphalt,   256, 2.4f, 0.00f, 0.18f, 0.16f, 0.85f);
            var pbrWood      = StationPBRMapGenerator.GenerateAndPersist(TexDir, "PBR_Wood",      hWood,      128, 2.2f, 0.00f, 0.36f, 0.20f, 0.75f);
            var pbrSandstone = StationPBRMapGenerator.GenerateAndPersist(TexDir, "PBR_Sandstone", hSandstone, 128, 2.5f, 0.00f, 0.24f, 0.14f, 0.80f);

            // 3. Architecture & Ground PBR Materials
            HeritageBrick    = MakeMat(litShader, "Mat_HeritageBrick",    new Color(0.76f, 0.34f, 0.25f), 0.0f, 0.20f, texBrick);
            StationPBRMapGenerator.ApplyPbrSet(HeritageBrick, pbrBrick, bumpScale: 1.15f, occlusionStrength: 0.88f);

            SandstoneTrim    = MakeMat(litShader, "Mat_SandstoneTrim",    new Color(0.86f, 0.74f, 0.56f), 0.0f, 0.24f, texSandstone);
            StationPBRMapGenerator.ApplyPbrSet(SandstoneTrim, pbrSandstone, bumpScale: 0.85f, occlusionStrength: 0.75f);

            CreamPlaster     = MakeMat(litShader, "Mat_CreamPlaster",     new Color(0.92f, 0.87f, 0.76f), 0.0f, 0.22f, texSandstone);
            StationPBRMapGenerator.ApplyPbrSet(CreamPlaster, pbrSandstone, bumpScale: 0.45f, occlusionStrength: 0.55f);

            TerrazzoTile     = MakeMat(litShader, "Mat_TerrazzoTile",     new Color(0.88f, 0.84f, 0.78f), 0.02f, 0.54f, texTerrazzo);
            StationPBRMapGenerator.ApplyPbrSet(TerrazzoTile, pbrTerrazzo, bumpScale: 0.60f, occlusionStrength: 0.65f);

            ConcreteDeck     = MakeMat(litShader, "Mat_ConcreteDeck",     new Color(0.56f, 0.55f, 0.52f), 0.0f, 0.22f, texSandstone);
            StationPBRMapGenerator.ApplyPbrSet(ConcreteDeck, pbrSandstone, bumpScale: 0.70f, occlusionStrength: 0.70f);

            TactileYellow    = MakeMat(litShader, "Mat_TactileYellow",    new Color(0.96f, 0.78f, 0.12f), 0.0f, 0.32f, texTactile);
            StationPBRMapGenerator.ApplyPbrSet(TactileYellow, pbrTactile, bumpScale: 1.05f, occlusionStrength: 0.65f);

            AsphaltRoad      = MakeMat(litShader, "Mat_AsphaltRoad",      new Color(0.24f, 0.25f, 0.27f), 0.0f, 0.18f, texAsphalt);
            StationPBRMapGenerator.ApplyPbrSet(AsphaltRoad, pbrAsphalt, bumpScale: 0.90f, occlusionStrength: 0.80f);

            GraniteBallast   = MakeMat(litShader, "Mat_GraniteBallast",   new Color(0.54f, 0.50f, 0.46f), 0.0f, 0.14f, texBallast);
            StationPBRMapGenerator.ApplyPbrSet(GraniteBallast, pbrBallast, bumpScale: 1.35f, occlusionStrength: 0.92f);

            ConcreteSleeper  = MakeMat(litShader, "Mat_ConcreteSleeper",  new Color(0.62f, 0.60f, 0.56f), 0.0f, 0.16f, texSandstone);
            StationPBRMapGenerator.ApplyPbrSet(ConcreteSleeper, pbrSandstone, bumpScale: 0.75f, occlusionStrength: 0.75f);

            SteelRail        = MakeMat(litShader, "Mat_SteelRail",        new Color(0.62f, 0.60f, 0.58f), 0.92f, 0.78f);
            DarkWood         = MakeMat(litShader, "Mat_DarkWood",         new Color(0.42f, 0.24f, 0.13f), 0.0f, 0.36f, texWood);
            StationPBRMapGenerator.ApplyPbrSet(DarkWood, pbrWood, bumpScale: 0.85f, occlusionStrength: 0.72f);

            CastIronGreen    = MakeMat(litShader, "Mat_CastIronGreen",    new Color(0.14f, 0.27f, 0.22f), 0.62f, 0.52f);
            StructuralSteel  = MakeMat(litShader, "Mat_StructuralSteel",  new Color(0.34f, 0.38f, 0.42f), 0.72f, 0.48f);

            CorrugatedRoof   = MakeMat(litShader, "Mat_CorrugatedRoof",   new Color(0.48f, 0.52f, 0.56f), 0.68f, 0.44f, texCorrug);
            StationPBRMapGenerator.ApplyPbrSet(CorrugatedRoof, pbrCorrug, bumpScale: 1.15f, occlusionStrength: 0.82f);

            BrassGold        = MakeMat(litShader, "Mat_BrassGold",        new Color(0.90f, 0.68f, 0.24f), 0.92f, 0.78f);

            // 4. Glossy ClearCoat Rolling Stock & Auto Enamels
            Wap7White        = MakeClearCoatMat(litShader, "Mat_Wap7White",   new Color(0.92f, 0.92f, 0.90f), 0.25f, 0.76f);
            Wap7Red          = MakeClearCoatMat(litShader, "Mat_Wap7Red",     new Color(0.76f, 0.13f, 0.15f), 0.28f, 0.76f);
            LhbSilver        = MakeClearCoatMat(litShader, "Mat_LhbSilver",   new Color(0.78f, 0.80f, 0.82f), 0.78f, 0.78f);
            Wdm3aOrange      = MakeClearCoatMat(litShader, "Mat_Wdm3aOrange", new Color(0.88f, 0.36f, 0.12f), 0.26f, 0.72f);
            IcfBlue          = MakeClearCoatMat(litShader, "Mat_IcfBlue",     new Color(0.11f, 0.26f, 0.58f), 0.24f, 0.72f);
            IcfCream         = MakeClearCoatMat(litShader, "Mat_IcfCream",    new Color(0.90f, 0.87f, 0.78f), 0.14f, 0.62f);
            TrainUnderframe  = MakeMat(litShader, "Mat_TrainUnderframe",      new Color(0.15f, 0.16f, 0.18f), 0.52f, 0.36f);

            // 5. Transmissive Refractive Glass Materials (URP 17 _CameraOpaqueTexture)
            SkylightGlass    = MakeTransmissiveGlass(glassShader, "Mat_SkylightGlass",
                new Color(0.68f, 0.82f, 0.92f, 0.28f), new Color(0.85f, 0.92f, 1.0f), 0.0f, 1.55f);
            TrainWindowGlow  = MakeTransmissiveGlass(glassShader, "Mat_TrainWindowGlow",
                new Color(0.20f, 0.26f, 0.32f, 0.42f), new Color(1.00f, 0.66f, 0.28f) * 1.65f, 1.15f, 1.25f);

            // 6. Calibrated HDR Emissives (for ACES Bloom Threshold ~0.95)
            WarmLampGlow     = MakeEmissive(litShader, "Mat_WarmLampGlow",    new Color(1.00f, 0.92f, 0.72f), new Color(1.00f, 0.72f, 0.34f) * 3.2f);
            HeadlightGlow    = MakeEmissive(litShader, "Mat_HeadlightGlow",   new Color(1.00f, 0.97f, 0.86f), new Color(1.00f, 0.92f, 0.70f) * 4.5f);
            SignalRed        = MakeEmissive(litShader, "Mat_SignalRed",       new Color(1.0f, 0.14f, 0.10f),  new Color(1.0f, 0.10f, 0.06f) * 3.2f);
            SignalYellow     = MakeEmissive(litShader, "Mat_SignalYellow",    new Color(1.0f, 0.78f, 0.10f),  new Color(1.0f, 0.74f, 0.08f) * 2.8f);
            SignalGreen      = MakeEmissive(litShader, "Mat_SignalGreen",     new Color(0.16f, 0.98f, 0.38f), new Color(0.12f, 0.98f, 0.36f) * 3.0f);

            // 7. Volumetric Light Beam Materials (Depth-faded + 3D Dust Wisps)
            HeadlightBeam      = MakeVolumetricBeam(beamShader, "Mat_HeadlightBeam",      new Color(1.00f, 0.88f, 0.56f, 0.26f), 2.0f, 2.2f);
            WarmVolumetricBeam = MakeVolumetricBeam(beamShader, "Mat_WarmVolumetricBeam", new Color(1.00f, 0.68f, 0.34f, 0.20f), 2.3f, 2.6f);
            CoolVolumetricBeam = MakeVolumetricBeam(beamShader, "Mat_CoolVolumetricBeam", new Color(0.76f, 0.90f, 1.00f, 0.16f), 2.4f, 2.6f);

            // 8. Procedural Dusk Skybox Material
            if (skyShader != null)
            {
                string skyPath = $"{MatDir}/Mat_DuskSkybox.mat";
                DuskSkyboxMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
                if (DuskSkyboxMat == null) { DuskSkyboxMat = new Material(skyShader) { name = "Mat_DuskSkybox" }; AssetDatabase.CreateAsset(DuskSkyboxMat, skyPath); }
                else { DuskSkyboxMat.shader = skyShader; }
                EditorUtility.SetDirty(DuskSkyboxMat);
            }

            // 9. Props, Signage & Skyline
            AutoGreen         = MakeClearCoatMat(litShader, "Mat_AutoGreen",  new Color(0.10f, 0.48f, 0.24f), 0.22f, 0.68f);
            AutoYellow        = MakeClearCoatMat(litShader, "Mat_AutoYellow", new Color(0.96f, 0.76f, 0.10f), 0.18f, 0.65f);
            WheelerBlue       = MakeMat(litShader, "Mat_WheelerBlue",         new Color(0.12f, 0.34f, 0.64f), 0.12f, 0.42f);
            IrctcTerracotta   = MakeMat(litShader, "Mat_IrctcTerracotta",     new Color(0.76f, 0.28f, 0.16f), 0.10f, 0.38f);
            FoliageGreen      = MakeMat(litShader, "Mat_FoliageGreen",        new Color(0.18f, 0.44f, 0.20f), 0.00f, 0.20f);
            TerracottaPot     = MakeMat(litShader, "Mat_TerracottaPot",       new Color(0.72f, 0.36f, 0.20f), 0.00f, 0.24f, texSandstone);
            MarigoldGlow      = MakeEmissive(litShader, "Mat_MarigoldGlow",   new Color(1.00f, 0.62f, 0.08f), new Color(1.00f, 0.56f, 0.06f) * 2.0f);
            PrimeBayGold      = MakeEmissive(litShader, "Mat_PrimeBayGold",   new Color(0.96f, 0.74f, 0.18f), new Color(0.95f, 0.68f, 0.12f) * 1.1f);

            StationNameboard  = MakeMat(litShader, "Mat_StationNameboard",    Color.white, 0.0f, 0.30f, texNameboard);
            ClockFace         = MakeEmissive(litShader, "Mat_ClockFace",      Color.white, new Color(1.00f, 0.86f, 0.60f) * 1.85f, texClock);
            CoachLED          = MakeEmissive(litShader, "Mat_CoachLED",       Color.white, new Color(1.00f, 0.40f, 0.10f) * 3.4f, texLED);
            SkylineSilhouette = MakeMat(litShader, "Mat_SkylineSilhouette",   new Color(0.16f, 0.14f, 0.22f), 0.0f, 0.10f);

            AssetDatabase.SaveAssets();
        }

        private static void EnsureDirs()
        {
            Directory.CreateDirectory(TexDir);
            Directory.CreateDirectory(MatDir);
        }

        private static Texture2D SaveTex(string fileName, Texture2D tex, TextureWrapMode wrap = TextureWrapMode.Repeat)
        {
            string path = Path.Combine(TexDir, fileName).Replace('\\', '/');
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.wrapMode = wrap;
                imp.filterMode = FilterMode.Trilinear;
                imp.anisoLevel = 8;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material MakeMat(Shader sh, string name, Color col, float metallic, float smooth, Texture2D tex = null)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(sh) { name = name }; AssetDatabase.CreateAsset(mat, path); }
            else { mat.shader = sh; }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_Color"))     mat.SetColor("_Color", col);
            if (mat.HasProperty("_Metallic"))  mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness", smooth);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeClearCoatMat(Shader sh, string name, Color col, float metallic, float smooth)
        {
            var mat = MakeMat(sh, name, col, metallic, smooth);
            if (mat.HasProperty("_ClearCoatMask"))       mat.SetFloat("_ClearCoatMask", 0.65f);
            if (mat.HasProperty("_ClearCoatSmoothness")) mat.SetFloat("_ClearCoatSmoothness", 0.90f);
            mat.EnableKeyword("_CLEARCOAT");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeEmissive(Shader sh, string name, Color col, Color emission, Texture2D tex = null)
        {
            var mat = MakeMat(sh, name, col, 0.05f, 0.55f, tex);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeTransmissiveGlass(Shader sh, string name, Color tint, Color interiorGlow, float glowIntensity, float reflIntensity)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(sh) { name = name }; AssetDatabase.CreateAsset(mat, path); }
            else { mat.shader = sh; }

            if (mat.HasProperty("_BaseColor"))              mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_InteriorGlowColor"))      mat.SetColor("_InteriorGlowColor", interiorGlow);
            if (mat.HasProperty("_InteriorGlowIntensity"))  mat.SetFloat("_InteriorGlowIntensity", glowIntensity);
            if (mat.HasProperty("_ReflectionIntensity"))    mat.SetFloat("_ReflectionIntensity", reflIntensity);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeVolumetricBeam(Shader sh, string name, Color beamColor, float fresnel, float depthFade)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(sh) { name = name }; AssetDatabase.CreateAsset(mat, path); }
            else { mat.shader = sh; }

            if (mat.HasProperty("_BeamColor"))     mat.SetColor("_BeamColor", beamColor);
            if (mat.HasProperty("_FresnelPower"))  mat.SetFloat("_FresnelPower", fresnel);
            if (mat.HasProperty("_SoftDepthFade")) mat.SetFloat("_SoftDepthFade", depthFade);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ─── Procedural Albedo Textures ───────────────────────────────────────

        private static Texture2D MakeTerrazzoTex(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
            var rng = new System.Random(101);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                bool grout = (x % 64 < 2) || (y % 64 < 2);
                Color c = grout ? new Color(0.48f, 0.45f, 0.41f) : new Color(0.84f, 0.80f, 0.74f);
                if (!grout)
                {
                    float n = (float)rng.NextDouble();
                    if (n > 0.93f) c = new Color(0.58f, 0.54f, 0.48f);
                    else if (n < 0.06f) c = new Color(0.94f, 0.91f, 0.85f);
                }
                tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeBrickTex(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
            int rows = 16, cols = 8;
            int rh = s / rows, cw = s / cols;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                int row = y / rh;
                int ox = (x + (row % 2 == 0 ? 0 : cw / 2)) % s;
                bool mortar = (y % rh < 2) || (ox % cw < 2);
                if (mortar) tex.SetPixel(x, y, new Color(0.68f, 0.63f, 0.55f));
                else
                {
                    int bId = row * 31 + (ox / cw) * 17;
                    float shade = 0.84f + ((bId * 19) % 100) * 0.0028f;
                    float grain = (Mathf.PerlinNoise(x * 0.15f, y * 0.15f) - 0.5f) * 0.08f;
                    tex.SetPixel(x, y, new Color(0.74f * shade + grain, 0.30f * shade + grain * 0.6f, 0.22f * shade + grain * 0.5f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeCorrugatedTex(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(x / (float)s * Mathf.PI * 24f);
                float v = Mathf.Lerp(0.60f, 1.0f, wave);
                float rust = Mathf.PerlinNoise(x * 0.12f, y * 0.12f) > 0.78f ? 0.18f : 0f;
                Color c = Color.Lerp(new Color(v, v, v * 1.03f), new Color(0.46f, 0.25f, 0.15f), rust);
                tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeBallastTex(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
            var rng = new System.Random(202);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float v = 0.38f + (float)rng.NextDouble() * 0.48f;
                float tint = (float)rng.NextDouble() * 0.06f;
                tex.SetPixel(x, y, new Color(v + tint, v, v - tint * 0.5f));
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeTactileTex(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = (x % 16) - 8f;
                float dy = (y % 16) - 8f;
                bool dot = (dx * dx + dy * dy) < 16f;
                tex.SetPixel(x, y, dot ? new Color(1.0f, 0.88f, 0.24f) : new Color(0.84f, 0.64f, 0.08f));
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeAsphaltTex(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
            var rng = new System.Random(303);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float v = 0.70f + (float)rng.NextDouble() * 0.30f;
                tex.SetPixel(x, y, new Color(v, v, v));
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeWoodGrainTex(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float g = Mathf.PerlinNoise(x * 0.04f, y * 0.32f);
                float v = Mathf.Lerp(0.68f, 1.0f, g);
                tex.SetPixel(x, y, new Color(v, v * 0.94f, v * 0.88f));
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeSandstoneTex(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float n1 = Mathf.PerlinNoise(x * 0.09f, y * 0.09f);
                float n2 = Mathf.PerlinNoise(x * 0.28f + 11f, y * 0.28f + 7f);
                float v = Mathf.Lerp(0.82f, 1.0f, n1 * 0.65f + n2 * 0.35f);
                tex.SetPixel(x, y, new Color(v, v * 0.98f, v * 0.94f));
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeStationBoardTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            Color yellow = new Color(0.98f, 0.78f, 0.08f);
            Color black  = new Color(0.08f, 0.08f, 0.10f);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, (x < 8 || x >= w - 8 || y < 8 || y >= h - 8) ? black : yellow);
            DrawText(tex, "CHAI JN.", 44, 42, 7, black);
            for (int y = 20; y < 27; y++)
            for (int x = 44; x < w - 44; x++)
                tex.SetPixel(x, y, black);
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeClockFaceTex(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
            float c = s * 0.5f, r = s * 0.46f;
            Color cream = new Color(0.97f, 0.94f, 0.84f);
            Color ink   = new Color(0.10f, 0.10f, 0.12f);
            Color brass = new Color(0.76f, 0.58f, 0.18f);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                tex.SetPixel(x, y, d > r ? brass : (d > r - 6f ? ink : cream));
            }
            for (int h = 0; h < 12; h++)
            {
                float a = h * Mathf.PI / 6f;
                for (float t = r - 24f; t < r - 9f; t += 1f)
                    FillDisc(tex, c + Mathf.Sin(a) * t, c + Mathf.Cos(a) * t, (h % 3 == 0) ? 3.5f : 2.0f, ink);
            }
            for (float t = 0; t < r * 0.55f; t += 1f) FillDisc(tex, c, c - t, 3.5f, ink);
            for (float t = 0; t < r * 0.78f; t += 1f) FillDisc(tex, c + t, c, 2.5f, ink);
            FillDisc(tex, c, c, 7f, brass);
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeCoachLedTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            Color bg = new Color(0.06f, 0.06f, 0.08f);
            Color led = new Color(1.00f, 0.34f, 0.08f);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) tex.SetPixel(x, y, bg);
            DrawText(tex, "12951 B2", 18, 16, 4, led);
            tex.Apply();
            return tex;
        }

        private static void FillDisc(Texture2D tex, float cx, float cy, float rad, Color col)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - rad)), x1 = Mathf.Min(tex.width - 1, Mathf.CeilToInt(cx + rad));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - rad)), y1 = Mathf.Min(tex.height - 1, Mathf.CeilToInt(cy + rad));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= rad * rad) tex.SetPixel(x, y, col);
        }

        private static void DrawText(Texture2D tex, string text, int sx, int sy, int scale, Color col)
        {
            int cx = sx;
            for (int i = 0; i < text.Length; i++)
            {
                string[] g = GetGlyph(text[i]);
                for (int row = 0; row < 5; row++)
                for (int c = 0; c < 4; c++)
                    if (g[4 - row][c] == '#')
                        for (int py = 0; py < scale; py++)
                        for (int px = 0; px < scale; px++)
                        {
                            int tx = cx + c * scale + px, ty = sy + row * scale + py;
                            if (tx >= 0 && tx < tex.width && ty >= 0 && ty < tex.height) tex.SetPixel(tx, ty, col);
                        }
                cx += 5 * scale;
            }
        }

        private static string[] GetGlyph(char ch) => char.ToUpperInvariant(ch) switch
        {
            'C' => new[] { "####", "#...", "#...", "#...", "####" },
            'H' => new[] { "#..#", "#..#", "####", "#..#", "#..#" },
            'A' => new[] { ".##.", "#..#", "####", "#..#", "#..#" },
            'I' => new[] { "####", ".##.", ".##.", ".##.", "####" },
            'J' => new[] { "####", "..#.", "..#.", "#.#.", "###." },
            'N' => new[] { "#..#", "##.#", "#.##", "#..#", "#..#" },
            'B' => new[] { "###.", "#..#", "###.", "#..#", "###." },
            '1' => new[] { ".##.", "..#.", "..#.", "..#.", "####" },
            '2' => new[] { "####", "...#", "####", "#...", "####" },
            '5' => new[] { "####", "#...", "####", "...#", "####" },
            '9' => new[] { "####", "#..#", "####", "...#", "####" },
            '.' => new[] { "....", "....", "....", ".##.", ".##." },
            _   => new[] { "....", "....", "....", "....", "...." }
        };
    }
}
#endif
