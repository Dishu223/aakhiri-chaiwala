using System;
using UnityEngine;
using UnityEngine.InputSystem;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Audio;

namespace ChaiThela.Sprint1
{
    /// <summary>
    /// Phase 2 Gamchha Cloth (red-and-white checkered woven cotton cloth):
    /// - Pickable in either hand (Left or Right).
    /// - Hold Gamcha in one hand + ANY utensil in the other (ChaiPatila, CupItem, ChanniStrainer,
    ///   MortarPestle, BrassSpoon / GrabbableItem) and press [R] or [LMB] to scrub it with a smooth
    ///   procedural circular/figure-8 wiping motion, restoring cleanliness to 100%!
    /// - Also cleans counter spills (MessSpot) or dirty utensils sitting on the cart!
    /// - UsesLeft resets when rinsed at a bucket or WaterPurifier.
    /// </summary>
    public class GamchhaCloth : GrabbableItem
    {
        [Header("Gamchha Settings")]
        public int MaxUses = 8;
        public float CleanlinessBoost = 5f;
        public float ScrubDuration = 0.72f;

        public int UsesLeft { get; private set; }
        public bool IsDirty => UsesLeft <= 0;
        public bool IsScrubbing => _scrubTimer > 0f;

        /// <summary>Fired whenever Gamcha cleans a utensil, counter, or spill: (cloth, target, newCleanliness01).</summary>
        public static event Action<GamchhaCloth, GameObject, float> OnUtensilCleaned;

        private float _scrubTimer;
        private Vector3 _scrubBaseLocalPos;
        private Vector3 _scrubBaseLocalRot;
        private bool _scrubBaseCaptured;
        private Transform _scrubTarget;
        private Vector3 _scrubTargetBasePos;

        public override string PromptTitle =>
            IsDirty ? $"{DisplayName} (Dirty — Rinse!)" : $"{DisplayName} ({UsesLeft}/{MaxUses} wipes)";

        public override string PromptAction =>
            IsDirty ? "[E] Grab  ·  Rinse at Bucket/Purifier" : "[E] Grab  ·  [R]/[LMB] Wipe Utensil or Counter";

        protected override void Awake()
        {
            base.Awake();
            Kind = ToolKind.Gamcha;
            if (string.IsNullOrEmpty(DisplayName) || DisplayName == "Item")
                DisplayName = "Gamchha Cloth";
            UsesLeft = MaxUses;
        }

        private void Update()
        {
            if (_scrubTimer > 0f)
                UpdateScrubAnimation();

            if (!IsHeld) return;
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;

            var interactor = PlayerInteractor.Instance;
            if (interactor == null) return;

            // Dual-hand wiping takes priority when holding Gamcha + another utensil
            int otherHandIdx = 1 - HeldHandIndex;
            var otherItem = interactor.GetHand(otherHandIdx);
            if (otherItem != null)
            {
                TryCleanUtensil(otherItem);
                return;
            }

            if (IsNearRinseSource(interactor))
            {
                Rinse();
                return;
            }

            // World dirty utensil or counter spill aimed at by player
            if (TryCleanAimedWorldTarget(interactor))
                return;

            TryWipe();
        }

        /// <summary>
        /// Cleans tea residue, stains, or spent leaves off ANY utensil (ChaiPatila, CupItem,
        /// ChanniStrainer, MortarPestle, BrassSpoon / GrabbableItem) and restores cleanliness to 100%.
        /// </summary>
        public bool TryCleanUtensil(Component targetUtensil)
        {
            if (targetUtensil == null) return false;
            if (IsDirty)
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast("Gamchha is dirty! Rinse at bucket or Water Purifier.", GamePalette.UiVermilion);
                return false;
            }

            string targetName = targetUtensil.gameObject.name;
            bool didClean = false;

            var channi = targetUtensil.GetComponent<ChanniStrainer>() ?? targetUtensil.GetComponentInParent<ChanniStrainer>();
            if (channi != null)
            {
                channi.CleanSludge(true);
                channi.RestoreCleanliness();
                targetName = channi.DisplayName;
                didClean = true;
            }

            var cup = targetUtensil.GetComponent<CupItem>() ?? targetUtensil.GetComponentInParent<CupItem>();
            if (cup != null)
            {
                cup.RestoreCleanliness();
                targetName = cup.DisplayName;
                didClean = true;
            }

