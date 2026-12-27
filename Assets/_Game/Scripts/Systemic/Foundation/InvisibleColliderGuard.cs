using UnityEngine;
using ChaiThela.Gameplay;

namespace ChaiThela.Systemic.Foundation
{
    /// <summary>
    /// Automatic runtime safety pass on scene load:
    /// 1. Disables rogue invisible solid colliders (objects with 0 enabled visible Renderers in their hierarchy)
    ///    and strips accidental GrabbableItem components from structural anchors (e.g. StoveBayAnchor).
    /// 2. Auto-syncs detached/offset colliders whose center is stranded far away from their own visible child mesh
    ///    (e.g. root BoxCollider left at the crosswalk while VisualModel sits 3-10m away near the stall/table).
    /// </summary>
    public static class InvisibleColliderGuard
    {
        /// <summary>Minimum center-to-center distance (m) before a collider is considered detached from its mesh.</summary>
        public const float DetachedCenterThreshold = 0.65f;

        /// <summary>Minimum gap (m) outside the visual bounding box before a collider is considered stranded.</summary>
        public const float DetachedSurfaceGapThreshold = 0.35f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void SanitizeSceneCollidersOnLoad()
        {
            var allCols = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None);
            int disabledCount = 0;
            int resyncedCount = 0;

            for (int i = 0; i < allCols.Length; i++)
            {
                var col = allCols[i];
                if (col == null || !col.enabled || col.isTrigger) continue;
                if (IsLegitimateNonRenderedCollider(col)) continue;

                if (!HasAnyEnabledRenderer(col.transform))
                {
                    col.enabled = false;
                    disabledCount++;
                    Debug.Log($"[InvisibleColliderGuard] Disabled invisible ghost collider '{col.gameObject.name}' at {col.transform.position:F2}");
                    continue;
                }

                if (IsDetachedOffsetCollider(col, out float centerDist, out Bounds worldVisualBounds))
                {
                    if (TryRecenterOffsetCollider(col, out string actionDesc))
                    {
                        resyncedCount++;
                        Debug.Log($"[InvisibleColliderGuard] Auto-synced detached collider '{col.gameObject.name}' (was {centerDist:F2}m from visual mesh at {worldVisualBounds.center:F2}): {actionDesc}");
                    }
                }
            }

            // Strip accidental GrabbableItem from structural anchors (like StoveBayAnchor)
            var allGrabbables = Object.FindObjectsByType<GrabbableItem>(FindObjectsSortMode.None);
            for (int i = 0; i < allGrabbables.Length; i++)
            {
                var g = allGrabbables[i];
                if (g == null) continue;
                if (g.gameObject.name.Contains("Anchor"))
                {
                    g.enabled = false;
                    var col = g.GetComponent<Collider>();
                    if (col != null) col.enabled = false;
                    Debug.Log($"[InvisibleColliderGuard] Disabled rogue GrabbableItem on anchor '{g.gameObject.name}' at {g.transform.position:F2}");
                }
            }

            if (disabledCount > 0 || resyncedCount > 0)
            {
                Physics.SyncTransforms();
                Debug.Log($"[InvisibleColliderGuard] Scene pass complete: disabled {disabledCount} ghost collider(s), resynced {resyncedCount} detached/offset collider(s).");
            }
        }

        public static bool IsLegitimateNonRenderedCollider(Collider col)
        {
            if (col == null) return true;

            // Never whitelist a structural Anchor that accidentally has a GrabbableItem attached!
            if (col.gameObject.name.Contains("Anchor") && col.GetComponent<GrabbableItem>() != null)
                return false;

            if (col is CharacterController || col is TerrainCollider) return true;
            if (col.GetComponentInParent<PlayerController>() != null) return true;
            if (col.GetComponentInParent<ThelaController>() != null) return true;
            if (col.GetComponentInParent<ChaiThela.Advanced.AdvancedThelaController>() != null) return true;
            if (col.GetComponentInParent<CustomerAgent>() != null) return true;
            if (col.GetComponentInParent<DeliveryRider>() != null) return true;
            if (col.GetComponentInParent<ChaiThela.Sprint1.ChhotuHelperAI>() != null) return true;
            if (col.GetComponentInParent<ChaiThela.Sprint1.StrayDogAI>() != null) return true;
            if (col.GetComponentInParent<ChaiThela.Sprint1.KachraGaadiController>() != null) return true;
            if (col.GetComponent<SnapAnchor>() != null || col.GetComponent<SeatSpot>() != null) return true;
            if (col.GetComponentInParent<ChaiThela.Advanced.BurnerSlotInteractable>() != null) return true;
            if (col.GetComponentInParent<ChaiThela.Advanced.AdvancedStorageDoors>() != null) return true;
            if (col.GetComponentInParent<ChaiThela.Systemic.Plates.ShelfPlateZone>() != null) return true;
            if (col.GetComponentInParent<ChaiThela.Systemic.Plates.FridgeThermalZone>() != null) return true;

            string n = col.gameObject.name;
            if (n.Contains("Boundary") || n.Contains("Ground") || n.Contains("Floor") ||
                n.Contains("Road") || n.Contains("Sidewalk") || n.Contains("Curb"))
                return true;

            return false;
        }

