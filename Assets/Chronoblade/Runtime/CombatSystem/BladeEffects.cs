using System.Collections.Generic;
using UnityEngine;

namespace Chronoblade.CombatSystem
{
    [RequireComponent(typeof(PlayerController)), DisallowMultipleComponent]
    [DefaultExecutionOrder(-10)]
    public sealed class BladeEffects : MonoBehaviour
    {
        [SerializeField] private Material material;
        [SerializeField] private AudioClip slash, hit, rush, impact;

        private static readonly Color Gold = new Color(5.2f, 3.1f, 1.1f);
        private static readonly Color Ice = new Color(.03f, 1.4f, 2.9f);
        private static readonly Color Violet = new Color(.65f, .18f, 2.1f);
        private static readonly Color Ember = new Color(4.1f, .8f, .13f);

        // Motion and confirmed contacts have separate ring buffers. A crowd can't evict a swing.
        private struct Trace
        {
            public bool Live;
            public PlayerAction Action;
            public AttackSpec Attack;
            public Vector3 Origin, Tip;
            public Quaternion Facing;
            public double Born, Last;
        }

        private const int Moves = 4, Hits = 12;
        private readonly Trace[] traces = new Trace[Moves + Hits];
        // At most four shock rings with debris plus twelve full contact bursts.
        private readonly List<Vector3> vertices = new List<Vector3>(4096);
        private readonly List<Vector2> edges = new List<Vector2>(4096);
        private readonly List<Color> colors = new List<Color>(4096);
        private readonly List<int> indices = new List<int>(9216);
        private int current, nextHit;
        private double nextHitSound;
        private float height;
        private PlayerController player;
        private PlayerMachine machine;
        private Mesh mesh;
        private Camera view;
        private Vector3 sight;
        private AudioSource motion, contact;
        private float snapUntil;
        private PullRefusal lastSnap;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            height = GetComponent<CharacterController>().height;
            mesh = new Mesh { name = "Blade light" };
            mesh.MarkDynamic();
            motion = gameObject.AddComponent<AudioSource>();
            contact = gameObject.AddComponent<AudioSource>();
            motion.playOnAwake = contact.playOnAwake = false;
        }

        private void OnEnable()
        {
            player.HitConfirmed += OnHit;
            view = Camera.main;
            Bind(player.Machine);
        }

        // Controller.OnEnable can replace the machine. Bind before its first simulation step.
        private void Update() => Bind(player.isActiveAndEnabled ? player.Machine : null);

        private void Bind(PlayerMachine next)
        {
            if (machine == next) return;
            if (machine != null)
            {
                machine.Entered -= OnMove;
                machine.PullResolved -= OnPull;
            }
            System.Array.Clear(traces, 0, traces.Length);
            nextHitSound = 0;
            machine = next;
            if (machine != null)
            {
                machine.Entered += OnMove;
                machine.PullResolved += OnPull;
            }
        }

        private void OnDisable()
        {
            player.HitConfirmed -= OnHit;
            Bind(null);
            motion.Stop();
            contact.Stop();
            snapUntil = 0;
        }

        private void OnDestroy()
        {
            Destroy(mesh);
            Destroy(motion);
            Destroy(contact);
        }

        private static bool Reverse(PlayerAction a) => a == PlayerAction.Ground2 || a == PlayerAction.Air2;
        private static bool Heavy(PlayerAction a) => a == PlayerAction.Ground3 || a == PlayerAction.Air3;

        private Trace Capture(PlayerAction action, Vector3 point) => new Trace
        {
            Live = true, Action = action, Attack = player.Tuning.Attack(action),
            Origin = point, Tip = point, Facing = transform.rotation, Born = Time.unscaledTimeAsDouble
        };

        private void OnMove(PlayerAction action)
        {
            traces[current].Tip = transform.position;
            traces[current].Last = Time.unscaledTimeAsDouble;
            current = (current + 1) % Moves;
            traces[current] = default;
            if (action == PlayerAction.Grounded || action == PlayerAction.Airborne) return;

            traces[current] = Capture(action, transform.position);
            AudioClip clip = action == PlayerAction.Impact ? impact : traces[current].Attack == null ? rush : slash;
            motion.pitch = Heavy(action) || action == PlayerAction.Plunge ? .81f :
                           Reverse(action) || action == PlayerAction.Dodge ? 1.11f : 1;
            if (clip != null) motion.PlayOneShot(clip, clip == impact ? .42f : .33f);
        }

