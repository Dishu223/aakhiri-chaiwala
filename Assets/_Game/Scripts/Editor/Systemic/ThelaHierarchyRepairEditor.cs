#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Gameplay;
using ChaiThela.Advanced;

namespace ChaiThela.EditorTools.Systemic
{
    /// <summary>
    /// 1-click diagnostic and repair tool for pushable Thela carts whose visual mesh stays frozen
    /// while ingredients & colliders move (caused by Static/BatchingStatic flags, unparented VisualModel,
    /// or drifted localPosition on VisualModel/Thela_Basic_Chai).
    /// </summary>
    public static class ThelaHierarchyRepairEditor
    {
        [MenuItem("Chai Thela/Diagnose & Repair Thela Cart Hierarchy")]
        public static void DiagnoseAndRepairThelas()
        {
            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Repair Thela Cart Hierarchy");

            int staticCleared = 0;
            int visualsFixed = 0;

            // 1. Repair Starter Thela(s) (ThelaController / ChaiThela_Main)
            var thelas = FindAll<ThelaController>();
            if (thelas.Length == 0)
            {
                Debug.LogWarning("[ThelaRepair] No ThelaController found in the open scene.");
            }

            for (int i = 0; i < thelas.Length; i++)
            {
                var tc = thelas[i];
                if (tc == null) continue;
                bool modified = false;

                int clearedHere = ClearStaticFlagsRecursively(tc.gameObject);
                staticCleared += clearedHere;
                if (clearedHere > 0) modified = true;

                Debug.Log($"[ThelaRepair] Inspecting ThelaController '{GetPath(tc.transform)}' at world pos {tc.transform.position:F2}");

                Transform vis = tc.transform.Find(BlenderAssetIntegrator.VisualContainerName);
                bool hasVisibleBody = vis != null && HasEnabledRenderer(vis);

                if (vis != null)
                {
                    if (!vis.gameObject.activeSelf)
                    {
                        Undo.RecordObject(vis.gameObject, "Enable Thela VisualModel");
                        vis.gameObject.SetActive(true);
                        visualsFixed++;
                        modified = true;
                    }

                    Vector2 visXZ = new Vector2(vis.localPosition.x, vis.localPosition.z);
                    if (visXZ.magnitude > 0.35f || Mathf.Abs(vis.localPosition.y) > 0.75f)
                    {
                        Debug.LogWarning($"[ThelaRepair] '{GetPath(vis)}' had drifted localPosition {vis.localPosition:F2} — snapping back to (0,0,0)!", vis.gameObject);
                        Undo.RecordObject(vis, "Recenter Thela VisualModel");
                        vis.localPosition = Vector3.zero;
                        visualsFixed++;
                        modified = true;
                    }

                    for (int c = 0; c < vis.childCount; c++)
                    {
                        var ch = vis.GetChild(c);
                        if (ch == null) continue;
                        Vector2 chXZ = new Vector2(ch.localPosition.x, ch.localPosition.z);
                        if (chXZ.magnitude > 1.25f)
                        {
                            Debug.LogWarning($"[ThelaRepair] Visual child '{GetPath(ch)}' drifted horizontally to {ch.localPosition:F2} — recentering XZ!", ch.gameObject);
                            Undo.RecordObject(ch, "Recenter Thela Visual Child");
                            ch.localPosition = new Vector3(0f, ch.localPosition.y, 0f);
                            visualsFixed++;
                            modified = true;
                        }
                    }

                    hasVisibleBody = HasEnabledRenderer(vis);
                }

                if (!hasVisibleBody)
                {
                    bool reattached = false;

                    // Search for an unparented/detached Thela_Basic_Chai sitting outside ChaiThela_Main
                    Transform orphan = FindClosestOrphanThelaVisual(tc.transform);
                    if (orphan != null)
                    {
                        bool isInnerPrefabChild = PrefabUtility.IsPartOfPrefabInstance(orphan.gameObject) &&
                                                  !PrefabUtility.IsOutermostPrefabInstanceRoot(orphan.gameObject);

                        if (isInnerPrefabChild)
                        {
                            var pRoot = PrefabUtility.GetOutermostPrefabInstanceRoot(orphan.gameObject);
                            Debug.LogWarning($"[ThelaRepair] Orphan '{GetPath(orphan)}' is an inner child of prefab '{(pRoot != null ? pRoot.name : "unknown")}' and cannot be re-parented directly. Attaching a fresh Thela_Basic visual instead.", orphan.gameObject);
                        }
                        else
                        {
                            float dist = Vector3.Distance(tc.transform.position, orphan.position);
                            Debug.LogWarning($"[ThelaRepair] Found detached cart visual '{GetPath(orphan)}' ({dist:F2}m away from '{tc.name}') — re-parenting under '{tc.name}/VisualModel'!", orphan.gameObject);

                            if (vis == null)
                            {
                                var containerGo = new GameObject(BlenderAssetIntegrator.VisualContainerName);
                                Undo.RegisterCreatedObjectUndo(containerGo, "Create Thela VisualModel");
                                containerGo.transform.SetParent(tc.transform, false);
                                vis = containerGo.transform;
                            }
                            Undo.RecordObject(vis, "Reset VisualModel Transform");
                            vis.localPosition = Vector3.zero;
                            vis.localRotation = Quaternion.identity;
                            vis.localScale = Vector3.one;

                            staticCleared += ClearStaticFlagsRecursively(orphan.gameObject);

                            // Preserve Blender's baked Z-up -> Y-up localRotation so the cart does not tip over!
                            Quaternion preservedLocalRot = orphan.localRotation;
                            Undo.SetTransformParent(orphan, vis, false, "Re-Parent Detached Thela Visual");

                            if (orphan.parent == vis)
                            {
                                Undo.RecordObject(orphan, "Align Re-Parented Thela Visual");
                                orphan.localRotation = preservedLocalRot;
                                orphan.localPosition = Vector3.zero;

                                // Ground bottom cleanly at local y = 0 and center XZ using tight local mesh bounds
                                if (TryComputeTightLocalBounds(vis, orphan, out Bounds lb))
                                {
                                    orphan.localPosition = new Vector3(-lb.center.x, -lb.min.y, -lb.center.z);
                                }
                                visualsFixed++;
                                modified = true;
                                reattached = true;
                            }
                            else
                            {
                                Debug.LogWarning($"[ThelaRepair] Could not re-parent '{GetPath(orphan)}' (prefab restriction); attaching a fresh Thela_Basic visual instead.", orphan.gameObject);
                            }
                        }
                    }

                    if (!reattached)
                    {
                        bool hadContainer = tc.transform.Find(BlenderAssetIntegrator.VisualContainerName) != null;
                        var attached = BlenderAssetIntegrator.TryAttachByKey(tc.gameObject, "Thela_Basic", Vector3.zero, Vector3.zero, 1.888f, true, false);
                        if (attached != null)
                        {
                            if (!hadContainer)
                            {
                                var createdContainer = tc.transform.Find(BlenderAssetIntegrator.VisualContainerName);
                                if (createdContainer != null)
                                    Undo.RegisterCreatedObjectUndo(createdContainer.gameObject, "Create Thela VisualModel");
                            }
                            else
                            {
                                Undo.RegisterCreatedObjectUndo(attached, "Re-Attach Thela_Basic Visual");
                            }
                            staticCleared += ClearStaticFlagsRecursively(attached);
                            Debug.LogWarning($"[ThelaRepair] Re-attached fresh 'Thela_Basic' FBX visual directly onto '{tc.name}'!", attached);
                            visualsFixed++;
                            modified = true;
                        }
                        else
                        {
                            int reenabled = ReenableProceduralBody(tc.transform);
                            if (reenabled > 0)
                            {
                                Debug.LogWarning($"[ThelaRepair] FBX not found; re-enabled {reenabled} procedural body renderer(s) on '{tc.name}'.", tc.gameObject);
                                visualsFixed++;
                                modified = true;
                            }
                        }
                    }
                }

                if (modified)
                {
                    EditorUtility.SetDirty(tc.gameObject);
                    EditorSceneManager.MarkSceneDirty(tc.gameObject.scene);
                }
            }

            // 2. Repair Flagship Advanced Thela(s) too (clear static flags & verify VisualModel alignment)
            var advThelas = FindAll<AdvancedThelaController>();
            for (int i = 0; i < advThelas.Length; i++)
            {
                var adv = advThelas[i];
                if (adv == null) continue;
                bool modified = false;

                int clearedHere = ClearStaticFlagsRecursively(adv.gameObject);
                staticCleared += clearedHere;
                if (clearedHere > 0) modified = true;

                Debug.Log($"[ThelaRepair] Inspected AdvancedThelaController '{GetPath(adv.transform)}' at world pos {adv.transform.position:F2}");

                Transform vis = adv.transform.Find(BlenderAssetIntegrator.VisualContainerName);
                if (vis != null)
                {
                    Vector2 visXZ = new Vector2(vis.localPosition.x, vis.localPosition.z);
                    if (visXZ.magnitude > 0.35f || Mathf.Abs(vis.localPosition.y) > 0.75f)
                    {
                        Debug.LogWarning($"[ThelaRepair] '{GetPath(vis)}' had drifted localPosition {vis.localPosition:F2} — snapping back to (0,0,0)!", vis.gameObject);
                        Undo.RecordObject(vis, "Recenter AdvancedThela VisualModel");
                        vis.localPosition = Vector3.zero;
                        visualsFixed++;
                        modified = true;
                    }
                }

                if (modified)
                {
                    EditorUtility.SetDirty(adv.gameObject);
                    EditorSceneManager.MarkSceneDirty(adv.gameObject.scene);
                }
            }

            // 3. Report any remaining orphan Thela meshes in the scene (outside TestingStorageRoom/Showcase)
            var strayList = FindAllStrayOrphanThelaMeshes();
            if (strayList.Count > 0)
            {
                Selection.objects = strayList.ToArray();
                for (int i = 0; i < strayList.Count; i++)
                {
                    Debug.LogWarning($"[ThelaRepair] Stray unparented Thela visual still in scene: '{GetPath(strayList[i].transform)}' at {strayList[i].transform.position:F2}. Inspect or delete if duplicate!", strayList[i]);
                }
            }

            Undo.CollapseUndoOperations(undoGroup);
            Physics.SyncTransforms();

            Debug.Log($"[ThelaRepair] Done! Cleared static flags on {staticCleared} object(s), repaired {visualsFixed} visual alignment(s). Press Ctrl+S to save your scene!");
        }

