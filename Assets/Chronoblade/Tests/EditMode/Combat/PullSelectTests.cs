using Chronoblade.CombatSystem;
using NUnit.Framework;

namespace Chronoblade.Tests
{
    public class PullSelectTests
    {
        private static PullCandidate Body(int id, float x, float z, bool anchored = false,
                                          bool boss = false, bool airborne = false, bool alive = true)
        {
            return new PullCandidate
            {
                Id = id, X = x, Z = z, Alive = alive,
                Anchored = anchored, Boss = boss, Airborne = airborne
            };
        }

        private static PullRefusal Pick(PullCandidate[] bodies, int locked, out int chosen)
        {
            return PullSelect.Choose(0, 0, 0, 1, bodies, bodies.Length, locked, 12f, .22f, out chosen);
        }

        [Test]
        public void NearestPullableTargetInFrontIsChosen()
        {
            var bodies = new[] { Body(0, 0, 6), Body(1, .4f, 3.2f), Body(2, 0, -4) };
            Assert.That(Pick(bodies, -1, out int chosen), Is.EqualTo(PullRefusal.None));
            Assert.That(chosen, Is.EqualTo(1));
        }

        [Test]
        public void TargetBehindThePlayerIsIgnored()
        {
            var bodies = new[] { Body(0, 0, -5) };
            Assert.That(Pick(bodies, -1, out int chosen), Is.EqualTo(PullRefusal.NoTarget));
            Assert.That(chosen, Is.EqualTo(-1));
        }

        [Test]
        public void AnchoredGuardInFrontIsNotPulled()
        {
            var bodies = new[] { Body(0, 0, 4, anchored: true) };
            Assert.That(Pick(bodies, -1, out int chosen), Is.EqualTo(PullRefusal.Anchored));
            Assert.That(chosen, Is.EqualTo(-1));
        }

        [Test]
        public void FutureBossInFrontIsNotPulled()
        {
            var bodies = new[] { Body(0, 0, 5, boss: true) };
            Assert.That(Pick(bodies, -1, out int chosen), Is.EqualTo(PullRefusal.Anchored));
            Assert.That(chosen, Is.EqualTo(-1));
        }

        [Test]
        public void OrdinaryScoutStillWinsWhenAnAnchorIsAlsoInFront()
        {
            var bodies = new[] { Body(0, 0, 3.5f, anchored: true), Body(1, 1.2f, 5.5f) };
            Assert.That(Pick(bodies, -1, out int chosen), Is.EqualTo(PullRefusal.None));
            Assert.That(chosen, Is.EqualTo(1));
        }

        [Test]
        public void LockedAnchorIsRefusedEvenIfAScoutIsNearby()
        {
            var bodies = new[] { Body(0, 0, 4, anchored: true), Body(1, 1.5f, 4.2f) };
            Assert.That(Pick(bodies, 0, out int chosen), Is.EqualTo(PullRefusal.Anchored));
            Assert.That(chosen, Is.EqualTo(-1));
        }

        [Test]
        public void LockedScoutIsPreferredOverANearerScout()
        {
            var bodies = new[] { Body(0, 0, 3), Body(1, .2f, 7) };
            Assert.That(Pick(bodies, 1, out int chosen), Is.EqualTo(PullRefusal.None));
            Assert.That(chosen, Is.EqualTo(1));
        }

        [Test]
        public void AirborneScoutIsNotPulled()
        {
            var bodies = new[] { Body(0, 0, 4, airborne: true) };
            Assert.That(Pick(bodies, -1, out int chosen), Is.EqualTo(PullRefusal.Airborne));
            Assert.That(chosen, Is.EqualTo(-1));
        }

        [Test]
        public void DeadOrDistantTargetsAreIgnored()
        {
            var bodies = new[] { Body(0, 0, 4, alive: false), Body(1, 0, 14) };
            Assert.That(Pick(bodies, -1, out int chosen), Is.EqualTo(PullRefusal.NoTarget));
            Assert.That(chosen, Is.EqualTo(-1));
        }
    }
}
