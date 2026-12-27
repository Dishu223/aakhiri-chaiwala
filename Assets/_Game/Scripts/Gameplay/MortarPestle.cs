using System;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Phase 2 Brass Okhli-Musal (Mortar & Pestle) on the thela.
    /// Supports Adrak (ginger), Elaichi (cardamom), Kali Mirch (peppercorns), and Gud (jaggery).
    /// Displays the Whole 3D mesh inside the mortar bowl at hit 0, progressively flattens/morphs
    /// through hits 1..2, and swaps to the Crushed 3D mesh at hit 3 with tactile pounding animation!
    /// </summary>
    public class MortarPestle : MonoBehaviour, IInteractable
    {
        public Transform PestleTransform;
        public ParticleSystem DustParticles;
        public GameObject ContentsVisual;

        [Header("Phase 2 Whole vs. Crushed Meshes (Optional direct refs)")]
        public GameObject WholeVisualRoot;
        public GameObject CrushedVisualRoot;
        public Mesh AdrakWholeMesh;
        public Mesh AdrakCrushedMesh;
        public Mesh ElaichiWholeMesh;
        public Mesh ElaichiCrushedMesh;
        public Mesh KaliMirchWholeMesh;
        public Mesh KaliMirchCrushedMesh;
        public Mesh GudWholeMesh;
        public Mesh GudCrushedMesh;
        public Material AtlasMaterial;

        public bool HasSpice { get; private set; }
        public IngredientId LoadedSpice { get; private set; }
        public int CrushHits { get; private set; }
        public const int RequiredHits = 3;
        public bool IsCrushed => HasSpice && CrushHits >= RequiredHits;

        /// <summary>Fired on every pestle pound: (mortar, ingredient, hitCount, requiredHits, isComplete).</summary>
        public static event Action<MortarPestle, IngredientId, int, int, bool> OnIngredientCrushed;

        private Vector3 _pestleRestPos;
        private Vector3 _bowlRestPos;
        private float _slamAnim;


        private void ResolvePestleTransform()
        {
            if (PestleTransform != null) return;
            var all = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                var t = all[i];
                if (t == null || t == transform) continue;
                string n = t.name.ToLowerInvariant();
                if (n.Contains("pestle") || n.Contains("musal") || n.Contains("pounder") ||
                    n.Contains("danda") || n.Contains("rod") || n.Contains("stick"))
                {
                    PestleTransform = t;
                    return;
                }
            }
        }

        private void Awake()
        {
            ResolvePestleTransform();
            if (PestleTransform != null)
                _pestleRestPos = PestleTransform.localPosition;
            _bowlRestPos = transform.localPosition;
            RefreshVisual();
        }

        public static bool SupportsWholeCrushing(IngredientId id)
        {
            return id == IngredientId.Adrak
                || id == IngredientId.Elaichi
                || id == IngredientId.KaliMirch
                || id == IngredientId.Gud;
        }

        public string PromptTitle
        {
            get
            {
                if (!HasSpice) return "Mortar & Pestle (Empty)";
                if (!IsCrushed) return $"Crushing {LoadedSpice} ({CrushHits}/{RequiredHits})";
                return $"Crushed {LoadedSpice} Ready!";
            }
        }

        public string PromptAction
        {
            get
            {
                var held = PlayerInteractor.Instance?.ActiveHeld;
                if (!HasSpice)
                {
                    if (held != null && held.Kind == ToolKind.RawSpice)
                        return $"[E] Put Whole {held.LoadedSpice} in Mortar";
                    return "Grab Adrak / Elaichi / Kali Mirch / Gud first";
                }
                if (!IsCrushed) return "[E] Pound with Pestle";
                if (held != null && held.Kind == ToolKind.Spoon)
                    return $"[E] Scoop Crushed {LoadedSpice}";
                return $"[E] Take Crushed {LoadedSpice}";
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            var held = interactor.ActiveHeld;

            if (!HasSpice)
            {
                if (held != null && held.Kind == ToolKind.RawSpice)
                {
                    LoadedSpice = held.LoadedSpice;
                    HasSpice = true;
                    CrushHits = 0;
                    interactor.ConsumeActiveHeld();
                    ProceduralAudioBank.Instance?.PlayClink();
                    EconomyDomain.Instance?.RaiseToast($"Placed whole {LoadedSpice} in mortar · Tap [E] to crush!", GamePalette.UiBrass);
                    RefreshVisual();
                }
                else
                {
                    EconomyDomain.Instance?.RaiseToast("Grab whole Adrak, Elaichi, Kali Mirch, or Gud first!", GamePalette.UiParchmentDark);
                }
                return;
            }

            if (!IsCrushed)
            {
                CrushHits++;
                ProceduralAudioBank.Instance?.PlayCrunch();
                UI.GameJuiceFX.Instance?.Shake(0.025f, 0.08f);
                if (DustParticles != null) DustParticles.Play();
                ResolvePestleTransform();
                if (PestleTransform != null)
                {
                    Effects.ProceduralAnimDirector.PlayMortarCrush(PestleTransform, IsCrushed ? 3 : 2);
                    Effects.ProceduralAnimDirector.PlaySnapBounce(transform);
                }
                else
                {
                    // Fallback if the imported mesh merged mortar & pestle into one node: bounce whole assembly visibly!
                    Effects.ProceduralAnimDirector.PlayMortarCrush(transform, IsCrushed ? 3 : 2);
                }

                var grab = GetComponent<GrabbableItem>();
                if (grab != null) grab.ApplyResidue(0.10f);

                if (IsCrushed)
                {
                    UI.GameJuiceFX.Instance?.SpawnFloatingText($"{LoadedSpice} Crushed!", GamePalette.Marigold, null, 24);
                    EconomyDomain.Instance?.RaiseToast($"{LoadedSpice} crushed! Grab or scoop into Patila!", GamePalette.UiSage);
                }
                OnIngredientCrushed?.Invoke(this, LoadedSpice, CrushHits, RequiredHits, IsCrushed);
                RefreshVisual();
                return;
            }

            // Take crushed spice with Spoon OR into free hand!
            if (held != null && held.Kind == ToolKind.Spoon)
            {
                if (held.HasLoadedScoop && held.LoadedSpice != LoadedSpice)
                    EconomyDomain.Instance?.AddStock(held.LoadedSpice, 1);
                held.LoadedSpice = LoadedSpice;
                held.HasLoadedScoop = true;
                held.RefreshScoopVisual();
                ClearMortar();
                ProceduralAudioBank.Instance?.PlayClink();
                EconomyDomain.Instance?.RaiseToast($"Scooped crushed {held.LoadedSpice}!", GamePalette.UiSage);
                return;
            }

            if (interactor.FindFreeHand() != -1)
            {
                var spiceObj = SpawnSpiceHandItem(LoadedSpice, crushed: true);
                interactor.Grab(spiceObj);
                ClearMortar();
                ProceduralAudioBank.Instance?.PlayClick();
            }
            else
            {
                EconomyDomain.Instance?.RaiseToast("Free a hand [Q] or hold Spoon!", GamePalette.UiVermilion);
            }
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }

        private void ClearMortar()
        {
            HasSpice = false;
            CrushHits = 0;
            RefreshVisual();
        }

        private Mesh GetMeshForState(IngredientId id, bool crushed)
        {
            return id switch
            {
                IngredientId.Adrak => crushed ? AdrakCrushedMesh : AdrakWholeMesh,
                IngredientId.Elaichi => crushed ? ElaichiCrushedMesh : ElaichiWholeMesh,
                IngredientId.KaliMirch => crushed ? KaliMirchCrushedMesh : KaliMirchWholeMesh,
                IngredientId.Gud => crushed ? GudCrushedMesh : GudWholeMesh,
                _ => null
            };
        }

        private void RefreshVisual()
        {
            // Dedicated Whole vs Crushed roots if assigned in Inspector
            if (WholeVisualRoot != null || CrushedVisualRoot != null)
            {
                if (WholeVisualRoot != null)
                {
                    WholeVisualRoot.SetActive(HasSpice && !IsCrushed);
                    if (HasSpice && !IsCrushed)
                    {
                        float p = (float)CrushHits / RequiredHits;
                        WholeVisualRoot.transform.localScale = new Vector3(1f + p * 0.22f, Mathf.Lerp(1f, 0.52f, p), 1f + p * 0.22f);
                    }
                }
                if (CrushedVisualRoot != null)
                    CrushedVisualRoot.SetActive(IsCrushed);
            }

            if (ContentsVisual != null)
            {
                ContentsVisual.SetActive(HasSpice);
                if (HasSpice)
                {
                    var mf = ContentsVisual.GetComponent<MeshFilter>();
                    Mesh targetMesh = GetMeshForState(LoadedSpice, IsCrushed);
                    if (mf != null && targetMesh != null)
                        mf.sharedMesh = targetMesh;

                    var r = ContentsVisual.GetComponent<Renderer>();
                    if (r != null)
                    {
                        if (targetMesh != null && AtlasMaterial != null)
                        {
                            r.sharedMaterial = AtlasMaterial;
                        }
                        else if (r.material != null && r.material.HasProperty("_BaseColor"))
                        {
                            r.material.SetColor("_BaseColor", GrabbableItem.GetSpiceColor(LoadedSpice));
                        }
                    }

                    if (targetMesh != null)
                    {
                        // Progressive flattening as hits accumulate before swapping to Crushed mesh
                        float p = IsCrushed ? 0f : (float)CrushHits / RequiredHits;
                        ContentsVisual.transform.localScale = IsCrushed
                            ? Vector3.one
                            : new Vector3(1f + p * 0.20f, Mathf.Lerp(1f, 0.55f, p), 1f + p * 0.20f);
                    }
                    else
                    {
                        float p = Mathf.Clamp01((float)CrushHits / RequiredHits);
                        ContentsVisual.transform.localScale = IsCrushed
                            ? new Vector3(0.068f, 0.012f, 0.068f)
                            : new Vector3(Mathf.Lerp(0.056f, 0.066f, p), Mathf.Lerp(0.032f, 0.018f, p), Mathf.Lerp(0.056f, 0.066f, p));
                    }
                }
            }
        }

        private void Update()
        {
            if (_slamAnim > 0f)
            {
                _slamAnim = Mathf.MoveTowards(_slamAnim, 0f, Time.deltaTime * 5.2f);
                float dip = Mathf.Sin(_slamAnim * Mathf.PI);
                if (PestleTransform != null)
                    PestleTransform.localPosition = _pestleRestPos + new Vector3(0f, -dip * 0.070f, 0f);
                // Subtle mortar recoil feel
                transform.localPosition = _bowlRestPos + new Vector3(0f, -dip * 0.004f, 0f);
            }
        }

        public static GrabbableItem SpawnSpiceHandItem(IngredientId id, bool crushed)
        {
            var go = new GameObject($"{(crushed ? "Crushed" : "Raw")}_{id}");
            Color c = GrabbableItem.GetSpiceColor(id);
            var mat = GamePalette.MakeToon($"Mat_Spice_{id}", c, 0.2f, 0.08f, 0.002f);

            if (crushed)
            {
                ProceduralMeshFactory.MakePrimitive("Paste", PrimitiveType.Sphere, mat, go.transform, Vector3.zero, Vector3.zero, new Vector3(0.065f, 0.024f, 0.065f));
            }
            else if (id == IngredientId.Adrak)
            {
                ProceduralMeshFactory.MakePrimitive("RootA", PrimitiveType.Capsule, mat, go.transform, Vector3.zero, new Vector3(0, 20, 75), new Vector3(0.036f, 0.052f, 0.036f));
                ProceduralMeshFactory.MakePrimitive("RootB", PrimitiveType.Sphere, mat, go.transform, new Vector3(0.028f, 0.01f, 0.018f), Vector3.zero, new Vector3(0.036f, 0.028f, 0.036f));
            }
            else if (id == IngredientId.Gud)
            {
                ProceduralMeshFactory.MakePrimitive("Block", PrimitiveType.Cube, mat, go.transform, Vector3.zero, new Vector3(8, 22, 4), new Vector3(0.048f, 0.040f, 0.046f));
            }
            else if (id == IngredientId.KaliMirch)
            {
                for (int i = 0; i < 5; i++)
                {
                    float ang = (i / 5f) * Mathf.PI * 2f;
                    ProceduralMeshFactory.MakePrimitive($"Corn_{i}", PrimitiveType.Sphere, mat, go.transform,
                        new Vector3(Mathf.Cos(ang) * 0.016f, 0.008f, Mathf.Sin(ang) * 0.016f), Vector3.zero, Vector3.one * 0.015f);
                }
            }
            else
            {
                for (int i = 0; i < 3; i++)
                    ProceduralMeshFactory.MakePrimitive($"Pod_{i}", PrimitiveType.Capsule, mat, go.transform, new Vector3((i - 1) * 0.018f, 0.01f, (i % 2) * 0.014f), new Vector3(0, i * 35, 80), new Vector3(0.018f, 0.020f, 0.018f));
            }

            go.AddComponent<BoxCollider>().size = new Vector3(0.08f, 0.05f, 0.08f);
            go.AddComponent<Rigidbody>().isKinematic = true;
            var g = go.AddComponent<GrabbableItem>();
            g.Kind = crushed ? ToolKind.CrushedSpice : ToolKind.RawSpice;
            g.LoadedSpice = id;
            g.DisplayName = crushed ? $"Crushed {id}" : $"Raw {id}";
            g.HeldLocalPos = new Vector3(0.28f, -0.22f, 0.45f);
            return g;
        }
    }
}
