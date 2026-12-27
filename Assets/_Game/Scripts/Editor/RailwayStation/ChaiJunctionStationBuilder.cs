#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ChaiThela.CameraTools;
using ChaiThela.RailwayStation.Runtime;

namespace ChaiThela.EditorTools.RailwayStation
{
    /// <summary>
    /// Master 1-Click Generator for Aakhiri Chai's 10x Expanded, QA-Verified,
    /// Live Circular-Track Railway Station Preview Scene (v3)!
    /// Menu: Chai Thela -> Generate Railway Station Preview Scene
    /// </summary>
    public static class ChaiJunctionStationBuilder
    {
        public const string PreviewScenePath = "Assets/_Game/Scenes/AakhiriChai_RailwayStation_Preview.unity";
        public const string MeshAssetPath    = StationMaterialBank.RootDir + "/ChaiJunction_Meshes.asset";

        [MenuItem("Chai Thela/Generate Railway Station Preview Scene", false, 10)]
        public static void GenerateStationPreviewScene()
        {
            EditorUtility.DisplayProgressBar("Chai Junction v3 (10x + Circular Trains)", "Building PBR Material Bank...", 0.12f);
            try
            {
                EnsureFolder("Assets/_Game/Scenes");
                EnsureFolder(StationMaterialBank.RootDir);

                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                var mats = new StationMaterialBank();
                mats.BuildAll();

                var root = new GameObject("ChaiJunction_RailwayStation_Root");
                var walkColRoot = new GameObject("Station_WalkColliders");
                walkColRoot.transform.SetParent(root.transform, false);

                var obstacleColRoot = new GameObject("Station_ObstacleColliders");
                obstacleColRoot.transform.SetParent(root.transform, false);

                var walkGraphGo = new GameObject("Station_WalkwayGraph");
                walkGraphGo.transform.SetParent(root.transform, false);
                var walkGraph = walkGraphGo.AddComponent<StationWalkwayGraph>();

                var batcher = new StationMeshBatcher();

                EditorUtility.DisplayProgressBar("Chai Junction v3", "Building 10x World, QA-Fixed Bridges & Walkways...", 0.34f);
                StationArchitectureBuilder.Build(batcher, mats, walkColRoot.transform, walkGraph);

                EditorUtility.DisplayProgressBar("Chai Junction v3", "Building 3 Circular Track Loops & Dynamic Trains...", 0.56f);
                StationTrainsAndTracksBuilder.Build(batcher, mats, root.transform);

                EditorUtility.DisplayProgressBar("Chai Junction v3", "Populating De-Conflicted Shops, Props & Colliders...", 0.72f);
                StationShopsAndPropsBuilder.Build(batcher, mats, obstacleColRoot.transform);

                EditorUtility.DisplayProgressBar("Chai Junction v3", "Persisting Batched Static Meshes...", 0.84f);
                var meshParent = new GameObject("Station_CombinedMeshes");
                meshParent.transform.SetParent(root.transform, false);
                batcher.BuildAndSave(meshParent.transform, MeshAssetPath);

                // GPU-Instanced Foliage across 10x world
                var foliageGo = new GameObject("Station_Instanced_Foliage");
                foliageGo.transform.SetParent(root.transform, false);
                var foliage = foliageGo.AddComponent<StationInstancedFoliage>();
                foliage.TrunkMaterial = mats.DarkWood;
                foliage.CanopyMaterial = mats.FoliageGreen;
                foliage.BougainvilleaMaterial = mats.MarigoldGlow;
                foliage.BuildProceduralMeshesAndInstances();

                // Atmosphere Volumetric Beams & Particles
                StationAtmosphereVFXBuilder.Build(root.transform);

                // Preview Camera with 1800m Far Clip + Walk Mode + Follow Train + Live Timetable HUD
                var camGo = new GameObject("StationPreview_MainCamera");
                camGo.tag = "MainCamera";
                var cam = camGo.AddComponent<Camera>();
                cam.fieldOfView = 52f;
                cam.nearClipPlane = 0.20f;
                cam.farClipPlane = 1800f;
                cam.allowHDR = true;
                camGo.AddComponent<AudioListener>();
                camGo.AddComponent<StationPreviewFlyCam>();

                EditorUtility.DisplayProgressBar("Chai Junction v3", "Persisting Golden-Dusk URP PostFX & Runtime Guard...", 0.94f);
                StationLightingAndPostFXBuilder.BuildAll(root.transform, mats, cam);

                EditorSceneManager.SaveScene(scene, PreviewScenePath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                Debug.Log($"[ChaiJunction v3] Built 10x Station + 3 Circular Dynamic Trains + Zero-Overlap Bridges + PlayMode PostFX Guard! Saved to {PreviewScenePath}");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
#endif
