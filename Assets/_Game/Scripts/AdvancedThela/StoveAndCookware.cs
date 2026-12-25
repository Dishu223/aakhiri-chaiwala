using System;
using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Gameplay;
using ChaiThela.Audio;

namespace ChaiThela.Advanced
{
    public enum BuyableStoveTier
    {
        OneBurner = 1,
        TwoBurner = 2,
        ThreeBurner = 3,
        FourBurner = 4,
        FiveBurner = 5
    }

    public enum CookwareType
    {
        Patila,
        Kadhai,
        PressureCooker,
        TawaPan
    }

    public static class StoveTierCatalog
    {
        public static int GetPriceINR(BuyableStoveTier tier)
        {
            switch (tier)
            {
                case BuyableStoveTier.OneBurner:   return 1200;
                case BuyableStoveTier.TwoBurner:   return 2400;
                case BuyableStoveTier.ThreeBurner: return 3600;
                case BuyableStoveTier.FourBurner:  return 4800;
                case BuyableStoveTier.FiveBurner:  return 6200;
                default:                           return 1200;
            }
        }

        public static string GetDisplayName(BuyableStoveTier tier)
        {
            int count = (int)tier;
            return count == 1 ? "1-Burner Gas Stove" : $"{count}-Burner Commercial Stove";
        }

        public static int GetBurnerCount(BuyableStoveTier tier)
        {
            return Mathf.Clamp((int)tier, 1, 5);
        }

        public static float GetCooktopWidth(BuyableStoveTier tier)
        {
            int n = GetBurnerCount(tier);
            switch (n)
            {
                case 1:  return 0.36f;
                case 2:  return 0.64f;
                case 3:  return 0.92f;
                case 4:  return 1.20f;
                default: return 1.46f;
            }
        }
    }

    public class BurnerSlot
    {
        public int Index;
        public BurnerSlotInteractable Interactable;
        public Transform CookwareAnchor;
        public Transform KnobPivot;
        public Quaternion KnobBaseRot;
        public GameObject FlameRoot;
        public Vector3 FlameBaseScale;
        public Light FlameLight;
        public GameObject PlacedCookware;
        public CookwareType? PlacedType;
        public ParticleSystem SteamFx;
        public bool IsOn;
        public float PhaseOffset;
    }

    /// <summary>
    /// Individual burner knob interactable so aiming at any knob toggles just that burner.
    /// </summary>
    public class BurnerSlotInteractable : MonoBehaviour, IInteractable
    {
        public MultiBurnerStove Owner;
        public int BurnerIndex;

        public string PromptTitle
        {
            get
            {
                if (Owner == null) return $"Burner {BurnerIndex + 1}";
                var slot = Owner.GetBurner(BurnerIndex);
                string state = (slot != null && slot.IsOn) ? "ON" : "OFF";
                string pot = (slot != null && slot.PlacedType.HasValue) ? $" · {slot.PlacedType.Value}" : "";
                return $"Burner {BurnerIndex + 1} ({state}){pot}";
            }
        }

        public string PromptAction
        {
            get
            {
                if (Owner == null) return "[E] Toggle Burner";
                var held = PlayerInteractor.Instance?.ActiveHeld;
                if (held != null && held.Kind == ChaiThela.Domain.ToolKind.Patila)
                    return $"[E] Place Patila on Burner {BurnerIndex + 1}";
                var slot = Owner.GetBurner(BurnerIndex);
                string toggle = (slot != null && slot.IsOn) ? "[E] Turn OFF" : "[E] Ignite Burner";
                return $"{toggle}  ·  [RMB] Swap Cookware";
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => Owner != null;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (Owner == null) return;
            var held = interactor != null ? interactor.ActiveHeld : null;
            if (held != null && held.Kind == ChaiThela.Domain.ToolKind.Patila)
            {
                var anchor = Owner.GetCookwareAnchor(BurnerIndex);
                if (anchor != null)
                {
                    Owner.ClearCookware(BurnerIndex);
                    var placed = interactor.DetachActiveForPlacement();
                    if (placed != null)
                    {
                        placed.PlaceAt(anchor.position, anchor.rotation, anchor, true);
                        var patila = placed.GetComponent<ChaiPatila>();
                        var slot = Owner.GetBurner(BurnerIndex);
                        if (patila != null && slot != null) patila.SetHeat(slot.IsOn);
                        ProceduralAudioBank.Instance?.PlayClink();
                        ChaiThela.Domain.EconomyDomain.Instance?.RaiseToast($"Placed {placed.DisplayName} on Burner {BurnerIndex + 1}", GamePalette.UiSage);
                    }
                    return;
                }
            }
            Owner.ToggleBurner(BurnerIndex);
        }

        public void OnSecondaryInteract(PlayerInteractor interactor)
        {
            Owner?.CycleCookwareOnBurner(BurnerIndex);
        }
    }

    /// <summary>
    /// Brushed-steel commercial rectangular gas cooktop scaled dynamically for 1 to 5 burners.
    /// Each burner has a brass ring, 4-prong cast-iron grate, rotating knob with dial stripe,
    /// animated low blue flame (base scale preserved), soft orange point light, and cookware anchor.
    /// </summary>
    public class MultiBurnerStove : MonoBehaviour
    {
        public BuyableStoveTier Tier { get; private set; } = BuyableStoveTier.ThreeBurner;
        public int BurnerCount => _burners.Count;
        public IReadOnlyList<BurnerSlot> Burners => _burners;

        public float StoveWidth { get; private set; }
        public float StoveDepth { get; private set; } = 0.48f;
        public float GrateTopY { get; private set; } = 0.145f;