        private void OnPull(PullRefusal refusal)
        {
            lastSnap = refusal;
            snapUntil = Time.unscaledTime + (refusal == PullRefusal.None ? .08f : .22f);
            if (rush == null) return;
            motion.pitch = refusal == PullRefusal.None ? 1.18f : .74f;
            motion.PlayOneShot(rush, refusal == PullRefusal.None ? .28f : .22f);
        }

        private void OnHit(Vector3 point, PlayerAction action)
        {
            traces[Moves + nextHit] = Capture(action, point);
            nextHit = (nextHit + 1) % Hits;
            if (hit == null || Time.unscaledTimeAsDouble < nextHitSound) return;
            nextHitSound = Time.unscaledTimeAsDouble + .045;
            contact.pitch = Heavy(action) ? .86f : Reverse(action) ? 1.09f : 1;
            contact.PlayOneShot(hit, action == PlayerAction.Impact ? .24f : .41f);
        }

        private void LateUpdate()
        {
            if (material == null || machine == null) return;
            vertices.Clear();
            colors.Clear();
            edges.Clear();
            indices.Clear();
            double now = Time.unscaledTimeAsDouble;
            sight = view != null ? view.transform.forward : transform.forward;
            for (int i = 0; i < traces.Length; i++)
            {
                ref Trace e = ref traces[i];
                if (!e.Live) continue;
                // Follow the capsule only while active; leave cancelled trails in world space.
                if (i == current)
                {
                    e.Tip = transform.position;
                    e.Born = now - machine.Elapsed;
                    e.Last = now;
                }
                float t = (float)(now - e.Born);
                if (i >= Moves) e.Live = Scatter(e, t, false);
                else if (e.Action == PlayerAction.Impact) e.Live = Shock(e, t);
                else if (e.Attack != null) e.Live = Sweep(e, t);
                else if (e.Action == PlayerAction.Pull) e.Live = Tether(e, t);
                else e.Live = Wake(e, (float)(now - e.Last) / .14f);
            }
            if (Time.unscaledTime < snapUntil && lastSnap != PullRefusal.None)
                Snap(1 - (snapUntil - Time.unscaledTime) / .22f);
            if (vertices.Count == 0) return;
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, edges);
            mesh.SetTriangles(indices, 0);
            var draw = new RenderParams(material) { layer = gameObject.layer, worldBounds = mesh.bounds };
            Graphics.RenderMesh(draw, mesh, 0, Matrix4x4.identity);
        }

        private bool Sweep(in Trace e, float t)
        {
            float start = e.Attack.hitStart, end = e.Attack.hitEnd;
            float fade = Mathf.Clamp01((t - end) / .16f);
            if (fade >= 1) return false;
            // The leading edge crosses forward as the active window opens.
            float head = t < start ? .46f * Mathf.InverseLerp(Mathf.Max(0, start - .055f), start, t)
                                   : .46f + .54f * Mathf.InverseLerp(start, end, t) + .04f * fade;
            if (head <= 0) return true;
            float tail = Mathf.Max(0, head - .84f) + .74f * fade * fade;
            float sign = Reverse(e.Action) ? -1 : 1;
            bool rise = e.Action == PlayerAction.Launcher, heavy = Heavy(e.Action);
            float slope = heavy ? -.43f : Reverse(e.Action) ? -.065f : .27f;
            float reach = e.Attack.reach + e.Attack.radius * (heavy ? .62f : .5f);
            Vector3 pivot = e.Tip + e.Facing * (rise
                ? new Vector3(.36f, height * .65f, .4f)
                : new Vector3(0, height * .56f, .12f));
            for (int i = 0; i <= 36; i++)
            {
                float u = i / 36f;
                float angle = (Mathf.Lerp(tail, head, u) - .5f) * (heavy ? 3.48f : 2.95f);
                float x = Mathf.Sin(angle), z = Mathf.Cos(angle);
                Vector3 radial = rise ? new Vector3(.27f * x + .16f * z, .63f * x, .86f * z) :
                    new Vector3(sign * x, slope * x, z);
                Vector3 p = pivot + e.Facing * radial * reach;
                float taper = 2 * Mathf.Sqrt(u * (1 - u)) * (.55f + .7f * u);
                Vector3 w = e.Facing * (radial + (rise ? Vector3.right : Vector3.up) * .56f) * taper;
                float glow = (.16f + .84f * u) * Mathf.Clamp01(head * 4) * (1 - fade);
                int stride = i == 0 ? 0 : 10;
                Band(p - w * (.33f + .14f * u), w * .023f, Ice, glow * .55f, stride);
                Band(p - w * .21f, w * .37f, Ice, glow * .29f, stride);
                Band(p - w * .075f, w * .11f, Ice, glow, stride);
                Band(p, w * .061f, Gold, glow, stride);
                Band(p + w * .16f, w * .026f, Violet, glow * .65f, stride);
            }
            return true;
        }

        private bool Tether(in Trace e, float t)
        {
            if (machine == null || machine.State != PlayerAction.Pull) return t < .12f;
            Vector3 from = transform.position + Vector3.up * (height * .62f) + transform.right * -.18f;
            Vector3 to = player.PullPoint + Vector3.up * 1.05f;
            Vector3 delta = to - from;
            float length = delta.magnitude;
            if (length < .05f) return true;
            Vector3 dir = delta / length;
            Vector3 side = Vector3.Cross(sight, dir);
            if (side.sqrMagnitude < 1e-5f) side = transform.right;
            side.Normalize();
            int ticks = Mathf.Clamp(Mathf.RoundToInt(length * 3.2f), 6, 28);
            float slide = Mathf.Repeat(t * 4.4f, 1f);
            for (int i = 0; i <= ticks; i++)
            {
                float u = i / (float)ticks;
                Vector3 p = Vector3.Lerp(from, to, u);
                float mark = Mathf.Abs(Mathf.Repeat(u * ticks - slide, 1f) - .5f);
                float glow = (.35f + .65f * (1 - mark * 2)) * Mathf.Clamp01(1.1f - t / Mathf.Max(.12f, player.Tuning.pullDuration));
                int stride = i == 0 ? 0 : 6;
                Band(p, side * .035f, Ice, glow, stride);
                Band(p + Vector3.up * .02f, side * .012f, Gold, glow * .8f, stride);
            }
            return true;
        }

        private void Snap(float t)
        {
            float glow = 1 - Mathf.Clamp01(t);
            Vector3 origin = transform.position + Vector3.up * (height * .6f) + transform.forward * .7f;
            for (int i = 0; i < 10; i++)
            {
                float a = i * .63f;
                Vector3 dir = transform.rotation * new Vector3(Mathf.Cos(a), .2f + .15f * (i % 3), Mathf.Sin(a));
                Vector3 p = origin + dir * (.12f + t * .55f);
                Shard(p, dir * (.18f * glow), .03f, lastSnap == PullRefusal.Anchored ? Gold : Ice, glow);
            }
        }

        private bool Wake(in Trace e, float fade)
        {
            if (fade >= 1) return false;
            bool plunge = e.Action == PlayerAction.Plunge, dodge = e.Action == PlayerAction.Dodge;
            float distance = Vector3.Distance(e.Origin, e.Tip);
            if (distance < .05f) return true;
            float length = Mathf.Min(1, 2.2f / distance) * (1 - fade);
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i <= 12; i++)
            {
                float u = i / 12f, bell = Mathf.Sin(Mathf.PI * u);
                Vector3 p = Vector3.Lerp(e.Origin, e.Tip, 1 - length * (1 - u));
                p += e.Facing * new Vector3(side * (.31f + bell * (dodge ? .32f : .12f)),
                    height * (.34f + side * .09f + bell * (dodge ? .32f : .12f)), plunge ? .23f : 0);
                Vector3 w = e.Facing * (plunge ? Vector3.right : new Vector3(side * .55f, 1, 0)) * bell;
                int stride = i == 0 ? 0 : 6;
                Band(p - w * .18f, w * .02f, dodge ? Ice : Gold, .51f * (1 - fade), stride);
                Band(p, w * .155f, dodge ? Violet : Ice, .37f * (1 - fade), stride);
                Band(p + w * .044f, w * .036f, plunge ? Gold : Ice, .88f * (1 - fade), stride);
            }
            return true;
        }

        private bool Shock(in Trace e, float t)
        {
            float glow = 1 - t / .4f;
            if (glow <= 0) return false;
            float expand = 1 - Mathf.Clamp01(t / (e.Attack.hitEnd * 2));
            float radius = Mathf.Lerp(e.Attack.radius, .18f, expand * expand * expand);
            for (int i = 0; i <= 64; i++)
            {
                float a = i * Mathf.PI / 32;
                Vector3 ray = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                Vector3 p = e.Origin + ray * radius + Vector3.up * .095f;
                Vector3 w = ray + Vector3.up * .36f;
                int stride = i == 0 ? 0 : 6;
                Band(p - ray * .08f, w * .21f, Ice, .45f * glow, stride);
                Band(p, w * .037f, Gold, glow, stride);
                Band(p - ray * (radius * .18f), w * .03f, Violet, glow, i % 4 == 1 ? 0 : stride);
            }
            Scatter(e, t, true);
            return true;
        }

        private bool Scatter(in Trace e, float t, bool ground)
        {
            if (t >= .38f) return false;
            Vector3 origin = e.Origin + (ground ? Vector3.up * .09f : Vector3.zero);
            float sign = Reverse(e.Action) ? -1 : 1;
            float tilt = e.Action == PlayerAction.Launcher ? 1.57f : Heavy(e.Action) ? -.45f : .26f;
            if (!ground && t < .105f)
            {
                float hot = 1 - t / .105f;
                Shard(origin, e.Facing * new Vector3(sign * 1.4f, .34f, 0) * hot, .14f, Gold, hot);
                Shard(origin, e.Facing * new Vector3(-sign * .17f, .78f, 0) * hot, .095f, Ice, hot);
            }
            // Deterministic low-discrepancy samples, without touching the gameplay RNG.
            for (int i = 0; i < (ground ? 26 : 19); i++)
            {
                float u = Mathf.Repeat(.75488f * i + .27f, 1), v = Mathf.Repeat(.56984f * i + .42f, 1);
                float life = 1 - t / ((ground ? .2f : .16f) + .18f * u);
                if (life <= 0) continue;
                float a = ground ? i * 2.4f : tilt + (v - .5f) * 2.6f + (i % 4 == 0 ? Mathf.PI : 0);
                Vector3 dir = ground ? new Vector3(Mathf.Cos(a), .2f + .73f * v, Mathf.Sin(a)) :
                    e.Facing * new Vector3(sign * Mathf.Cos(a), Mathf.Sin(a), .42f - u);
                float range = ground ? .74f + u * 1.38f : .55f + u * 1.03f;
                Vector3 p = origin + dir * (.16f + range * (1 - life * life * life)) - Vector3.up * (t * t * 9);
                bool crystal = i % 3 == 0;
                Shard(p, dir * (life * (crystal ? .24f : .55f)), crystal ? .065f : .028f,
                      crystal ? Ice : i % 2 == 0 ? Gold : Ember, life);
            }
            return true;
        }

        private void Shard(Vector3 p, Vector3 line, float width, Color tint, float glow)
        {
            Vector3 side = Vector3.Cross(sight, line).normalized * (width * glow);
            Band(p - line * .6f, Vector3.zero, tint, 0, 0);
            Band(p, side, tint, glow, 2);
            Band(p + line * .4f, Vector3.zero, tint, 0, 2);
        }

        // Each sample adds a pair of vertices. Stride reaches back to the same interleaved band.
        private void Band(Vector3 p, Vector3 width, Color tint, float glow, int stride)
        {
            int n = vertices.Count;
            vertices.Add(p - width);
            vertices.Add(p + width);
            bool tip = width.sqrMagnitude < .0000001f;
            edges.Add(tip ? Vector2.zero : Vector2.left);
            edges.Add(tip ? Vector2.zero : Vector2.right);
            tint.a = glow;
            colors.Add(tint);
            colors.Add(tint);
            if (stride == 0) return;
            int a = n - stride;
            indices.Add(a); indices.Add(a + 1); indices.Add(n);
            indices.Add(n); indices.Add(a + 1); indices.Add(n + 1);
        }
    }
}
