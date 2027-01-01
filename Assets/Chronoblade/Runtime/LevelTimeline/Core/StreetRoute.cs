using System;

namespace Chronoblade.LevelTimeline
{
    [Serializable]
    public sealed class Encounter
    {
        public string district;
        public float position;
        public int scouts;
        public int guards;
    }

    public enum RoutePhase { Approach, Combat, Exit, Complete, Defeated }

    // Locations are measured along the main road's +Z axis. A wave must be cleared
    // before the next location becomes eligible, even when crossing at dash speed.
    public sealed class StreetRoute
    {
        private readonly Encounter[] sites;
        private readonly float exit;
        public RoutePhase Phase { get; private set; }
        public int Cleared { get; private set; }
        public int Count => sites.Length;
        public bool Finished => Phase == RoutePhase.Complete || Phase == RoutePhase.Defeated;
        public Encounter Current => Cleared < Count ? sites[Cleared] : null;
        public float Destination => Current?.position ?? exit;

        public StreetRoute(Encounter[] sites, float exit)
        {
            if (sites == null || sites.Length == 0) throw new ArgumentException("Missing encounters");
            float previous = 0;
            foreach (var site in sites)
            {
                if (site == null || !(site.position > previous && site.position < exit) ||
                    site.scouts < 0 || site.guards < 0 || site.scouts + site.guards < 1)
                    throw new ArgumentException("Each encounter needs a clear position and at least one enemy");
                previous = site.position;
            }
            this.sites = sites;
            this.exit = exit;
        }

        public void Advance(float playerZ, int health, int enemiesAlive)
        {
            if (Finished) return;
            if (health <= 0) Phase = RoutePhase.Defeated;
            else if (Phase == RoutePhase.Approach && playerZ >= Destination - 10) Phase = RoutePhase.Combat;
            else if (Phase == RoutePhase.Combat && enemiesAlive == 0)
            {
                Cleared++;
                Phase = Cleared == Count ? RoutePhase.Exit : RoutePhase.Approach;
            }
            else if (Phase == RoutePhase.Exit && playerZ >= exit) Phase = RoutePhase.Complete;
        }
    }
}
