using Chronoblade.AbilitySystem;
using Chronoblade.CombatSystem;
using NUnit.Framework;

namespace Chronoblade.Tests
{
    public class HasteClockTests
    {
        private sealed class FloorBody : IPlayerBody
        {
            public float Travel;
            public Contact Move(PlayerAction action, float travel, float vertical)
            {
                Travel += travel;
                return Contact.Floor;
            }
            public bool Sweep(PlayerAction action, AttackSpec attack) => true;
            public PullRefusal BeginPull() => PullRefusal.None;
            public void AdvancePull(float elapsed, float duration) { }
            public void EndPull() { }
        }

        [Test]
        public void HasteCooldownStartsOnTriggerAndEarlyReleaseIsFree()
        {
            var haste = new HasteClock(4f, 7f);
            Assert.That(haste.TryStart(), Is.True);
            Assert.That(haste.Active, Is.True);
            Assert.That(haste.Wait, Is.EqualTo(7f));
            haste.Advance(1.5f);
            Assert.That(haste.Remaining, Is.EqualTo(2.5f).Within(1e-4));
            Assert.That(haste.Release(), Is.True);
            Assert.That(haste.Active, Is.False);
            Assert.That(haste.Wait, Is.EqualTo(5.5f).Within(1e-4));
            Assert.That(haste.TryStart(), Is.False);
            haste.Advance(5.5f);
            Assert.That(haste.TryStart(), Is.True);
        }

        [Test]
        public void RefusedRewindDoesNotStartCooldown()
        {
            var rewind = new RewindClock(10f);
            Assert.That(rewind.Ready, Is.True);
            rewind.Advance(0.2f);
            Assert.That(rewind.Wait, Is.EqualTo(0f));
            rewind.CommitSuccess();
            Assert.That(rewind.Ready, Is.False);
            rewind.Advance(10f);
            Assert.That(rewind.Ready, Is.True);
        }

        [Test]
        public void HasteRaisesMoveSpeedAttackSpeedAndIncomingDamage()
        {
            var body = new FloorBody();
            var tuning = new PlayerTuning();
            var player = new PlayerMachine(tuning, body);
            player.SetTempo(1.25f, 1.25f, 1.3f);

            for (int i = 1; i <= 120; i++) player.AdvanceTo(i / 120.0);
            Assert.That(body.Travel, Is.EqualTo(tuning.moveSpeed * 1.25f).Within(.001));

            player.Enqueue(PlayerCommand.Light, 1.01);
            player.AdvanceTo(1.02);
            Assert.That(player.State, Is.EqualTo(PlayerAction.Ground1));
            double opened = 1.02 + tuning.ground1.chainStart / 1.25f;
            player.AdvanceTo(opened - 1.0 / 60.0);
            Assert.That(player.CanChain, Is.False);
            player.AdvanceTo(opened + 1.0 / 60.0);
            Assert.That(player.State, Is.EqualTo(PlayerAction.Ground1));
            Assert.That(player.CanChain, Is.True);

            int before = player.Health;
            Assert.That(player.TryTakeDamage(10), Is.True);
            Assert.That(player.Health, Is.EqualTo(before - 13));
        }

        [Test]
        public void RestoreReturnsToAControllableStateAndClearsBufferedInput()
        {
            var body = new FloorBody();
            var player = new PlayerMachine(new PlayerTuning(), body);
            player.Enqueue(PlayerCommand.Light, 0);
            player.AdvanceTo(.05);
            player.Enqueue(PlayerCommand.Light, .05);
            Assert.That(player.State, Is.EqualTo(PlayerAction.Ground1));
            Assert.That(player.TryTakeDamage(20), Is.True);
            Assert.That(player.TryRestore(90, 0f, true), Is.True);
            Assert.That(player.Health, Is.EqualTo(90));
            Assert.That(player.State, Is.EqualTo(PlayerAction.Grounded));
            Assert.That(player.BufferedCount, Is.EqualTo(0));
        }

        [Test]
        public void RestoreCannotReviveADefeatedPlayer()
        {
            var player = new PlayerMachine(new PlayerTuning(), new FloorBody());
            Assert.That(player.TryTakeDamage(100), Is.True);
            Assert.That(player.Health, Is.EqualTo(0));
            Assert.That(player.TryRestore(80, 0f, true), Is.False);
            Assert.That(player.Health, Is.EqualTo(0));
        }
    }
}
