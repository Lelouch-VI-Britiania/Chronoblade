using System;
using Chronoblade.AbilitySystem;
using NUnit.Framework;

namespace Chronoblade.Tests
{
    public class AbilityLedgerTests
    {
        private AbilityLedger sand;

        [SetUp]
        public void CreateLedger()
        {
            sand = new AbilityLedger(AbilityTuning.Trial);
        }

        [Test]
        public void EncounterStartsAtSixtyAndStopsSpendFifteen()
        {
            Assert.That(sand.Sand, Is.EqualTo(60));
            Assert.That(sand.TryBeginStop(), Is.True);
            Assert.That(sand.Sand, Is.EqualTo(45));
            Assert.That(sand.StopActive, Is.True);
            Assert.That(sand.OutgoingDamageScale, Is.EqualTo(0.60f));
            Assert.That(sand.Drain(20f, 1f), Is.True);
            Assert.That(sand.Sand, Is.EqualTo(25));
        }

        [Test]
        public void FailedStopKeepsSandAndDoesNotStartCooldown()
        {
            Assert.That(sand.TryBeginStop(), Is.True);
            sand.Drain(20f, 2f);
            sand.NotifyStopEnded();
            sand.Advance(5.5f);
            Assert.That(sand.Sand, Is.EqualTo(5));
            Assert.That(sand.TryBeginStop(), Is.False);
            Assert.That(sand.LastReject, Is.EqualTo(AbilityReject.InsufficientSand));
            Assert.That(sand.Sand, Is.EqualTo(5));
            Assert.That(sand.CooldownWait, Is.EqualTo(0f));
            Assert.That(sand.StopActive, Is.False);
        }

        [Test]
        public void EarlyReleaseIsFreeAndCooldownStartsWhenStopEnds()
        {
            Assert.That(sand.TryBeginStop(), Is.True);
            sand.NotifyStopEnded();
            Assert.That(sand.Sand, Is.EqualTo(45));
            Assert.That(sand.CooldownWait, Is.EqualTo(5.5f));
            Assert.That(sand.TryBeginStop(), Is.False);
            Assert.That(sand.LastReject, Is.EqualTo(AbilityReject.CoolingDown));
            sand.Advance(5.5f);
            sand.GrantAnchorBroken(3);
            Assert.That(sand.TryBeginStop(), Is.True);
        }

        [Test]
        public void HitsPerfectDodgesRankUpsAndAnchorsRefillWithoutRepeating()
        {
            Assert.That(sand.GrantHit(1, 11), Is.EqualTo(3));
            Assert.That(sand.GrantHit(1, 11), Is.EqualTo(0));
            Assert.That(sand.GrantHit(1, 12), Is.EqualTo(3));
            Assert.That(sand.GrantHit(1, 13), Is.EqualTo(0));
            Assert.That(sand.Sand, Is.EqualTo(66));

            Assert.That(sand.GrantPerfectDodge(4), Is.EqualTo(12));
            Assert.That(sand.GrantPerfectDodge(4), Is.EqualTo(0));
            Assert.That(sand.GrantRankUp(1), Is.EqualTo(8));
            Assert.That(sand.GrantRankUp(1), Is.EqualTo(0));
            Assert.That(sand.GrantAnchorBroken(9), Is.EqualTo(14));
            Assert.That(sand.GrantAnchorBroken(9), Is.EqualTo(0));
            Assert.That(sand.Sand, Is.EqualTo(100));
            sand.ResetEncounter();
            Assert.That(sand.GrantAnchorBroken(9), Is.EqualTo(25));
        }

        [Test]
        public void SandNeverExceedsTheCapAndEncounterResetRestoresTheStartValue()
        {
            sand.GrantAnchorBroken(1);
            sand.GrantAnchorBroken(2);
            Assert.That(sand.Sand, Is.EqualTo(100));
            sand.ResetEncounter();
            Assert.That(sand.Sand, Is.EqualTo(60));
            Assert.That(sand.GrantAnchorBroken(1), Is.EqualTo(25));
        }

        [Test]
        public void InvalidTuningIsRejected()
        {
            var bad = AbilityTuning.Trial;
            bad.sandStart = 140;
            Assert.Throws<ArgumentException>(() => new AbilityLedger(bad));
            Assert.Throws<ArgumentOutOfRangeException>(() => sand.Advance(-0.1f));
        }
    }
}
