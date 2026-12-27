#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ChaiThela.Gameplay;
using ChaiThela.Systemic.Foundation;

namespace ChaiThela.EditorTools.Systemic
{
    /// <summary>
    /// Editor diagnostic & cleanup tools for invisible colliders, ghost grabbables, and detached/offset colliders:
    /// 1. `Chai Thela -> Audit & Select Invisible Colliders In Scene`
    /// 2. `Chai Thela -> Clean Up Invisible Ghost Colliders`
    /// 3. `Chai Thela -> Audit & Select Offset Colliders In Scene`
    /// 4. `Chai Thela -> Fix Offset & Detached Colliders In Scene`
    /// </summary>
    public static class SceneGhostCleanerEditor
    {
        [MenuItem("Chai Thela/Audit & Select Invisible Colliders In Scene")]
        public static void AuditInvisibleColliders()
        {
            var found = FindGhostColliderObjects();
            if (found.Count == 0)
            {
                Debug.Log("[GhostCleaner] Clean! No invisible ghost colliders or rogue anchor grabbables found in the open scene.");
                return;
            }

            Selection.objects = found.ToArray();
            for (int i = 0; i < found.Count; i++)
            {
                var go = found[i];
                Debug.LogWarning($"[GhostCleaner] Invisible ghost #{i + 1}: '{GetHierarchyPath(go.transform)}' at {go.transform.position:F2}", go);
            }
            Debug.LogWarning($"[GhostCleaner] Found & selected {found.Count} invisible ghost object(s). Inspect them or run 'Chai Thela -> Clean Up Invisible Ghost Colliders'.");
        }

        [MenuItem("Chai Thela/Clean Up Invisible Ghost Colliders")]
        public static void CleanUpInvisibleColliders()
        {
            var found = FindGhostColliderObjects();
            int cleaned = 0;

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Clean Up Invisible Ghost Colliders");

            for (int i = 0; i < found.Count; i++)
            {
                var go = found[i];
                var cols = go.GetComponents<Collider>();
                for (int c = 0; c < cols.Length; c++)
                {
                    if (cols[c] != null && cols[c].enabled && !cols[c].isTrigger)
                    {
                        Undo.RecordObject(cols[c], "Disable Invisible Ghost Collider");
                        cols[c].enabled = false;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(cols[c]);
                        EditorUtility.SetDirty(cols[c]);
                        EditorSceneManager.MarkSceneDirty(go.scene);
                        cleaned++;
                    }
                }

                var grab = go.GetComponent<GrabbableItem>();
                if (grab != null && grab.enabled)
                {
                    Undo.RecordObject(grab, "Disable Invisible Ghost Grabbable");
                    grab.enabled = false;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(grab);
                    EditorUtility.SetDirty(grab);
                    EditorSceneManager.MarkSceneDirty(go.scene);
                }
            }

            Undo.CollapseUndoOperations(undoGroup);
            Debug.Log($"[GhostCleaner] Disabled {cleaned} invisible ghost collider(s) across {found.Count} object(s). Save your scene (Ctrl+S) to keep the fix!");
        }

        [MenuItem("Chai Thela/Audit & Select Offset Colliders In Scene")]
        public static void AuditOffsetColliders()
        {
            var offsetCols = FindOffsetColliders();
            if (offsetCols.Count == 0)
            {
                Debug.Log("[GhostCleaner] Clean! All solid colliders are properly aligned with their visible meshes.");
                return;
            }

            var selected = new List<Object>();
            var seen = new HashSet<GameObject>();
            for (int i = 0; i < offsetCols.Count; i++)
            {
                var col = offsetCols[i];
                if (seen.Add(col.gameObject))
                    selected.Add(col.gameObject);

                InvisibleColliderGuard.IsDetachedOffsetCollider(col, out float dist, out Bounds visBounds);
                Debug.LogWarning(
                    $"[GhostCleaner] Detached/Offset collider #{i + 1}: '{GetHierarchyPath(col.transform)}' ({col.GetType().Name}) — " +
                    $"collider center {col.bounds.center:F2} is {dist:F2}m away from its visible mesh at {visBounds.center:F2}!",
                    col.gameObject);
            }

            Selection.objects = selected.ToArray();
            Debug.LogWarning($"[GhostCleaner] Found & selected {selected.Count} object(s) with detached/offset colliders ({offsetCols.Count} collider(s)). Run 'Chai Thela -> Fix Offset & Detached Colliders In Scene' to snap them onto their real meshes!");
        }