            var patila = targetUtensil.GetComponent<ChaiPatila>() ?? targetUtensil.GetComponentInParent<ChaiPatila>();
            if (patila != null)
            {
                var pg = patila.GetComponent<GrabbableItem>();
                if (pg != null) pg.RestoreCleanliness();
                targetName = "Patila";
                didClean = true;
            }

            var mortar = targetUtensil.GetComponent<MortarPestle>() ?? targetUtensil.GetComponentInParent<MortarPestle>();
            if (mortar != null)
            {
                var mg = mortar.GetComponent<GrabbableItem>();
                if (mg != null) mg.RestoreCleanliness();
                targetName = "Mortar & Pestle";
                didClean = true;
            }

            var grab = targetUtensil.GetComponent<GrabbableItem>() ?? targetUtensil.GetComponentInParent<GrabbableItem>();
            if (grab != null && grab != this)
            {
                grab.RestoreCleanliness();
                if (!didClean) targetName = grab.DisplayName;
                didClean = true;
            }

            if (!didClean) return false;

            UsesLeft = Mathf.Max(0, UsesLeft - 1);
            TriggerScrubAnim(targetUtensil.transform);
            ProceduralAudioBank.Instance?.PlaySweep();
            if (EconomyDomain.Instance != null)
                EconomyDomain.Instance.SetCleanliness(EconomyDomain.Instance.CleanlinessPercent + 2f);

            EconomyDomain.Instance?.RaiseToast($"Wiped {targetName} spotless (100% clean)!", GamePalette.UiSage);
            OnUtensilCleaned?.Invoke(this, targetUtensil.gameObject, 1f);
            return true;
        }

        /// <summary>
        /// Checks raycast in front of player for a dirty utensil or counter spill (MessSpot) to scrub.
        /// </summary>
        public bool TryCleanAimedWorldTarget(PlayerInteractor interactor)
        {
            if (interactor == null || interactor.RayOrigin == null) return false;
            if (!Physics.Raycast(interactor.RayOrigin.position, interactor.RayOrigin.forward, out RaycastHit hit, interactor.InteractRange, ~0, QueryTriggerInteraction.Ignore))
                return false;

            var spill = hit.collider.GetComponentInParent<MessSpot>();
            if (spill != null)
            {
                if (IsDirty)
                {
                    ProceduralAudioBank.Instance?.PlayBad();
                    EconomyDomain.Instance?.RaiseToast("Gamchha is dirty! Rinse at bucket or Water Purifier.", GamePalette.UiVermilion);
                    return true;
                }
                UsesLeft = Mathf.Max(0, UsesLeft - 1);
                TriggerScrubAnim(null);
                ProceduralAudioBank.Instance?.PlaySweep();
                Destroy(spill.gameObject);
                if (EconomyDomain.Instance != null)
                    EconomyDomain.Instance.SetCleanliness(EconomyDomain.Instance.CleanlinessPercent + CleanlinessBoost);
                EconomyDomain.Instance?.RaiseToast($"Wiped spill spotless! (+{CleanlinessBoost:0}%)", GamePalette.UiSage);
                OnUtensilCleaned?.Invoke(this, hit.collider.gameObject, 1f);
                return true;
            }

            var channi = hit.collider.GetComponentInParent<ChanniStrainer>();
            if (channi != null && channi.HasResidue)
                return TryCleanUtensil(channi);

            var grab = hit.collider.GetComponentInParent<GrabbableItem>();
            if (grab != null && grab != this && (grab.HasResidue || grab.GetComponent<ChaiPatila>() != null || grab.GetComponent<CupItem>() != null || grab.GetComponent<MortarPestle>() != null))
                return TryCleanUtensil(grab);

            var mortar = hit.collider.GetComponentInParent<MortarPestle>();
            if (mortar != null)
                return TryCleanUtensil(mortar);

            return false;
        }

        /// <summary>
        /// Wipes counter smears, boosting Cleanliness by +5%.
        /// </summary>
        public bool TryWipe()
        {
            if (IsDirty)
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast("Gamchha is dirty! Rinse at bucket or Water Purifier.", GamePalette.UiVermilion);
                return false;
            }

