using Chronoblade.RewindSystem;
using NUnit.Framework;

namespace Chronoblade.Tests
{
    public class HistoryRingTests
    {
        private sealed class Actor : IRewindActor
        {
            public int ActorId { get; set; }
            public int Generation { get; set; } = 1;
            public bool CanRecord { get; set; } = true;
            public bool CanRestore { get; set; }
            public float X;
            public int Restores;
            public void WritePose(ref RewindSample sample)
            {
                sample.X = X;
                sample.Health = 100;
                sample.Grounded = true;
            }
            public bool ApplyRestore(RewindSample sample)
            {
                if (!CanRestore) return false;
                X = sample.X;
                Restores++;
                return true;
            }
        }

        [Test]
        public void SamplesLandOnAFiveHundredthsGridAndKeepAtMostThreeSeconds()
        {
            var ring = new HistoryRing();
            for (int i = 0; i <= 80; i++)
            {
                ring.Push(new RewindSample { Time = i * 0.05, X = i, Health = 100, CanRestore = true });
            }

            Assert.That(ring.Count, Is.LessThanOrEqualTo(HistoryRing.Capacity));
            Assert.That(ring.Span, Is.LessThanOrEqualTo(HistoryRing.Horizon + 1e-6));
            Assert.That(ring.Newest.Time - ring.Oldest.Time, Is.EqualTo(3.0).Within(1e-6));
            Assert.That(ring.Count, Is.EqualTo(61));
        }

        [Test]
        public void ALongFrameFillsCrossedStampsInsteadOfCopyingTheEndPose()
        {
            var board = new RewindBoard();
            var player = new Actor { ActorId = 1, CanRestore = true, X = 0 };
            board.Register(player, true);
            board.Advance(0);
            player.X = 12;
            board.Advance(0.12);

            Assert.That(board.TryRing(1, out HistoryRing ring), Is.True);
            Assert.That(ring.Count, Is.EqualTo(3));
            Assert.That(ring.At(0).Time, Is.EqualTo(0).Within(1e-6));
            Assert.That(ring.At(1).Time, Is.EqualTo(0.05).Within(1e-6));
            Assert.That(ring.At(2).Time, Is.EqualTo(0.10).Within(1e-6));
            Assert.That(ring.At(1).X, Is.EqualTo(5f).Within(1e-4));
            Assert.That(ring.At(2).X, Is.EqualTo(10f).Within(1e-4));
            Assert.That(ring.At(1).X, Is.Not.EqualTo(ring.At(2).X));
        }

        [Test]
        public void KeyEnemyHistoryIsRecordedButRestoreStaysPlayerOnly()
        {
            var board = new RewindBoard();
            var player = new Actor { ActorId = 1, CanRestore = true, X = 0 };
            var keyEnemy = new Actor { ActorId = 7, CanRestore = false, X = 3 };
            var ordinary = new Actor { ActorId = 8, CanRecord = false, CanRestore = false, X = 9 };
            board.Register(player, true);
            board.Register(keyEnemy);
            board.Register(ordinary);

            for (int i = 0; i <= 60; i++)
            {
                player.X = i;
                keyEnemy.X = 3 + i * 0.1f;
                ordinary.X = 9;
                board.Advance(i * 0.05);
            }

            Assert.That(board.TryRing(7, out HistoryRing enemyRing), Is.True);
            Assert.That(enemyRing.Count, Is.GreaterThan(10));
            Assert.That(board.TryRing(8, out HistoryRing ordinaryRing), Is.True);
            Assert.That(ordinaryRing.Count, Is.EqualTo(0));

            var plan = board.PlanPlayerRestore(3.0, 100, 2.5f, 2f, null);
            Assert.That(plan.Accepted, Is.True);
            Assert.That(plan.Sample.ActorId, Is.EqualTo(1));
            Assert.That(board.TryRestoreActor(7, enemyRing.Newest), Is.False);
            Assert.That(keyEnemy.Restores, Is.EqualTo(0));

            float enemyX = keyEnemy.X;
            Assert.That(board.CommitPlayerRestore(plan), Is.True);
            Assert.That(player.Restores, Is.EqualTo(1));
            Assert.That(keyEnemy.X, Is.EqualTo(enemyX));
        }
    }
}