        [MenuItem("Chai Thela/Fix Offset & Detached Colliders In Scene")]
        public static void FixOffsetColliders()
        {
            var offsetCols = FindOffsetColliders();
            if (offsetCols.Count == 0)
            {
                Debug.Log("[GhostCleaner] Clean! No detached/offset colliders needed fixing.");
                return;
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Fix Offset & Detached Colliders");

            int fixedCount = 0;
            int prefabInstanceCount = 0;

            for (int i = 0; i < offsetCols.Count; i++)
            {
                var col = offsetCols[i];
                if (col == null) continue;

                InvisibleColliderGuard.IsDetachedOffsetCollider(col, out float dist, out Bounds visBounds);
                bool isPrefabInst = PrefabUtility.IsPartOfPrefabInstance(col);
                if (isPrefabInst) prefabInstanceCount++;

                Undo.RecordObject(col, "Fix Detached/Offset Collider");

                if (col is MeshCollider mc)
                {
                    mc.enabled = false;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(mc);
                    EditorUtility.SetDirty(mc);

                    if (InvisibleColliderGuard.TryComputeLocalVisualBounds(mc.transform, out Bounds localBounds))
                    {
                        bool hasOtherSolid = false;
                        var siblings = mc.GetComponents<Collider>();
                        for (int s = 0; s < siblings.Length; s++)
                        {
                            if (siblings[s] != null && siblings[s] != mc && siblings[s].enabled && !siblings[s].isTrigger)
                            {
                                hasOtherSolid = true;
                                break;
                            }
                        }
                        if (!hasOtherSolid)
                        {
                            var replacement = Undo.AddComponent<BoxCollider>(mc.gameObject);
                            replacement.sharedMaterial = mc.sharedMaterial;
                            replacement.center = localBounds.center;
                            replacement.size = new Vector3(
                                Mathf.Max(0.02f, localBounds.size.x),
                                Mathf.Max(0.02f, localBounds.size.y),
                                Mathf.Max(0.02f, localBounds.size.z));
                            PrefabUtility.RecordPrefabInstancePropertyModifications(replacement);
                            EditorUtility.SetDirty(replacement);
                        }
                    }

                    var rb = mc.attachedRigidbody != null ? mc.attachedRigidbody : mc.GetComponentInParent<Rigidbody>();
                    if (rb != null)
                    {
                        rb.ResetCenterOfMass();
                        rb.ResetInertiaTensor();
                    }

                    EditorSceneManager.MarkSceneDirty(mc.gameObject.scene);
                    fixedCount++;
                    Debug.Log($"[GhostCleaner] Fixed stranded MeshCollider on '{GetHierarchyPath(col.transform)}' (was {dist:F2}m from mesh at {visBounds.center:F2}).", col.gameObject);
                }
                else if (InvisibleColliderGuard.TryRecenterOffsetCollider(col, out string desc))
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(col);
                    EditorUtility.SetDirty(col);
                    EditorSceneManager.MarkSceneDirty(col.gameObject.scene);
                    fixedCount++;
                    Debug.Log($"[GhostCleaner] Fixed '{GetHierarchyPath(col.transform)}' (was {dist:F2}m away): {desc}", col.gameObject);
                }
            }

            Undo.CollapseUndoOperations(undoGroup);
            Physics.SyncTransforms();

            if (prefabInstanceCount > 0)
            {
                Debug.LogWarning($"[GhostCleaner] Note: {prefabInstanceCount} fixed collider(s) were on Prefab Instances (overrides recorded). Apply overrides to the source Prefab if you spawn more copies later.");
            }
            Debug.Log($"[GhostCleaner] Fixed {fixedCount} detached/offset collider(s)! Press Ctrl+S to save your scene.");
        }

        private static List<Collider> FindOffsetColliders()
        {
            var result = new List<Collider>();
            var allCols = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None);
            for (int i = 0; i < allCols.Length; i++)
            {
                var col = allCols[i];
                if (InvisibleColliderGuard.IsDetachedOffsetCollider(col, out _, out _))
                    result.Add(col);
            }
            return result;
        }

        private static List<GameObject> FindGhostColliderObjects()
        {
            var result = new List<GameObject>();
            var seen = new HashSet<GameObject>();

            var allCols = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None);
            for (int i = 0; i < allCols.Length; i++)
            {
                var col = allCols[i];
                if (col == null || !col.enabled || col.isTrigger) continue;
                if (InvisibleColliderGuard.IsLegitimateNonRenderedCollider(col)) continue;

                if (!InvisibleColliderGuard.HasAnyEnabledRenderer(col.transform))
                {
                    if (seen.Add(col.gameObject))
                        result.Add(col.gameObject);
                }
            }

            // Also scan for rogue GrabbableItems attached to structural anchors (e.g. StoveBayAnchor)
            var allGrabbables = Object.FindObjectsByType<GrabbableItem>(FindObjectsSortMode.None);
            for (int i = 0; i < allGrabbables.Length; i++)
            {
                var g = allGrabbables[i];
                if (g == null || !g.enabled) continue;
                if (g.gameObject.name.Contains("Anchor") && seen.Add(g.gameObject))
                    result.Add(g.gameObject);
            }

            return result;
        }

        private static string GetHierarchyPath(Transform t)
        {
            string path = t.name;
            while (t.parent != null)
            {
                t = t.parent;
                path = t.name + "/" + path;
            }
            return path;
        }
    }
}
#endif