        private readonly List<BurnerSlot> _burners = new List<BurnerSlot>();

        public event Action<int, bool> OnBurnerToggled;

        public static MultiBurnerStove BuildStove(BuyableStoveTier tier, Transform parent, Vector3 localPos)
        {
            int count = StoveTierCatalog.GetBurnerCount(tier);
            float width = StoveTierCatalog.GetCooktopWidth(tier);
            float depth = 0.48f;
            float bodyHeight = 0.088f;
            float footHeight = 0.022f;
            float deckTopY = footHeight + bodyHeight; // 0.110m

            var root = new GameObject($"MultiBurnerStove_{count}B");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            var stove = root.AddComponent<MultiBurnerStove>();
            stove.Tier = tier;
            stove.StoveWidth = width;
            stove.StoveDepth = depth;
            stove.GrateTopY = deckTopY + 0.036f; // 0.146m

            // Materials
            var steelMat = GamePalette.MakeToon("Mat_StoveSteel", GamePalette.Steel, 0.28f, 0.34f, 0.0028f);
            var steelBrightMat = GamePalette.MakeToon("Mat_StoveSteelBright", new Color(0.84f, 0.87f, 0.90f), 0.30f, 0.40f, 0.002f);
            var steelDarkMat = GamePalette.MakeToon("Mat_StoveTrimDark", GamePalette.SteelDark, 0.18f, 0.24f, 0.0028f);
            var castIronMat = GamePalette.MakeToon("Mat_CastIronGrate", new Color(0.16f, 0.16f, 0.19f), 0.14f, 0.18f, 0.0022f);
            var brassMat = GamePalette.MakeToon("Mat_StoveBrass", GamePalette.Brass, 0.32f, 0.46f, 0.0022f);
            var rubberMat = GamePalette.MakeToon("Mat_StoveFootRubber", new Color(0.12f, 0.12f, 0.13f), 0.08f, 0.05f, 0.001f);
            var dialWhiteMat = GamePalette.MakeToon("Mat_KnobStripe", GamePalette.SugarCream, 0.12f, 0.12f, 0f);
            var flameOuterMat = CreateFlameMaterial("Mat_FlameBlueOuter", new Color(0.20f, 0.62f, 1.00f, 0.86f));
            var flameInnerMat = CreateFlameMaterial("Mat_FlameCyanCore", new Color(0.68f, 0.94f, 1.00f, 0.95f));

            // 4 anti-slip rubber feet flush at y = 0
            float fx = width * 0.5f - 0.045f;
            float fz = depth * 0.5f - 0.050f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    ProceduralMeshFactory.MakePrimitive(
                        $"Foot_{sx}_{sz}", PrimitiveType.Cylinder, rubberMat, root.transform,
                        new Vector3(sx * fx, footHeight * 0.5f, sz * fz),
                        Vector3.zero,
                        new Vector3(0.052f, footHeight * 0.5f, 0.052f));
                }
            }

            // Main brushed-steel chassis body with solid collider
            var body = ProceduralMeshFactory.MakePrimitive(
                "Chassis", PrimitiveType.Cube, steelMat, root.transform,
                new Vector3(0f, footHeight + bodyHeight * 0.5f, 0f),
                Vector3.zero,
                new Vector3(width, bodyHeight, depth),
                keepCollider: true);

            // Slightly inset top bright deck plate with beveled look
            ProceduralMeshFactory.MakePrimitive(
                "TopDeckPlate", PrimitiveType.Cube, steelBrightMat, root.transform,
                new Vector3(0f, deckTopY + 0.004f, 0.015f),
                Vector3.zero,
                new Vector3(width - 0.024f, 0.008f, depth - 0.045f));

            // Left & right dark-steel beveled side edge rails
            for (int s = -1; s <= 1; s += 2)
            {
                ProceduralMeshFactory.MakePrimitive(
                    s < 0 ? "SideTrim_L" : "SideTrim_R", PrimitiveType.Cube, steelDarkMat, root.transform,
                    new Vector3(s * (width * 0.5f + 0.003f), footHeight + bodyHeight * 0.52f, 0f),
                    Vector3.zero,
                    new Vector3(0.012f, bodyHeight + 0.006f, depth + 0.006f));
            }

            // Front angled stainless control apron (faces vendor at -Z!)
            float apronZ = -depth * 0.5f - 0.016f;
            float apronY = footHeight + bodyHeight * 0.48f;
            ProceduralMeshFactory.MakePrimitive(
                "ControlApron", PrimitiveType.Cube, steelDarkMat, root.transform,
                new Vector3(0f, apronY, apronZ),
                new Vector3(-16f, 0f, 0f),
                new Vector3(width - 0.016f, bodyHeight * 0.88f, 0.032f));

            // Brushed brass accent bar beneath knobs
            ProceduralMeshFactory.MakePrimitive(
                "ApronBrassTrim", PrimitiveType.Cube, brassMat, root.transform,
                new Vector3(0f, footHeight + 0.008f, apronZ - 0.014f),
                Vector3.zero,
                new Vector3(width - 0.02f, 0.010f, 0.012f));

            // Rear splashguard lip (+Z customer-side edge of cooktop)
            ProceduralMeshFactory.MakePrimitive(
                "SplashGuard", PrimitiveType.Cube, steelMat, root.transform,
                new Vector3(0f, deckTopY + 0.036f, depth * 0.5f - 0.010f),
                Vector3.zero,
                new Vector3(width - 0.012f, 0.072f, 0.018f));
            ProceduralMeshFactory.MakePrimitive(
                "SplashGuardCap", PrimitiveType.Cube, brassMat, root.transform,
                new Vector3(0f, deckTopY + 0.074f, depth * 0.5f - 0.010f),
                Vector3.zero,
                new Vector3(width, 0.010f, 0.024f));

