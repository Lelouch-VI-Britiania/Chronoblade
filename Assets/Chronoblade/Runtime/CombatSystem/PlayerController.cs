using System.Collections.Generic;
using Chronoblade.Controls;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Chronoblade.CombatSystem
{
    public interface IHitTarget
    {
        bool TryHit(PlayerAction action, int damage);
        bool TryHit(PlayerAction action, int damage, float hitstun);
    }

    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public sealed class PlayerController : MonoBehaviour, IPlayerBody, IHitTarget
    {
        [SerializeField] private CharacterProfile character;
        [SerializeField] private InputActionAsset controls;
        [SerializeField] private LayerMask hitLayers = ~0;

        private readonly Collider[] overlaps = new Collider[32];
        private readonly HashSet<IHitTarget> struck = new HashSet<IHitTarget>();
        private readonly PullCandidate[] candidates = new PullCandidate[32];
        private readonly IPullable[] bodies = new IPullable[32];
        private CharacterController motor;
        private PlayerInputReader input;
        private Transform view;
        private Vector3 direction;
        private Vector3 committedDirection;
        private Hurtbox hurtbox;
        private IPullable pulled;
        private Vector3 pullFrom, pullTo, pullFacing;
        private float pullNoticeUntil;
        private float hitstop;
        private double frozen;

        public PlayerMachine Machine { get; private set; }
        public CharacterProfile Character => character;
        public PlayerTuning Tuning => character.controllerConfig.tuning;
        public Transform NearbyTarget { get; set; }
        public float OutgoingScale { get; set; } = 1f;
        public Hurtbox Hurtbox => hurtbox;
        public bool AbsorbedByDodge { get; private set; }
        public Vector3 LastPlanarVelocity { get; private set; }
        public Transform LockedTarget { get; set; }
        public PullRefusal LastPull { get; private set; }
        public bool HasPullNotice => Time.unscaledTime < pullNoticeUntil;
        public bool Pulling => pulled != null && Machine != null && Machine.State == PlayerAction.Pull;
        public Vector3 PullPoint => pulled != null ? pulled.PullPosition : transform.position + transform.forward * 1.2f;
        public float HitstopLeft => hitstop;
        public bool Locked => LockedTarget != null;
        public event System.Action<Vector3, PlayerAction> HitConfirmed;
        public event System.Action<Vector3, IHitTarget, PlayerAction, int, int> HitLanded;
        public event System.Action<int> Harmed;

        private void OnEnable()
        {
            if (character == null || character.controllerConfig == null || Tuning == null || !Tuning.Valid)
            {
                Debug.LogError("PlayerController 需要配置可用角色与动作参数。", this);
                enabled = false;
                return;
            }

            motor = GetComponent<CharacterController>();
            motor.height = character.height;
            motor.radius = character.radius;
            motor.center = Vector3.up * (character.height * .5f);
            hurtbox = GetComponent<Hurtbox>() ?? GetComponentInChildren<Hurtbox>();
            Camera main = Camera.main;
            view = main == null ? null : main.transform;
            motor.Move(Vector3.down * .03f);
            frozen = 0;
            hitstop = 0;
            Machine = new PlayerMachine(Tuning, this, InputState.currentTime, motor.isGrounded);
            Machine.Entered += CommitDirection;
            input = new PlayerInputReader(controls, (command, time) => Machine.Enqueue(command, time - frozen));
            HitLanded += OnLanded;
            Harmed += OnHarmed;
        }

        private void OnDisable()
        {
            input?.Dispose();
            input = null;
            if (Machine != null) Machine.Entered -= CommitDirection;
            HitLanded -= OnLanded;
            Harmed -= OnHarmed;
            EndPull();
        }

        private void OnApplicationFocus(bool focused)
        {
            frozen = 0;
            hitstop = 0;
            Machine?.ResyncClock(InputState.currentTime);
        }

        private void Update()
        {
            direction = input.Direction(view);
            Vector3 before = transform.position;
            float dt = Time.unscaledDeltaTime;
            if (hitstop > 0f)
            {
                hitstop = Mathf.Max(0f, hitstop - dt);
                frozen += dt;
            }
            double now = InputState.currentTime - frozen;
            input.PollPull(now);
            Machine.AdvanceTo(now);
            Vector3 delta = transform.position - before;
            delta.y = 0;
            LastPlanarVelocity = delta / Mathf.Max(Time.unscaledDeltaTime, 1e-4f);
        }

        public void SetTempo(float actionScale, float moveScale, float incomingScale) =>
            Machine?.SetTempo(actionScale, moveScale, incomingScale);

        private void OnLanded(Vector3 point, IHitTarget target, PlayerAction action, int damage, int attackSerial)
        {
            float hold = action == PlayerAction.Impact || action == PlayerAction.Ground3 || action == PlayerAction.Air3
                ? .072f
                : action == PlayerAction.Launcher || action == PlayerAction.Ground2 || action == PlayerAction.Air2
                    ? .052f
                    : .038f;
            hitstop = Mathf.Max(hitstop, hold);
        }

        private void OnHarmed(int damage) => hitstop = Mathf.Max(hitstop, .04f);

        public bool RestorePose(Vector3 position, float yaw, int health, float verticalSpeed, bool grounded)
        {
            if (Machine == null || motor == null) return false;
            motor.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            motor.enabled = true;
            LastPlanarVelocity = Vector3.zero;
            return Machine.TryRestore(health, verticalSpeed, grounded);
        }

        private void CommitDirection(PlayerAction action)
        {
            struck.Clear();
            Vector3 aim = direction;
            if (action == PlayerAction.Pull && pullFacing.sqrMagnitude > .01f) aim = pullFacing;
            else
            {
                Transform aimTarget = LockedTarget != null ? LockedTarget : NearbyTarget;
                if (Machine.Attack != null && aimTarget != null)
                {
                    Vector3 toward = Vector3.ProjectOnPlane(aimTarget.position - transform.position, Vector3.up);
                    float limit = LockedTarget != null ? 196f : 16f;
                    if (toward.sqrMagnitude > .01f && toward.sqrMagnitude < limit) aim = toward;
                }
            }
            if (aim.sqrMagnitude > 0) transform.forward = aim.normalized;
            bool backstep = action == PlayerAction.Dodge && direction.sqrMagnitude == 0;
            committedDirection = backstep ? -transform.forward : transform.forward;
        }

        Contact IPlayerBody.Move(PlayerAction action, float travel, float vertical)
        {
            bool free = action == PlayerAction.Grounded || action == PlayerAction.Airborne;
            if (free && LockedTarget != null)
            {
                Vector3 toward = Vector3.ProjectOnPlane(LockedTarget.position - transform.position, Vector3.up);
                if (toward.sqrMagnitude > .01f) transform.forward = toward.normalized;
            }
            else if (free && direction.sqrMagnitude > 0) transform.forward = direction.normalized;
            Vector3 heading = free ? direction : committedDirection;
            CollisionFlags flags = motor.Move(heading * travel + Vector3.up * vertical);
            if ((flags & CollisionFlags.Below) != 0) return Contact.Floor;
            return (flags & CollisionFlags.Above) != 0 ? Contact.Ceiling : Contact.None;
        }

        bool IPlayerBody.Sweep(PlayerAction action, AttackSpec attack)
        {
            Vector3 center = transform.position + motor.center + transform.forward * attack.reach;
            int count = Physics.OverlapSphereNonAlloc(center, attack.radius, overlaps, hitLayers,
                                                      QueryTriggerInteraction.Collide);
            bool connected = false;
            for (int i = 0; i < count; i++)
            {
                IHitTarget target = ResolveTarget(overlaps[i]);
                if (target == null || ReferenceEquals(target, this) || !struck.Add(target)) continue;
                Vector3 contact = overlaps[i].isTrigger
                    ? overlaps[i].bounds.center
                    : overlaps[i].ClosestPoint(center);
                int damage = CombatMath.ScaleDamage(attack.damage, OutgoingScale);
                if (!target.TryHit(action, damage, attack.hitstun)) continue;
                connected = true;
                HitConfirmed?.Invoke(contact, action);
                HitLanded?.Invoke(contact, target, action, damage, Machine.AttackSerial);
            }
            return connected;
        }

        public bool TryHit(PlayerAction action, int damage) =>
            TryHit(action, damage, Tuning != null ? Tuning.hitstun : 0f);

        public bool TryHit(PlayerAction action, int damage, float hitstun)
        {
            AbsorbedByDodge = false;
            if (!isActiveAndEnabled || Machine == null) return false;
            if (hurtbox != null && !hurtbox.Open) return false;
            if (Machine.Invulnerable)
            {
                AbsorbedByDodge = Machine.State == PlayerAction.Dodge;
                return false;
            }

            bool hurt = Machine.TryTakeDamage(damage);
            if (hurt) Harmed?.Invoke(damage);
            return hurt;
        }

        private static IHitTarget ResolveTarget(Collider collider)
        {
            Hurtbox box = collider.GetComponent<Hurtbox>();
            if (box != null) return box.Open ? box.Target : null;

            // A body that already owns a hurtbox is only hittable through that volume.
            if (collider.GetComponentInParent<Hurtbox>() != null) return null;
            return collider.GetComponentInParent<IHitTarget>();
        }

        PullRefusal IPlayerBody.BeginPull()
        {
            EndPull();
            int lockedId = -1;
            int count = CollectPullables(ref lockedId);
            Vector3 facing = transform.forward;
            PullRefusal refusal = PullSelect.Choose(
                transform.position.x, transform.position.z, facing.x, facing.z,
                candidates, count, lockedId, Tuning.pullRange, Tuning.pullMinDot, out int chosen);
            LastPull = refusal;
            pullNoticeUntil = Time.unscaledTime + 1.15f;
            if (refusal != PullRefusal.None) return refusal;

            pulled = bodies[chosen];
            Vector3 toward = Vector3.ProjectOnPlane(pulled.PullPosition - transform.position, Vector3.up);
            pullFacing = toward.sqrMagnitude > .01f ? toward.normalized : transform.forward;
            transform.forward = pullFacing;
            pullFrom = pulled.PullPosition;
            PullReel.Landing(transform.position.x, transform.position.z, pullFacing.x, pullFacing.z,
                pullFrom.x, pullFrom.z, Tuning.pullLand, out float landX, out float landZ);
            pullTo = new Vector3(landX, pullFrom.y, landZ);
            pulled.BeginPull();
            return PullRefusal.None;
        }

        void IPlayerBody.AdvancePull(float elapsed, float duration)
        {
            if (pulled == null || !pulled.Alive)
            {
                EndPull();
                return;
            }
            float t = duration <= 0 ? 1 : Mathf.Clamp01(elapsed / duration);
            PullReel.Step(pullFrom.x, pullFrom.z, pullTo.x, pullTo.z, t, out float x, out float z);
            pulled.MovePull(new Vector3(x, pulled.PullPosition.y, z));
        }

        void IPlayerBody.EndPull() => EndPull();

        private void EndPull()
        {
            if (pulled == null) return;
            pulled.EndPull();
            pulled = null;
        }

        private int CollectPullables(ref int lockedId)
        {
            int found = Physics.OverlapSphereNonAlloc(
                transform.position + Vector3.up, Tuning.pullRange, overlaps, hitLayers,
                QueryTriggerInteraction.Collide);
            int count = 0;
            IPullable locked = LockedTarget == null ? null : LockedTarget.GetComponentInParent<IPullable>();
            for (int i = 0; i < found && count < bodies.Length; i++)
            {
                IPullable body = overlaps[i].GetComponentInParent<IPullable>();
                if (body == null || Contains(count, body)) continue;
                bodies[count] = body;
                Vector3 point = body.PullPosition;
                candidates[count] = new PullCandidate
                {
                    Id = count,
                    X = point.x,
                    Z = point.z,
                    Alive = body.Alive,
                    Anchored = body.Anchored,
                    Boss = body.Boss,
                    Airborne = body.Airborne
                };
                if (locked != null && ReferenceEquals(body, locked)) lockedId = count;
                count++;
            }
            if (locked != null && lockedId < 0) lockedId = int.MaxValue;
            return count;
        }

        private bool Contains(int count, IPullable body)
        {
            for (int i = 0; i < count; i++)
                if (ReferenceEquals(bodies[i], body)) return true;
            return false;
        }
    }
}
