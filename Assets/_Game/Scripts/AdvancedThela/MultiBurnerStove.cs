using System;
using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Gameplay;
using ChaiThela.Audio;

namespace ChaiThela.Advanced
{
    /// <summary>
    /// Brushed-steel commercial rectangular gas cooktop scaled dynamically for 1 to 5 burners.
    /// Each burner has a brass ring, 4-prong cast-iron grate, rotating knob with dial stripe,
    /// animated low blue flame (base scale preserved), soft orange point light, and cookware SnapAnchor.
    /// Serialized cleanly so state survives Edit-mode scene builds into Play mode!
    /// </summary>
    public class MultiBurnerStove : MonoBehaviour
    {
        [SerializeField] public BuyableStoveTier Tier = BuyableStoveTier.ThreeBurner;
        public int BurnerCount => _burners.Count;
        public IReadOnlyList<BurnerSlot> Burners => _burners;

        public float StoveWidth;
        public float StoveDepth = 0.48f;
        public float GrateTopY = 0.145f;

        [SerializeField] private List<BurnerSlot> _burners = new List<BurnerSlot>();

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
            ProceduralMeshFactory.MakePrimitive(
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
            for (int p = 0; p < 4; p++)
            {
                float ang = p * 90f + 45f;
                Vector3 legDir = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
                ProceduralMeshFactory.MakePrimitive(
                    $"GrateFoot_{p}", PrimitiveType.Cube, castIronMat, grateRoot.transform,
                    legDir * 0.125f + Vector3.up * 0.014f,
                    new Vector3(0f, ang, 0f),
                    new Vector3(0.013f, 0.028f, 0.016f));
                ProceduralMeshFactory.MakePrimitive(
                    $"GrateProng_{p}", PrimitiveType.Cube, castIronMat, grateRoot.transform,
                    legDir * 0.088f + Vector3.up * 0.026f,
                    new Vector3(0f, ang, 0f),
                    new Vector3(0.012f, 0.010f, 0.092f));
            }

            // Animated low blue flame ring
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

            // Soft warm subtle glow light above burner ring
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

            // Rotating rotary knob on front slanted apron
            var knobMount = new GameObject($"KnobMount_{index + 1}");
            knobMount.transform.SetParent(owner.transform, false);
            knobMount.transform.localPosition = knobPos;
            knobMount.transform.localEulerAngles = new Vector3(-16f, 0f, 0f);

            ProceduralMeshFactory.MakePrimitive(
                "KnobBezel", PrimitiveType.Cylinder, brassMat, knobMount.transform,
                new Vector3(0f, 0f, 0.006f),
                new Vector3(90f, 0f, 0f),
                new Vector3(0.046f, 0.005f, 0.046f));

            var col = knobMount.AddComponent<BoxCollider>();
            col.size = new Vector3(0.075f, 0.075f, 0.055f);
            col.center = new Vector3(0f, 0f, -0.012f);

            var interactable = knobMount.AddComponent<BurnerSlotInteractable>();
            interactable.Owner = owner;
            interactable.BurnerIndex = index;

            var knobPivot = new GameObject("KnobDial").transform;
            knobPivot.SetParent(knobMount.transform, false);
            knobPivot.localPosition = new Vector3(0f, 0f, -0.014f);
            knobPivot.localRotation = Quaternion.identity;

            ProceduralMeshFactory.MakePrimitive(
                "KnobDrum", PrimitiveType.Cylinder, rubberMat, knobPivot,
                Vector3.zero,
                new Vector3(90f, 0f, 0f),
                new Vector3(0.036f, 0.012f, 0.036f));
            ProceduralMeshFactory.MakePrimitive(
                "KnobGripBar", PrimitiveType.Cube, castIronMat, knobPivot,
                new Vector3(0f, 0f, -0.014f),
                Vector3.zero,
                new Vector3(0.010f, 0.034f, 0.012f));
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
                IsOn = false,
                HasPlacedCookware = false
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
                var modBurner = slot.CookwareAnchor.GetComponent<ChaiThela.Systemic.ModularGasBurner>();
                if (modBurner != null)
                {
                    modBurner.IsConnectedToCylinder = true;
                    modBurner.GasState = on ? ChaiThela.Systemic.BurnerGasState.Lit : ChaiThela.Systemic.BurnerGasState.Off;
                }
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
            slot.HasPlacedCookware = true;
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
            slot.HasPlacedCookware = false;
            slot.SteamFx = null;
        }

        public void CycleCookwareOnBurner(int burnerIndex)
        {
            var slot = GetBurner(burnerIndex);
            if (slot == null) return;
            if (!slot.HasPlacedCookware)
            {
                PlaceCookware(burnerIndex, CookwareType.Patila);
            }
            else if (slot.PlacedType == CookwareType.TawaPan)
            {
                ClearCookware(burnerIndex);
            }
            else
            {
                int next = ((int)slot.PlacedType + 1) % 4;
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
}
