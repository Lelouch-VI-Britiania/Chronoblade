using Chronoblade.CombatSystem;
using Chronoblade.Timing;
using UnityEngine;

namespace Chronoblade.Lab
{
    // An immortal, launchable probe. No AI or independent simulation clock.
    public sealed class PracticeTarget : MonoBehaviour, IHitTarget, ITimeAffected
    {
        private Vector3 origin;
        private float height;
        private float speed;
        private float flash;

        public bool IsStopImmune => false;
        public int Hits { get; private set; }
        public int Damage { get; private set; }
        public PlayerAction LastHit { get; private set; }

        private void Awake() => origin = transform.position;

        public bool TryHit(PlayerAction action, int damage)
        {
            Hits++;
            Damage += damage;
            LastHit = action;
            flash = .10f;
            if (action == PlayerAction.Launcher) speed = 9.6f;
            if (action == PlayerAction.Air1 || action == PlayerAction.Air2 || action == PlayerAction.Air3)
                speed = Mathf.Max(speed, 2.6f);
            if (action == PlayerAction.Impact) speed = -20f;
            return true;
        }

        public void Tick(float deltaSeconds)
        {
            flash = Mathf.Max(0, flash - deltaSeconds);
            transform.localScale = Vector3.one * (1 + flash);
            height = Mathf.Clamp(height + speed * deltaSeconds - 12f * deltaSeconds * deltaSeconds, 0, 2.25f);
            speed = height > 0 ? speed - 24 * deltaSeconds : 0;
            transform.position = origin + Vector3.up * height;
        }
    }
}
