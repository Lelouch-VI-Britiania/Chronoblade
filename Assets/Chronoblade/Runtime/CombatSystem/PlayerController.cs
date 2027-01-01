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
    }

    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public sealed class PlayerController : MonoBehaviour, IPlayerBody, IHitTarget
    {
        [SerializeField] private PlayerConfig config;
        [SerializeField] private InputActionAsset controls;
        [SerializeField] private LayerMask hitLayers = ~0;

        private readonly Collider[] overlaps = new Collider[32];
        private readonly HashSet<IHitTarget> struck = new HashSet<IHitTarget>();
        private CharacterController motor;
        private PlayerInputReader input;
        private Transform view;
        private Vector3 direction;
        private Vector3 committedDirection;

        public PlayerMachine Machine { get; private set; }
        public PlayerTuning Tuning => config.tuning;

        private void OnEnable()
        {
            if (config == null || controls == null || Tuning == null || !Tuning.Valid)
            {
                Debug.LogError("PlayerController 需要有效的 PlayerConfig 和 Gameplay 输入映射。", this);
                enabled = false;
                return;
            }

            motor = GetComponent<CharacterController>();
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
            Machine.AdvanceTo(InputState.currentTime);
        }

        private void CommitDirection(PlayerAction action)
        {
            struck.Clear();
            if (direction.sqrMagnitude > 0) transform.forward = direction.normalized;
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
                IHitTarget target = overlaps[i].GetComponentInParent<IHitTarget>();
                if (target == null || ReferenceEquals(target, this) || !struck.Add(target)) continue;
                connected |= target.TryHit(action, attack.damage);
            }
            return connected;
        }

        public bool TryHit(PlayerAction action, int damage) =>
            isActiveAndEnabled && Machine.TryTakeDamage(damage);
    }
}
