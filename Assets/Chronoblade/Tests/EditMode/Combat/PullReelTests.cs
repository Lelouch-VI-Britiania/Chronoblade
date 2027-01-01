using Chronoblade.CombatSystem;
using NUnit.Framework;

namespace Chronoblade.Tests
{
    public class PullReelTests
    {
        [Test]
        public void FarTargetLandsAtComboDistance()
        {
            PullReel.Landing(0, 0, 0, 1, 0, 6, 1.55f, out float x, out float z);
            Assert.That(x, Is.EqualTo(0).Within(.0001));
            Assert.That(z, Is.EqualTo(1.55f).Within(.0001));
        }

        [Test]
        public void CloseTargetIsNotPushedAway()
        {
            PullReel.Landing(0, 0, 0, 1, 0, 1.1f, 1.55f, out float x, out float z);
            Assert.That(x, Is.EqualTo(0).Within(.0001));
            Assert.That(z, Is.EqualTo(1.1f).Within(.0001));
        }

        [Test]
        public void ReelStartsAtTheOriginalPointAndFinishesOnTheLandingPoint()
        {
            PullReel.Step(0, 6, 0, 1.55f, 0, out float x0, out float z0);
            PullReel.Step(0, 6, 0, 1.55f, 1, out float x1, out float z1);
            PullReel.Step(0, 6, 0, 1.55f, .5f, out float _, out float mid);
            Assert.That(z0, Is.EqualTo(6).Within(.0001));
            Assert.That(x0, Is.EqualTo(0).Within(.0001));
            Assert.That(z1, Is.EqualTo(1.55f).Within(.0001));
            Assert.That(x1, Is.EqualTo(0).Within(.0001));
            Assert.That(mid, Is.LessThan(6).And.GreaterThan(1.55f));
        }
    }
}
