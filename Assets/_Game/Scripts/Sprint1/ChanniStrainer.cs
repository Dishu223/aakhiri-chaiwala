using UnityEngine;
using UnityEngine.InputSystem;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Audio;

namespace ChaiThela.Sprint1
{
    /// <summary>
    /// #01 Channi Strainer: wire strainer with sludge accumulation (0..3).
    /// Straining a cup yields a cleaner brew (+₹3 bonus).
    /// Smack on Prop_Dustbin or press [E] near dustbin to clear sludge (*thak-thak*).
    /// </summary>
    public class ChanniStrainer : GrabbableItem
    {
        public const int MaxSludge = 3;
        public const int StrainBonusINR = 3;

        [Header("Channi State")]
        [Range(0, MaxSludge)]
        public int SludgeLevel = 0;

        public Renderer MeshSludgeRenderer;

        public bool IsClogged => SludgeLevel >= MaxSludge;

        public override string PromptTitle
        {
            get
            {
                if (IsClogged) return $"{DisplayName} (CLOGGED {SludgeLevel}/{MaxSludge})";
                if (SludgeLevel > 0) return $"{DisplayName} (Sludge {SludgeLevel}/{MaxSludge})";
                return $"{DisplayName} (Clean)";
            }
        }

        public override string PromptAction
        {
            get
            {
                if (IsClogged) return "[E] Grab  ·  Smack on Dustbin to Clean!";
                return "[E] Grab  ·  Hold over Cup (+₹3 Bonus)";
            }
        }

        protected override void Awake()
        {
            base.Awake();
            if (string.IsNullOrEmpty(DisplayName) || DisplayName == "Item")
                DisplayName = "Channi Strainer";
            RefreshSludgeVisual();
        }

        private void Update()
        {
            if (!IsHeld) return;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null || mouse == null) return;

            // [LMB] while holding tries to strain an aimed cup or clean on dustbin
            if (mouse.leftButton.wasPressedThisFrame)
            {
                var interactor = PlayerInteractor.Instance;
                if (interactor == null) return;

                if (interactor.CurrentTarget is CupItem cup && cup.IsFilled)
                {
                    if (TryStrain(cup, out int bonus) && bonus > 0)
                        EconomyDomain.Instance?.RecordSale(0, bonus, "Channi Strained Bonus");
                }
                else if (IsAimingAtDustbin(interactor))
                {
                    CleanSludge();
                }
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (SludgeLevel <= 0 || collision.gameObject == null) return;
            string hitName = collision.gameObject.name;
            if (hitName.Contains("Prop_Dustbin") || hitName.Contains("Dustbin"))
            {
                CleanSludge();
            }
        }

        /// <summary>
        /// Strains a poured brew for a cleaner cup (+₹3 bonus) and increments sludge.
        /// </summary>
        public bool TryStrain(CupItem cup, out int bonusINR)
        {
            bonusINR = 0;
            if (IsClogged)
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast("Channi clogged! Smack it on the Dustbin (*thak-thak*)!", GamePalette.UiVermilion);
                return false;
            }

            SludgeLevel = Mathf.Min(MaxSludge, SludgeLevel + 1);
            bonusINR = StrainBonusINR;
            RefreshSludgeVisual();
            ProceduralAudioBank.Instance?.PlayPour();
            EconomyDomain.Instance?.RaiseToast($"Strained clean brew! (+₹{bonusINR} bonus · Sludge {SludgeLevel}/{MaxSludge})", GamePalette.UiSage);
            return true;
        }

        /// <summary>
        /// Resets sludge to 0 with a satisfying *thak-thak* toast.
        /// </summary>
        public void CleanSludge()
        {
            if (SludgeLevel == 0)
            {
                EconomyDomain.Instance?.RaiseToast("Channi is already spotless!", GamePalette.UiParchmentDark);
                return;
            }
            SludgeLevel = 0;
            RefreshSludgeVisual();
            ProceduralAudioBank.Instance?.PlayClick();
            ProceduralAudioBank.Instance?.PlayClink();
            EconomyDomain.Instance?.RaiseToast("*thak-thak* Channi cleaned!", GamePalette.UiBrass);
        }

        private bool IsAimingAtDustbin(PlayerInteractor interactor)
        {
            if (interactor.RayOrigin == null) return false;
            if (Physics.Raycast(interactor.RayOrigin.position, interactor.RayOrigin.forward, out RaycastHit hit, interactor.InteractRange))
            {
                string n = hit.collider.gameObject.name;
                return n.Contains("Prop_Dustbin") || n.Contains("Dustbin");
            }
            return false;
        }

        private void RefreshSludgeVisual()
        {
            if (MeshSludgeRenderer == null || MeshSludgeRenderer.material == null) return;
            if (!MeshSludgeRenderer.material.HasProperty("_BaseColor")) return;
            float t = Mathf.Clamp01((float)SludgeLevel / MaxSludge);
            MeshSludgeRenderer.material.SetColor("_BaseColor", Color.Lerp(GamePalette.Steel, GamePalette.ChaiPattiDark, t));
        }
    }
}
