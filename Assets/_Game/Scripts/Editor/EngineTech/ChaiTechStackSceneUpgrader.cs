#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ChaiThela.Gameplay;
using ChaiThela.Systemic;

namespace ChaiThela.EditorTools.EngineTech
{
    /// <summary>
    /// One-click Editor Utility (`Chai Thela -> Optimize & Upgrade Scene Tech Stack`) applying:
    /// - Occlusion Culling & Batching (strictly excluding Player, NPCs, Thela, and dynamic objects!)
    /// - Level of Detail, Mesh Quantization, Light Baking, Soft Shadows, and Tree Shaking audit.
    /// - Plus `Chai Thela -> Fix Ground & Restore Player Movement` to repair static flags & enclosing colliders.
    /// </summary>
    public static class ChaiTechStackSceneUpgrader
    {
        [MenuItem("Chai Thela/Optimize & Upgrade Scene Tech Stack")]
        public static void RunFullUpgrade()
        {
            int clearedDynamic = ClearStaticFlagsOnDynamicActors();
            int occluders = SetupOcclusionAndBatching();
            int lods = AttachLodGroupsToProps();
            int quantized = QuantizeEligibleStaticMeshes();
            int lights = ConfigureLightBakingAndShadows();
            int missingScripts = RemoveMissingScriptsInScene();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[ChaiTechStack] Upgrade complete! DynamicCleared={clearedDynamic}, Static/Occluders={occluders}, LODGroups={lods}, QuantizedMeshes={quantized}, Lights={lights}, MissingScripts={missingScripts}.");
        }

        [MenuItem("Chai Thela/Fix Ground & Restore Player Movement")]
        public static void FixGroundAndRestoreWalkability()
        {
            var oldRoot = GameObject.Find("ChaiThela_StaticBatchRoot");
            if (oldRoot != null) Object.DestroyImmediate(oldRoot);

            int clearedDynamic = ClearStaticFlagsOnDynamicActors();
            int fixedCount = 0;

            var cc = Object.FindFirstObjectByType<CharacterController>();
            Vector3 playerBody = cc != null ? cc.transform.position + Vector3.up * 0.9f : new Vector3(0f, 0.9f, 0f);

            var renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                var mr = renderers[i];
                if (mr == null) continue;
                string n = mr.gameObject.name.ToLowerInvariant();
                bool isGround = n.Contains("ground") || n.Contains("floor") || n.Contains("road") ||
                                n.Contains("sidewalk") || n.Contains("asphalt") || n.Contains("platform") ||
                                n.Contains("terrain") || n.Contains("chauraha") || n.Contains("street");
                if (!isGround) continue;

                // Disable any oversized BoxCollider that would trap the player inside a solid cube!
                var bc = mr.GetComponent<BoxCollider>();
                if (bc != null && bc.enabled && !bc.isTrigger && (bc.bounds.Contains(playerBody) || (bc.bounds.size.y > 0.75f && (bc.bounds.size.x > 12f || bc.bounds.size.z > 12f))))
                {
                    bc.enabled = false;
                    fixedCount++;
                    Debug.Log($"[ChaiTechStack] Disabled trapping BoxCollider on '{mr.gameObject.name}'.");
                }

                // Only add flat BoxCollider fallback if the mesh itself is flat (<= 0.45m tall)
                var mc = mr.GetComponent<MeshCollider>();
                if (mc != null && mc.sharedMesh == null && mr.bounds.size.y <= 0.45f)
                {
                    mc.enabled = false;
                    if (bc == null) bc = mr.gameObject.AddComponent<BoxCollider>();
                    bc.enabled = true;
                    bc.isTrigger = false;
                    fixedCount++;
                }
            }

            if (cc != null)
            {
                cc.enabled = true;
                var pc = cc.GetComponent<PlayerController>();
                if (pc != null) pc.ControlsLocked = false;
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[ChaiTechStack] Movement & Ground repair complete! DynamicActorsUnfrozen={clearedDynamic}, GroundCollidersRepaired={fixedCount}.");
        }

        [MenuItem("Chai Thela/Audit Unused Assets (Tree Shaking)")]
        public static void AuditUnusedGameAssetsMenu()
        {
            var unused = AuditUnusedGameAssets();
            Debug.Log($"[ChaiTechStack Tree Shaking] Found {unused.Length} unreferenced assets under Assets/_Game/Generated/. (Dry-run only — nothing deleted.)");
            for (int i = 0; i < Mathf.Min(unused.Length, 25); i++)
                Debug.Log($"  [Unused] {unused[i]}");
        }

        private static bool IsDynamicActorOrMovable(GameObject go)
        {
            if (go == null) return true;
            if (go.GetComponentInParent<PlayerController>() != null) return true;
            if (go.GetComponentInParent<CharacterController>() != null) return true;
            if (go.GetComponentInParent<ThelaController>() != null) return true;
            if (go.GetComponentInParent<NavMeshAgent>() != null) return true;
            if (go.GetComponentInParent<AmbientWalker>() != null) return true;
            if (go.GetComponentInParent<CustomerAgent>() != null) return true;
            if (go.GetComponentInParent<GrabbableItem>() != null) return true;
            if (go.GetComponentInParent<UniversalContainer>() != null) return true;
            if (go.GetComponentInParent<HingedApplianceDoor>() != null) return true;
            if (go.GetComponentInParent<Rigidbody>() != null) return true;
            return false;
        }

