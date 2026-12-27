using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using ChaiThela.Effects;

namespace ChaiThela.EditorTools
{
    /// <summary>
    /// One-click Unity Editor tool that configures the 4K clear glass bottle PBR textures,
    /// pairs Bottle_ClearGlass_24cm.obj with the exact matching Bottle_LiquidInner_24cm.obj volume,
    /// wires ChaiAlyxLiquidController + AlyxLiquidTestRig, and saves/opens:
    /// Assets/_Game/Scenes/BottleLiquidPreview.unity
    /// </summary>
    public static class GlassBottleLiquidPreviewBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/BottleLiquidPreview.unity";
        public const string MaterialFolder = "Assets/_Game/Materials/BottlePreview";
        public const string BottleObjPath = "Assets/_Game/Models/GlassBottle/Bottle_ClearGlass_24cm.obj";
        public const string LiquidObjPath = "Assets/_Game/Models/GlassBottle/Bottle_LiquidInner_24cm.obj";

        private const string BaseColorTexPath = "Assets/_Game/Textures/GlassBottle/T_ClearGlass_BaseColor_4K.png";
        private const string MetSmoothTexPath = "Assets/_Game/Textures/GlassBottle/T_ClearGlass_MetallicSmoothness_4K.png";
        private const string RoughTexPath = "Assets/_Game/Textures/GlassBottle/T_ClearGlass_Roughness_4K.png";
        private const string NormalTexPath = "Assets/_Game/Textures/GlassBottle/T_ClearGlass_Normal_4K.png";
        private const string ThicknessTexPath = "Assets/_Game/Textures/GlassBottle/T_ClearGlass_Thickness_4K.png";

        private const string AlyxShaderName = "ChaiThela/URP/ChaiAlyxLiquid";
        private const string UrpLitShaderName = "Universal Render Pipeline/Lit";

