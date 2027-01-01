using System;
using System.Collections.Generic;

namespace Chronoblade.Timing
{
    // One instance per independently stoppable group. No Unity clock or global registry.
    public sealed class LocalTimeDomain
    {
        public double RealSeconds { get; private set; }
        public double LocalSeconds { get; private set; }
        public double StopRemaining { get; private set; }
        public bool IsStopped => StopRemaining > 0;

        public event Action<bool> StopChanged;

        public bool TryStop(float duration)
        {
            if (IsStopped || !(duration > 0) || float.IsInfinity(duration))
                return false;

            StopRemaining = duration;
            StopChanged?.Invoke(true);
            return true;
        }

        public void Resume()
        {
            if (!IsStopped) return;

            StopRemaining = 0;
            StopChanged?.Invoke(false);
        }

        public void Advance(float realDelta, IReadOnlyList<ITimeAffected> targets)
        {
            if (realDelta < 0 || float.IsNaN(realDelta) || float.IsInfinity(realDelta))
                throw new ArgumentOutOfRangeException(nameof(realDelta));
            if (realDelta == 0) return;

            // If Stop expires mid-frame only the tail of this frame belongs to local time.
            double frozen = Math.Min(StopRemaining, realDelta);
            double localDelta = realDelta - frozen;
            RealSeconds += realDelta;
            LocalSeconds += localDelta;
            StopRemaining -= frozen;
            if (frozen > 0 && !IsStopped)
                StopChanged?.Invoke(false);

            for (int i = 0; i < targets.Count; i++)
            {
                ITimeAffected target = targets[i];
                float delta = target.IsStopImmune ? realDelta : (float)localDelta;
                if (delta > 0)
                    target.Tick(delta);
            }
        }
    }
}
