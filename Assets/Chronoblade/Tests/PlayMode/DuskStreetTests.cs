using System.Collections;
using Chronoblade.CombatSystem;
using Chronoblade.LevelTimeline;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Chronoblade.Tests
{
    public class DuskStreetTests
    {
        [UnityTest]
        public IEnumerator HeldForwardWalksTheRuinedStreetAndStaysGrounded()
        {
            yield return SceneManager.LoadSceneAsync("DuskStreet");
            yield return null;
            var player = GameObject.FindWithTag("Player").GetComponent<PlayerController>();
            var run = Object.FindFirstObjectByType<DistrictRun>();
            Assert.That(run, Is.Not.Null);
            Assert.That(run.Route.Phase, Is.EqualTo(RoutePhase.Approach));
            Assert.That(player.GetComponent<BladeEffects>(), Is.Not.Null);
            Assert.That(player.GetComponentInChildren<CharacterView>(), Is.Not.Null);

            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                float from = player.transform.position.z;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                yield return new WaitForSecondsRealtime(.45f);
                Assert.That(player.transform.position.z, Is.GreaterThan(from + 1.2f));
                Assert.That(player.GetComponent<CharacterController>().isGrounded, Is.True);
                Assert.That(Mathf.Abs(player.transform.position.x), Is.LessThan(6f));
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
            }
        }
    }
}
