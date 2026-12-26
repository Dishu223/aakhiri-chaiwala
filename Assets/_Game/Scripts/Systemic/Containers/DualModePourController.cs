using UnityEngine;
using UnityEngine.InputSystem;
using ChaiThela.Gameplay;

namespace ChaiThela.Systemic
{
    /// <summary>
    /// Handles Hold-LMB slow precision pouring for liquids, chutneys, and dry spices,
    /// plus 2-hand synergy (e.g., holding Patila in Right Hand + Channi Strainer in Left Hand!).
    /// Attach this to the same Player GameObject as PlayerInteractor.
    /// </summary>
    public class DualModePourController : MonoBehaviour
    {
        [Header("Pour Feedback")]
        [Tooltip("Visual tilt angle applied to held container while pouring.")]
        public float PourTiltDegrees = 52f;
        public float TiltLerpSpeed = 10f;
        public AudioSource PourLoopAudio;

        public bool IsPouring { get; private set; }
        public bool IsStrainingWithOffHand { get; private set; }

        private float _currentTilt;

        private void Update()
        {
            var interactor = PlayerInteractor.Instance;
            if (interactor == null || Mouse.current == null)
            {
                StopPourFeedback();
                return;
            }

            bool lmbHeld = Mouse.current.leftButton.isPressed;
            var heldContainer = interactor.HeldItem as UniversalContainer;
            var targetContainer = interactor.CurrentTarget as UniversalContainer;

            // Check 2-hand synergy: off-hand holding a Channi/Strainer while pouring hot brew!
            int offHandIdx = 1 - interactor.ActiveHand;
            var offHandItem = interactor.GetHand(offHandIdx);
            IsStrainingWithOffHand = offHandItem != null &&
                offHandItem.DisplayName.ToLowerInvariant().Contains("channi");

            if (lmbHeld && heldContainer != null && targetContainer != null && heldContainer != targetContainer)
            {
                float poured = heldContainer.TryContinuousPourTo(targetContainer, Time.deltaTime);
                if (poured > 0f)
                {
                    IsPouring = true;
                    _currentTilt = Mathf.Lerp(_currentTilt, PourTiltDegrees, Time.deltaTime * TiltLerpSpeed);
                    ApplyPourTilt(heldContainer);

                    // Bonus craft quality when straining with off-hand Channi!
                    if (IsStrainingWithOffHand && targetContainer.Primary != null)
                        targetContainer.Primary.Quality.CraftScore01 = Mathf.Min(1f, targetContainer.Primary.Quality.CraftScore01 + Time.deltaTime * 0.15f);

                    if (PourLoopAudio != null && !PourLoopAudio.isPlaying)
                        PourLoopAudio.Play();
                    return;
                }
            }

            // Smoothly return tilt to rest
            IsPouring = false;
            if (heldContainer != null && Mathf.Abs(_currentTilt) > 0.2f)
            {
                _currentTilt = Mathf.Lerp(_currentTilt, 0f, Time.deltaTime * TiltLerpSpeed);
                ApplyPourTilt(heldContainer);
            }
            StopPourFeedback();
        }

        private void ApplyPourTilt(UniversalContainer held)
        {
            if (held == null) return;
            Vector3 baseEuler = held.HeldLocalRot;
            held.transform.localEulerAngles = new Vector3(baseEuler.x + _currentTilt, baseEuler.y, baseEuler.z);
        }

        private void StopPourFeedback()
        {
            if (PourLoopAudio != null && PourLoopAudio.isPlaying)
                PourLoopAudio.Stop();
        }
    }
}
