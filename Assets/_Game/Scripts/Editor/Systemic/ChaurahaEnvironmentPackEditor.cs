#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ChaiThela.Effects;
using ChaiThela.Sprint1;

namespace ChaiThela.EditorTools
{
    /// <summary>
    /// 1-click Editor tools for Aakhiri Chai:
    /// 1. Populate Chauraha Environment & VFX Pack (places all 10 high-detail low-poly static props
    ///    using 1 shared URP Lit atlas material + attaches ChaurahaAtmosphereVFX to _GameSystems).
    /// 2. Clear Placed Props (Keep Prefabs & VFX) (removes placed prop group and rebuilds stored prefabs).
    /// 3. Snap Chalkboard UI Flush to Board (aligns DynamicBoardCanvas_A & B flush to wooden slate).
    /// </summary>
    public static class ChaurahaEnvironmentPackEditor
    {
        private const string PackFolder = "Assets/_Game/Art/EnvironmentPack";
        private const string AtlasPath = PackFolder + "/ChaurahaProps_Atlas.png";
        private const string SharedMatPath = PackFolder + "/Mat_ChaurahaProps.mat";

        [MenuItem("Chai Thela/2. Environment & Prefabs/Populate Chauraha Environment & VFX Pack", false, 30)]
        public static void PopulateEnvironmentAndVFX()
        {
            var world = GameObject.Find("World_IndianChauraha");
            if (world == null)
            {
                Debug.LogWarning("[EnvPack] 'World_IndianChauraha' not found in active scene. Open AakhiriChai_MainClean first.");
                return;
            }

            Material sharedMat = GetOrCreateSharedAtlasMaterial();

            // Rebuild clean container so repeated runs never duplicate props
            Transform existing = world.transform.Find("ChaurahaEnvironmentPack_V1");
            if (existing != null)
                Object.DestroyImmediate(existing.gameObject);

            var packRoot = new GameObject("ChaurahaEnvironmentPack_V1");
            packRoot.transform.SetParent(world.transform, false);

            // Sidewalk base Y is 0.16m around the northwest stall corner (-9.8, 0.16, 10.2)
            const float sy = 0.16f;

            // 1. Terracotta Matka Water Stand (cozy beside stall corner)
            PlaceStaticProp(packRoot.transform, "Env_MatkaWaterStand", new Vector3(-11.55f, sy, 10.75f), 25f, sharedMat);

            // 2. Tulsi Vrindavan Planter Pedestal (opposite sidewalk corner + near shop)
            PlaceStaticProp(packRoot.transform, "Env_TulsiPlanterPedestal", new Vector3(-12.2f, sy, 8.6f), 15f, sharedMat);
            PlaceStaticProp(packRoot.transform, "Env_TulsiPlanterPedestal_2", "Env_TulsiPlanterPedestal", new Vector3(-6.4f, sy, 13.8f), -20f, sharedMat);

            // 3. Brass Diya Lamp Stand (warm corner accent near stall & Tulsi)
            PlaceStaticProp(packRoot.transform, "Env_BrassDiyaLampStand", new Vector3(-11.6f, sy, 9.2f), 0f, sharedMat);

            // 4. Classic Indian Electric Pole & Transformer (street edge)
            PlaceStaticProp(packRoot.transform, "Env_ElectricPoleTransformer", new Vector3(-13.8f, sy, 11.4f), 90f, sharedMat);

            // 5. Painted Black & Yellow Sidewalk Safety Bollards (framing curb cleanly)
            PlaceStaticProp(packRoot.transform, "Env_Bollard_1", "Env_ConcreteBollardPainted", new Vector3(-8.4f, sy, 7.65f), 0f, sharedMat);
            PlaceStaticProp(packRoot.transform, "Env_Bollard_2", "Env_ConcreteBollardPainted", new Vector3(-10.8f, sy, 7.65f), 0f, sharedMat);
            PlaceStaticProp(packRoot.transform, "Env_Bollard_3", "Env_ConcreteBollardPainted", new Vector3(-6.8f, sy, 9.4f), 0f, sharedMat);

            // 6. Panchayat Covered Notice Board (near sidewalk back wall)
            PlaceStaticProp(packRoot.transform, "Env_PanchayatNoticeBoard", new Vector3(-12.8f, sy, 13.2f), 160f, sharedMat);

            // 7. Stacked Wooden Fruit Crates (lively street corner clutter, clear of player)
            PlaceStaticProp(packRoot.transform, "Env_WoodenFruitCrateStack", new Vector3(-7.0f, sy, 11.8f), -35f, sharedMat);

            // 8. Iconic Green Street Handpump (roadside utility corner)
            PlaceStaticProp(packRoot.transform, "Env_StreetHandpump", new Vector3(-13.1f, sy, 7.9f), 45f, sharedMat);

            // 9. Festive Marigold Toran Arch (hanging cleanly overhead near shopfront)
            PlaceStaticProp(packRoot.transform, "Env_MarigoldToranArch", new Vector3(-9.8f, 2.55f, 13.5f), 0f, sharedMat);

            // 10. Retro Roadside Paan/Shopfront Awning Sign
            PlaceStaticProp(packRoot.transform, "Env_PaanTapriSign", "Env_PaanTapriAwningSign", new Vector3(-5.8f, sy, 11.4f), -125f, sharedMat);

            // Attach ChaurahaAtmosphereVFX to _GameSystems so all 8 ambient particle systems run in Play Mode
            var sys = GameObject.Find("_GameSystems");
            if (sys != null && sys.GetComponent<ChaurahaAtmosphereVFX>() == null)
            {
                sys.AddComponent<ChaurahaAtmosphereVFX>();
                EditorUtility.SetDirty(sys);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("[EnvPack] Populated 10 unique low-poly Indian street props (1 shared URP Lit atlas material, static-batched) + ChaurahaAtmosphereVFX (8 ambient particle systems)!");
        }

        [MenuItem("Chai Thela/2. Environment & Prefabs/Clear Placed Props (Keep Prefabs & VFX)", false, 31)]
        public static void ClearPlacedPropsAndSavePrefabs()
        {
            // 1. Remove placed prop group from scene cleanly (Undo-safe)
            var world = GameObject.Find("World_IndianChauraha");
            int removed = 0;
            if (world != null)
            {
                Transform placed = world.transform.Find("ChaurahaEnvironmentPack_V1");
                if (placed != null)
                {
                    Undo.DestroyObjectImmediate(placed.gameObject);
                    removed = 1;
                }
            }

            // 2. Ensure all 10 models are saved as ready-to-drag Prefabs under Assets/_Game/Art/EnvironmentPack/Prefabs/
            int prefabsBuilt = BuildStoredPropPrefabs();

            if (removed > 0)
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            AssetDatabase.SaveAssets();
            Debug.Log($"[EnvPack] Cleared placed scene props (kept ChaurahaAtmosphereVFX) and stored {prefabsBuilt} ready-to-drag Prefabs in '{PackFolder}/Prefabs/'.");
        }

        private static int BuildStoredPropPrefabs()
        {
            Material sharedMat = GetOrCreateSharedAtlasMaterial();
            const string prefabFolder = PackFolder + "/Prefabs";
            if (!AssetDatabase.IsValidFolder(prefabFolder))
                AssetDatabase.CreateFolder(PackFolder, "Prefabs");

            string[] propAssets =
            {
                "Env_MatkaWaterStand",
                "Env_TulsiPlanterPedestal",
                "Env_BrassDiyaLampStand",
                "Env_ElectricPoleTransformer",
                "Env_ConcreteBollardPainted",
                "Env_PanchayatNoticeBoard",
                "Env_WoodenFruitCrateStack",
                "Env_StreetHandpump",
                "Env_MarigoldToranArch",
                "Env_PaanTapriAwningSign"
            };

            int built = 0;
            for (int i = 0; i < propAssets.Length; i++)
            {
                string objName = propAssets[i];
                string objPath = $"{PackFolder}/{objName}.obj";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(objPath);
                if (model == null) continue;

                // Use safe prefab name for PaanTapriSign so it never triggers AutoBinder "awning" keyword
                string safeName = objName == "Env_PaanTapriAwningSign" ? "Env_PaanTapriSign" : objName;
                string prefabPath = $"{prefabFolder}/{safeName}.prefab";

                var temp = Object.Instantiate(model);
                temp.name = safeName;

                var cols = temp.GetComponentsInChildren<Collider>(true);
                for (int c = 0; c < cols.Length; c++)
                    Object.DestroyImmediate(cols[c]);

                var renderers = temp.GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < renderers.Length; r++)
                {
                    if (sharedMat != null)
                        renderers[r].sharedMaterial = sharedMat;
                    renderers[r].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    renderers[r].receiveShadows = true;
                }

                var transforms = temp.GetComponentsInChildren<Transform>(true);
                StaticEditorFlags flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic;
                for (int t = 0; t < transforms.Length; t++)
                    GameObjectUtility.SetStaticEditorFlags(transforms[t].gameObject, flags);

                if (PrefabUtility.SaveAsPrefabAsset(temp, prefabPath) != null)
                    built++;
                Object.DestroyImmediate(temp);
            }
            return built;
        }