            // Gas manifold brass pipe inlet protruding subtly from rear-left
            ProceduralMeshFactory.MakePrimitive(
                "GasInletPipe", PrimitiveType.Cylinder, brassMat, root.transform,
                new Vector3(-width * 0.5f - 0.026f, footHeight + 0.038f, 0.08f),
                new Vector3(0f, 0f, 90f),
                new Vector3(0.020f, 0.032f, 0.020f));

            // Compute burner X coordinates evenly spaced along cooktop
            float spacing = count == 1 ? 0f : Mathf.Min(0.28f, (width - 0.24f) / (count - 1));
            float startX = -(count - 1) * spacing * 0.5f;
            float burnerZ = 0.035f;

            for (int i = 0; i < count; i++)
            {
                float bx = startX + i * spacing;
                var slot = BuildBurnerUnit(
                    stove, i, new Vector3(bx, deckTopY + 0.008f, burnerZ),
                    new Vector3(bx, apronY + 0.002f, apronZ - 0.020f),
                    castIronMat, brassMat, steelDarkMat, rubberMat, dialWhiteMat, flameOuterMat, flameInnerMat);
                stove._burners.Add(slot);
            }

            return stove;
        }

        private static BurnerSlot BuildBurnerUnit(
            MultiBurnerStove owner,
            int index,
            Vector3 burnerPos,
            Vector3 knobPos,
            Material castIronMat,
            Material brassMat,
            Material steelDarkMat,
            Material rubberMat,
            Material dialWhiteMat,
            Material flameOuterMat,
            Material flameInnerMat)
        {
            var slotRoot = new GameObject($"Burner_{index + 1}");
            slotRoot.transform.SetParent(owner.transform, false);
            slotRoot.transform.localPosition = burnerPos;

            // Recessed dark enamel drip bowl
            ProceduralMeshFactory.MakePrimitive(
                "DripBowl", PrimitiveType.Cylinder, steelDarkMat, slotRoot.transform,
                new Vector3(0f, 0.003f, 0f),
                Vector3.zero,
                new Vector3(0.185f, 0.004f, 0.185f));

            // Stepped brass burner head & inner ring cap
            ProceduralMeshFactory.MakePrimitive(
                "BrassBaseCollar", PrimitiveType.Cylinder, castIronMat, slotRoot.transform,
                new Vector3(0f, 0.010f, 0f),
                Vector3.zero,
                new Vector3(0.082f, 0.008f, 0.082f));
            ProceduralMeshFactory.MakePrimitive(
                "BrassBurnerRing", PrimitiveType.Cylinder, brassMat, slotRoot.transform,
                new Vector3(0f, 0.019f, 0f),
                Vector3.zero,
                new Vector3(0.072f, 0.007f, 0.072f));
            ProceduralMeshFactory.MakePrimitive(
                "BurnerCenterCap", PrimitiveType.Cylinder, castIronMat, slotRoot.transform,
                new Vector3(0f, 0.025f, 0f),
                Vector3.zero,
                new Vector3(0.036f, 0.003f, 0.036f));

            // 4-prong heavy cast-iron grate
            var grateRoot = new GameObject("CastIronGrate");
            grateRoot.transform.SetParent(slotRoot.transform, false);

            // Outer octagonal-feel square support ring (4 edge bars)
            float halfRing = 0.105f;
            float ringY = 0.022f;
            for (int e = 0; e < 4; e++)
            {
                float ang = e * 90f;
                Vector3 off = Quaternion.Euler(0f, ang, 0f) * new Vector3(0f, ringY, halfRing);
                ProceduralMeshFactory.MakePrimitive(
                    $"GrateRim_{e}", PrimitiveType.Cube, castIronMat, grateRoot.transform,
                    off, new Vector3(0f, ang, 0f), new Vector3(halfRing * 2.02f, 0.012f, 0.012f));
            }
            // 4 diagonal/cardinal prongs reaching inward toward pot bottom (flush at y = 0.028m)
            for (int p = 0; p < 4; p++)
            {
                float ang = p * 90f + 45f;
                Vector3 legDir = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
                // Outer vertical foot
                ProceduralMeshFactory.MakePrimitive(
                    $"GrateFoot_{p}", PrimitiveType.Cube, castIronMat, grateRoot.transform,
                    legDir * 0.125f + Vector3.up * 0.014f,
                    new Vector3(0f, ang, 0f),
                    new Vector3(0.013f, 0.028f, 0.016f));
                // Horizontal arm rising slightly to support pot rim
                ProceduralMeshFactory.MakePrimitive(
                    $"GrateProng_{p}", PrimitiveType.Cube, castIronMat, grateRoot.transform,
                    legDir * 0.088f + Vector3.up * 0.026f,
                    new Vector3(0f, ang, 0f),
                    new Vector3(0.012f, 0.010f, 0.092f));
            }

            // Animated low blue flame ring (12 tiny jet petals arranged in a circle!)
            var flameRoot = new GameObject("BlueFlame");
            flameRoot.transform.SetParent(slotRoot.transform, false);
            flameRoot.transform.localPosition = new Vector3(0f, 0.022f, 0f);
            int petals = 10;
            for (int k = 0; k < petals; k++)
            {
                float a = (k / (float)petals) * Mathf.PI * 2f;
                float r = 0.038f;
                Vector3 p = new Vector3(Mathf.Cos(a) * r, 0.008f, Mathf.Sin(a) * r);
                ProceduralMeshFactory.MakePrimitive(
                    $"JetOuter_{k}", PrimitiveType.Sphere, flameOuterMat, flameRoot.transform,
                    p, Vector3.zero, new Vector3(0.014f, 0.022f, 0.014f));
                ProceduralMeshFactory.MakePrimitive(
                    $"JetCore_{k}", PrimitiveType.Sphere, flameInnerMat, flameRoot.transform,
                    p + Vector3.up * -0.002f, Vector3.zero, new Vector3(0.008f, 0.014f, 0.008f));
            }
            Vector3 flameBaseScale = Vector3.one;
            flameRoot.SetActive(false);

            // Soft warm orange-amber subtle glow light above burner ring
            var lightGo = new GameObject("FlameLight");
            lightGo.transform.SetParent(slotRoot.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.065f, 0f);
            var flameLight = lightGo.AddComponent<Light>();
            flameLight.type = LightType.Point;
            flameLight.color = Color.Lerp(GamePalette.FlameOrange, GamePalette.FlameBlue, 0.25f);
            flameLight.intensity = 0.48f;
            flameLight.range = 0.95f;
            flameLight.shadows = LightShadows.None;
            flameLight.enabled = false;

            // Cookware anchor seated squarely on grate prongs (doubles as a SnapAnchor for real Patila!)
            var anchor = new GameObject("CookwareAnchor").transform;
            anchor.SetParent(slotRoot.transform, false);
            anchor.localPosition = new Vector3(0f, 0.030f, 0f);
            var snap = anchor.gameObject.AddComponent<SnapAnchor>();
            snap.AcceptedKind = ChaiThela.Domain.ToolKind.Patila;
            snap.Label = $"Burner {index + 1} Grate";
            snap.SnapRadius = 0.35f;

            // Generous grate surface collider so aiming directly at any burner slot works for placing/swapping cookware!
            var grateCol = slotRoot.AddComponent<BoxCollider>();
            grateCol.size = new Vector3(0.22f, 0.04f, 0.22f);
            grateCol.center = new Vector3(0f, 0.02f, 0f);
            var grateInteract = slotRoot.AddComponent<BurnerSlotInteractable>();
            grateInteract.Owner = owner;
            grateInteract.BurnerIndex = index;

            // Rotating rotary knob on front slanted apron (tilted -16 deg to match apron normal!)
            var knobMount = new GameObject($"KnobMount_{index + 1}");
            knobMount.transform.SetParent(owner.transform, false);
            knobMount.transform.localPosition = knobPos;
            knobMount.transform.localEulerAngles = new Vector3(-16f, 0f, 0f);

            // Recessed brass bezel behind knob
            ProceduralMeshFactory.MakePrimitive(
                "KnobBezel", PrimitiveType.Cylinder, brassMat, knobMount.transform,
                new Vector3(0f, 0f, 0.006f),
                new Vector3(90f, 0f, 0f),
                new Vector3(0.046f, 0.005f, 0.046f));

            // Interactable collider on knob mount so aiming anywhere near the knob works easily!
            var col = knobMount.AddComponent<BoxCollider>();
            col.size = new Vector3(0.075f, 0.075f, 0.055f);
            col.center = new Vector3(0f, 0f, -0.012f);

            var interactable = knobMount.AddComponent<BurnerSlotInteractable>();
            interactable.Owner = owner;
            interactable.BurnerIndex = index;

            // Rotating dial pivot (rotates around local Z which points straight out from the apron!)
            var knobPivot = new GameObject("KnobDial").transform;
            knobPivot.SetParent(knobMount.transform, false);
            knobPivot.localPosition = new Vector3(0f, 0f, -0.014f);
            knobPivot.localRotation = Quaternion.identity;

            // Main knurled knob drum
            ProceduralMeshFactory.MakePrimitive(
                "KnobDrum", PrimitiveType.Cylinder, rubberMat, knobPivot,
                Vector3.zero,
                new Vector3(90f, 0f, 0f),
                new Vector3(0.036f, 0.012f, 0.036f));
            // Classic raised wing grip bar across dial face
            ProceduralMeshFactory.MakePrimitive(
                "KnobGripBar", PrimitiveType.Cube, castIronMat, knobPivot,
                new Vector3(0f, 0f, -0.014f),
                Vector3.zero,
                new Vector3(0.010f, 0.034f, 0.012f));
            // Crisp white indicator stripe pointing straight UP (12 o'clock = OFF)
            ProceduralMeshFactory.MakePrimitive(
                "DialStripe", PrimitiveType.Cube, dialWhiteMat, knobPivot,
                new Vector3(0f, 0.010f, -0.0205f),
                Vector3.zero,
                new Vector3(0.004f, 0.014f, 0.003f));

            return new BurnerSlot
            {
                Index = index,
                Interactable = interactable,
                CookwareAnchor = anchor,
                KnobPivot = knobPivot,
                KnobBaseRot = knobPivot.localRotation,
                FlameRoot = flameRoot,
                FlameBaseScale = flameBaseScale,
                FlameLight = flameLight,
                PhaseOffset = index * 1.73f,
                IsOn = false
            };
        }

