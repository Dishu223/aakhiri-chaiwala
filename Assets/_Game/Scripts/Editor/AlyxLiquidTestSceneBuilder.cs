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
    /// One-click generator that builds and opens a standalone sample scene
    /// (Assets/_Game/Scenes/AlyxLiquidTest.unity) demonstrating the Half-Life: Alyx
    /// plane-sliced sloshing liquid shader across 3 vessels (Cutting Glass, Patila, Kulhad).
    /// Also adds ChaiThela/URP/ChaiAlyxLiquid to Always Included Shaders automatically.
    /// </summary>
    public static class AlyxLiquidTestSceneBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/AlyxLiquidTest.unity";
        public const string MaterialFolder = "Assets/_Game/Materials/LiquidTest";
        private const string AlyxShaderName = "ChaiThela/URP/ChaiAlyxLiquid";
        private const string UrpLitShaderName = "Universal Render Pipeline/Lit";

        [MenuItem("Chai Thela/Tools/Build Alyx Liquid Test Scene", false, 50)]
        public static void BuildTestScene()
        {
            Shader alyxShader = Shader.Find(AlyxShaderName);
            if (alyxShader == null)
            {
                EditorUtility.DisplayDialog(
                    "Missing Shader",
                    $"Could not find shader '{AlyxShaderName}'.\n\nPlease make sure ChaiAlyxLiquid.shader is imported in Assets/_Game/Shaders/ with no compile errors.",
                    "OK");
                return;
            }

            EnsureFolder(MaterialFolder);
            EnsureFolder("Assets/_Game/Scenes");
            EnsureShaderAlwaysIncluded(alyxShader);

            Shader litShader = Shader.Find(UrpLitShaderName);
            if (litShader == null) litShader = Shader.Find("Standard");

            // Create / reuse test materials
            Material plinthMat = CreateOrUpdateLitMat($"{MaterialFolder}/Mat_AlyxTest_Plinth.mat", litShader, new Color(0.22f, 0.20f, 0.19f, 1f), 0.25f, 0f);
            Material floorMat = CreateOrUpdateLitMat($"{MaterialFolder}/Mat_AlyxTest_Floor.mat", litShader, new Color(0.14f, 0.14f, 0.16f, 1f), 0.15f, 0f);
            Material steelMat = CreateOrUpdateLitMat($"{MaterialFolder}/Mat_AlyxTest_Steel.mat", litShader, new Color(0.76f, 0.78f, 0.80f, 1f), 0.78f, 0.90f);
            Material clayMat = CreateOrUpdateLitMat($"{MaterialFolder}/Mat_AlyxTest_Kulhad.mat", litShader, new Color(0.68f, 0.36f, 0.22f, 1f), 0.18f, 0f);
            Material glassMat = CreateOrUpdateGlassMat($"{MaterialFolder}/Mat_AlyxTest_Glass.mat", litShader, new Color(0.86f, 0.94f, 0.98f, 0.22f));

            Material chaiCuttingMat = CreateOrUpdateLiquidMat(
                $"{MaterialFolder}/Mat_AlyxChai_Cutting.mat", alyxShader,
                new Color(0.72f, 0.34f, 0.10f, 0.96f),
                new Color(0.82f, 0.44f, 0.16f, 0.98f),
                0.08f);

            Material chaiMasalaMat = CreateOrUpdateLiquidMat(
                $"{MaterialFolder}/Mat_AlyxChai_Masala.mat", alyxShader,
                new Color(0.68f, 0.36f, 0.16f, 0.98f),
                new Color(0.76f, 0.44f, 0.21f, 0.99f),
                0.18f);

            Material chaiDoodhMat = CreateOrUpdateLiquidMat(
                $"{MaterialFolder}/Mat_AlyxChai_Doodh.mat", alyxShader,
                new Color(0.84f, 0.68f, 0.48f, 0.98f),
                new Color(0.90f, 0.78f, 0.60f, 0.99f),
                0.22f);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting & camera
            GameObject keyLightGo = new GameObject("KeyLight");
            Light keyLight = keyLightGo.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.intensity = 1.6f;
            keyLight.color = new Color(1.0f, 0.93f, 0.80f);
            keyLight.shadows = LightShadows.Soft;
            keyLightGo.transform.rotation = Quaternion.Euler(42f, -28f, 0f);

            GameObject fillLightGo = new GameObject("FillLight");
            Light fillLight = fillLightGo.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.intensity = 0.55f;
            fillLight.color = new Color(0.72f, 0.82f, 1.0f);
            fillLight.shadows = LightShadows.None;
            fillLightGo.transform.rotation = Quaternion.Euler(18f, 145f, 0f);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.11f, 0.13f, 1f);
            cam.fieldOfView = 36f;
            cam.nearClipPlane = 0.02f;
            camGo.transform.position = new Vector3(0f, 0.48f, -1.35f);
            camGo.transform.LookAt(new Vector3(0f, 0.24f, 0f));

            // Studio floor & plinth
            MakeBox("StudioFloor", floorMat, null, new Vector3(0f, -0.05f, 0f), new Vector3(6f, 0.1f, 6f));
            MakeBox("TestPlinth", plinthMat, null, new Vector3(0f, 0.06f, 0f), new Vector3(1.15f, 0.12f, 0.48f));
            const float topY = 0.12f;

            // Root rig
            GameObject rigGo = new GameObject("AlyxLiquidTestRig");
            AlyxLiquidTestRig rig = rigGo.AddComponent<AlyxLiquidTestRig>();

            // Build 3 test vessels
            var p1 = BuildVessel(
                "Vessel_CuttingGlass", rigGo.transform,
                new Vector3(-0.34f, topY + 0.11f, 0f),
                glassMat, chaiCuttingMat,
                outerRadius: 0.055f, innerRadius: 0.049f, height: 0.16f, isOpenTop: true);

            var p2 = BuildVessel(
                "Vessel_OpenPatila", rigGo.transform,
                new Vector3(0.0f, topY + 0.10f, 0f),
                steelMat, chaiMasalaMat,
                outerRadius: 0.095f, innerRadius: 0.088f, height: 0.12f, isOpenTop: true);

            var p3 = BuildVessel(
                "Vessel_DoodhKulhad", rigGo.transform,
                new Vector3(0.36f, topY + 0.10f, 0f),
                clayMat, chaiDoodhMat,
                outerRadius: 0.062f, innerRadius: 0.056f, height: 0.13f, isOpenTop: true);

            rig.vesselPivots = new[] { p1.pivot, p2.pivot, p3.pivot };
            rig.liquids = new[] { p1.liquid, p2.liquid, p3.liquid };

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Selection.activeGameObject = rigGo;

            Debug.Log($"[AlyxLiquidTestSceneBuilder] Created {ScenePath}. Press Play to test sliders, Auto-Sway (T), and Shake (Space)!");
        }

        private static (Transform pivot, ChaiAlyxLiquidController liquid) BuildVessel(
            string name, Transform parent, Vector3 localPos,
            Material vesselMat, Material liquidMat,
            float outerRadius, float innerRadius, float height, bool isOpenTop)
        {
            GameObject pivotGo = new GameObject(name);
            pivotGo.transform.SetParent(parent, false);
            pivotGo.transform.localPosition = localPos;

            // Outer shell (half-height offset so pivot sits near the middle for natural wrist-tilt)
            GameObject shellGo = new GameObject($"{name}_Shell");
            shellGo.transform.SetParent(pivotGo.transform, false);
            shellGo.transform.localPosition = Vector3.zero;
            MeshFilter shellMf = shellGo.AddComponent<MeshFilter>();
            MeshRenderer shellMr = shellGo.AddComponent<MeshRenderer>();
            string meshPath = $"{MaterialFolder}/Mesh_{name}.asset";
            Mesh savedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (savedMesh == null)
            {
                savedMesh = CreateHollowCupMesh(outerRadius, innerRadius, height, 28, isOpenTop);
                savedMesh.name = $"Mesh_{name}";
                AssetDatabase.CreateAsset(savedMesh, meshPath);
            }
            shellMf.sharedMesh = savedMesh;
            shellMr.sharedMaterial = vesselMat;

            // Inner closed 3D liquid volume (primitive cylinder scaled to fit snugly inside shell)
            GameObject liqGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            liqGo.name = $"{name}_Liquid";
            liqGo.transform.SetParent(pivotGo.transform, false);
            liqGo.transform.localPosition = Vector3.zero;
            liqGo.transform.localScale = new Vector3(innerRadius * 1.94f, height * 0.48f, innerRadius * 1.94f);
            Collider col = liqGo.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);

            MeshRenderer liqMr = liqGo.GetComponent<MeshRenderer>();
            liqMr.sharedMaterial = liquidMat;
            liqMr.shadowCastingMode = ShadowCastingMode.Off;

            ChaiAlyxLiquidController ctrl = liqGo.AddComponent<ChaiAlyxLiquidController>();
            SerializedObject so = new SerializedObject(ctrl);
            SerializedProperty rendProp = so.FindProperty("targetRenderer");
            if (rendProp != null) rendProp.objectReferenceValue = liqMr;
            SerializedProperty hProp = so.FindProperty("vesselHeightMeters");
            if (hProp != null) hProp.floatValue = height;
            so.ApplyModifiedPropertiesWithoutUndo();

            return (pivotGo.transform, ctrl);
        }

        private static Mesh CreateHollowCupMesh(float outerR, float innerR, float height, int segments, bool openTop)
        {
            float halfH = height * 0.5f;
            float baseThickness = 0.008f;

            // Build outer wall + rim + inner wall + bottom disc so the interior is visible from above
            int ringVerts = segments + 1;
            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();

            void AddCylinderWall(float r, float y0, float y1, bool flipNormals)
            {
                int start = verts.Count;
                for (int i = 0; i < ringVerts; i++)
                {
                    float a = (i / (float)segments) * Mathf.PI * 2f;
                    float x = Mathf.Cos(a) * r;
                    float z = Mathf.Sin(a) * r;
                    verts.Add(new Vector3(x, y0, z));
                    verts.Add(new Vector3(x, y1, z));
                }
                for (int i = 0; i < segments; i++)
                {
                    int b0 = start + i * 2;
                    int t0 = b0 + 1;
                    int b1 = b0 + 2;
                    int t1 = b0 + 3;
                    if (!flipNormals)
                    {
                        tris.Add(b0); tris.Add(t0); tris.Add(b1);
                        tris.Add(b1); tris.Add(t0); tris.Add(t1);
                    }
                    else
                    {
                        tris.Add(b0); tris.Add(b1); tris.Add(t0);
                        tris.Add(b1); tris.Add(t1); tris.Add(t0);
                    }
                }
            }

            void AddRingCap(float rIn, float rOut, float y, bool faceUp)
            {
                int start = verts.Count;
                for (int i = 0; i < ringVerts; i++)
                {
                    float a = (i / (float)segments) * Mathf.PI * 2f;
                    float c = Mathf.Cos(a);
                    float s = Mathf.Sin(a);
                    verts.Add(new Vector3(c * rIn, y, s * rIn));
                    verts.Add(new Vector3(c * rOut, y, s * rOut));
                }
                for (int i = 0; i < segments; i++)
                {
                    int i0 = start + i * 2;
                    int o0 = i0 + 1;
                    int i1 = i0 + 2;
                    int o1 = i0 + 3;
                    if (faceUp)
                    {
                        tris.Add(i0); tris.Add(i1); tris.Add(o0);
                        tris.Add(i1); tris.Add(o1); tris.Add(o0);
                    }
                    else
                    {
                        tris.Add(i0); tris.Add(o0); tris.Add(i1);
                        tris.Add(i1); tris.Add(o0); tris.Add(o1);
                    }
                }
            }

            void AddDisc(float r, float y, bool faceUp)
            {
                int centerIdx = verts.Count;
                verts.Add(new Vector3(0f, y, 0f));
                int start = verts.Count;
                for (int i = 0; i < ringVerts; i++)
                {
                    float a = (i / (float)segments) * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r));
                }
                for (int i = 0; i < segments; i++)
                {
                    int v0 = start + i;
                    int v1 = start + i + 1;
                    if (faceUp)
                    {
                        tris.Add(centerIdx); tris.Add(v1); tris.Add(v0);
                    }
                    else
                    {
                        tris.Add(centerIdx); tris.Add(v0); tris.Add(v1);
                    }
                }
            }

            AddCylinderWall(outerR, -halfH, halfH, false);
            AddCylinderWall(innerR, -halfH + baseThickness, halfH, true);
            if (openTop) AddRingCap(innerR, outerR, halfH, true);
            AddDisc(innerR, -halfH + baseThickness, true);
            AddDisc(outerR, -halfH, false);

            Mesh m = new Mesh { name = "ProceduralHollowVessel" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static GameObject MakeBox(string name, Material mat, Transform parent, Vector3 pos, Vector3 scale)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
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

        private static Material CreateOrUpdateGlassMat(string path, Shader shader, Color color)
        {
            Material mat = CreateOrUpdateLitMat(path, shader, color, 0.96f, 0.05f);
            // Configure URP Lit transparent surface + renderQueue Transparent+10 (3010)
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.SetShaderPassEnabled("ShadowCaster", false);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = 3010; // Renders over the sloshing liquid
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
        }
    }
}
