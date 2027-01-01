using System;
using System.Collections.Generic;

namespace Chronoblade.RewindSystem
{
    // Records the player plus explicitly marked key enemies and projectiles.
    // Restore permission is a separate flag: only the player may be restored.
    public sealed class RewindBoard
    {
        private readonly Dictionary<int, IRewindActor> actors = new Dictionary<int, IRewindActor>();
        private readonly Dictionary<int, HistoryRing> rings = new Dictionary<int, HistoryRing>();
        private readonly Dictionary<int, RewindSample> previous = new Dictionary<int, RewindSample>();
        private readonly Dictionary<int, RewindSample> current = new Dictionary<int, RewindSample>();
        private readonly SampleClock clock = new SampleClock();
        private int playerId = -1;
        private int encounter;
        private int timeline;

        public int Encounter => encounter;
        public int Timeline => timeline;
        public int PlayerId => playerId;
        public double LastSampleTime => clock.Last;

        public void SetScope(int encounterId, int timelineId)
        {
            if (encounterId == encounter && timelineId == timeline) return;
            encounter = encounterId;
            timeline = timelineId;
            ClearHistory();
        }

        public void Register(IRewindActor actor, bool player = false)
        {
            if (actor == null) throw new ArgumentNullException(nameof(actor));
            actors[actor.ActorId] = actor;
            if (!rings.ContainsKey(actor.ActorId)) rings[actor.ActorId] = new HistoryRing();
            if (player) playerId = actor.ActorId;
        }

        public void Unregister(int actorId)
        {
            actors.Remove(actorId);
            rings.Remove(actorId);
            previous.Remove(actorId);
            current.Remove(actorId);
            if (playerId == actorId) playerId = -1;
        }

        public void ClearHistory()
        {
            foreach (HistoryRing ring in rings.Values) ring.Clear();
            previous.Clear();
            current.Clear();
            clock.Reset();
        }

        public void Advance(double now)
        {
            CaptureLive(now);
            clock.Advance(now, Record);
            foreach (var pair in current) previous[pair.Key] = pair.Value;
        }

        public bool TryRing(int actorId, out HistoryRing ring) => rings.TryGetValue(actorId, out ring);

        public HistoryRing PlayerHistory =>
            playerId >= 0 && rings.TryGetValue(playerId, out HistoryRing ring) ? ring : null;

        public RewindPlan PlanPlayerRestore(double now, int health, float lookback, float minLookback, ILandingCheck landing)
        {
            if (playerId < 0 || !actors.TryGetValue(playerId, out IRewindActor player) || !player.CanRestore)
                return new RewindPlan { Reason = RewindRefuse.NotRestorable };

            return RewindPlanner.Plan(PlayerHistory, now, health, player.Generation, encounter, timeline,
                                      lookback, minLookback, landing);
        }

        public bool CommitPlayerRestore(RewindPlan plan)
        {
            if (!plan.Accepted || playerId < 0) return false;
            if (!actors.TryGetValue(playerId, out IRewindActor player) || !player.CanRestore) return false;
            if (!player.ApplyRestore(plan.Sample)) return false;

            foreach (var pair in actors)
            {
                if (pair.Key == playerId || !pair.Value.CanRestore) continue;
                if (!rings.TryGetValue(pair.Key, out HistoryRing history)) continue;
                if (!history.TryQuery(plan.Sample.Time, out RewindSample sample)) continue;
                pair.Value.ApplyRestore(sample);
            }

            if (rings.TryGetValue(playerId, out HistoryRing ring)) ring.DropAfter(plan.Sample.Time);
            previous.Clear();
            current.Clear();
            clock.Reset();
            return true;
        }

        public bool TryRestoreActor(int actorId, RewindSample sample)
        {
            if (!actors.TryGetValue(actorId, out IRewindActor actor) || !actor.CanRestore) return false;
            return actor.ApplyRestore(sample);
        }

        private void CaptureLive(double now)
        {
            current.Clear();
            foreach (var pair in actors)
            {
                IRewindActor actor = pair.Value;
                if (!actor.CanRecord) continue;
                var live = new RewindSample
                {
                    ActorId = actor.ActorId,
                    Generation = actor.Generation,
                    Encounter = encounter,
                    Timeline = timeline,
                    Time = now,
                    CanRestore = actor.CanRestore
                };
                actor.WritePose(ref live);
                current[actor.ActorId] = live;
            }
        }

        private void Record(double time, float t)
        {
            foreach (var pair in current)
            {
                RewindSample live = pair.Value;
                RewindSample sample = live;
                if (previous.TryGetValue(pair.Key, out RewindSample prior) && t < 1f - 1e-5f)
                {
                    sample = RewindSample.Lerp(prior, live, t);
                    sample.Time = time;
                    sample.ActorId = live.ActorId;
                    sample.Generation = live.Generation;
                    sample.Encounter = live.Encounter;
                    sample.Timeline = live.Timeline;
                    sample.CanRestore = live.CanRestore;
                }
                else sample.Time = time;

                rings[pair.Key].Push(sample);
            }
        }
    }
}
