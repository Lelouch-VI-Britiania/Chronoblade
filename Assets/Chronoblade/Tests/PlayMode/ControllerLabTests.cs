using System.Collections;
using System.Collections.Generic;
using Chronoblade.CombatSystem;
using Chronoblade.Lab;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Chronoblade.Tests
{
    public class ControllerLabTests
    {
        [UnityTest]
        public IEnumerator HeldKeysAndLeftStickActuallyDisplaceThePlayerCapsule()
        {
            yield return SceneManager.LoadSceneAsync("ControllerLab");
            yield return null;
            var player = GameObject.FindWithTag("Player").GetComponent<PlayerController>();
            Assert.That(player.GetComponentInChildren<CharacterView>(), Is.Not.Null);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                var from = player.transform.position;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                yield return new WaitForSecondsRealtime(.4f);
                Assert.That(player.transform.position.z, Is.GreaterThan(from.z + 1));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                from = player.transform.position;
                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.right });
                yield return new WaitForSecondsRealtime(.3f);
                Assert.That(player.transform.position.x, Is.GreaterThan(from.x + .8f));
                Assert.That(player.GetComponent<CharacterController>().isGrounded, Is.True);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(pad);
            }
        }

        [UnityTest]
        public IEnumerator PrefabCompletesEightDistinctHitsAndReturnsToFloor()
        {
            yield return SceneManager.LoadSceneAsync("ControllerLab");
            yield return null;
            var controller = GameObject.FindWithTag("Player").GetComponent<PlayerController>();
            var target = GameObject.Find("Practice Target").GetComponent<PracticeTarget>();
            var machine = controller.Machine;
            Assert.That(machine.State, Is.EqualTo(PlayerAction.Grounded));
            Assert.That(controller.GetComponentInChildren<MeshFilter>().sharedMesh, Is.Not.Null);
            Assert.That(controller.Tuning.inputBuffer, Is.EqualTo(.15f));
            var states = new List<PlayerAction>();
            machine.Entered += states.Add;

            double start = InputState.currentTime + .05;
            machine.Enqueue(PlayerCommand.Light, start + .01);
            machine.Enqueue(PlayerCommand.Light, start + .10);
            machine.Enqueue(PlayerCommand.Light, start + .28);
            machine.Enqueue(PlayerCommand.Vertical, start + .64);
            machine.Enqueue(PlayerCommand.Jump, start + .82);
            machine.Enqueue(PlayerCommand.Light, start + 1.01);
            machine.Enqueue(PlayerCommand.Light, start + 1.10);
            machine.Enqueue(PlayerCommand.Light, start + 1.27);
            machine.Enqueue(PlayerCommand.Vertical, start + 1.51);
            yield return new WaitForSecondsRealtime(2.7f);
            machine.Entered -= states.Add;

            Assert.That(states, Is.EqualTo(new[] {
                PlayerAction.Ground1, PlayerAction.Ground2, PlayerAction.Ground3, PlayerAction.Launcher,
                PlayerAction.Airborne, PlayerAction.Air1, PlayerAction.Air2, PlayerAction.Air3,
                PlayerAction.Plunge, PlayerAction.Impact, PlayerAction.Grounded
            }));
            Assert.That(target.Hits, Is.EqualTo(8), "Each move can hit the same target only once.");
            Assert.That(target.Damage, Is.EqualTo(112));
            Assert.That(target.LastHit, Is.EqualTo(PlayerAction.Impact));
            Assert.That(controller.GetComponent<CharacterController>().isGrounded, Is.True);
        }

        [UnityTest]
        public IEnumerator FastMouseTapCanBeDodgeCancelledAndGamepadCanJump()
        {
            yield return SceneManager.LoadSceneAsync("ControllerLab");
            yield return null;
            var player = GameObject.FindWithTag("Player").GetComponent<PlayerController>();
            var m = player.Machine;
            var mouse = InputSystem.AddDevice<Mouse>();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var gamepad = InputSystem.AddDevice<Gamepad>();
            try
            {
                // A press and release in the same input update must still start one attack.
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return AwaitState(m, PlayerAction.Ground1);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return AwaitState(m, PlayerAction.Dodge);
                yield return new WaitForSecondsRealtime(.05f);
                Assert.That(m.Invulnerable, Is.True);
                Assert.That(player.TryHit(PlayerAction.Ground1, 5), Is.False);
                yield return AwaitState(m, PlayerAction.Grounded);
                Assert.That(player.TryHit(PlayerAction.Ground1, 5), Is.True);

                InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(GamepadButton.South));
                yield return AwaitState(m, PlayerAction.Airborne);
            }
            finally
            {
                InputSystem.RemoveDevice(gamepad);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
            }
        }

        private static IEnumerator AwaitState(PlayerMachine machine, PlayerAction desired)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 1;
            while (machine.State != desired && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            Assert.That(machine.State, Is.EqualTo(desired));
        }
    }
}
