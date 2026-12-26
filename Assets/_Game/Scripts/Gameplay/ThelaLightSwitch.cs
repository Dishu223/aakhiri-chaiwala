using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Physical brass toggle switch mounted on the thela pole to turn stall lights ON/OFF!
    /// </summary>
    public class ThelaLightSwitch : MonoBehaviour, IInteractable
    {
        public ThelaController Owner;
        public Transform Lever;

        public string PromptTitle => (Owner != null && Owner.MasterLightsOn) ? "Thela Light Switch (ON)" : "Thela Light Switch (OFF)";
        public string PromptAction => (Owner != null && Owner.MasterLightsOn) ? "[E] Switch Lights OFF" : "[E] Switch Lights ON";

        public bool CanInteract(PlayerInteractor interactor) => Owner != null;

        private Coroutine _seqRoutine;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (Owner == null) return;
            bool nextOn = !Owner.MasterLightsOn;
            if (Lever != null)
                Lever.localEulerAngles = new Vector3(nextOn ? -28f : 28f, 0f, 0f);
            ProceduralAudioBank.Instance?.PlayClick();

            if (nextOn)
            {
                if (_seqRoutine != null) StopCoroutine(_seqRoutine);
                _seqRoutine = StartCoroutine(PopLightsSequential());
                EconomyDomain.Instance?.RaiseToast("Switching on evening bulbs...", GamePalette.UiBrass);
            }
            else
            {
                if (_seqRoutine != null) StopCoroutine(_seqRoutine);
                Owner.SetMasterLights(false);
                EconomyDomain.Instance?.RaiseToast("Thela Lights OFF", GamePalette.UiBrass);
            }
        }

        private System.Collections.IEnumerator PopLightsSequential()
        {
            // Sequential warm bulb pop-on (#85): enables MasterLights and pulses each bulb one-by-one!
            Owner.SetMasterLights(true);
            if (Owner.SlotWarmBulbs != null)
            {
                int n = Owner.SlotWarmBulbs.transform.childCount;
                for (int i = 0; i < n; i++) Owner.SlotWarmBulbs.transform.GetChild(i).gameObject.SetActive(false);
                for (int i = 0; i < n; i++)
                {
                    Owner.SlotWarmBulbs.transform.GetChild(i).gameObject.SetActive(true);
                    ProceduralAudioBank.Instance?.PlayClink();
                    yield return new WaitForSeconds(0.065f);
                }
            }
            EconomyDomain.Instance?.RaiseToast("Evening bulbs lit!", GamePalette.Marigold);
            _seqRoutine = null;
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }
}
