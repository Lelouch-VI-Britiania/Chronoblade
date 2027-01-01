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
        private bool pullTriggerHeld;

        public PlayerInputReader(InputActionAsset controls, Action<PlayerCommand, double> submit)
        {
            this.submit = submit;
            InputActionMap source = controls == null ? null : controls.FindActionMap("Gameplay");
            if (source == null)
                Debug.LogWarning("Gameplay 输入映射未加载，使用默认键鼠和手柄。");
            map = source?.Clone() ?? new InputActionMap("Gameplay");
            move = map.FindAction("Move");
            Bind("LightAttack", PlayerCommand.Light, "<Mouse>/leftButton", "<Gamepad>/buttonWest");
            Bind("VerticalAttack", PlayerCommand.Vertical, "<Mouse>/rightButton", "<Gamepad>/buttonNorth");
            AddKey("LightAttack", "<Keyboard>/j");
            AddKey("VerticalAttack", "<Keyboard>/k");
            Bind("Jump", PlayerCommand.Jump, "<Keyboard>/space", "<Gamepad>/buttonSouth");
            Bind("Dodge", PlayerCommand.Dodge, "<Keyboard>/leftShift", "<Gamepad>/buttonEast");
            Bind("Dash", PlayerCommand.Dash, "<Keyboard>/leftCtrl", "<Gamepad>/leftStickPress");
            Bind("Pull", PlayerCommand.Pull, "<Keyboard>/e", "<Gamepad>/rightTrigger");
            StripTrigger(map.FindAction("Pull"));
            map.Enable();
        }

        // Right trigger uses the documented 0.55 / 0.35 hysteresis and does not repeat while held.
        public void PollPull(double time)
        {
            Gamepad pad = Gamepad.current;
            float trigger = pad == null ? 0 : pad.rightTrigger.ReadValue();
            if (!pullTriggerHeld && trigger >= 0.55f)
            {
                pullTriggerHeld = true;
                submit(PlayerCommand.Pull, time);
            }
            else if (pullTriggerHeld && trigger <= 0.35f)
                pullTriggerHeld = false;
        }

        private static void StripTrigger(InputAction action)
        {
            if (action == null) return;
            for (int i = action.bindings.Count - 1; i >= 0; i--)
                if (action.bindings[i].path == "<Gamepad>/rightTrigger")
                    action.ChangeBinding(i).Erase();
        }

        private void Bind(string name, PlayerCommand command, string key, string pad)
        {
            var action = map.FindAction(name);
            if (action == null)
            {
                action = map.AddAction(name, InputActionType.Button, key);
                action.AddBinding(pad);
            }
            // Preserve all press edges, including multiple presses between two renders.
            action.performed += context => submit(command, context.time);
        }

        private void AddKey(string name, string key)
        {
            var action = map.FindAction(name);
            if (action == null) return;
            foreach (var binding in action.bindings)
                if (binding.path == key) return;
            action.AddBinding(key);
        }

        public Vector3 Direction(Transform camera)
        {
            Vector2 stick = move?.ReadValue<Vector2>() ?? Vector2.zero;
            // The independent device path also works when the input asset fails to
            // resolve after import. Never sum both paths (which would double speed).
            if (stick == Vector2.zero)
            {
                Keyboard keys = Keyboard.current;
                if (keys != null)
                {
                    stick = new Vector2(keys.dKey.ReadValue() - keys.aKey.ReadValue(),
                                        keys.wKey.ReadValue() - keys.sKey.ReadValue());
                    if (stick == Vector2.zero)
                        stick = new Vector2(keys.rightArrowKey.ReadValue() - keys.leftArrowKey.ReadValue(),
                                            keys.upArrowKey.ReadValue() - keys.downArrowKey.ReadValue());
                }
                if (stick == Vector2.zero && Gamepad.current != null)
                    stick = Gamepad.current.leftStick.ReadValue();
            }
            stick = Vector2.ClampMagnitude(stick, 1);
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
