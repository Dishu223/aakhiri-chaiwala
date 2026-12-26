#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Effects;
using ChaiThela.Gameplay;
using ChaiThela.UI;

namespace ChaiThela.EditorTools
{
    /// <summary>
    /// 1-Click Play Mode Showcase Menu for Aakhiri Chai's Upgraded VFX & Game Juice!
    /// </summary>
    public static class JuiceShowcaseMenu
    {
        private static int _demoCombo;

        [MenuItem("Chai Thela/Juice & VFX/Trigger Perfect Serve (Coins + Hitstop + FOV + Flash)")]
        public static void TriggerPerfectServe()
        {
            if (!Application.isPlaying || GameJuiceFX.Instance == null)
            {
                Debug.LogWarning("[JuiceShowcase] Enter Play Mode first to preview runtime VFX & Juice!");
                return;
            }
            Vector3 pos = GetFrontPos();
            GameJuiceFX.Instance.RegisterServe(true, pos);
            GameJuiceFX.Instance.SpawnFloatingText("KADAK PERFECT! +₹35", GamePalette.Marigold, new Vector2(0f, 82f), 30);
            SnapGlowRingVFX.PlaySnapLockPulse(pos - Vector3.up * 0.4f, GamePalette.Marigold, 0.45f);
        }

        [MenuItem("Chai Thela/Juice & VFX/Trigger Combo Ladder Step (1x -> 6x)")]
        public static void TriggerComboStep()
        {
            if (!Application.isPlaying || GameJuiceFX.Instance == null)
            {
                Debug.LogWarning("[JuiceShowcase] Enter Play Mode first!");
                return;
            }
            _demoCombo = (_demoCombo % 6) + 1;
            GameJuiceFX.Instance.RegisterServe(_demoCombo >= 3, GetFrontPos());
            GameJuiceFX.Instance.SpawnFloatingText($"CHAI STREAK {_demoCombo}×!", GamePalette.DiwaliWarm, new Vector2(0f, 52f), 26);
        }

        [MenuItem("Chai Thela/Juice & VFX/Trigger Error Crimson Flash")]
        public static void TriggerErrorFlash()
        {
            if (!Application.isPlaying || GameJuiceFX.Instance == null) return;
            GameJuiceFX.Instance.ResetCombo();
            GameJuiceFX.Instance.PulseEdgeFlash(GamePalette.UiVermilion, 0.36f, 0.40f);
            GameJuiceFX.Instance.Shake(0.055f, 0.20f);
            GameJuiceFX.Instance.SpawnFloatingText("OVERBOILED! STREAK RESET", GamePalette.UiVermilion, new Vector2(0f, 60f), 26);
            ProceduralAudioBank.Instance?.PlayBad();
        }

        [MenuItem("Chai Thela/Juice & VFX/Trigger Squash-Stretch on Selected Object")]
        public static void TriggerSquashSelected()
        {
            if (!Application.isPlaying || Selection.activeTransform == null) return;
            ProceduralAnimDirector.PlaySquashStretch(Selection.activeTransform, 0.24f, 0.28f);
        }

        private static Vector3 GetFrontPos()
        {
            if (PlayerController.Instance != null)
                return PlayerController.Instance.transform.position + PlayerController.Instance.transform.forward * 2.1f + Vector3.up * 1.25f;
            return Vector3.up * 1.25f;
        }
    }
}
#endif
