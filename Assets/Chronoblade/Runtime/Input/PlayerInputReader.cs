using System;
using Chronoblade.CombatSystem;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chronoblade.Controls
{
    internal sealed class PlayerInputReader : IDisposable
    {
        private readonly InputActionMap map;
        private readonly InputAction move;
        private readonly Action<PlayerCommand, double> submit;

        public PlayerInputReader(InputActionAsset controls, Action<PlayerCommand, double> submit)
        {
            this.submit = submit;
            map = controls.FindActionMap("Gameplay", true).Clone();
            move = map.FindAction("Move", true);
            Bind("LightAttack", PlayerCommand.Light);
            Bind("VerticalAttack", PlayerCommand.Vertical);
            Bind("Jump", PlayerCommand.Jump);
            Bind("Dodge", PlayerCommand.Dodge);
            Bind("Dash", PlayerCommand.Dash);
            map.Enable();
        }

        private void Bind(string name, PlayerCommand command)
        {
            // Preserve all press edges, including multiple presses between two renders.
            map.FindAction(name, true).performed += context => submit(command, context.time);
        }

        public Vector3 Direction(Transform camera)
        {
            Vector2 stick = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1);
            float yaw = camera == null ? 0 : camera.eulerAngles.y;
            return Quaternion.Euler(0, yaw, 0) * new Vector3(stick.x, 0, stick.y);
        }

        public void Dispose()
        {
            map.Disable();
            map.Dispose();
        }
    }
}
