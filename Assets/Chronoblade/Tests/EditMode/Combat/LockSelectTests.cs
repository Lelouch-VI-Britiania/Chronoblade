using Chronoblade.CombatSystem;
using NUnit.Framework;

namespace Chronoblade.Tests
{
    public class LockSelectTests
    {
        private static LockCandidate Body(int id, float x, float z, bool alive = true)
        {
            return new LockCandidate { Id = id, X = x, Z = z, Alive = alive };
        }

        [Test]
        public void NearestFrontTargetIsChosen()
        {
            var bodies = new[] { Body(0, 0, 8), Body(1, .3f, 3.4f), Body(2, 0, -5) };
            Assert.That(LockSelect.Choose(0, 0, 0, 1, bodies, bodies.Length, LockSelect.Range), Is.EqualTo(1));
        }

        [Test]
        public void FarTargetBehindThePlayerIsIgnored()
        {
            var bodies = new[] { Body(0, 0, -6) };
            Assert.That(LockSelect.Choose(0, 0, 0, 1, bodies, bodies.Length, LockSelect.Range), Is.EqualTo(-1));
        }

        [Test]
        public void CloseTargetBehindThePlayerCanStillBeTaken()
        {
            var bodies = new[] { Body(0, 0, -2.1f) };
            Assert.That(LockSelect.Choose(0, 0, 0, 1, bodies, bodies.Length, LockSelect.Range), Is.EqualTo(0));
        }

        [Test]
        public void DeadBodiesAreSkipped()
        {
            var bodies = new[] { Body(0, 0, 2, false), Body(1, 0, 5) };
            Assert.That(LockSelect.Choose(0, 0, 0, 1, bodies, bodies.Length, LockSelect.Range), Is.EqualTo(1));
        }

        [Test]
        public void CycleWalksAroundThePlayerAndWraps()
        {
            var bodies = new[] { Body(0, 3, 1), Body(1, -3, 1), Body(2, 0, 4) };
            int first = LockSelect.Cycle(0, 0, bodies, bodies.Length, 2, 1);
            int second = LockSelect.Cycle(0, 0, bodies, bodies.Length, first, 1);
            int third = LockSelect.Cycle(0, 0, bodies, bodies.Length, second, 1);
            Assert.That(first, Is.Not.EqualTo(2));
            Assert.That(second, Is.Not.EqualTo(first));
            Assert.That(third, Is.EqualTo(2));
        }
    }
}