        [MenuItem("Chai Thela/1. Scene/Snap Chalkboard UI Flush to Board", false, 11)]
        public static void SnapAllChalkboardsFlush()
        {
#if UNITY_6000_4_OR_NEWER
            var boards = Object.FindObjectsByType<CustomSignboardInteract>(FindObjectsInactive.Include);
#else
            var boards = Object.FindObjectsByType<CustomSignboardInteract>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#endif
            int count = 0;
            for (int i = 0; i < boards.Length; i++)
            {
                if (boards[i] == null) continue;
                Undo.RecordObject(boards[i].gameObject, "Snap Chalkboard UI Flush");
                boards[i].SnapUIToBoardSurface();
                EditorUtility.SetDirty(boards[i].gameObject);
                count++;
            }

            if (count > 0)
            {
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                Debug.Log($"[EnvPack] Snapped UI canvases flush on {count} Chalkboard(s)!");
            }
            else
            {
                Debug.LogWarning("[EnvPack] No CustomSignboardInteract found in active scene.");
            }
        }

        private static void PlaceStaticProp(Transform parent, string assetName, Vector3 worldPos, float yawDeg, Material sharedMat)
            => PlaceStaticProp(parent, assetName, assetName, worldPos, yawDeg, sharedMat);

        private static void PlaceStaticProp(Transform parent, string instanceName, string objName, Vector3 worldPos, float yawDeg, Material sharedMat)
        {
            string assetPath = $"{PackFolder}/{objName}.obj";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[EnvPack] Missing 3D model at '{assetPath}'. Make sure the EnvironmentPack folder was extracted into Assets/_Game/Art/EnvironmentPack/.");
                return;
            }