        [MenuItem("Chai Thela/Tools/Build Glass Bottle Liquid Preview Scene", false, 51)]
        public static void BuildBottlePreviewScene()
        {
            Shader alyxShader = Shader.Find(AlyxShaderName);
            if (alyxShader == null)
            {
                EditorUtility.DisplayDialog(
                    "Missing Shader",
                    $"Could not find shader '{AlyxShaderName}'.\n\nPlease import Step 2.4 (ChaiAlyxLiquid.shader & ChaiAlyxLiquidController.cs) first.",
                    "OK");
                return;
            }

            GameObject bottlePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BottleObjPath);
            GameObject liquidPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LiquidObjPath);
            if (bottlePrefab == null || liquidPrefab == null)
            {
                EditorUtility.DisplayDialog(
                    "Missing Bottle Assets",
                    $"Could not find bottle meshes at:\n- {BottleObjPath}\n- {LiquidObjPath}\n\nPlease extract the bottle asset ZIP into Assets/ first.",
                    "OK");
                return;
            }

            EnsureFolder(MaterialFolder);
            EnsureFolder("Assets/_Game/Scenes");
            EnsureShaderAlwaysIncluded(alyxShader);

            // Configure 4K texture import settings cleanly
            ConfigureTextureImporter(BaseColorTexPath, isNormal: false, isSrgb: true);
            ConfigureTextureImporter(MetSmoothTexPath, isNormal: false, isSrgb: false);
            ConfigureTextureImporter(RoughTexPath, isNormal: false, isSrgb: false);
            ConfigureTextureImporter(NormalTexPath, isNormal: true, isSrgb: false);
            ConfigureTextureImporter(ThicknessTexPath, isNormal: false, isSrgb: false);
            AssetDatabase.Refresh();

            Texture2D baseColorTex = AssetDatabase.LoadAssetAtPath<Texture2D>(BaseColorTexPath);
            Texture2D metSmoothTex = AssetDatabase.LoadAssetAtPath<Texture2D>(MetSmoothTexPath);
            Texture2D normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(NormalTexPath);

            Shader litShader = Shader.Find(UrpLitShaderName);
            if (litShader == null) litShader = Shader.Find("Standard");

            Material floorMat = CreateOrUpdateLitMat($"{MaterialFolder}/Mat_BottlePreview_Floor.mat", litShader, new Color(0.84f, 0.85f, 0.87f, 1f), 0.12f, 0f);
            Material plinthMat = CreateOrUpdateLitMat($"{MaterialFolder}/Mat_BottlePreview_Plinth.mat", litShader, new Color(0.76f, 0.77f, 0.79f, 1f), 0.18f, 0f);
            Material glassMat = CreateOrUpdateGlassMat($"{MaterialFolder}/Mat_ClearGlass_4K.mat", litShader, baseColorTex, metSmoothTex, normalTex);
            Material chaiMat = CreateOrUpdateLiquidMat(
                $"{MaterialFolder}/Mat_BottleLiquid_Chai.mat", alyxShader,
                new Color(0.70f, 0.32f, 0.10f, 0.96f),
                new Color(0.80f, 0.42f, 0.15f, 0.98f),
                0.10f);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Neutral bright studio lighting for clear glass readability
            GameObject keyLightGo = new GameObject("StudioKeyLight");
            Light keyLight = keyLightGo.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.intensity = 1.65f;
            keyLight.color = new Color(1.0f, 0.98f, 0.95f);
            keyLight.shadows = LightShadows.Soft;
            keyLightGo.transform.rotation = Quaternion.Euler(36f, -34f, 0f);

            GameObject rimLightGo = new GameObject("StudioRimLight");
            Light rimLight = rimLightGo.AddComponent<Light>();
            rimLight.type = LightType.Directional;
            rimLight.intensity = 0.75f;
            rimLight.color = new Color(0.90f, 0.95f, 1.0f);
            rimLight.shadows = LightShadows.None;
            rimLightGo.transform.rotation = Quaternion.Euler(18f, 148f, 0f);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.80f, 0.81f, 0.83f, 1f);
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.02f;
            camGo.transform.position = new Vector3(0f, 0.24f, -0.62f);
            camGo.transform.LookAt(new Vector3(0f, 0.16f, 0f));

            // Studio cyclorama floor & plinth
            MakeBox("StudioFloor", floorMat, new Vector3(0f, -0.05f, 0f), new Vector3(6f, 0.1f, 6f));
            MakeBox("BottlePlinth", plinthMat, new Vector3(0f, 0.03f, 0f), new Vector3(0.45f, 0.06f, 0.45f));
            const float topY = 0.06f;

            // Rig root
            GameObject rigGo = new GameObject("BottleLiquidPreviewRig");
            AlyxLiquidTestRig rig = rigGo.AddComponent<AlyxLiquidTestRig>();
            rig.fillAmount = 0.62f;
            rig.autoSway = true;

            // Pivot centered near bottle mid-height (0.12 m above base) for natural wrist-tilt
            GameObject pivotGo = new GameObject("GlassBottle_Pivot");
            pivotGo.transform.SetParent(rigGo.transform, false);
            pivotGo.transform.localPosition = new Vector3(0f, topY + 0.12f, 0f);

            // Outer 24cm clear glass bottle (bottom-center pivot offset by -0.12m)
            GameObject bottleInst = (GameObject)PrefabUtility.InstantiatePrefab(bottlePrefab, pivotGo.transform);
            bottleInst.name = "Bottle_ClearGlass_24cm";
            bottleInst.transform.localPosition = new Vector3(0f, -0.12f, 0f);
            bottleInst.transform.localRotation = Quaternion.identity;
            bottleInst.transform.localScale = Vector3.one;
            foreach (MeshRenderer mr in bottleInst.GetComponentsInChildren<MeshRenderer>(true))
            {
                mr.sharedMaterial = glassMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }

            // Matching inner closed 3D liquid volume (fills punt, body, rounded shoulder, and neck!)
            GameObject liquidInst = (GameObject)PrefabUtility.InstantiatePrefab(liquidPrefab, pivotGo.transform);
            liquidInst.name = "Bottle_LiquidInner_24cm";
            liquidInst.transform.localPosition = new Vector3(0f, -0.12f, 0f);
            liquidInst.transform.localRotation = Quaternion.identity;
            liquidInst.transform.localScale = Vector3.one;

            MeshRenderer liqMr = liquidInst.GetComponentInChildren<MeshRenderer>(true);
            ChaiAlyxLiquidController ctrl = null;
            if (liqMr != null)
            {
                liqMr.sharedMaterial = chaiMat;
                liqMr.shadowCastingMode = ShadowCastingMode.Off;

                ctrl = liqMr.gameObject.AddComponent<ChaiAlyxLiquidController>();
                SerializedObject so = new SerializedObject(ctrl);
                SerializedProperty rendProp = so.FindProperty("targetRenderer");
                if (rendProp != null) rendProp.objectReferenceValue = liqMr;
                SerializedProperty hProp = so.FindProperty("vesselHeightMeters");
                if (hProp != null) hProp.floatValue = 0.194f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            rig.vesselPivots = new[] { pivotGo.transform };
            rig.liquids = ctrl != null ? new[] { ctrl } : new ChaiAlyxLiquidController[0];

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Selection.activeGameObject = rigGo;

            Debug.Log($"[GlassBottleLiquidPreviewBuilder] Created {ScenePath}. Press Play to test Fill, Tilt, Auto-Sway (T), and Shake (Space)!");
        }

        private static void ConfigureTextureImporter(string assetPath, bool isNormal, bool isSrgb)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            bool dirty = false;
            TextureImporterType targetType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != targetType) { importer.textureType = targetType; dirty = true; }
            if (importer.sRGBTexture != isSrgb) { importer.sRGBTexture = isSrgb; dirty = true; }
            if (importer.maxTextureSize != 4096) { importer.maxTextureSize = 4096; dirty = true; }
            if (importer.wrapMode != TextureWrapMode.Repeat) { importer.wrapMode = TextureWrapMode.Repeat; dirty = true; }
            if (importer.filterMode != FilterMode.Trilinear) { importer.filterMode = FilterMode.Trilinear; dirty = true; }

            if (dirty) importer.SaveAndReimport();
        }

        private static GameObject MakeBox(string name, Material mat, Vector3 pos, Vector3 scale)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = mat;
            return go;
        }

        private static Material CreateOrUpdateLitMat(string path, Shader shader, Color color, float smoothness, float metallic)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateGlassMat(string path, Shader shader, Texture2D baseColorTex, Texture2D metSmoothTex, Texture2D normalTex)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (baseColorTex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", baseColorTex);
            if (metSmoothTex != null && mat.HasProperty("_MetallicGlossMap"))
            {
                mat.SetTexture("_MetallicGlossMap", metSmoothTex);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 1f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (normalTex != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normalTex);
                mat.SetFloat("_BumpScale", 0.35f);
                mat.EnableKeyword("_NORMALMAP");
            }

            // URP Lit Transparent + renderQueue 3010 (renders cleanly over sloshing liquid)
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.SetShaderPassEnabled("ShadowCaster", false);
            mat.SetShaderPassEnabled("DepthOnly", false);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = 3010;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateLiquidMat(string path, Shader shader, Color baseCol, Color topCol, float foam)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetColor("_BaseColor", baseCol);
            mat.SetColor("_TopColor", topCol);
            mat.SetFloat("_FoamAmount", foam);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string full = Path.GetFullPath(assetPath);
            Directory.CreateDirectory(full);
            AssetDatabase.Refresh();
        }

        private static void EnsureShaderAlwaysIncluded(Shader shader)
        {
            Object[] gfxAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (gfxAssets == null || gfxAssets.Length == 0 || gfxAssets[0] == null) return;
            Object graphicsAsset = gfxAssets[0];
            SerializedObject so = new SerializedObject(graphicsAsset);
            SerializedProperty arr = so.FindProperty("m_AlwaysIncludedShaders");
            if (arr == null) return;

            for (int i = 0; i < arr.arraySize; i++)
            {
                if (arr.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                    return;
            }
            int idx = arr.arraySize;
            arr.InsertArrayElementAtIndex(idx);
            arr.GetArrayElementAtIndex(idx).objectReferenceValue = shader;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(graphicsAsset);
        }
    }
}