        /// <summary>
        /// Checks whether <paramref name="t"/> has any enabled visible Renderer on itself, its children,
        /// its direct parent, or siblings under a shared IInteractable root (so child colliders under
        /// an empty prop root with a sibling VisualModel are not falsely disabled as ghosts).
        /// </summary>
        public static bool HasAnyEnabledRenderer(Transform t)
        {
            if (t == null) return false;
            var childRenderers = t.GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < childRenderers.Length; i++)
            {
                if (IsValidVisualRenderer(childRenderers[i]))
                    return true;
            }
            if (t.parent != null)
            {
                var pr = t.parent.GetComponent<Renderer>();
                if (IsValidVisualRenderer(pr))
                    return true;

                // If parent is an interactable/prop root that owns sibling visual meshes (e.g. Table/ColliderChild + Table/VisualChild)
                if (t.parent.GetComponent<IInteractable>() != null || t.parent.GetComponent<Rigidbody>() != null)
                {
                    var siblingRenderers = t.parent.GetComponentsInChildren<Renderer>(false);
                    for (int i = 0; i < siblingRenderers.Length; i++)
                    {
                        if (IsValidVisualRenderer(siblingRenderers[i]))
                            return true;
                    }
                }
            }
            return false;
        }

        public static bool IsValidVisualRenderer(Renderer r)
        {
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) return false;
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) return false;
            if (r.transform.lossyScale.sqrMagnitude <= 1e-6f) return false;
            string n = r.gameObject.name;
            if (n.Contains("Highlight") || n.Contains("Ghost")) return false;
            return true;
        }

        /// <summary>
        /// Computes the combined world-space Bounds of enabled visible Renderers under <paramref name="root"/>.
        /// Only checks self and children (never parent) so child colliders are not stretched to a parent's bounds.
        /// </summary>
        public static bool TryComputeWorldVisualBounds(Transform root, out Bounds worldBounds)
        {
            worldBounds = default;
            if (root == null) return false;

            bool hasBounds = false;
            var renderers = root.GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (!IsValidVisualRenderer(r)) continue;
                if (!hasBounds)
                {
                    worldBounds = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    worldBounds.Encapsulate(r.bounds);
                }
            }
            return hasBounds;
        }

        /// <summary>
        /// Computes tight local-space Bounds of all visible child meshes in <paramref name="targetSpace"/>'s local space.
        /// Properly handles rotated, non-uniformly scaled, and rigged (SkinnedMeshRenderer.rootBone) hierarchies.
        /// </summary>
        public static bool TryComputeLocalVisualBounds(Transform targetSpace, out Bounds localBounds)
        {
            localBounds = default;
            if (targetSpace == null) return false;

            bool hasBounds = false;
            var renderers = targetSpace.GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (!IsValidVisualRenderer(r)) continue;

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
                    else
                    {
                        srcBounds = r.bounds;
                    }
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
                {
                    for (int sy = -1; sy <= 1; sy += 2)
                    {
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            Vector3 corner = new Vector3(c.x + sx * e.x, c.y + sy * e.y, c.z + sz * e.z);
                            Vector3 worldPt = isLocal ? srcTransform.TransformPoint(corner) : corner;
                            Vector3 localPt = targetSpace.InverseTransformPoint(worldPt);
                            if (!hasBounds)
                            {
                                localBounds = new Bounds(localPt, Vector3.zero);
                                hasBounds = true;
                            }
                            else
                            {
                                localBounds.Encapsulate(localPt);
                            }
                        }
                    }
                }
            }

            return hasBounds;
        }

        /// <summary>
        /// Returns true if <paramref name="col"/> has visible child renderers, yet its collider center sits
        /// well outside and far away from those renderers (e.g. collider stranded at the crosswalk while mesh is 3-10m away).
        /// </summary>
        public static bool IsDetachedOffsetCollider(Collider col, out float centerDistance, out Bounds worldVisualBounds)
        {
            centerDistance = 0f;
            worldVisualBounds = default;

            if (col == null || !col.enabled || col.isTrigger) return false;
            if (IsLegitimateNonRenderedCollider(col)) return false;

            if (!TryComputeWorldVisualBounds(col.transform, out worldVisualBounds))
                return false;

            Vector3 colCenter = col.bounds.center;
            centerDistance = Vector3.Distance(colCenter, worldVisualBounds.center);
            if (centerDistance <= DetachedCenterThreshold) return false;

            // Ensure the collider center is genuinely outside the visual mesh (avoids touching legitimate multi-part colliders)
            Vector3 closestOnVisual = worldVisualBounds.ClosestPoint(colCenter);
            float surfaceGap = Vector3.Distance(colCenter, closestOnVisual);
            return surfaceGap > DetachedSurfaceGapThreshold;
        }

        /// <summary>
        /// Recenters and refits a detached collider to match its visible child meshes in local space,
        /// compensating for non-uniform lossyScale on SphereCollider/CapsuleCollider and resetting any attached Rigidbody.
        /// </summary>
        public static bool TryRecenterOffsetCollider(Collider col, out string actionDescription)
        {
            actionDescription = "";
            if (col == null) return false;

            if (!TryComputeLocalVisualBounds(col.transform, out Bounds localBounds))
                return false;

            Vector3 ls = col.transform.lossyScale;
            Vector3 absScale = new Vector3(
                Mathf.Max(1e-4f, Mathf.Abs(ls.x)),
                Mathf.Max(1e-4f, Mathf.Abs(ls.y)),
                Mathf.Max(1e-4f, Mathf.Abs(ls.z)));

            bool modified = false;

            if (col is BoxCollider bc)
            {
                bc.center = localBounds.center;
                bc.size = new Vector3(
                    Mathf.Max(0.02f, localBounds.size.x),
                    Mathf.Max(0.02f, localBounds.size.y),
                    Mathf.Max(0.02f, localBounds.size.z));
                actionDescription = $"Recentered BoxCollider -> center {bc.center:F2}, size {bc.size:F2}";
                modified = true;
            }
            else if (col is SphereCollider sc)
            {
                sc.center = localBounds.center;
                // Unity multiplies SphereCollider.radius by max(|sx|, |sy|, |sz|)
                float worldMaxExt = Mathf.Max(
                    localBounds.extents.x * absScale.x,
                    Mathf.Max(localBounds.extents.y * absScale.y, localBounds.extents.z * absScale.z));
                float maxScale = Mathf.Max(absScale.x, Mathf.Max(absScale.y, absScale.z));
                sc.radius = Mathf.Max(0.02f, worldMaxExt / maxScale);
                actionDescription = $"Recentered SphereCollider -> center {sc.center:F2}, radius {sc.radius:F2}";
                modified = true;
            }
            else if (col is CapsuleCollider cc)
            {
                cc.center = localBounds.center;
                Vector3 worldSize = Vector3.Scale(localBounds.size, absScale);
                float hAxisScale, rAxisScale, worldH, worldR;
                if (cc.direction == 0)
                {
                    hAxisScale = absScale.x;
                    rAxisScale = Mathf.Max(absScale.y, absScale.z);
                    worldH = worldSize.x;
                    worldR = 0.5f * Mathf.Max(worldSize.y, worldSize.z);
                }
                else if (cc.direction == 2)
                {
                    hAxisScale = absScale.z;
                    rAxisScale = Mathf.Max(absScale.x, absScale.y);
                    worldH = worldSize.z;
                    worldR = 0.5f * Mathf.Max(worldSize.x, worldSize.y);
                }
                else
                {
                    hAxisScale = absScale.y;
                    rAxisScale = Mathf.Max(absScale.x, absScale.z);
                    worldH = worldSize.y;
                    worldR = 0.5f * Mathf.Max(worldSize.x, worldSize.z);
                }
                cc.radius = Mathf.Max(0.02f, worldR / rAxisScale);
                float minWorldH = 2f * (cc.radius * rAxisScale);
                cc.height = Mathf.Max(0.04f, Mathf.Max(worldH, minWorldH) / hAxisScale);
                actionDescription = $"Recentered CapsuleCollider -> center {cc.center:F2}, h={cc.height:F2}, r={cc.radius:F2}";
                modified = true;
            }
            else if (col is MeshCollider mc)
            {
                mc.enabled = false;
                bool hasOtherSolid = false;
                var siblings = col.GetComponents<Collider>();
                for (int i = 0; i < siblings.Length; i++)
                {
                    if (siblings[i] != null && siblings[i] != mc && siblings[i].enabled && !siblings[i].isTrigger)
                    {
                        hasOtherSolid = true;
                        break;
                    }
                }
                if (!hasOtherSolid && Application.isPlaying)
                {
                    var replacement = col.gameObject.AddComponent<BoxCollider>();
                    replacement.sharedMaterial = mc.sharedMaterial;
                    replacement.center = localBounds.center;
                    replacement.size = new Vector3(
                        Mathf.Max(0.02f, localBounds.size.x),
                        Mathf.Max(0.02f, localBounds.size.y),
                        Mathf.Max(0.02f, localBounds.size.z));
                    actionDescription = $"Disabled stranded MeshCollider & added fitted BoxCollider at {replacement.center:F2}";
                }
                else
                {
                    actionDescription = "Disabled stranded MeshCollider";
                }
                modified = true;
            }

            if (modified)
            {
                var rb = col.attachedRigidbody != null ? col.attachedRigidbody : col.GetComponentInParent<Rigidbody>();
                if (rb != null)
                {
                    rb.ResetCenterOfMass();
                    rb.ResetInertiaTensor();
                }
            }

            return modified;
        }
    }
}
