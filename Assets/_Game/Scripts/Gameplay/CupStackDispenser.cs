using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    public class CupStackDispenser : MonoBehaviour, IInteractable
    {
        public CupType Type = CupType.Kulhad;
        public string DisplayName = "Kulhad Stack";

        public string PromptTitle
        {
            get
            {
                int stock = EconomyDomain.Instance != null ? EconomyDomain.Instance.GetCupStock(Type) : 0;
                return $"{DisplayName} ({stock})";
            }
        }

        public string PromptAction => $"[E] Take {Type} Cup";

        public bool CanInteract(PlayerInteractor interactor) => interactor.HeldItem == null;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (EconomyDomain.Instance != null && EconomyDomain.Instance.GetCupStock(Type) <= 0)
            {
                EconomyDomain.Instance.RaiseToast($"Out of {Type} cups! Order on Phone [Tab]", GamePalette.UiVermilion);
                return;
            }
            if (EconomyDomain.Instance != null)
                EconomyDomain.Instance.AddCups(Type, -1);

            var cupGo = new GameObject($"Cup_{Type}");
            var slot = cupGo.AddComponent<BlenderAssetSlot>();
            slot.AssetName = Type == CupType.Kulhad ? "Cup_Kulhad"
                           : Type == CupType.CuttingGlass ? "Cup_CuttingGlass"
                           : "Cup_Paper";

            Mesh mesh = Type == CupType.Kulhad ? ProceduralMeshFactory.CreateKulhadMesh()
                      : Type == CupType.CuttingGlass ? ProceduralMeshFactory.CreateCuttingGlassMesh()
                      : ProceduralMeshFactory.CreatePaperCupMesh();
            Color col = Type == CupType.Kulhad ? GamePalette.TerracottaCup
                      : Type == CupType.CuttingGlass ? GamePalette.GlassTint
                      : GamePalette.UiParchment;

            var cupMat = GamePalette.MakeToon($"Mat_{Type}Cup", col, 0.25f, Type == CupType.CuttingGlass ? 0.45f : 0.08f, 0.0028f);
            ProceduralMeshFactory.MakePart("CupMesh", mesh, cupMat, cupGo.transform, Vector3.zero, Vector3.zero, Vector3.one);

            var liq = ProceduralMeshFactory.MakePrimitive("ChaiLiquid", PrimitiveType.Cylinder,
                GamePalette.MakeToon("Mat_CupLiquid", GamePalette.ChaiBrew, 0.1f, 0.25f, 0f),
                cupGo.transform, new Vector3(0, 0.068f, 0), Vector3.zero, new Vector3(0.062f, 0.006f, 0.062f));
            liq.SetActive(false);

            var bc = cupGo.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.09f, 0.10f, 0.09f);
            bc.center = new Vector3(0, 0.05f, 0);

            var rb = cupGo.AddComponent<Rigidbody>();
            rb.mass = 0.2f;

            var cupItem = cupGo.AddComponent<CupItem>();
            cupItem.Type = Type;
            cupItem.DisplayName = DisplayName;
            cupItem.LiquidFillVisual = liq;
            cupItem.HeldLocalPos = new Vector3(0.28f, -0.22f, 0.48f);
            cupItem.HeldLocalRot = new Vector3(0f, 0f, 0f);

            interactor.Grab(cupItem);
            ProceduralAudioBank.Instance?.PlayClink();
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }
}
