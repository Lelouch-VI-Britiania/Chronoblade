using Chronoblade.AbilitySystem;
using NUnit.Framework;

namespace Chronoblade.Tests
{
    public class StanceGateTests
    {
        [Test]
        public void FailedHasteKeepsStopAndSuccessfulHasteEndsStop()
        {
            var gate = new StanceGate(new HasteClock(4f, 7f), new RewindClock(10f));
            bool stopped = true;
            gate.SyncStop(true);
            Assert.That(gate.Haste.TryStart(), Is.True);
            gate.Haste.Release();
            Assert.That(gate.TryToggleHaste(() => stopped = false), Is.False);
            Assert.That(stopped, Is.True);
            Assert.That(gate.Current, Is.EqualTo(Stance.Stop));

            gate.Haste.Advance(7f);
            Assert.That(gate.TryToggleHaste(() => stopped = false), Is.True);
            Assert.That(stopped, Is.False);
            Assert.That(gate.Current, Is.EqualTo(Stance.Haste));
        }

        [Test]
        public void FailedStopKeepsHasteAndSuccessfulStopEndsHaste()
        {
            var gate = new StanceGate(new HasteClock(4f, 7f), new RewindClock(10f));
            Assert.That(gate.TryToggleHaste(null), Is.True);
            Assert.That(gate.TryBeginStop(() => false, () => true), Is.False);
            Assert.That(gate.Haste.Active, Is.True);

            bool started = false;
            Assert.That(gate.TryBeginStop(() => true, () => started = true), Is.True);
            Assert.That(started, Is.True);
            Assert.That(gate.Haste.Active, Is.False);
            Assert.That(gate.Current, Is.EqualTo(Stance.Stop));
        }
    }
}
