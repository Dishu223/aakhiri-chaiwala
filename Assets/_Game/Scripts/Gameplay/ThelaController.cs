using System;
using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    public class ThelaPushHandle : MonoBehaviour, IInteractable
    {
        public ThelaController Owner;
        public string PromptTitle => "Thela Push Handles";
        public string PromptAction => "[E] Grab & Push Cart";
        public bool CanInteract(PlayerInteractor interactor) => interactor.HeldItem == null;
        public void OnPrimaryInteract(PlayerInteractor interactor) => interactor.TogglePushThela(Owner);
        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }

    /// <summary>
    /// Controls the Indian Chai Thela cart: smooth push-steering with anchored equipment,
    /// modular cosmetics slots (awning, warm bulbs, Diwali jhalar, marigold toran + nimbu-mirchi,
    /// signboard, brass showcase, radio/bell), 4 live paint schemes, and runtime visual-hierarchy self-healing
    /// so the cart chassis NEVER detaches from its ingredients/colliders when pushed!
    /// </summary>
    public class ThelaController : MonoBehaviour
    {
        public static ThelaController Instance { get; private set; }

        [Header("Modular Cosmetic Slots")]
        public GameObject SlotAwning;
        public GameObject SlotWarmBulbs;
        public GameObject SlotDiwaliJhalar;
        public GameObject SlotMarigoldGarland;
        public GameObject SlotSignboard;
        public GameObject SlotGlassShowcase;
        public GameObject SlotBellAndRadio;

        [Header("Paintable Renderers")]
        public List<Renderer> PrimaryBodyRenderers = new List<Renderer>();
        public List<Renderer> TrimAccentRenderers = new List<Renderer>();
        public List<Light> StallLights = new List<Light>();
        public List<Transform> Wheels = new List<Transform>();

        public ThelaPaintScheme CurrentPaint { get; private set; } = ThelaPaintScheme.ClassicRedTeak;
        public bool MasterLightsOn { get; private set; } = true;

        private readonly Dictionary<CosmeticToggle, bool> _cosmetics = new Dictionary<CosmeticToggle, bool>();
        private Vector3 _lastPos;

        public event Action OnCosmeticsChanged;

        /// <summary>
        /// Called by ThelaFleetProgressionManager when swapping active carts in the fleet pool.
        /// </summary>
        public void RegisterAsActiveInstance()
        {
            Instance = this;
            _lastPos = transform.position;
            if (gameObject.activeInHierarchy)
                EnsureCartBodyAttachedAndVisible();
        }

        public void SetMasterLights(bool on)
        {
            MasterLightsOn = on;
            ApplyCosmetics();
            OnCosmeticsChanged?.Invoke();
        }

        private void Awake()
        {
            Instance = this;
            _lastPos = transform.position;

            EnsureCartBodyAttachedAndVisible();

            // Starter look: classic striped awning + signboard + warm bulbs!
            _cosmetics[CosmeticToggle.Awning] = true;
            _cosmetics[CosmeticToggle.WarmBulbs] = true;
            _cosmetics[CosmeticToggle.DiwaliJhalar] = false;
            _cosmetics[CosmeticToggle.MarigoldGarland] = true;
            _cosmetics[CosmeticToggle.Signboard] = true;
            _cosmetics[CosmeticToggle.GlassShowcase] = false;
            _cosmetics[CosmeticToggle.BellAndRadio] = true;

            ApplyCosmetics();
        }

        /// <summary>
        /// Runtime self-healing guard:
        /// 1. Ensures no child of this pushable cart is marked isStatic.
        /// 2. If VisualModel drifted horizontally (XZ > 0.45m), snaps XZ back to 0 without wiping baked FBX rotations.
        /// 3. If VisualModel was unparented out of ChaiThela_Main, finds the orphan Thela_Basic_Chai nearby
        ///    and re-parents it cleanly under VisualModel (preserving Blender Z-up -> Y-up rotation) so the cart
        ///    body moves WITH the ingredients!
        /// 4. If no Blender cart mesh exists at all, re-enables the procedural CabinetBody/SteelDeck/Wheels
        ///    so the cart is never invisible.
        /// </summary>
        private void EnsureCartBodyAttachedAndVisible()
        {
            // Clear isStatic recursively (note: StaticBatching in builds must also be cleared in Editor via ThelaHierarchyRepairEditor)
            var allTransforms = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                if (allTransforms[i] != null && allTransforms[i].gameObject.isStatic)
                    allTransforms[i].gameObject.isStatic = false;
            }

            Transform visContainer = transform.Find(BlenderAssetIntegrator.VisualContainerName);
            if (visContainer != null)
            {
                if (!visContainer.gameObject.activeSelf)
                    visContainer.gameObject.SetActive(true);

                Vector2 visXZ = new Vector2(visContainer.localPosition.x, visContainer.localPosition.z);
                if (visXZ.magnitude > 0.45f || Mathf.Abs(visContainer.localPosition.y) > 0.75f)
                {
                    Debug.LogWarning($"[ThelaController] VisualModel had a drifted localPosition {visContainer.localPosition:F2} — snapped back to (0,0,0)!");
                    visContainer.localPosition = Vector3.zero;
                }

                // Check direct children inside VisualModel for horizontal XZ drift only (preserve Y height & baked rotation)
                for (int i = 0; i < visContainer.childCount; i++)
                {
                    var ch = visContainer.GetChild(i);
                    if (ch == null) continue;
                    Vector2 chXZ = new Vector2(ch.localPosition.x, ch.localPosition.z);
                    if (chXZ.magnitude > 1.25f)
                    {
                        Debug.LogWarning($"[ThelaController] Child visual '{ch.name}' drifted horizontally to {ch.localPosition:F2} — recentering XZ to 0.");
                        ch.localPosition = new Vector3(0f, ch.localPosition.y, 0f);
                    }
                }

                if (HasActiveEnabledRenderer(visContainer))
                    return;
            }

            // If CabinetBody procedural mesh is already visible, cart body is present
            Transform cab = transform.Find("CabinetBody");
            if (cab != null && HasActiveEnabledRenderer(cab))
                return;

            // Otherwise, search for an unparented orphan Thela_Basic_Chai / Thela_Chatai_Starter nearby!
#if UNITY_6000_4_OR_NEWER
            var allSceneTransforms = FindObjectsByType<Transform>();
#else
            var allSceneTransforms = FindObjectsByType<Transform>(FindObjectsSortMode.None);
#endif
            Transform bestOrphan = null;
            float bestDist = 28f;
            for (int i = 0; i < allSceneTransforms.Length; i++)
            {
                var t = allSceneTransforms[i];
                if (t == null || t.IsChildOf(transform)) continue;
                string n = t.name;
                if (!(n.Contains("Thela_Basic") || n.Contains("Thela_Chatai"))) continue;
                if (IsInsideIgnoredArea(t)) continue;
                if (t.GetComponentInParent<ThelaController>() != null) continue;
                if (t.GetComponentInParent<ChaiThela.Advanced.AdvancedThelaController>() != null) continue;
                if (!HasActiveEnabledRenderer(t)) continue;
                if (t.parent != null && (t.parent.name.Contains("Thela_Basic") || t.parent.name.Contains("Thela_Chatai")))
                    continue;

                float d = Vector3.Distance(transform.position, t.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestOrphan = t;
                }
            }

            if (bestOrphan != null)
            {
                if (visContainer == null)
                {
                    var containerGo = new GameObject(BlenderAssetIntegrator.VisualContainerName);
                    containerGo.transform.SetParent(transform, false);
                    visContainer = containerGo.transform;
                }
                visContainer.localPosition = Vector3.zero;
                visContainer.localRotation = Quaternion.identity;
                visContainer.localScale = Vector3.one;

                // Preserve Blender's baked Z-up -> Y-up localRotation so the FBX does not tip over!
                Quaternion preservedLocalRot = bestOrphan.localRotation;
                bestOrphan.SetParent(visContainer, false);
                bestOrphan.localRotation = preservedLocalRot;
                bestOrphan.localPosition = Vector3.zero;
                bestOrphan.gameObject.isStatic = false;

                // Ground bottom cleanly to local y = 0 and center XZ using tight local mesh bounds
                if (TryGetTightLocalBounds(visContainer, bestOrphan, out Bounds lb))
                {
                    bestOrphan.localPosition = new Vector3(-lb.center.x, -lb.min.y, -lb.center.z);
                }

                Debug.LogWarning($"[ThelaController] Re-attached detached cart visual '{bestOrphan.name}' (was {bestDist:F2}m away) back onto '{name}'!");
                return;
            }

            // Last-resort fallback: re-enable hidden procedural body parts so cart is never invisible
            string[] fallbackParts = { "CabinetBody", "FrontPanel", "LowerTrim", "SteelDeck", "LowerShelf", "Wheel_FL", "Wheel_FR", "Wheel_BL", "Wheel_BR", "FramePole_0", "FramePole_1", "FramePole_2", "FramePole_3" };
            int reenabled = 0;
            for (int i = 0; i < fallbackParts.Length; i++)
            {
                var part = transform.Find(fallbackParts[i]);
                if (part == null) continue;
                var rs = part.GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < rs.Length; r++)
                {
                    if (rs[r] != null && !rs[r].enabled)
                    {
                        rs[r].enabled = true;
                        reenabled++;
                    }
                }
            }
            if (reenabled > 0)
                Debug.LogWarning($"[ThelaController] VisualModel was missing — re-enabled {reenabled} procedural cart body renderer(s) as fallback.");
        }

        private static bool HasActiveEnabledRenderer(Transform root)
        {
            var rs = root.GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < rs.Length; i++)
            {
                if (rs[i] != null && rs[i].enabled && rs[i].gameObject.activeInHierarchy && !(rs[i] is ParticleSystemRenderer))
                    return true;
            }
            return false;
        }

        private static bool IsInsideIgnoredArea(Transform t)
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

        private static bool TryGetTightLocalBounds(Transform space, Transform target, out Bounds combined)
        {
            combined = default;
            var rs = target.GetComponentsInChildren<Renderer>(false);
            if (rs.Length == 0) return false;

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
                    if (!has) { combined = new Bounds(lp, Vector3.zero); has = true; }
                    else combined.Encapsulate(lp);
                }
            }
            return has;
        }

        public bool IsCosmeticOn(CosmeticToggle c) => _cosmetics.TryGetValue(c, out bool v) && v;

        public void SetCosmetic(CosmeticToggle c, bool enabled)
        {
            _cosmetics[c] = enabled;
            ApplyCosmetics();
            ProceduralAudioBank.Instance?.PlayClick();
            OnCosmeticsChanged?.Invoke();
        }

        public void ToggleCosmetic(CosmeticToggle c)
        {
            SetCosmetic(c, !IsCosmeticOn(c));
        }

        public void SetPaintScheme(ThelaPaintScheme scheme)
        {
            CurrentPaint = scheme;
            Color primary, accent;
            switch (scheme)
            {
                case ThelaPaintScheme.RoyalTealBrass:
                    primary = GamePalette.RoyalTeal;
                    accent = GamePalette.Brass;
                    break;
                case ThelaPaintScheme.MarigoldFestival:
                    primary = GamePalette.Saffron;
                    accent = GamePalette.Marigold;
                    break;
                case ThelaPaintScheme.MonsoonSlate:
                    primary = GamePalette.WallIndigo;
                    accent = GamePalette.MintFresh;
                    break;
                default:
                    primary = GamePalette.AgedTeak;
                    accent = GamePalette.Vermilion;
                    break;
            }

            foreach (var r in PrimaryBodyRenderers)
                if (r != null && r.material.HasProperty("_BaseColor"))
                    r.material.SetColor("_BaseColor", primary);
            foreach (var r in TrimAccentRenderers)
                if (r != null && r.material.HasProperty("_BaseColor"))
                    r.material.SetColor("_BaseColor", accent);

            ProceduralAudioBank.Instance?.PlayClick();
            OnCosmeticsChanged?.Invoke();
        }

        private void ApplyCosmetics()
        {
            bool warmOn = IsCosmeticOn(CosmeticToggle.WarmBulbs);
            if (SlotAwning != null) SlotAwning.SetActive(IsCosmeticOn(CosmeticToggle.Awning));
            if (SlotWarmBulbs != null)
            {
                // Keep the wire and unlit BulbOFF glass globes visible even when switched OFF!
                SlotWarmBulbs.SetActive(warmOn);
                if (warmOn)
                {
                    int n = SlotWarmBulbs.transform.childCount;
                    for (int i = 0; i < n; i++)
                    {
                        var child = SlotWarmBulbs.transform.GetChild(i);
                        var onObj = child.Find("BulbON");
                        var offObj = child.Find("BulbOFF");
                        if (onObj != null && offObj != null)
                        {
                            onObj.gameObject.SetActive(MasterLightsOn);
                            offObj.gameObject.SetActive(!MasterLightsOn);
                        }
                    }
                }
            }
            if (SlotDiwaliJhalar != null) SlotDiwaliJhalar.SetActive(MasterLightsOn && IsCosmeticOn(CosmeticToggle.DiwaliJhalar));
            if (SlotMarigoldGarland != null) SlotMarigoldGarland.SetActive(IsCosmeticOn(CosmeticToggle.MarigoldGarland));
            if (SlotSignboard != null) SlotSignboard.SetActive(IsCosmeticOn(CosmeticToggle.Signboard));
            if (SlotGlassShowcase != null) SlotGlassShowcase.SetActive(IsCosmeticOn(CosmeticToggle.GlassShowcase));
            if (SlotBellAndRadio != null) SlotBellAndRadio.SetActive(IsCosmeticOn(CosmeticToggle.BellAndRadio));

            for (int i = 0; i < StallLights.Count; i++)
            {
                if (StallLights[i] != null)
                    StallLights[i].enabled = MasterLightsOn && (warmOn || IsCosmeticOn(CosmeticToggle.DiwaliJhalar));
            }

            float score = 10f;
            if (IsCosmeticOn(CosmeticToggle.Awning)) score += 12f;
            if (IsCosmeticOn(CosmeticToggle.WarmBulbs)) score += 14f;
            if (IsCosmeticOn(CosmeticToggle.DiwaliJhalar)) score += 26f;
            if (IsCosmeticOn(CosmeticToggle.MarigoldGarland)) score += 14f;
            if (IsCosmeticOn(CosmeticToggle.Signboard)) score += 10f;
            if (IsCosmeticOn(CosmeticToggle.GlassShowcase)) score += 10f;
            if (IsCosmeticOn(CosmeticToggle.BellAndRadio)) score += 8f;

            EconomyDomain.Instance?.SetCosmeticAppeal(score);
        }

        public void DriveFromPlayer(Transform player)
        {
            Vector3 target = player.position + player.forward * 1.45f;
            target.y = transform.position.y;
            target.x = Mathf.Clamp(target.x, -42f, 42f);
            target.z = Mathf.Clamp(target.z, -42f, 42f);

            // Prevent pushing the cart straight through buildings/walls!
            Vector3 nextPos = Vector3.Lerp(transform.position, target, Time.deltaTime * 6f);
            Vector3 checkCenter = nextPos + Vector3.up * 0.95f;
            Collider[] hits = Physics.OverlapBox(checkCenter, new Vector3(0.82f, 0.55f, 0.48f), transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            bool blocked = false;
            for (int i = 0; i < hits.Length; i++)
            {
                var c = hits[i];
                if (c == null || c.transform.IsChildOf(transform) || c.transform.IsChildOf(player)) continue;
                string nm = c.gameObject.name;
                if (nm.Contains("Bldg") || nm.Contains("Building") || nm.Contains("Wall") || nm.Contains("Shelter") || nm.Contains("Auto"))
                {
                    blocked = true;
                    break;
                }
            }

            if (!blocked)
                transform.position = nextPos;
            Quaternion targetRot = Quaternion.LookRotation(player.forward, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 6f);

            float dist = Vector3.Distance(transform.position, _lastPos);
            if (dist > 0.002f)
            {
                float spin = (dist / (2f * Mathf.PI * 0.25f)) * 360f;
                for (int i = 0; i < Wheels.Count; i++)
                    if (Wheels[i] != null) Wheels[i].Rotate(Vector3.right, spin, Space.Self);
            }
            _lastPos = transform.position;
        }

        private void Update()
        {
            bool lightsActive = MasterLightsOn && (IsCosmeticOn(CosmeticToggle.WarmBulbs) || IsCosmeticOn(CosmeticToggle.DiwaliJhalar));
            bool isDuskOrNight = World.TimeCycleController.Instance != null && (World.TimeCycleController.Instance.Hours >= 16.5f || World.TimeCycleController.Instance.IsNight);
            float intensity = (lightsActive && isDuskOrNight) ? (IsCosmeticOn(CosmeticToggle.DiwaliJhalar) ? 1.35f : 0.95f) : (lightsActive ? 0.35f : 0f);

            for (int i = 0; i < StallLights.Count; i++)
            {
                if (StallLights[i] != null)
                {
                    StallLights[i].enabled = lightsActive;
                    StallLights[i].intensity = intensity * (0.95f + Mathf.Sin(Time.time * 4f + i) * 0.05f);
                }
            }
        }
    }
}
