using System.Collections;
using System.Linq;
using Chronoblade.Lab;
using Chronoblade.Timing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Chronoblade.Tests
{
    public class TimeDomainLabTests
    {
        [UnityTest]
        public IEnumerator SpaceStopsOnlyLocalActorsWhileMovementAndCameraRemainLive()
        {
            yield return SceneManager.LoadSceneAsync("TimeDomainLab");
            yield return null;

            var roots = SceneManager.GetActiveScene().GetRootGameObjects();
            var lab = roots.Select(go => go.GetComponent<TimeDomainLab>()).Single(c => c != null);
            var player = roots.Single(go => go.name == "Player").transform;
            var actors = roots.Select(go => go.GetComponent<LabMotion>()).Where(c => c != null).ToArray();
            Assert.That(actors.Length, Is.EqualTo(4));
            Assert.That(lab.Manager.RegisteredCount, Is.EqualTo(4));
            Assert.That(actors.Single(a => a.name == "Soldier").Domain, Is.EqualTo(TimeDomain.Enemy));
            Assert.That(actors.Single(a => a.name == "Projectile").Domain, Is.EqualTo(TimeDomain.Projectile));
            Assert.That(actors.Single(a => a.name == "Sweep Mechanism").Domain, Is.EqualTo(TimeDomain.Environment));
            Assert.That(actors.Single(a => a.IsStopImmune).name, Is.EqualTo("Anchored Soldier"));

            var filters = roots.Select(go => go.GetComponent<MeshFilter>()).Where(c => c != null).ToArray();
            Assert.That(filters.Length, Is.EqualTo(6));
            foreach (var filter in filters)
                Assert.That(filter.sharedMesh, Is.Not.Null, filter.name);
            Assert.That(player.GetComponent<MeshFilter>().sharedMesh.bounds.size.y, Is.InRange(1.8f, 2.1f));

            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                yield return null;
                Assert.That(lab.Clock.IsStopped, Is.True);
                double frozenAt = lab.Clock.LocalSeconds;
                var poses = actors.ToDictionary(a => a, a => a.transform.localToWorldMatrix);
                var position = player.position;
                var rotation = lab.transform.rotation;

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D, Key.E));
                yield return new WaitForSecondsRealtime(0.1f);
                Assert.That(lab.Clock.LocalSeconds, Is.EqualTo(frozenAt));
                Assert.That(player.position, Is.Not.EqualTo(position));
                Assert.That(lab.transform.rotation, Is.Not.EqualTo(rotation));
                foreach (var actor in actors)
                {
                    bool moved = !actor.transform.localToWorldMatrix.Equals(poses[actor]);
                    Assert.That(moved, Is.EqualTo(actor.IsStopImmune), actor.name);
                }

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                yield return null;
                Assert.That(lab.Clock.IsStopped, Is.False);
                yield return new WaitForSecondsRealtime(0.1f);
                Assert.That(lab.Clock.LocalSeconds, Is.GreaterThan(frozenAt));
                foreach (var actor in actors)
                    Assert.That(actor.transform.localToWorldMatrix, Is.Not.EqualTo(poses[actor]), actor.name);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
            }
        }
    }
}
