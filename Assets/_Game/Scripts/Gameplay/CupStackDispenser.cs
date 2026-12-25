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

        public string PromptAction => $"[E] Grab / Stack {Type}";

        public bool CanInteract(PlayerInteractor interactor)
        {
            // Allow grabbing if hand is free OR matching empty cup stack < 6!
            for (int h = 0; h < 2; h++)
            {
                var item = interactor.GetHand(h);
                if (item == null) return true;
                if (item is CupItem c && !c.IsFilled && c.Type == Type && c.StackCount < 6) return true;
            }
            return false;
        }

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (EconomyDomain.Instance != null && EconomyDomain.Instance.GetCupStock(Type) <= 0)
            {
                EconomyDomain.Instance.RaiseToast($"Out of {Type} cups! Order on Phone [Tab] or Storage [I]", GamePalette.UiVermilion);
                return;
            }
            if (EconomyDomain.Instance != null)
                EconomyDomain.Instance.AddCups(Type, -1);

            var cupItem = SpawnSingleCup(Type);
            interactor.Grab(cupItem);
            ProceduralAudioBank.Instance?.PlayClink();
        }

        public static CupItem SpawnSingleCup(CupType type)
        {
            var cupGo = new GameObject($"Cup_{type}");
            cupGo.AddComponent<BlenderAssetSlot>().AssetName = type == CupType.Kulhad ? "Cup_Kulhad"
                           : type == CupType.CuttingGlass ? "Cup_CuttingGlass"
                           : "Cup_Paper";

            Mesh mesh = type == CupType.Kulhad ? ProceduralMeshFactory.CreateKulhadMesh()
                      : type == CupType.CuttingGlass ? ProceduralMeshFactory.CreateCuttingGlassMesh()
                      : ProceduralMeshFactory.CreatePaperCupMesh();
            Color col = type == CupType.Kulhad ? GamePalette.TerracottaCup
                      : type == CupType.CuttingGlass ? GamePalette.GlassTint
                      : GamePalette.UiParchment;

            var cupMat = GamePalette.MakeToon($"Mat_{type}Cup", col, 0.25f, type == CupType.CuttingGlass ? 0.45f : 0.08f, 0.0028f);
            ProceduralMeshFactory.MakePart("CupMesh", mesh, cupMat, cupGo.transform, Vector3.zero, Vector3.zero, Vector3.one);

            var liq = ProceduralMeshFactory.MakePrimitive("ChaiLiquid", PrimitiveType.Cylinder,
                GamePalette.MakeToon("Mat_CupLiquid", GamePalette.ChaiBrew, 0.1f, 0.25f, 0f),
                cupGo.transform, new Vector3(0, 0.068f, 0), Vector3.zero, new Vector3(0.062f, 0.006f, 0.062f));
            liq.SetActive(false);

            var bc = cupGo.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.095f, 0.10f, 0.095f);
            bc.center = new Vector3(0, 0.05f, 0);

            var rb = cupGo.AddComponent<Rigidbody>();
            rb.mass = 0.2f;

            var cupItem = cupGo.AddComponent<CupItem>();
            cupItem.Type = type;
            cupItem.DisplayName = type.ToString();
            cupItem.LiquidFillVisual = liq;
            cupItem.HeldLocalPos = new Vector3(0.28f, -0.22f, 0.48f);
            cupItem.HeldLocalRot = Vector3.zero;
            return cupItem;
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }
}