            var inst = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject ?? Object.Instantiate(prefab, parent);
            inst.name = instanceName;
            inst.transform.position = worldPos;
            inst.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            inst.transform.localScale = Vector3.one;

            // Strip any imported colliders and assign the 1 shared URP Lit atlas material for single-batch rendering
            var cols = inst.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
                Object.DestroyImmediate(cols[i]);

            var renderers = inst.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (sharedMat != null)
                    renderers[i].sharedMaterial = sharedMat;
                renderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                renderers[i].receiveShadows = true;
            }

            // Mark fully static for Unity Static Batching & Occlusion Culling (near-zero CPU/GPU cost!)
            var transforms = inst.GetComponentsInChildren<Transform>(true);
            StaticEditorFlags flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic;
            for (int i = 0; i < transforms.Length; i++)
                GameObjectUtility.SetStaticEditorFlags(transforms[i].gameObject, flags);
        }

        private static Material GetOrCreateSharedAtlasMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SharedMatPath);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);

            if (mat == null)
            {
                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(urpLit) { name = "Mat_ChaurahaProps" };
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.22f);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.05f);
                AssetDatabase.CreateAsset(mat, SharedMatPath);
            }

            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
                EditorUtility.SetDirty(mat);
            }

            return mat;
        }
    }
}
#endif
