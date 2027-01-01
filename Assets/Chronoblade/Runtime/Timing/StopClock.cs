using System;

namespace Chronoblade.Timing
{
    // Street stop is a toggle with a cooldown. The domain still owns the frozen interval;
    // this clock only decides when another stop may begin.
    public sealed class StopClock
    {
        public float Duration { get; }
        public float Cooldown { get; }
        public float Wait { get; private set; }
        public bool Ready => Wait <= 0f;

        public StopClock(float duration, float cooldown)
        {
            if (!(duration > 0) || float.IsInfinity(duration) || !(cooldown >= 0) || float.IsInfinity(cooldown))
                throw new ArgumentOutOfRangeException(nameof(duration));
            Duration = duration;
            Cooldown = cooldown;
        }

        public bool Toggle(LocalTimeDomain domain)
        {
            if (domain == null) throw new ArgumentNullException(nameof(domain));
            if (domain.IsStopped)
            {
                domain.Resume();
                Wait = Cooldown;
                return true;
            }

            return Ready && domain.TryStop(Duration);
        }

        public void Advance(float realDelta, bool stoppedBefore, bool stoppedNow)
        {
            if (realDelta < 0 || float.IsNaN(realDelta) || float.IsInfinity(realDelta))
                throw new ArgumentOutOfRangeException(nameof(realDelta));
            if (stoppedBefore && !stoppedNow) Wait = Cooldown;
            else if (!stoppedNow) Wait = Math.Max(0f, Wait - realDelta);
        }
    }
}
