using System;
using System.Collections.Generic;
using Chronoblade.Timing;
using NUnit.Framework;

namespace Chronoblade.Tests
{
    public class TimeManagerTests
    {
        private sealed class Probe : ITimeAffected
        {
            public bool IsStopImmune { get; set; }
            public readonly List<float> Ticks = new List<float>();
            public Action<float> OnTick;
            public void Tick(float deltaSeconds)
            {
                Ticks.Add(deltaSeconds);
                OnTick?.Invoke(deltaSeconds);
            }
        }

        [Test]
        public void StopFreezesEnemyProjectileAndEnvironmentOnly()
        {
            var manager = new TimeManager();
            var player = new Probe();
            var enemy = new Probe();
            var projectile = new Probe();
            var mechanism = new Probe();
            var ui = new Probe();
            manager.Register(player, TimeDomain.Player);
            manager.Register(enemy, TimeDomain.Enemy);
            manager.Register(projectile, TimeDomain.Projectile);
            manager.Register(mechanism, TimeDomain.Environment);
            manager.Register(ui, TimeDomain.UI);

            manager.Advance(0.25f);
            Assert.That(manager.TryStop(2f), Is.True);
            manager.Advance(0.5f);

            Assert.That(player.Ticks, Is.EqualTo(new[] { 0.25f, 0.5f }));
            Assert.That(ui.Ticks, Is.EqualTo(new[] { 0.25f, 0.5f }));
            Assert.That(enemy.Ticks, Is.EqualTo(new[] { 0.25f }));
            Assert.That(projectile.Ticks, Is.EqualTo(new[] { 0.25f }));
            Assert.That(mechanism.Ticks, Is.EqualTo(new[] { 0.25f }));
            Assert.That(manager.Clock.LocalSeconds, Is.EqualTo(0.25));
            Assert.That(manager.Clock.RealSeconds, Is.EqualTo(0.75));
        }

        [Test]
        public void StopImmuneEnemyKeepsItsDomainScale()
        {
            var manager = new TimeManager();
            var anchor = new Probe { IsStopImmune = true };
            manager.Register(anchor, TimeDomain.Enemy);
            manager.SetDomainScale(TimeDomain.Enemy, 0.5f);
            manager.TryStop(1f);
            manager.Advance(0.4f);
            Assert.That(anchor.Ticks, Is.EqualTo(new[] { 0.2f }));
        }

        [Test]
        public void SetDomainScaleChangesOnlyThatDomain()
        {
            var manager = new TimeManager();
            var player = new Probe();
            var enemy = new Probe();
            manager.Register(player, TimeDomain.Player);
            manager.Register(enemy, TimeDomain.Enemy);
            manager.SetDomainScale(TimeDomain.Player, 1.25f);
            manager.SetDomainScale(TimeDomain.Enemy, 0.5f);
            manager.Advance(0.4f);

            Assert.That(player.Ticks, Is.EqualTo(new[] { 0.5f }));
            Assert.That(enemy.Ticks, Is.EqualTo(new[] { 0.2f }));
            Assert.That(manager.GetDomainScale(TimeDomain.UI), Is.EqualTo(1f));
        }

        [Test]
        public void UnregisterStopsTicksAndRegisterRejectsDuplicates()
        {
            var manager = new TimeManager();
            var enemy = new Probe();
            manager.Register(enemy, TimeDomain.Enemy);
            Assert.Throws<InvalidOperationException>(() => manager.Register(enemy, TimeDomain.Enemy));
            manager.Advance(0.1f);
            manager.Unregister(enemy);
            manager.Unregister(enemy);
            manager.Advance(0.2f);

            Assert.That(enemy.Ticks, Is.EqualTo(new[] { 0.1f }));
            Assert.That(manager.RegisteredCount, Is.EqualTo(0));
            manager.Register(enemy, TimeDomain.Projectile);
            manager.Advance(0.3f);
            Assert.That(enemy.Ticks, Is.EqualTo(new[] { 0.1f, 0.3f }));
        }

        [Test]
        public void UnregisterDuringTickDoesNotSkipTheNextTarget()
        {
            var manager = new TimeManager();
            var first = new Probe();
            var second = new Probe();
            first.OnTick = _ => manager.Unregister(first);
            manager.Register(first, TimeDomain.Enemy);
            manager.Register(second, TimeDomain.Projectile);
            manager.Advance(0.2f);

            Assert.That(first.Ticks, Is.EqualTo(new[] { 0.2f }));
            Assert.That(second.Ticks, Is.EqualTo(new[] { 0.2f }));
            Assert.That(manager.RegisteredCount, Is.EqualTo(1));
        }

        [Test]
        public void MidFrameResumeAdvancesOnlyTheUnfrozenTail()
        {
            var manager = new TimeManager();
            var enemy = new Probe();
            var player = new Probe();
            manager.Register(enemy, TimeDomain.Enemy);
            manager.Register(player, TimeDomain.Player);
            manager.TryStop(1f);
            manager.Advance(0.75f);
            manager.Advance(0.5f);

            Assert.That(enemy.Ticks, Is.EqualTo(new[] { 0.25f }));
            Assert.That(player.Ticks, Is.EqualTo(new[] { 0.75f, 0.5f }));
            Assert.That(manager.IsStopped, Is.False);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        public void RegisteredDomainsStayConsistentAcrossFrameRates(int fps)
        {
            var manager = new TimeManager();
            var enemy = new Probe();
            var player = new Probe();
            manager.Register(enemy, TimeDomain.Enemy);
            manager.Register(player, TimeDomain.Player);
            manager.TryStop(3f);
            float step = 1f / fps;
            for (int i = 0; i < 5 * fps; i++)
                manager.Advance(step);

            Assert.That(manager.Clock.RealSeconds, Is.EqualTo(5).Within(0.000001));
            Assert.That(manager.Clock.LocalSeconds, Is.EqualTo(2).Within(0.000001));
            Assert.That(player.Ticks.Count, Is.EqualTo(5 * fps));
            // A 1/fps step is not always exact, so the expiry frame may contribute a short tail.
            Assert.That(enemy.Ticks.Count, Is.InRange(2 * fps, 2 * fps + 1));
            float playerSum = 0f;
            float enemySum = 0f;
            for (int i = 0; i < player.Ticks.Count; i++) playerSum += player.Ticks[i];
            for (int i = 0; i < enemy.Ticks.Count; i++) enemySum += enemy.Ticks[i];
            Assert.That(playerSum, Is.EqualTo(5f).Within(0.001f));
            Assert.That(enemySum, Is.EqualTo(2f).Within(0.001f));
        }

        [Test]
        public void InvalidScaleAndNullTargetsAreRejected()
        {
            var manager = new TimeManager();
            Assert.Throws<ArgumentNullException>(() => manager.Register(null, TimeDomain.Enemy));
            Assert.Throws<ArgumentNullException>(() => manager.Unregister(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => manager.SetDomainScale(TimeDomain.Enemy, -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => manager.SetDomainScale(TimeDomain.Enemy, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => manager.Advance(-1f));
            Assert.That(manager.GetDomainScale(TimeDomain.Enemy), Is.EqualTo(1f));
        }
    }
}
