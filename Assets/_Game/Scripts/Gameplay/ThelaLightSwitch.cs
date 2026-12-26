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
        private bool _targetOn;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (Owner == null) return;
            bool currentTarget = _seqRoutine != null ? _targetOn : Owner.MasterLightsOn;
            bool nextOn = !currentTarget;
            _targetOn = nextOn;
            if (Lever != null)
                Lever.localEulerAngles = new Vector3(nextOn ? -28f : 28f, 0f, 0f);
            ProceduralAudioBank.Instance?.PlayClick();

            if (_seqRoutine != null) StopCoroutine(_seqRoutine);
            _seqRoutine = StartCoroutine(PopLightsSequential(nextOn));
            EconomyDomain.Instance?.RaiseToast(nextOn ? "Switching on evening bulbs..." : "Switching off bulbs...", GamePalette.UiBrass);
        }

        private static void SetBulbChildState(Transform bulb, bool isOn)
        {
            // Never hide the electrical wire or non-bulb structural children!
            if (bulb.name.IndexOf("Wire", System.StringComparison.OrdinalIgnoreCase) >= 0) return;

            var onObj = bulb.Find("BulbON");
            var offObj = bulb.Find("BulbOFF");
            if (onObj != null && offObj != null)
            {
                onObj.gameObject.SetActive(isOn);
                offObj.gameObject.SetActive(!isOn);
            }
            else if (bulb.name.StartsWith("Bulb"))
            {
                bulb.gameObject.SetActive(isOn);
            }
        }

        private System.Collections.IEnumerator PopLightsSequential(bool turnOn)
        {
            if (turnOn)
            {
                Owner.SetMasterLights(true);
                if (Owner.SlotWarmBulbs != null)
                {
                    int n = Owner.SlotWarmBulbs.transform.childCount;
                    for (int i = 0; i < n; i++) SetBulbChildState(Owner.SlotWarmBulbs.transform.GetChild(i), false);
                    for (int i = 0; i < n; i++)
                    {
                        SetBulbChildState(Owner.SlotWarmBulbs.transform.GetChild(i), true);
                        ProceduralAudioBank.Instance?.PlayClink();
                        yield return new WaitForSeconds(0.08f);
                    }
                    for (int i = 0; i < n; i++) SetBulbChildState(Owner.SlotWarmBulbs.transform.GetChild(i), true);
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
                        SetBulbChildState(Owner.SlotWarmBulbs.transform.GetChild(i), false);
                        ProceduralAudioBank.Instance?.PlayClick();
                        yield return new WaitForSeconds(0.075f);
                    }
                    for (int i = 0; i < n; i++) SetBulbChildState(Owner.SlotWarmBulbs.transform.GetChild(i), false);
                }
                Owner.SetMasterLights(false);
                EconomyDomain.Instance?.RaiseToast("Thela Lights OFF", GamePalette.UiBrass);
            }
            _seqRoutine = null;
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }
    }
}
