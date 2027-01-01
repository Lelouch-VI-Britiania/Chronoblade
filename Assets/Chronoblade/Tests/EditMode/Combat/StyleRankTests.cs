using Chronoblade.CombatSystem;
using NUnit.Framework;

namespace Chronoblade.Tests
{
    public class StyleRankTests
    {
        [Test]
        public void FirstHigherRankRaisesOnceAndScoreDecayDoesNotDropTheHeldRank()
        {
            var rank = new StyleRank();
            int raised = 0;
            rank.RankRaised += _ => raised++;
            rank.NoteHit(1);
            rank.NoteHit(2);
            rank.NoteHit(3);
            Assert.That(rank.Score, Is.EqualTo(18));
            Assert.That(rank.HighestRank, Is.EqualTo(1));
            Assert.That(raised, Is.EqualTo(1));

            rank.NoteHurt();
            Assert.That(rank.HighestRank, Is.EqualTo(1));
            rank.Advance(4f);
            Assert.That(rank.Score, Is.LessThan(15));
            Assert.That(rank.HighestRank, Is.EqualTo(1));
            rank.NoteHit(4);
            rank.NoteHit(5);
            rank.NoteHit(6);
            Assert.That(raised, Is.EqualTo(1));
        }

        [Test]
        public void BurstAndPerfectDodgeRefreshTheIdleTimer()
        {
            var rank = new StyleRank();
            rank.NotePerfectDodge();
            rank.NoteBurst();
            Assert.That(rank.Score, Is.EqualTo(16));
            rank.Advance(2.5f);
            Assert.That(rank.Score, Is.EqualTo(16));
        }
    }
}
