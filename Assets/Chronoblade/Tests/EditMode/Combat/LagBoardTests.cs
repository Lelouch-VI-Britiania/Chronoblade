using Chronoblade.CombatSystem;
using NUnit.Framework;

namespace Chronoblade.Tests
{
    public class LagBoardTests
    {
        [Test]
        public void FrozenHitsStackToFiveAndReleaseOncePerLivingTarget()
        {
            var lag = new LagBoard(5, 7);
            lag.Begin();
            for (int i = 0; i < 7; i++)
                Assert.That(lag.TryStack(1, true, false, true), Is.True);
            Assert.That(lag.StacksOn(1), Is.EqualTo(5));
            Assert.That(lag.TryStack(2, true, false, true), Is.True);
            Assert.That(lag.TryStack(3, true, true, true), Is.False);
            Assert.That(lag.TryStack(4, false, false, true), Is.False);

            BurstHit[] first = lag.Release(id => id != 2);
            Assert.That(first.Length, Is.EqualTo(1));
            Assert.That(first[0].TargetId, Is.EqualTo(1));
            Assert.That(first[0].Stacks, Is.EqualTo(5));
            Assert.That(first[0].Damage, Is.EqualTo(35));
            Assert.That(lag.Release(id => true).Length, Is.EqualTo(0));
            Assert.That(lag.TryStack(1, true, false, true), Is.False);
        }

        [Test]
        public void DeadTargetsClearWithoutBurstAndDiscardPaysNothing()
        {
            var lag = new LagBoard(5, 7);
            lag.Begin();
            lag.TryStack(8, true, false, true);
            BurstHit[] bursts = lag.Release(id => false);
            Assert.That(bursts.Length, Is.EqualTo(0));

            lag.Begin();
            lag.TryStack(8, true, false, true);
            lag.Discard();
            Assert.That(lag.Release(id => true).Length, Is.EqualTo(0));
        }

        [Test]
        public void StopDamageScaleRoundsAwayFromZeroAndKeepsAMinimumOfOne()
        {
            Assert.That(CombatMath.ScaleDamage(10, 0.60f), Is.EqualTo(6));
            Assert.That(CombatMath.ScaleDamage(10, 0.65f), Is.EqualTo(7));
            Assert.That(CombatMath.ScaleDamage(18, 0.65f), Is.EqualTo(12));
            Assert.That(CombatMath.ScaleDamage(1, 0.65f), Is.EqualTo(1));
            Assert.That(CombatMath.ScaleDamage(10, 1f), Is.EqualTo(10));
        }
    }
}