        private static T[] FindAll<T>() where T : Object
        {
#if UNITY_6000_4_OR_NEWER
            return Object.FindObjectsByType<T>();
#else
            return Object.FindObjectsByType<T>(FindObjectsSortMode.None);
#endif
        }

        private static int ClearStaticFlagsRecursively(GameObject root)
        {
            int cleared = 0;
            var transforms = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                var go = transforms[i].gameObject;
                if (GameObjectUtility.GetStaticEditorFlags(go) != 0 || go.isStatic)
                {
                    Undo.RecordObject(go, "Clear Static Flags On Movable Thela");
                    GameObjectUtility.SetStaticEditorFlags(go, 0);
                    go.isStatic = false;
                    EditorUtility.SetDirty(go);
                    cleared++;
                }
            }
            return cleared;
        }

        private static Transform FindClosestOrphanThelaVisual(Transform thelaRoot)
        {
            var all = FindAll<Transform>();
            Transform best = null;
            float bestDist = 35f;

            for (int i = 0; i < all.Length; i++)
            {
                var t = all[i];
                if (t == null || t.IsChildOf(thelaRoot)) continue;
                string n = t.name;
                if (!(n.Contains("Thela_Basic") || n.Contains("Thela_Chatai"))) continue;
                if (IsIgnoredArea(t)) continue;
                if (t.GetComponentInParent<ThelaController>() != null) continue;
                if (t.GetComponentInParent<AdvancedThelaController>() != null) continue;
                if (!HasEnabledRenderer(t)) continue;

                // Prefer the top-most orphan container (not a sub-mesh child of another matching orphan)
                if (t.parent != null && (t.parent.name.Contains("Thela_Basic") || t.parent.name.Contains("Thela_Chatai")))
                    continue;

                float d = Vector3.Distance(thelaRoot.position, t.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = t;
                }
            }
            return best;
        }

