using Chronoblade.CombatSystem;
using Chronoblade.Timing;
using UnityEngine;

namespace Chronoblade.LevelTimeline
{
    public sealed class StreetEnemy : MonoBehaviour, ITimeAffected, IHitTarget, IPullable
    {
        [SerializeField] private int health = 48;
        [SerializeField] private int damage = 8;
        [SerializeField] private float chaseSpeed = 2.6f;
        [SerializeField] private float range = 2.1f;
        [SerializeField] private float windup = .8f;
        [SerializeField] private bool anchored;
        [SerializeField] private Material warningLight;
        private PlayerController player;
        private LineRenderer ring;
        private Transform body;
        private Vector3 homeScale, homePosition;
        private Quaternion homeTurn;
        private float wait, warning, warningSpan, lift, climb, recoil, stride, strike, fade;
        private bool airborne, chasing, pulling;
        private int combo;

        public int Remaining { get; private set; }
        public float Fraction => health <= 0 ? 0 : Remaining / (float)health;
        public bool Warning => warning > 0;
        public bool IsStopImmune => anchored;
        public bool Engaged { get; set; }
        public bool Present => Remaining > 0 || fade > 0;
        public int StrikeSerial { get; private set; }
        public float Hitstun { get; private set; }
        public event System.Action<StreetEnemy, int> PerfectDodge;
        public bool Alive => Remaining > 0;
        public bool Anchored => anchored;
        public bool Boss => false;
        public bool Airborne => airborne;
        public Vector3 PullPosition => transform.position;

        private void LateUpdate()
        {
            // Death collapse is presentation, so stop-time must not hold the seal shut.
            if (Remaining != 0 || fade <= 0) return;
            fade = Mathf.Max(0, fade - Time.unscaledDeltaTime);
            float fall = 1 - fade / .46f;
            Pose(fall * 82f, fall * 16f, -fall * .28f, 1 - fall * .18f);
            if (fade <= 0) gameObject.SetActive(false);
        }

        public void Spawn(PlayerController owner, int index)
        {
            player = owner;
            body = transform.Find("Body");
            homeScale = body != null ? body.localScale : Vector3.one;
            homePosition = body != null ? body.localPosition : Vector3.zero;
            homeTurn = body != null ? body.localRotation : Quaternion.identity;
            Remaining = health;
            wait = .35f * index;
            fade = 0;
            ring = new GameObject("Strike radius").AddComponent<LineRenderer>();
            ring.sharedMaterial = warningLight;
            ring.textureScale = new Vector2(0, 1);
            ring.loop = true;
            ring.useWorldSpace = true;
            ring.positionCount = 48;
            ring.startWidth = ring.endWidth = .08f;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.enabled = false;
            ring.startColor = ring.endColor = new Color(1, .035f, .018f);
        }

        public bool TryHit(PlayerAction action, int amount) => TryHit(action, amount, .22f);

        public bool TryHit(PlayerAction action, int amount, float hitstun)
        {
            if (Remaining == 0) return false;
            var hurtbox = GetComponent<Hurtbox>();
            if (hurtbox != null && !hurtbox.Open) return false;
            Remaining = Mathf.Max(0, Remaining - amount);
            if (Remaining == 0)
            {
                if (ring != null) ring.enabled = false;
                warning = 0;
                fade = .46f;
                Hitstun = 0;
                return true;
            }

            recoil = Mathf.Max(.12f, hitstun * .45f);
            Hitstun = Mathf.Max(0f, hitstun);
            Knock(action);
            if (anchored) return true;
            warning = 0;
            combo = 0;
            if (ring != null) ring.enabled = false;
            wait = Mathf.Max(.22f, Hitstun);
            if (action == PlayerAction.Launcher) { airborne = true; climb = 9.4f; }
            if (airborne && (action == PlayerAction.Air1 || action == PlayerAction.Air2 || action == PlayerAction.Air3))
                climb = Mathf.Max(2.8f, climb);
            if (action == PlayerAction.Impact) climb = -21;
            return true;
        }

        public bool ApplyBurst(int amount)
        {
            if (Remaining == 0 || amount <= 0) return false;
            Remaining = Mathf.Max(0, Remaining - amount);
            if (Remaining == 0)
            {
                if (ring != null) ring.enabled = false;
                warning = 0;
                fade = .46f;
                return true;
            }

            recoil = .12f;
            if (!anchored)
            {
                airborne = true;
                climb = Mathf.Max(climb, 6.2f);
            }
            return true;
        }

        public void BeginPull()
        {
            if (!Alive || Anchored || Boss || Airborne) return;
            pulling = true;
            warning = 0;
            if (ring != null) ring.enabled = false;
        }

        public void MovePull(Vector3 world)
        {
            if (!pulling) return;
            world.x = Mathf.Clamp(world.x, -5.4f, 5.4f);
            world.y = transform.position.y;
            transform.position = world;
        }

        public void EndPull()
        {
            if (!pulling) return;
            pulling = false;
            wait = Mathf.Max(wait, .18f);
        }

