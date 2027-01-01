using System;

namespace Chronoblade.RewindSystem
{
    // One actor, 0.05 s samples, at most 3 s. Including both ends that is 60
    // intervals and 61 samples. Expired samples drop by timestamp.
    public sealed class HistoryRing
    {
        public const double Interval = 0.05;
        public const double Horizon = 3.0;
        public const int Capacity = 61;

        private readonly RewindSample[] samples = new RewindSample[Capacity];
        private int start;
        private int count;

        public int Count => count;
        public RewindSample Oldest => count == 0 ? default(RewindSample) : samples[start];
        public RewindSample Newest => count == 0 ? default(RewindSample) : samples[Index(count - 1)];
        public double Span => count < 2 ? 0 : Newest.Time - Oldest.Time;

        public void Clear()
        {
            start = 0;
            count = 0;
        }

        public void Push(RewindSample sample)
        {
            if (count > 0 && sample.Time + 1e-9 < Newest.Time)
                throw new ArgumentOutOfRangeException(nameof(sample), "History samples must be chronological.");

            if (count == Capacity)
            {
                start = (start + 1) % Capacity;
                count--;
            }

            samples[Index(count)] = sample;
            count++;
            Expire(sample.Time);
        }

        public void Expire(double now)
        {
            double cutoff = now - Horizon;
            while (count > 0 && Oldest.Time < cutoff - 1e-9)
            {
                start = (start + 1) % Capacity;
                count--;
            }
        }

        public void DropAfter(double time)
        {
            while (count > 0 && Newest.Time > time + 1e-9)
                count--;
        }

        public bool TryQuery(double time, out RewindSample sample)
        {
            sample = default(RewindSample);
            if (count == 0) return false;
            if (time <= Oldest.Time + 1e-9)
            {
                sample = Oldest;
                return true;
            }
            if (time >= Newest.Time - 1e-9)
            {
                sample = Newest;
                return true;
            }

            for (int i = 1; i < count; i++)
            {
                RewindSample next = samples[Index(i)];
                if (next.Time + 1e-9 < time) continue;
                RewindSample prev = samples[Index(i - 1)];
                double span = next.Time - prev.Time;
                float t = span <= 1e-9 ? 1f : (float)((time - prev.Time) / span);
                sample = RewindSample.Lerp(prev, next, t);
                sample.Time = time;
                return true;
            }

            sample = Newest;
            return true;
        }

        public RewindSample At(int index) => samples[Index(index)];

        private int Index(int offset) => (start + offset) % Capacity;
    }
}
