using System.Collections.Generic;
using Chronoblade.CombatSystem;
using NUnit.Framework;

namespace Chronoblade.Tests
{
    public class PlayerMachineTests
    {
        private sealed class FloorBody : IPlayerBody
        {
            public float Height;
            public float Travel;
            public bool TargetInRange = true;
            public readonly List<PlayerAction> Sweeps = new List<PlayerAction>();

            public Contact Move(PlayerAction action, float travel, float vertical)
            {
                Travel += travel;
                Height += vertical;
                if (Height > 0) return Contact.None;
                Height = 0;
                return Contact.Floor;
            }

            public bool Sweep(PlayerAction action, AttackSpec attack)
            {
                Sweeps.Add(action);
                return TargetInRange;
            }

            public PullRefusal NextPull = PullRefusal.None;
            public int PullAdvances;
            public int PullEnds;

            public PullRefusal BeginPull() => NextPull;

            public void AdvancePull(float elapsed, float duration) => PullAdvances++;

            public void EndPull() => PullEnds++;
        }

        private FloorBody body;
        private PlayerTuning tuning;
        private PlayerMachine player;
        private List<PlayerAction> states;

        [SetUp]
        public void CreatePlayer()
        {
            body = new FloorBody();
            tuning = new PlayerTuning();
            player = new PlayerMachine(tuning, body);
            states = new List<PlayerAction>();
            player.Entered += states.Add;
        }

        [TestCase(15)]
        [TestCase(60)]
        [TestCase(144)]
        public void FreeMovementOffersOneSecondOfTravelRegardlessOfFrameRate(int fps)
        {
            for (int frame = 1; frame <= fps; frame++)
                player.AdvanceTo(frame / (double)fps);

            Assert.That(body.Travel, Is.EqualTo(tuning.moveSpeed).Within(.001));
            Assert.That(player.State, Is.EqualTo(PlayerAction.Grounded));
        }

        [TestCase(15)]
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        public void BufferedGroundAndAirRoutesAreFrameRateIndependent(int fps)
        {
            player.Enqueue(PlayerCommand.Light, .01);
            player.Enqueue(PlayerCommand.Light, .10);
            player.Enqueue(PlayerCommand.Light, .28);
            player.Enqueue(PlayerCommand.Vertical, .64);
            player.Enqueue(PlayerCommand.Jump, .82);
            player.Enqueue(PlayerCommand.Light, 1.01);
            player.Enqueue(PlayerCommand.Light, 1.10);
            player.Enqueue(PlayerCommand.Light, 1.27);
            player.Enqueue(PlayerCommand.Vertical, 1.51);
            for (int frame = 1; frame <= 3 * fps; frame++)
                player.AdvanceTo(frame / (double)fps);

            Assert.That(states, Is.EqualTo(new[] {
                PlayerAction.Ground1, PlayerAction.Ground2, PlayerAction.Ground3, PlayerAction.Launcher,
                PlayerAction.Airborne, PlayerAction.Air1, PlayerAction.Air2, PlayerAction.Air3,
                PlayerAction.Plunge, PlayerAction.Impact, PlayerAction.Grounded
            }));
            foreach (PlayerAction state in states)
                if (tuning.Attack(state) != null) Assert.That(body.Sweeps.Contains(state), Is.True, state.ToString());
            Assert.That(body.Height, Is.EqualTo(0));
            Assert.That(player.BufferedCount, Is.EqualTo(0));
            Assert.That(player.AttackSerial, Is.EqualTo(8));
        }

        [TestCase(0.150, PlayerAction.Ground2)]
        [TestCase(0.151, PlayerAction.Ground1)]
        public void BufferIsInclusiveAndExpiresInsteadOfReplaying(double lead, PlayerAction expected)
        {
            Assert.That(tuning.inputBuffer, Is.EqualTo(0.15f));
            tuning.ground1.chainStart = .25f;
            player.Enqueue(PlayerCommand.Light, 0);
            player.Enqueue(PlayerCommand.Light, .25 + 1d / PlayerMachine.Frequency - lead);
            player.AdvanceTo(.30);
            Assert.That(player.State, Is.EqualTo(expected));
            Assert.That(player.BufferedCount, Is.EqualTo(0));
        }

