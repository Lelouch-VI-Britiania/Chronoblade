using System;

namespace Chronoblade.RewindSystem
{
    // Unscaled sample clock. A long frame emits every crossed 0.05 s stamp
    // instead of copying the same end-of-frame pose more than once.
    public sealed class SampleClock
    {
        public const double Interval = HistoryRing.Interval;
        private bool primed;
        private double next;
        private double last;

        public double Last => last;
        public bool Primed => primed;

        public void Reset()
        {
            primed = false;
            next = 0;
            last = 0;
        }

        public void Advance(double now, Action<double, float> emit)
        {
            if (emit == null) throw new ArgumentNullException(nameof(emit));
            if (double.IsNaN(now) || double.IsInfinity(now) || now < 0)
                throw new ArgumentOutOfRangeException(nameof(now));

            if (!primed)
            {
                primed = true;
                last = now;
                next = now + Interval;
                emit(now, 1f);
                return;
            }

            if (now + 1e-9 < last) throw new ArgumentOutOfRangeException(nameof(now));
            double span = now - last;
            while (next <= now + 1e-9)
            {
                float t = span <= 1e-9 ? 1f : (float)((next - last) / span);
                emit(next, t);
                next += Interval;
            }
            last = now;
        }
    }
}