        public void Tick(float deltaSeconds)
        {
            if (Remaining == 0) return;
            if (pulling)
            {
                Animate(deltaSeconds);
                return;
            }

            recoil = Mathf.Max(0, recoil - deltaSeconds);
            strike = Mathf.Max(0, strike - deltaSeconds);
            Hitstun = Mathf.Max(0, Hitstun - deltaSeconds);
            chasing = false;
            if (!anchored && Hitstun > 0 && !airborne)
            {
                Animate(deltaSeconds);
                return;
            }
            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0;
            if (airborne)
            {
                climb -= 23 * deltaSeconds;
                lift = Mathf.Clamp(lift + climb * deltaSeconds, 0, 2.15f);
                transform.position = new Vector3(transform.position.x, lift, transform.position.z);
                airborne = lift > 0;
                Animate(deltaSeconds);
                return;
            }

            if (Warning)
            {
                warning = Mathf.Max(0, warning - deltaSeconds);
                ring.widthMultiplier = Mathf.Lerp(.26f, .04f, warning / Mathf.Max(.01f, warningSpan));
                if (!Warning)
                {
                    ring.enabled = false;
                    strike = .2f;
                    if (StrikeConnects(offset))
                    {
                        StrikeSerial++;
                        if (!player.TryHit(PlayerAction.Ground1, damage) && player.AbsorbedByDodge)
                            PerfectDodge?.Invoke(this, StrikeSerial);
                    }
                    if (!anchored && combo == 0 && offset.magnitude < range + .55f)
                    {
                        combo = 1;
                        wait = .30f;
                    }
                    else
                    {
                        combo = 0;
                        wait = anchored ? 1.35f : 1.05f;
                    }
                }
                Animate(deltaSeconds);
                return;
            }

            if (!Engaged)
            {
                if (offset.sqrMagnitude > .01f) transform.forward = offset.normalized;
                Animate(deltaSeconds);
                return;
            }

            wait -= deltaSeconds;
            if (wait > 0)
            {
                Animate(deltaSeconds);
                return;
            }
            if (offset.sqrMagnitude > .01f) transform.forward = offset.normalized;
            if (offset.magnitude > range - .45f)
            {
                chasing = true;
                transform.position += offset.normalized * Mathf.Min(chaseSpeed * deltaSeconds, offset.magnitude - 1.2f);
                Vector3 held = transform.position;
                held.x = Mathf.Clamp(held.x, -5.4f, 5.4f);
                transform.position = held;
                Animate(deltaSeconds);
                return;
            }

            // Lock the attack centre when the warning appears. Leaving the ring, jumping
            // over the sweep or dodging its impact are all valid counters.
            warningSpan = combo > 0 ? windup * .62f : windup;
            warning = warningSpan;
            ring.enabled = true;
            for (int i = 0; i < ring.positionCount; i++)
            {
                float angle = i * 2 * Mathf.PI / ring.positionCount;
                ring.SetPosition(i, transform.position + new Vector3(Mathf.Sin(angle) * range, .05f, Mathf.Cos(angle) * range));
            }
            Animate(deltaSeconds);
        }

        private void Knock(PlayerAction action)
        {
            if (anchored || player == null) return;
            Vector3 away = transform.position - player.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude < .01f) away = -player.transform.forward;
            float push = action == PlayerAction.Ground3 || action == PlayerAction.Impact || action == PlayerAction.Air3
                ? .46f : .24f;
            Vector3 next = transform.position + away.normalized * push;
            next.x = Mathf.Clamp(next.x, -5.4f, 5.4f);
            transform.position = next;
        }

        private bool StrikeConnects(Vector3 offset)
        {
            if (player.transform.position.y >= 1.1f) return false;
            Hurtbox hurt = player.Hurtbox;
            if (hurt != null) return hurt.Covers(transform.position, range);
            return offset.magnitude <= range;
        }

        private void Animate(float deltaSeconds)
        {
            stride += deltaSeconds * (chasing ? 8.2f : 2.4f);
            float bob = Mathf.Sin(stride) * (chasing ? .045f : .016f);
            float lean = chasing ? 9f : 2f;
            float twist = Mathf.Sin(stride * .5f) * (chasing ? 5f : 2f);
            if (Warning) { lean = -18f; twist = 14f; bob = .02f; }
            if (strike > 0) { lean = 24f; twist = -10f; }
            if (recoil > 0) lean += 12f;
            if (airborne) { lean = -32f; twist = 20f; bob = 0; }
            Pose(lean, twist, bob, 1 + recoil);
        }

        private void Pose(float lean, float twist, float bob, float scale)
        {
            if (body == null) return;
            body.localPosition = homePosition + Vector3.up * bob;
            body.localRotation = homeTurn * Quaternion.Euler(lean, twist, 0);
            body.localScale = homeScale * scale;
        }

        private void OnDestroy()
        {
            if (ring != null) Destroy(ring.gameObject);
        }
    }
}
