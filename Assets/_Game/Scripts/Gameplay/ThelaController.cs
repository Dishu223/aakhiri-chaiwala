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
    /// signboard, brass showcase, radio/bell), and 4 live paint schemes!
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

        public void RegisterAsActiveInstance()
        {
            Instance = this;
            _lastPos = transform.position;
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
