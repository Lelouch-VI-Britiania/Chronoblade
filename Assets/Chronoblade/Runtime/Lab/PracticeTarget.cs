using Chronoblade.CombatSystem;
using Chronoblade.Timing;
using UnityEngine;

namespace Chronoblade.Lab
{
    // An immortal, launchable probe. No AI or independent simulation clock.
    public sealed class PracticeTarget : MonoBehaviour, IHitTarget, ITimeAffected, IPullable
    {
        private Vector3 origin;
        private float height;
        private float speed;
        private float flash;

        public bool IsStopImmune => false;
        public int Hits { get; private set; }
        public int Damage { get; private set; }
        public PlayerAction LastHit { get; private set; }
        public float Hitstun { get; private set; }
        public bool Alive => true;
        public bool Anchored => false;
        public bool Boss => false;
        public bool Airborne => height > .05f;
        public Vector3 PullPosition => transform.position;

        private void Awake() => origin = transform.position;

        public void BeginPull() { }

        public void MovePull(Vector3 world)
        {
            origin.x = world.x;
            origin.z = world.z;
            transform.position = origin + Vector3.up * height;
        }

        public void EndPull() { }

        public bool TryHit(PlayerAction action, int damage) => TryHit(action, damage, .22f);

        public bool TryHit(PlayerAction action, int damage, float hitstun)
        {
            Hits++;
            Damage += damage;
            LastHit = action;
            Hitstun = Mathf.Max(Hitstun, Mathf.Max(0f, hitstun));
            flash = Mathf.Max(.10f, Hitstun);
            if (action == PlayerAction.Launcher) speed = 9.6f;
            if (action == PlayerAction.Air1 || action == PlayerAction.Air2 || action == PlayerAction.Air3)
                speed = Mathf.Max(speed, 2.6f);
            if (action == PlayerAction.Impact) speed = -20f;
            return true;
        }

        public void Tick(float deltaSeconds)
        {
            Hitstun = Mathf.Max(0, Hitstun - deltaSeconds);
            flash = Mathf.Max(0, flash - deltaSeconds);
            transform.localScale = Vector3.one * (1 + flash);
            height = Mathf.Clamp(height + speed * deltaSeconds - 12f * deltaSeconds * deltaSeconds, 0, 2.25f);
            speed = height > 0 ? speed - 24 * deltaSeconds : 0;
            transform.position = origin + Vector3.up * height;
        }
    }
}