            UsesLeft--;
            TriggerScrubAnim(null);
            if (EconomyDomain.Instance != null)
            {
                EconomyDomain.Instance.SetCleanliness(EconomyDomain.Instance.CleanlinessPercent + CleanlinessBoost);
            }
            ProceduralAudioBank.Instance?.PlaySweep();
            EconomyDomain.Instance?.RaiseToast($"Counter gleaming! (+{CleanlinessBoost:0}% Cleanliness · {UsesLeft} left)", GamePalette.UiSage);
            OnUtensilCleaned?.Invoke(this, gameObject, 1f);
            return true;
        }

        /// <summary>
        /// Starts the rhythmic circular / figure-8 dual-hand wiping motion over the target utensil.
        /// </summary>
        public void TriggerScrubAnim(Transform otherHandTarget)
        {
            if (!_scrubBaseCaptured)
            {
                _scrubBaseLocalPos = transform.localPosition;
                _scrubBaseLocalRot = transform.localEulerAngles;
                _scrubBaseCaptured = true;
            }
            _scrubTimer = ScrubDuration;
            _scrubTarget = otherHandTarget != null && otherHandTarget.parent == transform.parent ? otherHandTarget : null;
            if (_scrubTarget != null)
                _scrubTargetBasePos = _scrubTarget.localPosition;
        }

        private void UpdateScrubAnimation()
        {
            _scrubTimer -= Time.deltaTime;
            if (_scrubTimer <= 0f)
            {
                _scrubTimer = 0f;
                if (_scrubBaseCaptured)
                {
                    transform.localPosition = _scrubBaseLocalPos;
                    transform.localEulerAngles = _scrubBaseLocalRot;
                }
                if (_scrubTarget != null)
                    _scrubTarget.localPosition = _scrubTargetBasePos;
                _scrubTarget = null;
                _scrubBaseCaptured = false;
                return;
            }

            float norm = 1f - Mathf.Clamp01(_scrubTimer / Mathf.Max(0.05f, ScrubDuration));
            float env = Mathf.Sin(norm * Mathf.PI); // smooth ease-in/ease-out
            // Figure-8 Lissajous scrub pattern!
            float figX = Mathf.Sin(norm * Mathf.PI * 6f) * 0.09f * env;
            float figY = Mathf.Sin(norm * Mathf.PI * 12f) * 0.045f * env;
            float crossDir = HeldHandIndex == 1 ? 1f : -1f;

            Vector3 targetPos = _scrubBaseLocalPos + new Vector3(crossDir * 0.22f * env + figX, 0.05f * env + figY, 0.06f * env);
            if (_scrubTarget != null)
                targetPos = Vector3.Lerp(_scrubBaseLocalPos, _scrubTargetBasePos + new Vector3(figX * 0.8f, 0.05f + figY, -0.02f), env);

            transform.localPosition = targetPos;
            transform.localEulerAngles = _scrubBaseLocalRot + new Vector3(figY * 220f, figX * 180f, Mathf.Sin(norm * Mathf.PI * 6f) * 28f * env);

            // Subtle counter-motion in the held utensil hand for tactile two-hand feel!
            if (_scrubTarget != null)
                _scrubTarget.localPosition = _scrubTargetBasePos + new Vector3(-figX * 0.18f, -figY * 0.25f, 0f);
        }

        /// <summary>
        /// Resets UsesLeft to MaxUses after rinsing in bucket or WaterPurifier.
        /// </summary>
        public void Rinse()
        {
            UsesLeft = MaxUses;
            RestoreCleanliness();
            ProceduralAudioBank.Instance?.PlaySpray();
            EconomyDomain.Instance?.RaiseToast("Gamchha rinsed fresh!", GamePalette.UiBrass);
        }

        private bool IsNearRinseSource(PlayerInteractor interactor)
        {
            if (interactor.RayOrigin == null) return false;
            if (Physics.Raycast(interactor.RayOrigin.position, interactor.RayOrigin.forward, out RaycastHit hit, interactor.InteractRange))
            {
                if (hit.collider.GetComponentInParent<WaterPurifier>() != null) return true;
                string n = hit.collider.gameObject.name;
                if (n.Contains("Bucket") || n.Contains("WaterPurifier") || n.Contains("WaterTap")) return true;
            }
            return false;
        }
    }
}