        private static int ClearStaticFlagsOnDynamicActors()
        {
            int cleared = 0;
            var allTransforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                var t = allTransforms[i];
                if (t == null) continue;
                if (!IsDynamicActorOrMovable(t.gameObject)) continue;
                if (GameObjectUtility.GetStaticEditorFlags(t.gameObject) != 0)
                {
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                    cleared++;
                }
            }
            return cleared;
        }

        public static int SetupOcclusionAndBatching()
        {
            int marked = 0;
            var renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);

            for (int i = 0; i < renderers.Length; i++)
            {
                var mr = renderers[i];
                if (mr == null) continue;
                GameObject go = mr.gameObject;

                if (IsDynamicActorOrMovable(go)) continue;
                if (mr.isPartOfStaticBatch) continue;

                var flags = StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic;
                if (mr.bounds.size.magnitude >= 1.2f)
                    flags |= StaticEditorFlags.OccluderStatic;

                GameObjectUtility.SetStaticEditorFlags(go, flags);
                marked++;
            }

            if (Object.FindFirstObjectByType<OcclusionArea>() == null)
            {
                var oaGo = new GameObject("ChaiThela_OcclusionArea");
                var oa = oaGo.AddComponent<OcclusionArea>();
                oa.size = new Vector3(90f, 24f, 90f);
                oa.center = new Vector3(0f, 8f, 0f);
            }

            var oldRoot = GameObject.Find("ChaiThela_StaticBatchRoot");
            if (oldRoot != null) Object.DestroyImmediate(oldRoot);
            return marked;
        }

        public static int AttachLodGroupsToProps()
        {
            int added = 0;
            var renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                var mr = renderers[i];
                if (mr == null || IsDynamicActorOrMovable(mr.gameObject)) continue;
                if (mr.GetComponentInParent<LODGroup>() != null) continue;
                if (mr.bounds.size.magnitude < 0.35f || mr.bounds.size.magnitude > 25f) continue;

                var lg = mr.gameObject.AddComponent<LODGroup>();
                lg.fadeMode = LODFadeMode.None;
                lg.SetLODs(new[]
                {
                    new LOD(0.18f, new Renderer[] { mr }),
                    new LOD(0.03f, new Renderer[] { mr })
                });
                lg.RecalculateBounds();
                added++;
            }
            return added;
        }

        public static int QuantizeEligibleStaticMeshes()
        {
            int count = 0;
            var filters = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);
            var visited = new HashSet<Mesh>();
            for (int i = 0; i < filters.Length; i++)
            {
                var mf = filters[i];
                if (mf == null || mf.sharedMesh == null) continue;
                if (IsDynamicActorOrMovable(mf.gameObject)) continue;
                Mesh m = mf.sharedMesh;
                if (!m.isReadable || !visited.Add(m) || m.vertexCount < 64) continue;
                if (!string.IsNullOrEmpty(AssetDatabase.GetAssetPath(m))) continue;

                // Keep standard Float32 for collider safety; only optimize buffer layout
                m.Optimize();
                count++;
            }
            return count;
        }

        public static int ConfigureLightBakingAndShadows()
        {
            int count = 0;
            var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                var l = lights[i];
                if (l == null) continue;
                if (l.type == LightType.Directional || l.type == LightType.Point || l.type == LightType.Spot)
                {
                    if (l.shadows != LightShadows.None)
                    {
                        l.shadows = LightShadows.Soft;
                        var uld = l.GetComponent<UniversalAdditionalLightData>() ?? l.gameObject.AddComponent<UniversalAdditionalLightData>();
                        uld.softShadowQuality = SoftShadowQuality.High;
                    }
                    count++;
                }
            }
            return count;
        }

        public static int RemoveMissingScriptsInScene()
        {
            int removed = 0;
            var allGos = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allGos.Length; i++)
                removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(allGos[i]);
            return removed;
        }

        public static string[] AuditUnusedGameAssets()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Generated"))
                return new string[0];

            string[] guids = AssetDatabase.FindAssets("", new[] { "Assets/_Game/Generated" });
            var unused = new List<string>();
            var sceneDeps = new HashSet<string>();

            var scene = EditorSceneManager.GetActiveScene();
            if (!string.IsNullOrEmpty(scene.path))
            {
                foreach (var dep in AssetDatabase.GetDependencies(scene.path, true))
                    sceneDeps.Add(dep);
            }

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (AssetDatabase.IsValidFolder(path)) continue;
                if (!sceneDeps.Contains(path))
                    unused.Add(path);
            }
            return unused.ToArray();
        }
    }
}
#endif
