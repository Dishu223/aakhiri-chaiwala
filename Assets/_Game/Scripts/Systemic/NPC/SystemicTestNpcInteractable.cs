using UnityEngine;
using ChaiThela.Gameplay;

namespace ChaiThela.Systemic
{
    /// <summary>
    /// Simple interactable wrapper around AdvancedNpcBrain for the Systemic Test Bench.
    /// Walk up holding ANY UniversalContainer (e.g. Chai in a Katori, Radioactive Chutney-Chai, or Poha+Jalebi)
    /// and press [E] to see the NPC's comedy reaction in a floating world-space bubble + Console!
    /// </summary>
    [RequireComponent(typeof(AdvancedNpcBrain))]
    public class SystemicTestNpcInteractable : MonoBehaviour, IInteractable
    {
        public VesselArchetype ExpectedVessel = VesselArchetype.CuttingGlass;
        public TextMesh FloatingBubbleText;
        public float BubbleHideDelay = 6f;

        private AdvancedNpcBrain _brain;
        private float _bubbleTimer;

        private void Awake()
        {
            _brain = GetComponent<AdvancedNpcBrain>();
            _brain.OnSpeakLine += HandleSpeakLine;
        }

        private void OnDestroy()
        {
            if (_brain != null)
                _brain.OnSpeakLine -= HandleSpeakLine;
        }

        private void Update()
        {
            if (FloatingBubbleText != null && FloatingBubbleText.gameObject.activeSelf)
            {
                if (Camera.main != null)
                    FloatingBubbleText.transform.forward = Camera.main.transform.forward;

                _bubbleTimer -= Time.deltaTime;
                if (_bubbleTimer <= 0f)
                    FloatingBubbleText.gameObject.SetActive(false);
            }
        }

        public string PromptTitle => $"{_brain.DisplayName} ({_brain.Archetype})";

        public string PromptAction
        {
            get
            {
                var interactor = PlayerInteractor.Instance;
                if (interactor != null && interactor.HeldItem is UniversalContainer)
                    return "[E] Serve Held Container  ·  [RMB] Cycle Archetype";
                return "Hold any Container to Serve  ·  [RMB] Cycle Archetype";
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (interactor == null || !(interactor.HeldItem is UniversalContainer held))
            {
                HandleSpeakLine("Bhaiya kuch leke toh aao! Chai, Poha, ya kuch bhi!");
                return;
            }

            _brain.EvaluateServedContainer(held, ExpectedVessel, out int bonusTip, out int repDelta, out var line);
            Debug.Log($"[SystemicTestNPC] {_brain.DisplayName} ({_brain.Archetype}) | Tip: +₹{bonusTip} | Rep: {repDelta:+#;-#;0} | \"{line.HinglishText}\"");
        }

        public void OnSecondaryInteract(PlayerInteractor interactor)
        {
            // Cycle between fun test archetypes on [RMB] so you can test Snob vs CursedLover vs GenerousUncle!
            int next = ((int)_brain.Archetype + 1) % System.Enum.GetValues(typeof(NpcArchetype)).Length;
            _brain.Archetype = (NpcArchetype)next;
            HandleSpeakLine($"[Mode switched to: {_brain.Archetype}]");
        }

        private void HandleSpeakLine(string text)
        {
            if (FloatingBubbleText != null)
            {
                FloatingBubbleText.text = text;
                FloatingBubbleText.gameObject.SetActive(true);
                _bubbleTimer = BubbleHideDelay;
            }
        }
    }
}
