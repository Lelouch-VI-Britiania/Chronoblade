using System;
using System.Collections.Generic;
using Chronoblade.Timing;
using NUnit.Framework;

namespace Chronoblade.Tests
{
    public class LocalTimeDomainTests
    {
        private sealed class Probe : ITimeAffected
        {
            public bool IsStopImmune { get; set; }
            public readonly List<float> Ticks = new List<float>();
            public void Tick(float deltaSeconds) => Ticks.Add(deltaSeconds);
        }

        [Test]
        public void ExactStopBoundarySkipsSimulationButNotAnchorsOrOtherDomains()
        {
            var lab = new LocalTimeDomain();
            var other = new LocalTimeDomain();
            var soldier = new Probe();
            var anchor = new Probe { IsStopImmune = true };
            var outside = new Probe();
            var targets = new[] { soldier, anchor };

            lab.Advance(0.25f, targets);
            Assert.That(lab.TryStop(2), Is.True);
            lab.Advance(2, targets);
            other.Advance(2, new[] { outside });

            Assert.That(lab.IsStopped, Is.False);
            Assert.That(lab.LocalSeconds, Is.EqualTo(0.25));
            Assert.That(lab.RealSeconds, Is.EqualTo(2.25));
            Assert.That(soldier.Ticks, Is.EqualTo(new[] { 0.25f }));
            Assert.That(anchor.Ticks, Is.EqualTo(new[] { 0.25f, 2f }));
            Assert.That(outside.Ticks, Is.EqualTo(new[] { 2f }));
        }

        [Test]
        public void ExpiryInsideFrameOnlyAdvancesTheUnfrozenRemainder()
        {
            var domain = new LocalTimeDomain();
            var changes = new List<bool>();
            domain.StopChanged += changes.Add;
            var target = new Probe();
            var targets = new[] { target };
            domain.TryStop(1);
            domain.Advance(0.75f, targets);
            Assert.That(domain.TryStop(4), Is.False);
            domain.Advance(0.375f, targets);
            domain.Advance(0.25f, targets);

            Assert.That(target.Ticks, Is.EqualTo(new[] { 0.125f, 0.25f }));
            Assert.That(changes, Is.EqualTo(new[] { true, false }));
        }

        [Test]
        public void ManualResumeIsIdempotentAndDoesNotCatchUp()
        {
            var domain = new LocalTimeDomain();
            var changes = new List<bool>();
            domain.StopChanged += changes.Add;
            var target = new Probe();
            domain.TryStop(3);
            domain.Advance(1.5f, new[] { target });
            domain.Resume();
            domain.Resume();
            domain.Advance(0.125f, new[] { target });
            Assert.That(target.Ticks, Is.EqualTo(new[] { 0.125f }));
            Assert.That(changes, Is.EqualTo(new[] { true, false }));
            Assert.That(domain.TryStop(1), Is.True);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        public void ClockDifferenceMatchesStopDurationAtDifferentFrameRates(int fps)
        {
            var domain = new LocalTimeDomain();
            var targets = Array.Empty<ITimeAffected>();
            domain.TryStop(3);
            for (int i = 0; i < 5 * fps; i++)
                domain.Advance(1f / fps, targets);
            Assert.That(domain.RealSeconds, Is.EqualTo(5).Within(0.000001));
            Assert.That(domain.LocalSeconds, Is.EqualTo(2).Within(0.000001));
        }

        [Test]
        public void InvalidTimesDoNotCorruptTheClock()
        {
            var domain = new LocalTimeDomain();
            var targets = new[] { new Probe() };
            Assert.That(domain.TryStop(0), Is.False);
            domain.Advance(0, targets);
            foreach (float invalid in new[] { -1f, float.NaN, float.PositiveInfinity })
            {
                Assert.That(domain.TryStop(invalid), Is.False);
                Assert.Throws<ArgumentOutOfRangeException>(() => domain.Advance(invalid, targets));
            }
            Assert.That(targets[0].Ticks, Is.Empty);
            Assert.That(domain.RealSeconds, Is.EqualTo(0));
        }
    }
}
