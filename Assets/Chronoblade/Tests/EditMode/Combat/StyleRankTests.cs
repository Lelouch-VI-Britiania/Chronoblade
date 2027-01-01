using Chronoblade.CombatSystem;
using NUnit.Framework;

namespace Chronoblade.Tests
{
    public class StyleRankTests
    {
        [Test]
        public void VarietyRepeatAndNoHitFollowTheTrialTable()
        {
            var rank = new StyleRank();
            rank.Reset();
            Assert.That(rank.HeldGrade, Is.EqualTo(StyleGrade.D));
            Assert.That(rank.NoteHit((int)PlayerAction.Ground1, 1), Is.True);
            Assert.That(rank.Score, Is.EqualTo(6));
            rank.NoteHit((int)PlayerAction.Ground2, 2);
            rank.NoteHit((int)PlayerAction.Ground3, 3);
            Assert.That(rank.Score, Is.EqualTo(18));
            Assert.That(rank.HeldGrade, Is.EqualTo(StyleGrade.C));

            rank.NoteHit((int)PlayerAction.Ground3, 4);
            Assert.That(rank.Score, Is.EqualTo(15));
            rank.NoteHit((int)PlayerAction.Ground1, 5);
            Assert.That(rank.Score, Is.EqualTo(22));
            Assert.That(rank.UnhurtHits, Is.EqualTo(5));
        }

        [Test]
        public void OneAttackScoresOnceEvenWhenSeveralTargetsConnect()
        {
            var rank = new StyleRank();
            rank.Reset();
            Assert.That(rank.NoteHit((int)PlayerAction.Ground1, 7), Is.True);
            Assert.That(rank.NoteHit((int)PlayerAction.Ground1, 7), Is.False);
            Assert.That(rank.Score, Is.EqualTo(6));
            Assert.That(rank.UnhurtHits, Is.EqualTo(1));
        }

        [Test]
        public void HurtDropsScoreAndBreaksTheNoHitCountWithoutLoweringTheHeldGrade()
        {
            var rank = new StyleRank();
            rank.Reset();
            int raised = 0;
            rank.RankRaised += _ => raised++;
            rank.NoteHit(1, 1);
            rank.NoteHit(2, 2);
            rank.NoteHit(3, 3);
            Assert.That(rank.HeldGrade, Is.EqualTo(StyleGrade.C));
            Assert.That(raised, Is.EqualTo(1));

            rank.NoteHurt();
            Assert.That(rank.Score, Is.EqualTo(3));
            Assert.That(rank.UnhurtHits, Is.EqualTo(0));
            Assert.That(rank.HeldGrade, Is.EqualTo(StyleGrade.C));
            rank.NoteHit(4, 4);
            rank.NoteHit(5, 5);
            rank.NoteHit(6, 6);
            Assert.That(raised, Is.EqualTo(1));
        }

        [Test]
        public void PerfectDodgeStopAndBurstRaiseScoreOncePerRule()
        {
            var rank = new StyleRank();
            rank.Reset();
            rank.NotePerfectDodge();
            rank.NoteStopUsed();
            rank.NoteStopUsed();
            rank.NoteBurst();
            Assert.That(rank.Score, Is.EqualTo(20));
            rank.NoteStance(TimeStance.Rewind);
            rank.NoteStance(TimeStance.Haste);
            Assert.That(rank.Score, Is.EqualTo(28));
        }

        [Test]
        public void IdleDecayStartsAfterThreeSecondsAndDoesNotDropTheHeldGrade()
        {
            var rank = new StyleRank();
            rank.Reset();
            rank.NoteHit(1, 1);
            rank.NoteHit(2, 2);
            rank.NoteHit(3, 3);
            Assert.That(rank.Score, Is.EqualTo(18));
            rank.Advance(3f);
            Assert.That(rank.Score, Is.EqualTo(18));
            rank.Advance(1f);
            Assert.That(rank.Score, Is.EqualTo(13));
            Assert.That(rank.LiveGrade, Is.EqualTo(StyleGrade.D));
            Assert.That(rank.HeldGrade, Is.EqualTo(StyleGrade.C));
        }

        [Test]
        public void BurstAndPerfectDodgeRefreshTheIdleTimer()
        {
            var rank = new StyleRank();
            rank.Reset();
            rank.NotePerfectDodge();
            rank.NoteBurst();
            Assert.That(rank.Score, Is.EqualTo(16));
            rank.Advance(2.5f);
            Assert.That(rank.Score, Is.EqualTo(16));
        }

        [Test]
        public void ScoreStaysInsideZeroToOneHundred()
        {
            var rank = new StyleRank();
            rank.Reset();
            for (int i = 0; i < 30; i++)
                rank.NoteHit(i, i);
            Assert.That(rank.Score, Is.EqualTo(100));
            Assert.That(rank.HeldGrade, Is.EqualTo(StyleGrade.SSS));
            for (int i = 0; i < 12; i++)
                rank.NoteHurt();
            Assert.That(rank.Score, Is.EqualTo(0));
            Assert.That(rank.HeldGrade, Is.EqualTo(StyleGrade.SSS));
        }
    }
}
