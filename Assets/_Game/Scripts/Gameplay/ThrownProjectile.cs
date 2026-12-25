using UnityEngine;
using ChaiThela.UI;
using ChaiThela.Audio;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Attached to any thrown [G] item so bonking a customer or street NPC triggers
    /// the same white flash, shout, screen shake, and fleeing reaction as a broom hit!
    /// </summary>
    public class ThrownProjectile : MonoBehaviour
    {
        public Vector3 ThrowOrigin;
        private bool _triggered;
        private float _life = 4.0f;

        private void Update()
        {
            _life -= Time.deltaTime;
            if (_life <= 0f) Destroy(this);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_triggered || collision.relativeVelocity.magnitude < 1.35f) return;
            var react = collision.collider.GetComponentInParent<NpcHitReaction>();
            if (react != null)
            {
                _triggered = true;
                react.TakeHit(ThrowOrigin);
                ProceduralAudioBank.Instance?.PlaySlapHit();
                GameJuiceFX.Instance?.Shake(0.055f, 0.16f);
                GameJuiceFX.Instance?.SpawnFloatingText("BONK!", Core.GamePalette.Marigold, null, 28);
                Destroy(this);
            }
        }
    }
}