        [Test]
        public void EarlyDodgeWaitsUntilRecoveryThenBeatsQueuedAttack()
        {
            tuning.ground1.chainStart = .20f;
            tuning.ground1.dodgeFrom = .18f;
            player.Enqueue(PlayerCommand.Light, 0);
            player.Enqueue(PlayerCommand.Light, .09);
            player.Enqueue(PlayerCommand.Dodge, .10);
            player.AdvanceTo(.16);
            Assert.That(player.State, Is.EqualTo(PlayerAction.Ground1));
            player.AdvanceTo(.20);
            Assert.That(player.State, Is.EqualTo(PlayerAction.Dodge));
            player.AdvanceTo(.80);
            Assert.That(states, Is.EqualTo(new[] {PlayerAction.Ground1, PlayerAction.Dodge, PlayerAction.Grounded}));
        }

        [Test]
        public void DodgeOnlyRejectsDamageWithinConfiguredFrames()
        {
            tuning.invulnerableFrom = .05f;
            tuning.invulnerableUntil = .20f;
            player.Enqueue(PlayerCommand.Dodge, 0);
            player.AdvanceTo(.025);
            Assert.That(player.TryTakeDamage(7), Is.True);
            player.AdvanceTo(.05);
            Assert.That(player.TryTakeDamage(7), Is.False);
            player.AdvanceTo(.20);
            Assert.That(player.TryTakeDamage(7), Is.True);
            Assert.That(player.Health, Is.EqualTo(tuning.maxHealth - 14));
        }

        [Test]
        public void DashUsesConfiguredSpeedWithoutInvulnerability()
        {
            player.Enqueue(PlayerCommand.Dash, 0);
            player.AdvanceTo(.1);
            Assert.That(body.Travel, Is.EqualTo(tuning.dashSpeed * .1f).Within(.0001));
            Assert.That(player.TryTakeDamage(1), Is.True);
            player.AdvanceTo(.25);
            Assert.That(player.State, Is.EqualTo(PlayerAction.Grounded));
        }

        [Test]
        public void MissedLauncherCannotBeChaseCancelled()
        {
            body.TargetInRange = false;
            player.Enqueue(PlayerCommand.Vertical, 0);
            player.Enqueue(PlayerCommand.Jump, .14);
            player.AdvanceTo(.6);
            Assert.That(states, Is.EqualTo(new[] {PlayerAction.Launcher, PlayerAction.Grounded}));
        }

        [Test]
        public void ASubstepHitWindowIsNotSkippedDuringAHitch()
        {
            tuning.ground1.hitStart = .052f;
            tuning.ground1.hitEnd = .053f;
            player.Enqueue(PlayerCommand.Light, .02);
            player.AdvanceTo(.65);
            Assert.That(body.Sweeps, Is.EqualTo(new[] {PlayerAction.Ground1}));
        }

        [Test]
        public void IllegalEarlierCommandCannotBlockJumpToPlunge()
        {
            player.Enqueue(PlayerCommand.Jump, 0);
            player.Enqueue(PlayerCommand.Jump, .18);
            player.Enqueue(PlayerCommand.Vertical, .19);
            player.AdvanceTo(.25);
            Assert.That(player.State, Is.EqualTo(PlayerAction.Plunge));
            player.AdvanceTo(.50);
            Assert.That(player.State, Is.EqualTo(PlayerAction.Impact));
            Assert.That(body.Height, Is.EqualTo(0));
        }

        [Test]
        public void LandingDropsOnlyTheStaleAerialFinisher()
        {
            player.Enqueue(PlayerCommand.Jump, 0);
            player.Enqueue(PlayerCommand.Light, .79);
            player.Enqueue(PlayerCommand.Vertical, .8);
            player.Enqueue(PlayerCommand.Light, .91);
            player.AdvanceTo(1.05);
            Assert.That(states, Is.EqualTo(new[] {
                PlayerAction.Airborne, PlayerAction.Air1, PlayerAction.Grounded, PlayerAction.Ground1
            }));
        }

