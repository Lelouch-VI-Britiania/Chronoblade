using System;

namespace Chronoblade.RewindSystem
{
    public static class RewindPlanner
    {
        public static RewindPlan Plan(
            HistoryRing history,
            double now,
            int health,
            int generation,
            int encounter,
            int timeline,
            float lookback,
            float minLookback,
            ILandingCheck landing)
        {
            var plan = new RewindPlan();
            if (health <= 0)
            {
                plan.Reason = RewindRefuse.Dead;
                return plan;
            }
            if (history == null || history.Count == 0 || history.Span + 1e-6 < lookback)
            {
                plan.Reason = RewindRefuse.HistoryShort;
                return plan;
            }

            double oldestAllowed = now - lookback;
            double newestAllowed = now - minLookback;
            for (double target = oldestAllowed; target <= newestAllowed + 1e-9; target += HistoryRing.Interval)
            {
                if (!history.TryQuery(target, out RewindSample sample)) continue;
                if (sample.Generation != generation || sample.Encounter != encounter || sample.Timeline != timeline)
                {
                    plan.Reason = RewindRefuse.EncounterChanged;
                    continue;
                }
                if (sample.Health <= 0) continue;
                if (!sample.CanRestore)
                {
                    plan.Reason = RewindRefuse.NotRestorable;
                    return plan;
                }
                if (landing != null && !landing.IsSafe(sample)) continue;

                plan.Accepted = true;
                plan.Reason = RewindRefuse.None;
                plan.Sample = sample;
                plan.Lookback = (float)(now - sample.Time);
                return plan;
            }

            if (plan.Reason == RewindRefuse.None) plan.Reason = RewindRefuse.NoSafePoint;
            return plan;
        }
    }
}
