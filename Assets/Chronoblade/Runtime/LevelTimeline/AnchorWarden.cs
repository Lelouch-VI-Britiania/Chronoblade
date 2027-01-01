using Chronoblade.CombatSystem;
using Chronoblade.Timing;
using UnityEngine;

namespace Chronoblade.LevelTimeline
{
    // Three-phase warden. Stop never holds it forever: phase two lock can be
    // interrupted by stop, and later phases keep a readable punish window.
    public sealed class AnchorWarden : MonoBehaviour, ITimeAffected, IHitTarget, IPullable
    {
        [SerializeField] private int health = 220;
        private PlayerController player;
        private int phase = 1;
        private int shield = 36;
        private float windup, punish, lockLeft, strikeRadius = 2.6f;
        private bool locked, striking;
        private LineRenderer ring;

        public int Remaining { get; private set; }
        public int Phase => phase;
        public bool Shielded => phase == 1 && shield > 0;
        public float Fraction => health <= 0 ? 0 : Remaining / (float)health;
        public bool IsStopImmune => phase != 2 || lockLeft <= 0f;
        public bool Alive => Remaining > 0;
        public bool Anchored => true;
        public bool Boss => true;
        public bool Airborne => false;
        public Vector3 PullPosition => transform.position;
        public bool Warning => windup > 0f || locked;

        public void Spawn(PlayerController owner, Material light)
        {
            player = owner;
            Remaining = health;
            ring = new GameObject("Warden ring").AddComponent<LineRenderer>();
            ring.sharedMaterial = light;
            ring.loop = true;
            ring.useWorldSpace = true;
            ring.positionCount = 48;
            ring.startWidth = ring.endWidth = .09f;
            ring.enabled = false;
            ring.startColor = ring.endColor = new Color(1f, .72f, .28f);
        }

        public bool TryHit(PlayerAction action, int amount) => TryHit(action, amount, .18f);

        public bool TryHit(PlayerAction action, int amount, float hitstun)
        {
            if (Remaining <= 0 || amount <= 0) return false;
            if (Shielded)
            {
                bool haste = player != null && player.Machine != null && player.Machine.ActionScale > 1.2f;
                shield -= haste ? amount : Mathf.Max(1, amount / 3);
                if (shield <= 0)
                {
                    phase = 2;
                    shield = 0;
                }
                return true;
            }

            Remaining = Mathf.Max(0, Remaining - amount);
            if (Remaining <= health * .35f && phase < 3) phase = 3;
            if (punish > 0f) Remaining = Mathf.Max(0, Remaining - amount);
            return true;
        }

        public void BeginPull() { }
        public void MovePull(Vector3 world) { }
        public void EndPull() { }

        public bool StopHeld { get; set; }

        public void Tick(float deltaSeconds)
        {
            if (Remaining <= 0 || player == null) return;
            if (StopHeld && phase == 2 && locked) return;
            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude > .01f) transform.forward = offset.normalized;

            if (punish > 0f)
            {
                punish -= deltaSeconds;
                if (ring != null) ring.enabled = false;
                return;
            }

            if (phase == 2 && locked)
            {
                lockLeft -= deltaSeconds;
                Draw(2.2f);
                if (lockLeft <= 0f)
                {
                    locked = false;
                    if (ring != null) ring.enabled = false;
                    if (offset.magnitude < 2.4f)
                        player.TryHit(PlayerAction.Ground1, 16);
                    punish = 1.1f;
                }
                return;
            }

            if (striking)
            {
                windup -= deltaSeconds;
                Draw(strikeRadius);
                if (windup > 0f) return;
                striking = false;
                if (ring != null) ring.enabled = false;
                if (offset.magnitude < strikeRadius)
                    player.TryHit(PlayerAction.Ground1, phase == 3 ? 12 : 10);
                punish = phase == 3 ? 1.15f : .85f;
                return;
            }

            if (phase == 2)
            {
                locked = true;
                lockLeft = 1.25f;
                Draw(2.2f);
                return;
            }

            striking = true;
            strikeRadius = phase == 3 ? 3.1f : 2.6f;
            windup = phase == 3 ? .72f : .92f;
            Draw(strikeRadius);
        }

        private void Draw(float radius)
        {
            if (ring == null) return;
            ring.enabled = true;
            for (int i = 0; i < ring.positionCount; i++)
            {
                float angle = i * 2f * Mathf.PI / ring.positionCount;
                ring.SetPosition(i, transform.position + new Vector3(Mathf.Sin(angle) * radius, .06f, Mathf.Cos(angle) * radius));
            }
        }
    }
}
