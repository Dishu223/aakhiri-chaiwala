using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Brass Okhli-Musal (Mortar & Pestle) on the thela.
    /// Put raw Adrak (ginger) or Elaichi (cardamom) inside, crush 3× with animated pestle taps
    /// and spice dust FX, then take the crushed spice or scoop with spoon into the Patila!
    /// </summary>
    public class MortarPestle : MonoBehaviour, IInteractable
    {
        public Transform PestleTransform;
        public ParticleSystem DustParticles;
        public GameObject ContentsVisual;

        public bool HasSpice { get; private set; }
        public IngredientId LoadedSpice { get; private set; }
        public int CrushHits { get; private set; }
        public const int RequiredHits = 3;
        public bool IsCrushed => HasSpice && CrushHits >= RequiredHits;

        private Vector3 _pestleRestPos;
        private float _slamAnim;

        private void Awake()
        {
            if (PestleTransform != null)
                _pestleRestPos = PestleTransform.localPosition;
            RefreshVisual();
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
                        return $"[E] Put Raw {held.LoadedSpice} in Mortar";
                    return "Grab Adrak or Elaichi first";
                }
                if (!IsCrushed) return "[E] Crush with Pestle";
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
                    EconomyDomain.Instance?.RaiseToast($"Placed {LoadedSpice} in mortar · Tap [E] to crush!", GamePalette.UiBrass);
                    RefreshVisual();
                }
                else
                {
                    EconomyDomain.Instance?.RaiseToast("Grab raw Adrak or Elaichi from its dabba first!", GamePalette.UiParchmentDark);
                }
                return;
            }

            if (!IsCrushed)
            {
                CrushHits++;
                _slamAnim = 1f;
                ProceduralAudioBank.Instance?.PlayCrunch();
                UI.GameJuiceFX.Instance?.Shake(0.025f, 0.08f);
                if (DustParticles != null) DustParticles.Play();
                Effects.ProceduralAnimDirector.PlayMortarCrush(PestleTransform);

                if (IsCrushed)
                {
                    UI.GameJuiceFX.Instance?.SpawnFloatingText($"{LoadedSpice} Crushed!", GamePalette.Marigold, null, 24);
                    EconomyDomain.Instance?.RaiseToast($"{LoadedSpice} crushed! Grab or scoop into Patila!", GamePalette.UiSage);
                }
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

        private void RefreshVisual()
        {
            if (ContentsVisual != null)
            {
                ContentsVisual.SetActive(HasSpice);
                if (HasSpice)
                {
                    var r = ContentsVisual.GetComponent<Renderer>();
                    if (r != null && r.material != null && r.material.HasProperty("_BaseColor"))
                        r.material.SetColor("_BaseColor", GrabbableItem.GetSpiceColor(LoadedSpice));
                    ContentsVisual.transform.localScale = IsCrushed
                        ? new Vector3(0.068f, 0.012f, 0.068f)
                        : new Vector3(0.056f, 0.032f, 0.056f);
                }
            }
        }

        private void Update()
        {
            if (_slamAnim > 0f && PestleTransform != null)
            {
                _slamAnim = Mathf.MoveTowards(_slamAnim, 0f, Time.deltaTime * 5.2f);
                float dip = Mathf.Sin(_slamAnim * Mathf.PI) * 0.065f;
                PestleTransform.localPosition = _pestleRestPos + new Vector3(0f, -dip, 0f);
            }
        }

        public static GrabbableItem SpawnSpiceHandItem(IngredientId id, bool crushed)
        {
            var go = new GameObject($"{(crushed ? "Crushed" : "Raw")}_{id}");
            Color c = GrabbableItem.GetSpiceColor(id);
            var mat = GamePalette.MakeToon($"Mat_Spice_{id}", c, 0.2f, 0.08f, 0.002f);

            if (crushed)
                ProceduralMeshFactory.MakePrimitive("Paste", PrimitiveType.Sphere, mat, go.transform, Vector3.zero, Vector3.zero, new Vector3(0.065f, 0.024f, 0.065f));
            else if (id == IngredientId.Adrak)
            {
                ProceduralMeshFactory.MakePrimitive("RootA", PrimitiveType.Capsule, mat, go.transform, Vector3.zero, new Vector3(0, 20, 75), new Vector3(0.036f, 0.052f, 0.036f));
                ProceduralMeshFactory.MakePrimitive("RootB", PrimitiveType.Sphere, mat, go.transform, new Vector3(0.028f, 0.01f, 0.018f), Vector3.zero, new Vector3(0.036f, 0.028f, 0.036f));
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
