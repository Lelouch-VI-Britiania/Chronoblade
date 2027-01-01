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
        private CharacterController motor;
        private PlayerInputReader input;
        private Transform view;
        private Vector3 direction;
        private Vector3 committedDirection;
        private Hurtbox hurtbox;

        public PlayerMachine Machine { get; private set; }
        public CharacterProfile Character => character;
        public PlayerTuning Tuning => character.controllerConfig.tuning;
        public Transform NearbyTarget { get; set; }
        public float OutgoingScale { get; set; } = 1f;
        public Hurtbox Hurtbox => hurtbox;
        public bool AbsorbedByDodge { get; private set; }
        public Vector3 LastPlanarVelocity { get; private set; }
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
            Machine = new PlayerMachine(Tuning, this, InputState.currentTime, motor.isGrounded);
            Machine.Entered += CommitDirection;
            input = new PlayerInputReader(controls, Machine.Enqueue);
        }

        private void OnDisable()
        {
            input?.Dispose();
            input = null;
            if (Machine != null) Machine.Entered -= CommitDirection;
        }

        private void OnApplicationFocus(bool focused) => Machine?.ResyncClock(InputState.currentTime);

        private void Update()
        {
            direction = input.Direction(view);
            Vector3 before = transform.position;
            Machine.AdvanceTo(InputState.currentTime);
            Vector3 delta = transform.position - before;
            delta.y = 0;
            LastPlanarVelocity = delta / Mathf.Max(Time.unscaledDeltaTime, 1e-4f);
        }

        public void SetTempo(float actionScale, float moveScale, float incomingScale) =>
            Machine?.SetTempo(actionScale, moveScale, incomingScale);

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
            if (Machine.Attack != null && NearbyTarget != null)
            {
                Vector3 toward = Vector3.ProjectOnPlane(NearbyTarget.position - transform.position, Vector3.up);
                if (toward.sqrMagnitude > .01f && toward.sqrMagnitude < 9f) aim = toward;
            }
            if (aim.sqrMagnitude > 0) transform.forward = aim.normalized;
            bool backstep = action == PlayerAction.Dodge && direction.sqrMagnitude == 0;
            committedDirection = backstep ? -transform.forward : transform.forward;
        }

        Contact IPlayerBody.Move(PlayerAction action, float travel, float vertical)
        {
            bool free = action == PlayerAction.Grounded || action == PlayerAction.Airborne;
            if (free && direction.sqrMagnitude > 0) transform.forward = direction.normalized;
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
    }
}