        private static List<GameObject> FindAllStrayOrphanThelaMeshes()
        {
            var list = new List<GameObject>();
            var all = FindAll<Transform>();
            for (int i = 0; i < all.Length; i++)
            {
                var t = all[i];
                if (t == null) continue;
                string n = t.name;
                if (!(n.Contains("Thela_Basic") || n.Contains("Thela_Chatai") || n.Contains("Thela_Flagship"))) continue;
                if (IsIgnoredArea(t)) continue;
                if (t.GetComponentInParent<ThelaController>() != null) continue;
                if (t.GetComponentInParent<AdvancedThelaController>() != null) continue;
                if (t.parent != null && (t.parent.name.Contains("Thela_Basic") || t.parent.name.Contains("Thela_Chatai") || t.parent.name.Contains("Thela_Flagship")))
                    continue;
                list.Add(t.gameObject);
            }
            return list;
        }

        private static int ReenableProceduralBody(Transform root)
        {
            string[] parts = { "CabinetBody", "FrontPanel", "LowerTrim", "SteelDeck", "LowerShelf", "Wheel_FL", "Wheel_FR", "Wheel_BL", "Wheel_BR", "FramePole_0", "FramePole_1", "FramePole_2", "FramePole_3" };
            int count = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                var p = root.Find(parts[i]);
                if (p == null) continue;
                var rs = p.GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < rs.Length; r++)
                {
                    if (rs[r] != null && !rs[r].enabled)
                    {
                        Undo.RecordObject(rs[r], "Re-enable Procedural Thela Body");
                        rs[r].enabled = true;
                        EditorUtility.SetDirty(rs[r]);
                        count++;
                    }
                }
            }
            return count;
        }

        private static bool HasEnabledRenderer(Transform root)
        {
            var rs = root.GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < rs.Length; i++)
                if (rs[i] != null && rs[i].enabled && rs[i].gameObject.activeInHierarchy && !(rs[i] is ParticleSystemRenderer))
                    return true;
            return false;
        }

        private static bool IsIgnoredArea(Transform t)
        {
            Transform cur = t;
            while (cur != null)
            {
                string n = cur.name;
                if (n.Contains("TestingStorageRoom") || n.Contains("Showcase") || n.Contains("PreviewStudio"))
                    return true;
                cur = cur.parent;
            }
            return false;
        }

        private static bool TryComputeTightLocalBounds(Transform space, Transform target, out Bounds result)
        {
            result = default;
            var rs = target.GetComponentsInChildren<Renderer>(false);
            bool has = false;
            for (int i = 0; i < rs.Length; i++)
            {
                var r = rs[i];
                if (r == null || !r.enabled || r is ParticleSystemRenderer) continue;

                Bounds srcBounds;
                Transform srcTransform = r.transform;
                bool isLocal = false;

                if (r is MeshRenderer)
                {
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        srcBounds = mf.sharedMesh.bounds;
                        isLocal = true;
                    }
                    else srcBounds = r.bounds;
                }
                else if (r is SkinnedMeshRenderer smr)
                {
                    srcBounds = smr.localBounds;
                    srcTransform = smr.rootBone != null ? smr.rootBone : smr.transform;
                    isLocal = true;
                }
                else
                {
                    srcBounds = r.bounds;
                }

                Vector3 c = srcBounds.center;
                Vector3 e = srcBounds.extents;
                for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 corner = new Vector3(c.x + sx * e.x, c.y + sy * e.y, c.z + sz * e.z);
                    Vector3 worldPt = isLocal ? srcTransform.TransformPoint(corner) : corner;
                    Vector3 lp = space.InverseTransformPoint(worldPt);
                    if (!has) { result = new Bounds(lp, Vector3.zero); has = true; }
                    else result.Encapsulate(lp);
                }
            }
            return has;
        }

        private static string GetPath(Transform t)
        {
            string p = t.name;
            while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
            return p;
        }
    }
}
#endif