        [Test]
        public void ResumingFocusClearsOldInputWithoutSimulatingTheInterruption()
        {
            player.Enqueue(PlayerCommand.Light, 0);
            player.AdvanceTo(.1);
            player.Enqueue(PlayerCommand.Light, .1);
            player.ResyncClock(20);
            player.AdvanceTo(20.18);
            Assert.That(player.State, Is.EqualTo(PlayerAction.Ground1));
            Assert.That(player.Elapsed, Is.InRange(.27f, .28f));
            Assert.That(player.BufferedCount, Is.EqualTo(0));
        }

        [Test]
        public void HitstunLocksActionsAndDodgeInvulnerabilityStillRejectsDamage()
        {
            player.Enqueue(PlayerCommand.Light, 0);
            player.AdvanceTo(.1);
            Assert.That(player.State, Is.EqualTo(PlayerAction.Ground1));
            Assert.That(player.TryTakeDamage(5), Is.True);
            Assert.That(player.Stunned, Is.True);
            Assert.That(player.Health, Is.EqualTo(tuning.maxHealth - 5));
            Assert.That(player.State, Is.EqualTo(PlayerAction.Grounded));
            player.Enqueue(PlayerCommand.Light, .11);
            player.AdvanceTo(.2);
            Assert.That(player.State, Is.EqualTo(PlayerAction.Grounded));
            player.AdvanceTo(.1 + tuning.hitstun + .02);
            Assert.That(player.Stunned, Is.False);
            player.Enqueue(PlayerCommand.Dodge, .1 + tuning.hitstun + .03);
            player.AdvanceTo(.1 + tuning.hitstun + .08);
            Assert.That(player.State, Is.EqualTo(PlayerAction.Dodge));
            player.AdvanceTo(.1 + tuning.hitstun + .08 + tuning.invulnerableFrom);
            Assert.That(player.TryTakeDamage(5), Is.False);
            Assert.That(player.Health, Is.EqualTo(tuning.maxHealth - 5));
        }

        [Test]
        public void InvalidWindowIsRejectedBeforeSimulation()
        {
            tuning.air2.chainStart = tuning.air2.hitStart;
            Assert.Throws<System.ArgumentException>(() => new PlayerMachine(tuning, body));
        }

        [Test]
        public void SuccessfulPullEntersPullThenReturnsToGround()
        {
            player.Enqueue(PlayerCommand.Pull, 0);
            player.AdvanceTo(.05);
            Assert.That(player.State, Is.EqualTo(PlayerAction.Pull));
            Assert.That(player.LastPull, Is.EqualTo(PullRefusal.None));
            player.AdvanceTo(.40);
            Assert.That(player.State, Is.EqualTo(PlayerAction.Grounded));
            Assert.That(body.PullAdvances, Is.GreaterThan(0));
            Assert.That(body.PullEnds, Is.EqualTo(1));
        }

        [Test]
        public void RefusedPullKeepsTheCurrentActionAndReportsWhy()
        {
            body.NextPull = PullRefusal.Anchored;
            player.Enqueue(PlayerCommand.Pull, 0);
            player.AdvanceTo(.05);
            Assert.That(player.State, Is.EqualTo(PlayerAction.Grounded));
            Assert.That(player.LastPull, Is.EqualTo(PullRefusal.Anchored));
            Assert.That(body.PullAdvances, Is.EqualTo(0));
        }

        [Test]
        public void PullCanChainIntoALightAttackInsideTheWindow()
        {
            player.Enqueue(PlayerCommand.Pull, 0);
            player.Enqueue(PlayerCommand.Light, .22);
            player.AdvanceTo(.24);
            Assert.That(player.State, Is.EqualTo(PlayerAction.Ground1));
            Assert.That(body.PullEnds, Is.EqualTo(1));
        }

        [Test]
        public void DodgeCancelsPullAfterTheConfiguredWindow()
        {
            player.Enqueue(PlayerCommand.Pull, 0);
            player.Enqueue(PlayerCommand.Dodge, .10);
            player.AdvanceTo(.16);
            Assert.That(player.State, Is.EqualTo(PlayerAction.Pull));
            player.AdvanceTo(.20);
            Assert.That(player.State, Is.EqualTo(PlayerAction.Dodge));
            Assert.That(body.PullEnds, Is.EqualTo(1));
        }
    }
}
