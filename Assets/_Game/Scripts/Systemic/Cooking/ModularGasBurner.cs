using System;
using UnityEngine;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Sprint1;

namespace ChaiThela.Systemic
{
    public enum BurnerGasState
    {
        Off,
        HissingUnlit,
        Lit
    }

    /// <summary>
    /// Modular gas burner supporting realistic Indian street-thela ignition,
    /// interactive LPG hose attachment, comic gas-poof on unlit hiss, lid-retains-heat (+35% boil speed),
    /// and thermal heating up to 120°C (enabling boiling synthesis AND over-boil burns via ThermalRecipeEngine).
    /// </summary>
    public class ModularGasBurner : MonoBehaviour, IInteractable
    {
        [Header("Burner Specs")]
        public string BurnerName = "Gas Burner";
        public bool HasAutoIgnition = false;
        public bool IsConnectedToCylinder = false;
        public float HeatOutputCPerSec = 14f;
        public float GasBurnRatePerSec = 0.08f;

        [Header("State")]
        public BurnerGasState GasState = BurnerGasState.Off;
        public float UnlitHissDuration = 0f;
        public float UnlitPoofThresholdSeconds = 6.5f;

        [Header("Links")]
        public UniversalContainer MountedVessel;
        public GameObject BlueFlameVisual;
        public ParticleSystem GasPoofSingeVfx;
        public AudioSource GasHissAudio;
        public AudioClip ComicPoofClip;

        public event Action<ModularGasBurner> OnComicGasPoof;

        public string PromptTitle =>
            $"{BurnerName} ({(GasState == BurnerGasState.Lit ? "LIT" : GasState == BurnerGasState.HissingUnlit ? "HISSING!" : "OFF")})";

        public string PromptAction
        {
            get
            {
                if (LPGCylinderConnector.ActiveCarriedHose != null)
                    return "[E] Attach LPG Gas Hose to Stove  ·  [RMB] Drop Hose";
                if (!IsConnectedToCylinder)
                    return "Connect LPG Cylinder First! (Pick up hose from Cylinder)";
                if (GasState == BurnerGasState.Off)
                    return HasAutoIgnition ? "[E] Turn On & Auto-Ignite" : "[E] Turn Gas Knob On";
                if (GasState == BurnerGasState.HissingUnlit)
                    return "[E] Spark with Lighter  ·  [RMB] Turn Gas Off";
                return "[E] Turn Gas Off";
            }
        }

        private void Start()
        {
            RefreshVisuals();
        }

        private void Update()
        {
            if (GasState == BurnerGasState.HissingUnlit)
            {
                UnlitHissDuration += Time.deltaTime;
                if (GasHissAudio != null && !GasHissAudio.isPlaying)
                    GasHissAudio.Play();
            }
            else if (GasHissAudio != null && GasHissAudio.isPlaying)
            {
                GasHissAudio.Stop();
            }

            // Continuously heat any mounted vessel up to 120°C (+35% boil speed when lid is closed!) & evaluate live recipes!
            if (GasState == BurnerGasState.Lit && MountedVessel != null && MountedVessel.Primary != null)
            {
                var p = MountedVessel.Primary;
                if (!p.IsEmpty)
                {
                    float massFactor = Mathf.Lerp(1.15f, 0.72f, p.FillRatio);
                    float lidBonus = (MountedVessel.HasLid && !MountedVessel.IsLidOpen) ? 1.35f : 1.0f;
                    p.Quality.TemperatureC = Mathf.MoveTowards(p.Quality.TemperatureC, 120f, HeatOutputCPerSec * massFactor * lidBonus * Time.deltaTime);
                    ThermalRecipeEngine.Evaluate(p, Time.deltaTime);
                }
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (LPGCylinderConnector.ActiveCarriedHose != null)
            {
                LPGCylinderConnector.ActiveCarriedHose.TryAttachToStove(transform, false);
                return;
            }

            if (!IsConnectedToCylinder)
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast("Connect the LPG Gas Cylinder hose first!", GamePalette.UiVermilion);
                return;
            }

            if (GasState == BurnerGasState.Off)
            {
                if (HasAutoIgnition)
                {
                    Ignite(false);
                }
                else
                {
                    GasState = BurnerGasState.HissingUnlit;
                    UnlitHissDuration = 0f;
                    ProceduralAudioBank.Instance?.PlayClick();
                    EconomyDomain.Instance?.RaiseToast("Gas hissing! Spark with Brass Lighter!", GamePalette.Marigold);
                    RefreshVisuals();
                }
                return;
            }

            if (GasState == BurnerGasState.HissingUnlit)
            {
                if (TrySparkWithHeldLighter(interactor))
                {
                    bool comicPoof = UnlitHissDuration >= UnlitPoofThresholdSeconds;
                    Ignite(comicPoof);
                }
                else
                {
                    ProceduralAudioBank.Instance?.PlayBad();
                    EconomyDomain.Instance?.RaiseToast("Hold a Brass Lighter or Matchbox to ignite the gas!", GamePalette.UiVermilion);
                }
                return;
            }

            TurnOff();
        }

        public void OnSecondaryInteract(PlayerInteractor interactor)
        {
            if (LPGCylinderConnector.ActiveCarriedHose != null)
            {
                LPGCylinderConnector.ActiveCarriedHose.TryAttachToStove(transform, false);
                return;
            }
            TurnOff();
        }

        public void Ignite(bool triggerComicPoof)
        {
            GasState = BurnerGasState.Lit;
            UnlitHissDuration = 0f;
            RefreshVisuals();

            if (triggerComicPoof)
            {
                if (GasPoofSingeVfx != null) GasPoofSingeVfx.Play();
                if (ComicPoofClip != null) AudioSource.PlayClipAtPoint(ComicPoofClip, transform.position, 0.85f);
                ProceduralAudioBank.Instance?.PlayPop();
                EconomyDomain.Instance?.RaiseToast("WHOOSH!! Eyebrows slightly singed!", GamePalette.UiVermilion);
                OnComicGasPoof?.Invoke(this);
            }
            else
            {
                ProceduralAudioBank.Instance?.PlayPop();
            }
        }

        public void TurnOff()
        {
            GasState = BurnerGasState.Off;
            UnlitHissDuration = 0f;
            ProceduralAudioBank.Instance?.PlayClick();
            RefreshVisuals();
        }

        private static bool TrySparkWithHeldLighter(PlayerInteractor interactor)
        {
            if (interactor == null) return false;
            for (int h = 0; h < 2; h++)
            {
                var item = interactor.GetHand(h);
                if (item == null) continue;
                var lighter = item.GetComponent<LighterItem>();
                if (lighter != null) return lighter.TrySpark();
                if (SystemicInteractionResolver.GetToolRole(item) == SystemicToolRole.Lighter)
                    return true;
            }
            return false;
        }

        private void RefreshVisuals()
        {
            if (BlueFlameVisual != null)
                BlueFlameVisual.SetActive(GasState == BurnerGasState.Lit);
        }
    }
}
