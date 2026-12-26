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

            if (_seqRoutine != null) StopCoroutine(_seqRoutine);
            _seqRoutine = StartCoroutine(PopLightsSequential(nextOn));
            EconomyDomain.Instance?.RaiseToast(nextOn ? "Switching on evening bulbs..." : "Switching off bulbs...", GamePalette.UiBrass);
        }

        private System.Collections.IEnumerator PopLightsSequential(bool turnOn)
        {
            if (turnOn)
            {
                Owner.SetMasterLights(true);
                if (Owner.SlotWarmBulbs != null)
                {
                    int n = Owner.SlotWarmBulbs.transform.childCount;
                    for (int i = 0; i < n; i++) Owner.SlotWarmBulbs.transform.GetChild(i).gameObject.SetActive(false);
                    for (int i = 0; i < n; i++)
                    {
                        Owner.SlotWarmBulbs.transform.GetChild(i).gameObject.SetActive(true);
                        ProceduralAudioBank.Instance?.PlayClink();
                        yield return new WaitForSeconds(0.08f);
                    }
                }
                EconomyDomain.Instance?.RaiseToast("Evening bulbs lit!", GamePalette.Marigold);
            }
            else
            {
                if (Owner.SlotWarmBulbs != null)
                {
                    int n = Owner.SlotWarmBulbs.transform.childCount;
                    for (int i = n - 1; i >= 0; i--)
                    {
                        Owner.SlotWarmBulbs.transform.GetChild(i).gameObject.SetActive(false);
                        ProceduralAudioBank.Instance?.PlayClick();
                        yield return new WaitForSeconds(0.075f);
                    }
                }
                Owner.SetMasterLights(false);
                EconomyDomain.Instance?.RaiseToast("Thela Lights OFF", GamePalette.UiBrass);
            }
            _seqRoutine = null;
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }
}
