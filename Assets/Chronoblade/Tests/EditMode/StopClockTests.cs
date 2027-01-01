using System;
using Chronoblade.Timing;
using NUnit.Framework;

namespace Chronoblade.Tests
{
    public class StopClockTests
    {
        [Test]
        public void ASecondStopWaitsForTheCooldownAfterReleaseOrExpiry()
        {
            var domain = new LocalTimeDomain();
            var clock = new StopClock(2f, 4f);
            Assert.That(clock.Toggle(domain), Is.True);
            Assert.That(domain.IsStopped, Is.True);
            Assert.That(clock.Toggle(domain), Is.True);
            Assert.That(domain.IsStopped, Is.False);
            Assert.That(clock.Toggle(domain), Is.False);

            clock.Advance(3.9f, false, false);
            Assert.That(clock.Ready, Is.False);
            clock.Advance(0.2f, false, false);
            Assert.That(clock.Toggle(domain), Is.True);

            bool before = domain.IsStopped;
            domain.Advance(2f, Array.Empty<ITimeAffected>());
            clock.Advance(2f, before, domain.IsStopped);
            Assert.That(domain.IsStopped, Is.False);
            Assert.That(clock.Ready, Is.False);
            Assert.That(clock.Toggle(domain), Is.False);
        }

        [Test]
        public void InvalidStopTimingIsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new StopClock(0f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StopClock(1f, -1f));
            var clock = new StopClock(1f, 1f);
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(-0.1f, false, false));
        }
    }
}