        private static Material CreateFlameMaterial(string name, Color color)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s == null) s = Shader.Find("Unlit/Color");
            var mat = new Material(s) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 10;
            return mat;
        }

        public BurnerSlot GetBurner(int index)
        {
            if (index < 0 || index >= _burners.Count) return null;
            return _burners[index];
        }

        public Transform GetCookwareAnchor(int burnerIndex)
        {
            var slot = GetBurner(burnerIndex);
            return slot != null ? slot.CookwareAnchor : null;
        }

        public void ToggleBurner(int index)
        {
            var slot = GetBurner(index);
            if (slot == null) return;
            SetBurnerOn(index, !slot.IsOn);
        }

        public void SetBurnerOn(int index, bool on)
        {
            var slot = GetBurner(index);
            if (slot == null) return;

            slot.IsOn = on;
            if (slot.FlameRoot != null)
            {
                slot.FlameRoot.SetActive(on);
                if (on) slot.FlameRoot.transform.localScale = slot.FlameBaseScale;
            }
            if (slot.FlameLight != null)
            {
                slot.FlameLight.enabled = on;
                slot.FlameLight.intensity = 0.48f;
            }
            if (slot.SteamFx != null)
            {
                if (on) slot.SteamFx.Play();
                else slot.SteamFx.Stop();
            }
            if (slot.CookwareAnchor != null)
            {
                var realPatila = slot.CookwareAnchor.GetComponentInChildren<ChaiPatila>();
                if (realPatila != null) realPatila.SetHeat(on);
            }

            if (Application.isPlaying)
                ProceduralAudioBank.Instance?.PlayClick();

            OnBurnerToggled?.Invoke(index, on);
        }

        public void SetAllBurners(bool on)
        {
            for (int i = 0; i < _burners.Count; i++)
                SetBurnerOn(i, on);
        }

        public GameObject PlaceCookware(int burnerIndex, CookwareType type)
        {
            var slot = GetBurner(burnerIndex);
            if (slot == null || slot.CookwareAnchor == null) return null;

            ClearCookware(burnerIndex);

            var go = CookwareVisualFactory.BuildCookware(type, slot.CookwareAnchor, Vector3.zero, out ParticleSystem steamFx);
            slot.PlacedCookware = go;
            slot.PlacedType = type;
            slot.SteamFx = steamFx;
            if (steamFx != null)
            {
                if (slot.IsOn) steamFx.Play();
                else steamFx.Stop();
            }
            return go;
        }

        public void ClearCookware(int burnerIndex)
        {
            var slot = GetBurner(burnerIndex);
            if (slot == null) return;
            if (slot.PlacedCookware != null)
            {
                if (Application.isPlaying) Destroy(slot.PlacedCookware);
                else DestroyImmediate(slot.PlacedCookware);
            }
            slot.PlacedCookware = null;
            slot.PlacedType = null;
            slot.SteamFx = null;
        }

        public void CycleCookwareOnBurner(int burnerIndex)
        {
            var slot = GetBurner(burnerIndex);
            if (slot == null) return;
            if (!slot.PlacedType.HasValue)
            {
                PlaceCookware(burnerIndex, CookwareType.Patila);
            }
            else if (slot.PlacedType.Value == CookwareType.TawaPan)
            {
                ClearCookware(burnerIndex);
            }
            else
            {
                int next = ((int)slot.PlacedType.Value + 1) % 4;
                PlaceCookware(burnerIndex, (CookwareType)next);
            }
            if (Application.isPlaying)
                ProceduralAudioBank.Instance?.PlayClink();
        }

        private void Update()
        {
            float t = Time.time;
            for (int i = 0; i < _burners.Count; i++)
            {
                var slot = _burners[i];
                if (slot.KnobPivot != null)
                {
                    // Rotate cleanly around dial local Z relative to base rotation!
                    Quaternion targetRot = slot.KnobBaseRot * Quaternion.Euler(0f, 0f, slot.IsOn ? 90f : 0f);
                    slot.KnobPivot.localRotation = Quaternion.Slerp(slot.KnobPivot.localRotation, targetRot, Time.deltaTime * 12f);
                }

                if (slot.IsOn && slot.FlameRoot != null)
                {
                    float fx = 1f + Mathf.Sin(t * 22f + slot.PhaseOffset) * 0.06f;
                    float fy = 1f + Mathf.Cos(t * 17f + slot.PhaseOffset * 1.4f) * 0.14f;
                    slot.FlameRoot.transform.localScale = new Vector3(
                        slot.FlameBaseScale.x * fx,
                        slot.FlameBaseScale.y * fy,
                        slot.FlameBaseScale.z * fx);

                    if (slot.FlameLight != null)
                        slot.FlameLight.intensity = 0.44f + Mathf.Sin(t * 19f + slot.PhaseOffset) * 0.08f;
                }
            }
        }
    }

    /// <summary>
    /// Builds detailed stylized Indian street cookware props with bottoms seated cleanly at local Y = 0.
    /// </summary>
    public static class CookwareVisualFactory
    {
        public static GameObject BuildCookware(CookwareType type, Transform parent, Vector3 localPos)
        {
            return BuildCookware(type, parent, localPos, out _);
        }

        public static GameObject BuildCookware(CookwareType type, Transform parent, Vector3 localPos, out ParticleSystem steamFx)
        {
            steamFx = null;
            switch (type)
            {
                case CookwareType.Patila:
                    return BuildPatila(parent, localPos, out steamFx);
                case CookwareType.Kadhai:
                    return BuildKadhai(parent, localPos, out steamFx);
                case CookwareType.PressureCooker:
                    return BuildPressureCooker(parent, localPos, out steamFx);
                case CookwareType.TawaPan:
                    return BuildTawaPan(parent, localPos, out steamFx);
                default:
                    return BuildPatila(parent, localPos, out steamFx);
            }
        }

        private static GameObject BuildPatila(Transform parent, Vector3 localPos, out ParticleSystem steamFx)
        {
            var root = new GameObject("Cookware_Patila");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            var steelMat = GamePalette.MakeToon("Mat_PatilaSteel", GamePalette.Steel, 0.30f, 0.42f, 0.0028f);
            var brassMat = GamePalette.MakeToon("Mat_PatilaBrass", GamePalette.Brass, 0.32f, 0.44f, 0.0022f);
            var chaiMat = GamePalette.MakeToon("Mat_PatilaChai", GamePalette.ChaiPerfect, 0.14f, 0.30f, 0f);

            // Lathe-turned classic chai patila slightly scaled for snug fit on multi-burner grate
            var mesh = ProceduralMeshFactory.CreatePatilaMesh();
            ProceduralMeshFactory.MakePart("Body", mesh, steelMat, root.transform, Vector3.zero, Vector3.zero, new Vector3(0.88f, 0.90f, 0.88f));

            // Brass bottom heat-band accent
            ProceduralMeshFactory.MakePrimitive("RimBand", PrimitiveType.Cylinder, brassMat, root.transform,
                new Vector3(0f, 0.130f, 0f), Vector3.zero, new Vector3(0.244f, 0.006f, 0.244f));

            // Simmering chai liquid surface inside
            ProceduralMeshFactory.MakePrimitive("ChaiLiquid", PrimitiveType.Cylinder, chaiMat, root.transform,
                new Vector3(0f, 0.098f, 0f), Vector3.zero, new Vector3(0.205f, 0.008f, 0.205f));

            // Tiny steel ladle handle leaning out of the patila!
            var ladle = new GameObject("RestingLadle").transform;
            ladle.SetParent(root.transform, false);
            ladle.localPosition = new Vector3(0.055f, 0.105f, 0.02f);
            ladle.localEulerAngles = new Vector3(-28f, 35f, -18f);
            ProceduralMeshFactory.MakePrimitive("Handle", PrimitiveType.Cylinder, steelMat, ladle,
                new Vector3(0f, 0.095f, 0f), Vector3.zero, new Vector3(0.010f, 0.10f, 0.010f));
            ProceduralMeshFactory.MakePrimitive("TipHook", PrimitiveType.Cube, brassMat, ladle,
                new Vector3(0f, 0.192f, 0.006f), Vector3.zero, new Vector3(0.014f, 0.018f, 0.018f));

            steamFx = AttachSoftSteam(root.transform, new Vector3(0f, 0.135f, 0f), 0.075f, 5f);
            return root;
        }

        private static GameObject BuildKadhai(Transform parent, Vector3 localPos, out ParticleSystem steamFx)
        {
            var root = new GameObject("Cookware_Kadhai");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            var ironMat = GamePalette.MakeToon("Mat_KadhaiIron", new Color(0.20f, 0.21f, 0.24f), 0.20f, 0.30f, 0.0028f);
            var brassMat = GamePalette.MakeToon("Mat_KadhaiBrass", GamePalette.Brass, 0.30f, 0.44f, 0.0022f);
            var oilMat = GamePalette.MakeToon("Mat_GoldenOil", new Color(0.95f, 0.72f, 0.18f), 0.22f, 0.65f, 0f);
            var pakodaMat = GamePalette.MakeToon("Mat_FryingSnack", GamePalette.Saffron, 0.18f, 0.08f, 0.0018f);

            // Deep curved wok/kadhai lathe profile (bottom flat at y = 0!)
            var profile = new[]
            {
                new Vector2(0.000f, 0.000f),
                new Vector2(0.052f, 0.000f),
                new Vector2(0.082f, 0.016f),
                new Vector2(0.106f, 0.044f),
                new Vector2(0.120f, 0.076f),
                new Vector2(0.128f, 0.100f),
                new Vector2(0.134f, 0.106f),
                new Vector2(0.124f, 0.109f),
                new Vector2(0.114f, 0.098f),
                new Vector2(0.096f, 0.050f),
                new Vector2(0.052f, 0.012f),
                new Vector2(0.000f, 0.010f)
            };
            var kadhaiMesh = ProceduralMeshFactory.CreateLathe("Mesh_Kadhai", profile, 26);
            ProceduralMeshFactory.MakePart("Bowl", kadhaiMesh, ironMat, root.transform, Vector3.zero, Vector3.zero, Vector3.one);

            // Hammered copper/brass bottom accent collar
            ProceduralMeshFactory.MakePrimitive("CopperBase", PrimitiveType.Cylinder, brassMat, root.transform,
                new Vector3(0f, 0.009f, 0f), Vector3.zero, new Vector3(0.136f, 0.006f, 0.136f));

            // Dual curved loop side handles with riveted brackets
            for (int side = -1; side <= 1; side += 2)
            {
                var handle = new GameObject(side < 0 ? "LoopHandle_L" : "LoopHandle_R").transform;
                handle.SetParent(root.transform, false);
                handle.localPosition = new Vector3(side * 0.126f, 0.096f, 0f);

                // Side rivet bracket
                ProceduralMeshFactory.MakePrimitive("Bracket", PrimitiveType.Cube, brassMat, handle,
                    new Vector3(side * 0.008f, -0.006f, 0f), Vector3.zero, new Vector3(0.018f, 0.018f, 0.044f));

                // 3-segment curved ear loop handle
                ProceduralMeshFactory.MakePrimitive("LoopFront", PrimitiveType.Cylinder, ironMat, handle,
                    new Vector3(side * 0.018f, 0.012f, 0.018f), new Vector3(0f, 0f, -side * 38f), new Vector3(0.011f, 0.022f, 0.011f));
                ProceduralMeshFactory.MakePrimitive("LoopBack", PrimitiveType.Cylinder, ironMat, handle,
                    new Vector3(side * 0.018f, 0.012f, -0.018f), new Vector3(0f, 0f, -side * 38f), new Vector3(0.011f, 0.022f, 0.011f));
                ProceduralMeshFactory.MakePrimitive("LoopTop", PrimitiveType.Cylinder, brassMat, handle,
                    new Vector3(side * 0.029f, 0.026f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.012f, 0.022f, 0.012f));
            }

            // Simmering golden oil pool inside
            ProceduralMeshFactory.MakePrimitive("SimmeringOil", PrimitiveType.Cylinder, oilMat, root.transform,
                new Vector3(0f, 0.068f, 0f), Vector3.zero, new Vector3(0.208f, 0.006f, 0.208f));

            // 4 tiny golden snacks sizzling in the oil
            Vector3[] bits =
            {
                new Vector3(-0.042f, 0.072f, 0.024f),
                new Vector3(0.036f, 0.072f, -0.028f),
                new Vector3(0.018f, 0.072f, 0.044f),
                new Vector3(-0.028f, 0.072f, -0.036f)
            };
            for (int i = 0; i < bits.Length; i++)
            {
                ProceduralMeshFactory.MakePrimitive($"Fritter_{i}", PrimitiveType.Sphere, pakodaMat, root.transform,
                    bits[i], new Vector3(0f, i * 42f, 0f), new Vector3(0.034f, 0.018f, 0.028f));
            }

            steamFx = AttachSoftSteam(root.transform, new Vector3(0f, 0.092f, 0f), 0.085f, 6f);
            return root;
        }

        private static GameObject BuildPressureCooker(Transform parent, Vector3 localPos, out ParticleSystem steamFx)
        {
            var root = new GameObject("Cookware_PressureCooker");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            var alumMat = GamePalette.MakeToon("Mat_CookerAluminum", new Color(0.82f, 0.85f, 0.88f), 0.34f, 0.48f, 0.0028f);
            var blackMat = GamePalette.MakeToon("Mat_CookerBakelite", new Color(0.11f, 0.11f, 0.13f), 0.12f, 0.18f, 0.0022f);
            var brassMat = GamePalette.MakeToon("Mat_CookerBrass", GamePalette.Brass, 0.36f, 0.50f, 0.002f);
            var redMat = GamePalette.MakeToon("Mat_SafetyValve", GamePalette.Vermilion, 0.18f, 0.20f, 0.001f);

            // Classic rounded-belly Indian pressure cooker lathe profile
            var bodyProfile = new[]
            {
                new Vector2(0.000f, 0.000f),
                new Vector2(0.086f, 0.000f),
                new Vector2(0.106f, 0.018f),
                new Vector2(0.114f, 0.056f),
                new Vector2(0.112f, 0.104f),
                new Vector2(0.102f, 0.128f),
                new Vector2(0.108f, 0.138f),
                new Vector2(0.100f, 0.142f),
                new Vector2(0.000f, 0.142f)
            };
            ProceduralMeshFactory.MakePart("Body", ProceduralMeshFactory.CreateLathe("Mesh_CookerBody", bodyProfile, 26),
                alumMat, root.transform, Vector3.zero, Vector3.zero, Vector3.one);

            // Rubber sealing gasket ring
            ProceduralMeshFactory.MakePrimitive("GasketRing", PrimitiveType.Cylinder, blackMat, root.transform,
                new Vector3(0f, 0.139f, 0f), Vector3.zero, new Vector3(0.218f, 0.005f, 0.218f));

            // Flared interlocking domed lid
            var lidProfile = new[]
            {
                new Vector2(0.000f, 0.143f),
                new Vector2(0.112f, 0.143f),
                new Vector2(0.110f, 0.151f),
                new Vector2(0.094f, 0.163f),
                new Vector2(0.048f, 0.171f),
                new Vector2(0.000f, 0.172f)
            };
            ProceduralMeshFactory.MakePart("Lid", ProceduralMeshFactory.CreateLathe("Mesh_CookerLid", lidProfile, 26),
                alumMat, root.transform, Vector3.zero, Vector3.zero, Vector3.one);

            // Vent pipe & iconic brass whistle weight (seeti!)
            ProceduralMeshFactory.MakePrimitive("VentStem", PrimitiveType.Cylinder, alumMat, root.transform,
                new Vector3(0f, 0.180f, 0f), Vector3.zero, new Vector3(0.015f, 0.012f, 0.015f));
            ProceduralMeshFactory.MakePrimitive("WhistleBase", PrimitiveType.Cylinder, brassMat, root.transform,
                new Vector3(0f, 0.194f, 0f), Vector3.zero, new Vector3(0.026f, 0.012f, 0.026f));
            ProceduralMeshFactory.MakePrimitive("WhistleRing", PrimitiveType.Cylinder, brassMat, root.transform,
                new Vector3(0f, 0.209f, 0f), Vector3.zero, new Vector3(0.022f, 0.006f, 0.022f));
            ProceduralMeshFactory.MakePrimitive("WhistleKnob", PrimitiveType.Sphere, brassMat, root.transform,
                new Vector3(0f, 0.218f, 0f), Vector3.zero, new Vector3(0.016f, 0.014f, 0.016f));

            // Tiny red safety valve button on lid
            ProceduralMeshFactory.MakePrimitive("SafetyValve", PrimitiveType.Cylinder, redMat, root.transform,
                new Vector3(-0.048f, 0.170f, 0.022f), Vector3.zero, new Vector3(0.014f, 0.006f, 0.014f));

            // Main long black bakelite side handle (angled toward vendor -Z/+X corner)
            var hRoot = new GameObject("MainHandle").transform;
            hRoot.SetParent(root.transform, false);
            hRoot.localPosition = new Vector3(0.106f, 0.122f, -0.020f);
            hRoot.localEulerAngles = new Vector3(0f, 20f, 0f);
            ProceduralMeshFactory.MakePrimitive("HandleTang", PrimitiveType.Cube, alumMat, hRoot,
                new Vector3(0.024f, 0.002f, 0f), Vector3.zero, new Vector3(0.052f, 0.014f, 0.026f));
            ProceduralMeshFactory.MakePrimitive("HandleGrip", PrimitiveType.Cube, blackMat, hRoot,
                new Vector3(0.088f, 0.008f, 0f), new Vector3(0f, 0f, 8f), new Vector3(0.098f, 0.024f, 0.032f));
            // Upper lid matching bar locking into main handle
            ProceduralMeshFactory.MakePrimitive("LidHandleBar", PrimitiveType.Cube, blackMat, hRoot,
                new Vector3(0.030f, 0.034f, 0f), new Vector3(0f, 0f, -14f), new Vector3(0.084f, 0.014f, 0.022f));

            // Opposite black helper loop ear handle
            ProceduralMeshFactory.MakePrimitive("HelperHandle", PrimitiveType.Cube, blackMat, root.transform,
                new Vector3(-0.118f, 0.108f, 0.022f), new Vector3(0f, 20f, 0f), new Vector3(0.028f, 0.020f, 0.056f));

            steamFx = AttachSoftSteam(root.transform, new Vector3(0f, 0.228f, 0f), 0.018f, 7f);
            return root;
        }

        private static GameObject BuildTawaPan(Transform parent, Vector3 localPos, out ParticleSystem steamFx)
        {
            var root = new GameObject("Cookware_TawaPan");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            var ironMat = GamePalette.MakeToon("Mat_TawaCastIron", new Color(0.15f, 0.15f, 0.17f), 0.16f, 0.28f, 0.0026f);
            var oiledMat = GamePalette.MakeToon("Mat_TawaCenter", new Color(0.22f, 0.21f, 0.20f), 0.22f, 0.42f, 0f);
            var brassMat = GamePalette.MakeToon("Mat_TawaBrass", GamePalette.Brass, 0.30f, 0.44f, 0.002f);
            var woodMat = GamePalette.MakeToon("Mat_TawaWoodHandle", GamePalette.AgedTeak, 0.18f, 0.10f, 0.0024f);

            // Slightly concave flat cast-iron griddle disc
            var tawaProfile = new[]
            {
                new Vector2(0.000f, 0.000f),
                new Vector2(0.095f, 0.000f),
                new Vector2(0.120f, 0.006f),
                new Vector2(0.128f, 0.018f),
                new Vector2(0.122f, 0.022f),
                new Vector2(0.108f, 0.012f),
                new Vector2(0.000f, 0.009f)
            };
            ProceduralMeshFactory.MakePart("GriddleDisc", ProceduralMeshFactory.CreateLathe("Mesh_Tawa", tawaProfile, 28),
                ironMat, root.transform, Vector3.zero, Vector3.zero, Vector3.one);

            // Seasoned shiny center circle
            ProceduralMeshFactory.MakePrimitive("SeasonedCenter", PrimitiveType.Cylinder, oiledMat, root.transform,
                new Vector3(0f, 0.010f, 0f), Vector3.zero, new Vector3(0.188f, 0.002f, 0.188f));

            // Wooden handle angled cleanly toward the vendor side (-Z)
            var hRoot = new GameObject("WoodenHandle").transform;
            hRoot.SetParent(root.transform, false);
            hRoot.localPosition = new Vector3(0f, 0.016f, -0.118f);
            hRoot.localEulerAngles = new Vector3(-12f, 0f, 0f);

            // Riveted tang bracket
            ProceduralMeshFactory.MakePrimitive("Tang", PrimitiveType.Cube, brassMat, hRoot,
                new Vector3(0f, 0.002f, -0.022f), Vector3.zero, new Vector3(0.026f, 0.008f, 0.048f));
            // Brass ferrule collar
            ProceduralMeshFactory.MakePrimitive("Ferrule", PrimitiveType.Cylinder, brassMat, hRoot,
                new Vector3(0f, 0.004f, -0.048f), new Vector3(90f, 0f, 0f), new Vector3(0.026f, 0.010f, 0.026f));
            // Turned wooden grip
            ProceduralMeshFactory.MakePrimitive("WoodGrip", PrimitiveType.Cylinder, woodMat, hRoot,
                new Vector3(0f, 0.005f, -0.108f), new Vector3(90f, 0f, 0f), new Vector3(0.028f, 0.056f, 0.028f));
            // Hanging end cap ring
            ProceduralMeshFactory.MakePrimitive("EndCap", PrimitiveType.Sphere, brassMat, hRoot,
                new Vector3(0f, 0.005f, -0.166f), Vector3.zero, new Vector3(0.022f, 0.022f, 0.016f));

            steamFx = AttachSoftSteam(root.transform, new Vector3(0f, 0.028f, 0f), 0.075f, 4f);
            return root;
        }

        private static ParticleSystem AttachSoftSteam(Transform parent, Vector3 localPos, float radius, float rate)
        {
            var go = new GameObject("SteamFX");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.startColor = new Color(1f, 0.98f, 0.94f, 0.34f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 24;

            var emission = ps.emission;
            emission.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;

            var sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.45f, 1f, 1.8f));

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.65f, 0.25f), new GradientAlphaKey(0f, 1f) });
            colLife.color = grad;

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = ParticleTextureFactory.GetSteamMaterial();
            psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            psr.receiveShadows = false;

            return ps;
        }
    }
}
