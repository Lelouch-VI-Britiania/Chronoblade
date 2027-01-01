using Chronoblade.RewindSystem;
using NUnit.Framework;

namespace Chronoblade.Tests
{
    public class RewindPlannerTests
    {
        private sealed class AlwaysBlocked : ILandingCheck
        {
            public bool IsSafe(RewindSample sample) => false;
        }

        private sealed class BlockedNearLookback : ILandingCheck
        {
            public bool IsSafe(RewindSample sample) => sample.Time > 0.55;
        }

        private static HistoryRing Fill(double seconds)
        {
            var ring = new HistoryRing();
            int steps = (int)(seconds / 0.05 + 1e-6);
            for (int i = 0; i <= steps; i++)
            {
                ring.Push(new RewindSample
                {
                    ActorId = 1,
                    Generation = 1,
                    Encounter = 1,
                    Timeline = 0,
                    Time = i * 0.05,
                    X = i,
                    Health = 80,
                    Grounded = true,
                    CanRestore = true
                });
            }
            return ring;
        }

        [Test]
        public void ShortHistoryDeadPlayerAndMissingSafePointAreRefused()
        {
            HistoryRing ring = Fill(2.0);
            var shortHistory = RewindPlanner.Plan(ring, 2.0, 80, 1, 1, 0, 2.5f, 2f, null);
            Assert.That(shortHistory.Accepted, Is.False);
            Assert.That(shortHistory.Reason, Is.EqualTo(RewindRefuse.HistoryShort));

            ring = Fill(3.0);
            var dead = RewindPlanner.Plan(ring, 3.0, 0, 1, 1, 0, 2.5f, 2f, null);
            Assert.That(dead.Reason, Is.EqualTo(RewindRefuse.Dead));

            var blocked = RewindPlanner.Plan(ring, 3.0, 80, 1, 1, 0, 2.5f, 2f, new AlwaysBlocked());
            Assert.That(blocked.Accepted, Is.False);
            Assert.That(blocked.Reason, Is.EqualTo(RewindRefuse.NoSafePoint));
        }

        [Test]
        public void OccupiedLookbackSearchesTowardTheTwoSecondFloor()
        {
            HistoryRing ring = Fill(3.0);
            var plan = RewindPlanner.Plan(ring, 3.0, 80, 1, 1, 0, 2.5f, 2f, new BlockedNearLookback());
            Assert.That(plan.Accepted, Is.True);
            Assert.That(plan.Sample.Time, Is.GreaterThan(0.55));

            plan = RewindPlanner.Plan(ring, 3.0, 80, 1, 1, 0, 2.5f, 2f, new SafeAfter(0.5));
            Assert.That(plan.Accepted, Is.True);
            Assert.That(plan.Sample.Time, Is.GreaterThanOrEqualTo(0.5 - 1e-6));
            Assert.That(3.0 - plan.Sample.Time, Is.LessThanOrEqualTo(2.5 + 1e-6));
            Assert.That(3.0 - plan.Sample.Time, Is.GreaterThanOrEqualTo(2.0 - 1e-6));
        }

        [Test]
        public void PreferredSampleIsTwoPointFiveSecondsAgoWhenSafe()
        {
            HistoryRing ring = Fill(3.0);
            var plan = RewindPlanner.Plan(ring, 3.0, 80, 1, 1, 0, 2.5f, 2f, null);
            Assert.That(plan.Accepted, Is.True);
            Assert.That(plan.Sample.Time, Is.EqualTo(0.5).Within(1e-6));
            Assert.That(plan.Lookback, Is.EqualTo(2.5f).Within(1e-4));
        }

        private sealed class SafeAfter : ILandingCheck
        {
            private readonly double time;
            public SafeAfter(double time) => this.time = time;
            public bool IsSafe(RewindSample sample) => sample.Time + 1e-9 >= time;
        }
    }
}
