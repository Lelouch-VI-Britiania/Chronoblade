using Chronoblade.LevelTimeline;
using NUnit.Framework;

namespace Chronoblade.Tests
{
    public class StreetRouteTests
    {
        private static StreetRoute NewRun() => new StreetRoute(new[]
        {
            new Encounter { position = 16, scouts = 2 },
            new Encounter { position = 59, scouts = 2, guards = 1 },
            new Encounter { position = 107, scouts = 2, guards = 2 }
        }, 132);

        [Test]
        public void APlayerCannotBypassAClosedFightOrClearByRetreating()
        {
            StreetRoute route = NewRun();
            route.Advance(5, 100, 2);
            Assert.That(route.Phase, Is.EqualTo(RoutePhase.Approach));
            route.Advance(7, 100, 2);
            route.Advance(-1, 90, 1);
            route.Advance(135, 90, 1);
            Assert.That(route.Phase, Is.EqualTo(RoutePhase.Combat));
            Assert.That(route.Cleared, Is.EqualTo(0));
        }

        [Test]
        public void ClearingTheLastEncounterOpensTheExitButDoesNotEndTheRun()
        {
            StreetRoute route = NewRun();
            foreach (int position in new[] { 16, 59, 107 })
            {
                Assert.That(route.Destination, Is.EqualTo(position));
                route.Advance(position, 60, 1);
                route.Advance(position, 60, 0);
            }
            Assert.That(route.Cleared, Is.EqualTo(3));
            Assert.That(route.Phase, Is.EqualTo(RoutePhase.Exit));
            route.Advance(131, 60, 0);
            Assert.That(route.Finished, Is.False);
            route.Advance(132, 60, 0);
            route.Advance(0, 0, 0);
            Assert.That(route.Phase, Is.EqualTo(RoutePhase.Complete));
        }

        [Test]
        public void DefeatCannotAdvanceAFightAndANewRunStartsClean()
        {
            StreetRoute route = NewRun();
            route.Advance(16, 10, 1);
            route.Advance(16, 0, 0);
            route.Advance(60, 100, 0);
            Assert.That(route.Phase, Is.EqualTo(RoutePhase.Defeated));
            Assert.That(route.Cleared, Is.EqualTo(0));
            Assert.That(NewRun().Phase, Is.EqualTo(RoutePhase.Approach));
        }

        [Test]
        public void InvalidEncounterDataCannotMakeAnUnreachableExit()
        {
            Assert.Throws<System.ArgumentException>(() =>
                new StreetRoute(new[] { new Encounter { position = 16 } }, 132));
            Assert.Throws<System.ArgumentException>(() =>
                new StreetRoute(new[] { new Encounter { position = 150, scouts = 1 } }, 132));
        }
    }
}
