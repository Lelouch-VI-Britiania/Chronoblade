using Chronoblade.CombatSystem;
using Chronoblade.Timing;
using UnityEngine;

namespace Chronoblade.LevelTimeline
{
    // Forked-trail hunter. A successful player rewind marks the landing point;
    // the ring closes after a telegraph, so leaving the mark is the counter.
    public sealed class RewindHunter : MonoBehaviour, ITimeAffected, IHitTarget, IPullable
    {
        [SerializeField] private int health = 42;
        [SerializeField] private int damage = 9;
        [SerializeField] private float chaseSpeed = 3.55f;
        [SerializeField] private Material warningLight;
        private PlayerController player;
        private LineRenderer ring;
        private float wait, warning, strike, fade, punish, hitstun;
        private Vector3 punishPoint;
        private bool punishing;

        public int Remaining { get; private set; }
        public float Fraction => health <= 0 ? 0 : Remaining / (float)health;
        public bool Warning => warning > 0 || punishing;
        public bool IsStopImmune => false;
        public bool Engaged { get; set; }
        public bool Alive => Remaining > 0;
        public bool Anchored => false;
        public bool Boss => false;
        public bool Airborne => false;
        public Vector3 PullPosition => transform.position;
        public event System.Action<RewindHunter, int> PerfectDodge;
        public int StrikeSerial { get; private set; }

        public void Spawn(PlayerController owner, Material light)
        {
            player = owner;
            warningLight = light;
            Remaining = health;
            ring = new GameObject("Hunter mark").AddComponent<LineRenderer>();
            ring.sharedMaterial = warningLight;
            ring.loop = true;
            ring.useWorldSpace = true;
            ring.positionCount = 40;
            ring.startWidth = ring.endWidth = .07f;
            ring.enabled = false;
            ring.startColor = ring.endColor = new Color(.55f, .95f, 1f);
        }

        public void NoteRewind(Vector3 landing)
        {
            if (Remaining <= 0) return;
            punishing = true;
            punish = 1.15f;
            punishPoint = landing;
            DrawRing(punishPoint, 1.7f);
        }

        public bool TryHit(PlayerAction action, int amount) => TryHit(action, amount, .2f);

        public bool TryHit(PlayerAction action, int amount, float hitstunFromHit)
        {
            if (Remaining <= 0 || amount <= 0) return false;
            Remaining = Mathf.Max(0, Remaining - amount);
            if (Remaining == 0)
            {
                fade = .4f;
                hitstun = 0;
                if (ring != null) ring.enabled = false;
                return true;
            }

            hitstun = Mathf.Max(hitstun, Mathf.Max(.16f, hitstunFromHit));
            warning = 0;
            if (!punishing && ring != null) ring.enabled = false;
            wait = Mathf.Max(wait, hitstun);
            if (player != null)
            {
                Vector3 away = transform.position - player.transform.position;
                away.y = 0f;
                if (away.sqrMagnitude > .01f)
                {
                    Vector3 next = transform.position + away.normalized * .22f;
                    next.x = Mathf.Clamp(next.x, -5.4f, 5.4f);
                    transform.position = next;
                }
            }
            return true;
        }

        public void BeginPull() { }
        public void MovePull(Vector3 world)
        {
            world.x = Mathf.Clamp(world.x, -5.4f, 5.4f);
            world.y = transform.position.y;
            transform.position = world;
        }
        public void EndPull() { }

        public void Tick(float deltaSeconds)
        {
            if (Remaining <= 0) return;
            if (punishing)
            {
                punish -= deltaSeconds;
                if (punish <= 0f)
                {
                    punishing = false;
                    if (ring != null) ring.enabled = false;
                    Vector3 offset = player.transform.position - punishPoint;
                    offset.y = 0;
                    if (offset.magnitude <= 1.7f && player.transform.position.y < 1.1f)
                    {
                        StrikeSerial++;
                        if (!player.TryHit(PlayerAction.Ground1, damage + 4) && player.AbsorbedByDodge)
                            PerfectDodge?.Invoke(this, StrikeSerial);
                    }
                }
                return;
            }

            hitstun = Mathf.Max(0f, hitstun - deltaSeconds);
            if (hitstun > 0f) return;
            if (!Engaged) return;
            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0;
            if (toPlayer.sqrMagnitude > .01f) transform.forward = toPlayer.normalized;
            if (warning > 0f)
            {
                warning -= deltaSeconds;
                if (warning <= 0f)
                {
                    if (ring != null) ring.enabled = false;
                    strike = .2f;
                    if (toPlayer.magnitude <= 2.1f && player.transform.position.y < 1.1f)
                    {
                        StrikeSerial++;
                        if (!player.TryHit(PlayerAction.Ground1, damage) && player.AbsorbedByDodge)
                            PerfectDodge?.Invoke(this, StrikeSerial);
                    }
                    wait = 1.1f;
                }
                return;
            }

            wait -= deltaSeconds;
            if (wait > 0f) return;
            if (toPlayer.magnitude > 1.8f)
            {
                transform.position += toPlayer.normalized * Mathf.Min(chaseSpeed * deltaSeconds, toPlayer.magnitude - 1.2f);
                Vector3 held = transform.position;
                held.x = Mathf.Clamp(held.x, -5.4f, 5.4f);
                transform.position = held;
                return;
            }

            warning = .56f;
            DrawRing(transform.position, 2.1f);
        }

        private void LateUpdate()
        {
            if (Remaining != 0 || fade <= 0f) return;
            fade = Mathf.Max(0f, fade - Time.unscaledDeltaTime);
            if (fade <= 0f) gameObject.SetActive(false);
        }

        private void DrawRing(Vector3 center, float radius)
        {
            if (ring == null) return;
            ring.enabled = true;
            for (int i = 0; i < ring.positionCount; i++)
            {
                float angle = i * 2f * Mathf.PI / ring.positionCount;
                ring.SetPosition(i, center + new Vector3(Mathf.Sin(angle) * radius, .05f, Mathf.Cos(angle) * radius));
            }
        }

        private void OnDestroy()
        {
            if (ring != null) Destroy(ring.gameObject);
        }
    }
}
