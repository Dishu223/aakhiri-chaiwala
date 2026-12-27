using UnityEngine;
using UnityEngine.InputSystem;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;

namespace ChaiThela.Systemic
{
    /// <summary>
    /// v3 Polished LMB Continuous Pour Controller:
    /// - Hold [LMB] to pour from any UniversalContainer OR legacy MilkJug / WaterJug into compatible targets.
    /// - Shows clean rejection feedback ("Can't pour Milk into Biscuit Jar") for dry/incompatible targets — NEVER grabs them!
    /// - Smoothly tilts held container and resets tilt cleanly on release, hand switch, or drop.
    /// </summary>
    public class DualModePourController : MonoBehaviour
    {
        public float PourTiltDegrees = 52f;
        public float TiltLerpSpeed = 9f;
        public AudioSource PourLoopAudio;

        public bool IsPouring { get; private set; }
        public bool IsStrainingWithOffHand { get; private set; }

        private PlayerInteractor _interactor;
        private UniversalContainer _tiltedContainer;
        private float _currentTilt;
        private float _rejectToastCooldown;

        private void Awake()
        {
            _interactor = GetComponent<PlayerInteractor>();
        }

        private void Update()
        {
            var interactor = _interactor != null ? _interactor : PlayerInteractor.Instance;
            if (interactor == null || Mouse.current == null ||
                PlayerController.Instance == null || PlayerController.Instance.IsCursorFree ||
                interactor.IsUsingTimingNeedle ||
                ChaiThela.Sprint1.ChhotuHelperAI.IsAnyPourerBusyAtThela)
            {
                ResetTiltedContainer();
                StopPourFeedback();
                return;
            }

            _rejectToastCooldown = Mathf.Max(0f, _rejectToastCooldown - Time.deltaTime);
            bool lmbHeld = Mouse.current.leftButton.isPressed;
            var heldItem = interactor.HeldItem;
            var heldContainer = heldItem as UniversalContainer;
            var targetContainer = interactor.CurrentTarget as UniversalContainer;
            int offHandIdx = 1 - interactor.ActiveHand;
            var offHandItem = interactor.GetHand(offHandIdx);
            IsStrainingWithOffHand = SystemicInteractionResolver.GetToolRole(offHandItem) == SystemicToolRole.Channi;

            if (_tiltedContainer != null && _tiltedContainer != heldContainer)
                ResetTiltedContainer();

            if (lmbHeld && heldItem != null && targetContainer != null && heldItem != (IInteractable)targetContainer)
            {
                if (targetContainer.HasLid && !targetContainer.IsLidOpen)
                {
                    if (_rejectToastCooldown <= 0f)
                    {
                        ProceduralAudioBank.Instance?.PlayBad();
                        EconomyDomain.Instance?.RaiseToast($"[RMB] Open {targetContainer.DisplayName} lid first!", GamePalette.UiVermilion);
                        _rejectToastCooldown = 0.9f;
                    }
                    StopPourFeedback();
                    return;
                }

                string reject = SystemicInteractionResolver.GetPourRejectionReason(heldItem, targetContainer);
                if (reject != null)
                {
                    if (_rejectToastCooldown <= 0f)
                    {
                        ProceduralAudioBank.Instance?.PlayBad();
                        EconomyDomain.Instance?.RaiseToast(reject, GamePalette.UiVermilion);
                        _rejectToastCooldown = 0.9f;
                    }
                    StopPourFeedback();
                    return;
                }

                float poured = 0f;
                if (heldContainer != null)
                {
                    poured = heldContainer.TryContinuousPourTo(targetContainer, Time.deltaTime);
                    _tiltedContainer = heldContainer;
                }
                else if (heldItem.Kind == ToolKind.MilkJug || heldItem.Kind == ToolKind.WaterJug)
                {
                    var sub = SubstanceRegistry.Get(heldItem.Kind == ToolKind.MilkJug ? "milk" : "water");
                    var dst = sub != null ? targetContainer.FindCompatibleCompartment(sub) : null;
                    if (dst != null)
                        poured = dst.AddSubstance(sub, 65f * Time.deltaTime, heldItem.Kind == ToolKind.MilkJug ? 18f : 22f);
                }

                if (poured > 0f)
                {
                    IsPouring = true;
                    _currentTilt = Mathf.Lerp(_currentTilt, PourTiltDegrees, Time.deltaTime * TiltLerpSpeed);
                    if (_tiltedContainer != null) ApplyPourTilt(_tiltedContainer);
                    if (IsStrainingWithOffHand && targetContainer.Primary != null)
                        targetContainer.Primary.Quality.CraftScore01 = Mathf.Min(1f, targetContainer.Primary.Quality.CraftScore01 + Time.deltaTime * 0.15f);
                    if (PourLoopAudio != null && !PourLoopAudio.isPlaying) PourLoopAudio.Play();
                    return;
                }
            }

            IsPouring = false;
            if (_tiltedContainer != null && Mathf.Abs(_currentTilt) > 0.25f)
            {
                _currentTilt = Mathf.Lerp(_currentTilt, 0f, Time.deltaTime * TiltLerpSpeed);
                ApplyPourTilt(_tiltedContainer);
            }
            else if (_tiltedContainer != null)
            {
                ResetTiltedContainer();
            }
            StopPourFeedback();
        }

        private void ApplyPourTilt(UniversalContainer c)
        {
            if (c == null || !c.IsHeld) return;
            c.transform.localEulerAngles = c.HeldLocalRot + new Vector3(_currentTilt, 0f, -_currentTilt * 0.35f);
        }

        private void ResetTiltedContainer()
        {
            if (_tiltedContainer != null && _tiltedContainer.IsHeld)
                _tiltedContainer.transform.localEulerAngles = _tiltedContainer.HeldLocalRot;
            _tiltedContainer = null;
            _currentTilt = 0f;
            IsPouring = false;
        }

        private void StopPourFeedback()
        {
            if (PourLoopAudio != null && PourLoopAudio.isPlaying)
                PourLoopAudio.Stop();
        }
    }
}
