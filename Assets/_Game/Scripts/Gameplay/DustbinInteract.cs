using UnityEngine;
using UnityEngine.SceneManagement;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;
using ChaiThela.Sprint1;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Interactive roadside Dustbin — press [T] or [E] while holding a Channi Strainer
    /// to dump collected tea leaves cleanly (*thak-thak*), or [E] to toss waste cups/spices.
    /// Automatically spawns a clean Dustbin right beside the Thela if none is nearby.
    /// </summary>
    public class DustbinInteract : MonoBehaviour, IInteractable
    {
        public string PromptTitle => "Roadside Dustbin";

        public string PromptAction
        {
            get
            {
                var interactor = PlayerInteractor.Instance;
                var heldChanni = FindHeldChanni(interactor);
                if (heldChanni != null)
                    return heldChanni.HasResidue ? "[T] / [E] Empty Channi Tea Leaves" : "Channi is already clean";

                var held = interactor?.ActiveHeld;
                if (held == null) return "Hold Channi [T]/[E] or Waste Cup [E]";
                if (held.Kind == ToolKind.Cup || held.Kind == ToolKind.RawSpice || held.Kind == ToolKind.CrushedSpice)
                    return $"[E] Toss {held.DisplayName} into Bin";
                return "Only Channi leaves, cups, or loose spices can be dumped";
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            var heldChanni = FindHeldChanni(interactor);
            if (heldChanni != null)
            {
                heldChanni.CleanSludge();
                return;
            }

            var held = interactor?.ActiveHeld;
            if (held == null)
            {
                EconomyDomain.Instance?.RaiseToast("Hold a dirty Channi [T]/[E] or waste cup [E] to dump.", GamePalette.UiParchmentDark);
                return;
            }

            if (held.Kind == ToolKind.Cup || held.Kind == ToolKind.RawSpice || held.Kind == ToolKind.CrushedSpice)
            {
                string nm = held.DisplayName;
                interactor.ConsumeActiveHeld();
                ProceduralAudioBank.Instance?.PlayPop();
                EconomyDomain.Instance?.RaiseToast($"Tossed {nm} in dustbin!", GamePalette.UiSage);
            }
            else
            {
                EconomyDomain.Instance?.RaiseToast($"Don't throw away your {held.DisplayName}!", GamePalette.UiVermilion);
            }
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }

        private static ChanniStrainer FindHeldChanni(PlayerInteractor interactor)
        {
            if (interactor == null) return null;
            for (int h = 0; h < 2; h++)
            {
                var item = interactor.GetHand(h);
                if (item == null) continue;
                var ch = item.GetComponent<ChanniStrainer>();
                if (ch != null) return ch;
            }
            return null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RegisterAutoSpawner()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureNearThelaDustbin();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureNearThelaDustbin();
        }

        /// <summary>
        /// Places a clean stylized Dustbin right beside the Thela if no DustbinInteract exists within 2.5m.
        /// </summary>
        public static void EnsureNearThelaDustbin()
        {
            var thela = ThelaController.Instance;
            if (thela == null) return;

#if UNITY_6000_4_OR_NEWER
            var existingBins = FindObjectsByType<DustbinInteract>();
#else
            var existingBins = FindObjectsByType<DustbinInteract>(FindObjectsSortMode.None);
#endif
            for (int i = 0; i < existingBins.Length; i++)
            {
                if (existingBins[i] != null && Vector3.Distance(existingBins[i].transform.position, thela.transform.position) <= 2.5f)
                    return;
            }

            Vector3 rightSide = thela.transform.right * 1.42f + thela.transform.forward * -0.18f;
            Vector3 binPos = new Vector3(thela.transform.position.x + rightSide.x, 0f, thela.transform.position.z + rightSide.z);

            var root = new GameObject("Prop_Dustbin_ThelaSide");
            root.transform.position = binPos;
            root.transform.rotation = Quaternion.identity;

            // Body (metallic dark teal/green street bin)
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "DustbinBody";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.30f, 0f);
            body.transform.localScale = new Vector3(0.36f, 0.30f, 0.36f);
            var bodyCol = body.GetComponent<Collider>();
            if (bodyCol != null) Destroy(bodyCol);
            var bodyRend = body.GetComponent<Renderer>();
            if (bodyRend != null)
                bodyRend.material = GamePalette.MakeToon("Mat_ThelaDustbin", new Color(0.18f, 0.38f, 0.34f), 0.12f, 0.25f, 0f);

            // Top rim ring
            var rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rim.name = "DustbinRim";
            rim.transform.SetParent(root.transform, false);
            rim.transform.localPosition = new Vector3(0f, 0.60f, 0f);
            rim.transform.localScale = new Vector3(0.40f, 0.025f, 0.40f);
            var rimCol = rim.GetComponent<Collider>();
            if (rimCol != null) Destroy(rimCol);
            var rimRend = rim.GetComponent<Renderer>();
            if (rimRend != null)
                rimRend.material = GamePalette.MakeToon("Mat_ThelaDustbinRim", GamePalette.SteelDark, 0.10f, 0.40f, 0f);

            // Dark interior liner so looking down inside reads clearly as an open bin
            var inner = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            inner.name = "DustbinInner";
            inner.transform.SetParent(root.transform, false);
            inner.transform.localPosition = new Vector3(0f, 0.618f, 0f);
            inner.transform.localScale = new Vector3(0.33f, 0.012f, 0.33f);
            var innerCol = inner.GetComponent<Collider>();
            if (innerCol != null) Destroy(innerCol);
            var innerRend = inner.GetComponent<Renderer>();
            if (innerRend != null)
                innerRend.material = GamePalette.MakeToon("Mat_ThelaDustbinInner", new Color(0.08f, 0.08f, 0.09f), 0.05f, 0.05f, 0f);

            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.31f, 0f);
            box.size = new Vector3(0.42f, 0.64f, 0.42f);

            root.AddComponent<DustbinInteract>();
        }
    }
}
