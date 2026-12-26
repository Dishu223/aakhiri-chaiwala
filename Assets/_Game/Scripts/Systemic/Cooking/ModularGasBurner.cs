using System;
using UnityEngine;
using ChaiThela.Gameplay;

namespace ChaiThela.Systemic
{
    public enum BurnerGasState
    {
        Off,
        HissingUnlit, // Gas knob turned ON, waiting for Lighter spark!
        Lit           // Burning cleanly — heats any Patila/Kadhai/Tawa sitting on top!
    }

    /// <summary>
    /// Free-placeable 1-to-5 burner gas stove unit.
    /// Early game: turn knob (gas hisses!) -> click with Lighter for *WHOOSH!* ignition.
    /// Leave unlit too long -> comic *POOF!* eyebrow singe when sparked!
    /// Mid-game QOL upgrade: HasAutoIgnition = true lights instantly with one click.
    /// </summary>
    public class ModularGasBurner : MonoBehaviour, IInteractable
    {
        [Header("Burner Spec")]
        public string BurnerName = "Gas Burner";
        [Range(1, 5)] public int StoveBurnerCount = 1;
        public bool HasAutoIgnition = false; // Earnable QOL upgrade!
        public bool IsConnectedToCylinder = true;
        public float HeatOutputCPerSec = 14f;
        public float GasBurnRatePerSec = 0.35f;

        [Header("Visual & Audio Hooks")]
        public GameObject BlueFlameVisual;
        public ParticleSystem GasPoofSingeVfx;
        public AudioSource GasHissAudio;
        public AudioSource FlameLoopAudio;
        public AudioClip SparkWhooshClip;
        public AudioClip ComicPoofClip;

        [Header("Safety & Comedy")]
        [Tooltip("Seconds of unlit hissing before sparking causes a funny cartoon POOF! singe.")]
        public float UnlitPoofThresholdSeconds = 6.5f;

        public BurnerGasState GasState { get; private set; } = BurnerGasState.Off;
        public float UnlitHissDuration { get; private set; }
        public UniversalContainer MountedVessel;

        public event Action<ModularGasBurner> OnBurnerIgnited;
        public event Action<ModularGasBurner> OnComicGasPoof;

        public string PromptTitle => GasState switch
        {
            BurnerGasState.Off          => $"{BurnerName} (Off)",
            BurnerGasState.HissingUnlit => $"{BurnerName} (Hissing! Spark with Lighter!)",
            BurnerGasState.Lit          => $"{BurnerName} (Lit 🔥)",
            _                           => BurnerName
        };

        public string PromptAction
        {
            get
            {
                if (!IsConnectedToCylinder) return "Connect LPG Cylinder First!";
                if (GasState == BurnerGasState.Off)
                    return HasAutoIgnition ? "[E] Auto-Ignite Burner" : "[E] Turn Gas On (Needs Lighter)";
                if (GasState == BurnerGasState.HissingUnlit)
                    return "[E] Spark with Lighter  ·  [RMB] Turn Gas Off";
                return "[E] Turn Gas Off";
            }
        }

        private void Update()
        {
            if (GasState == BurnerGasState.HissingUnlit)
            {
                UnlitHissDuration += Time.deltaTime;
            }
            else if (GasState == BurnerGasState.Lit && MountedVessel != null && MountedVessel.Primary != null)
            {
                // Heat the vessel sitting on this burner!
                var p = MountedVessel.Primary;
                if (!p.IsEmpty)
                {
                    p.Quality.TemperatureC = Mathf.Min(105f, p.Quality.TemperatureC + HeatOutputCPerSec * Time.deltaTime);
                }
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => IsConnectedToCylinder;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (!IsConnectedToCylinder) return;

            if (GasState == BurnerGasState.Off)
            {
                if (HasAutoIgnition)
                    Ignite(false);
                else
                    StartHissing();
                return;
            }

            if (GasState == BurnerGasState.HissingUnlit)
            {
                // Check if player is holding a Lighter in Active OR Off-hand (2-hand synergy!)
                bool hasLighter = HasLighterInEitherHand(interactor);
                if (hasLighter)
                {
                    bool comicPoof = UnlitHissDuration >= UnlitPoofThresholdSeconds;
                    Ignite(comicPoof);
                }
                else
                {
                    TurnOff();
                }
                return;
            }

            if (GasState == BurnerGasState.Lit)
                TurnOff();
        }

        public void OnSecondaryInteract(PlayerInteractor interactor)
        {
            if (GasState != BurnerGasState.Off)
                TurnOff();
        }

        private bool HasLighterInEitherHand(PlayerInteractor interactor)
        {
            if (interactor == null) return false;
            for (int h = 0; h < 2; h++)
            {
                var item = interactor.GetHand(h);
                if (item != null && item.DisplayName.ToLowerInvariant().Contains("lighter"))
                    return true;
            }
            return false;
        }

        private void StartHissing()
        {
            GasState = BurnerGasState.HissingUnlit;
            UnlitHissDuration = 0f;
            if (GasHissAudio != null && !GasHissAudio.isPlaying) GasHissAudio.Play();
            if (BlueFlameVisual != null) BlueFlameVisual.SetActive(false);
        }

        private void Ignite(bool triggerComicPoof)
        {
            GasState = BurnerGasState.Lit;
            UnlitHissDuration = 0f;
            if (GasHissAudio != null) GasHissAudio.Stop();
            if (BlueFlameVisual != null) BlueFlameVisual.SetActive(true);
            if (FlameLoopAudio != null && !FlameLoopAudio.isPlaying) FlameLoopAudio.Play();

            if (triggerComicPoof)
            {
                if (GasPoofSingeVfx != null) GasPoofSingeVfx.Play();
                if (ComicPoofClip != null) AudioSource.PlayClipAtPoint(ComicPoofClip, transform.position);
                OnComicGasPoof?.Invoke(this);
            }
            else if (SparkWhooshClip != null)
            {
                AudioSource.PlayClipAtPoint(SparkWhooshClip, transform.position);
            }

            OnBurnerIgnited?.Invoke(this);
        }

        public void TurnOff()
        {
            GasState = BurnerGasState.Off;
            UnlitHissDuration = 0f;
            if (GasHissAudio != null) GasHissAudio.Stop();
            if (FlameLoopAudio != null) FlameLoopAudio.Stop();
            if (BlueFlameVisual != null) BlueFlameVisual.SetActive(false);
        }
    }
}
