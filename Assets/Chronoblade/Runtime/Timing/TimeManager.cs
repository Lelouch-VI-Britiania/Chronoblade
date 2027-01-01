using System;
using System.Collections.Generic;

namespace Chronoblade.Timing
{
    // Groups ITimeAffected objects by domain. Stop freezes Enemy, Projectile and
    // Environment only. Player and UI keep their own scale. This type never writes
    // Unity's global Time.timeScale.
    public sealed class TimeManager
    {
        private const int DomainCount = 5;

        private readonly LocalTimeDomain clock = new LocalTimeDomain();
        private readonly float[] scales = { 1f, 1f, 1f, 1f, 1f };
        private readonly List<Entry> entries = new List<Entry>(16);
        private int advanceDepth;

        public LocalTimeDomain Clock => clock;
        public bool IsStopped => clock.IsStopped;
        public int RegisteredCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < entries.Count; i++)
                    if (!entries[i].Removed) count++;
                return count;
            }
        }

        public event Action<bool> StopChanged
        {
            add => clock.StopChanged += value;
            remove => clock.StopChanged -= value;
        }

        public void SetDomainScale(TimeDomain domain, float scale)
        {
            int index = DomainIndex(domain);
            if (scale < 0f || float.IsNaN(scale) || float.IsInfinity(scale))
                throw new ArgumentOutOfRangeException(nameof(scale));
            scales[index] = scale;
        }

        public float GetDomainScale(TimeDomain domain) => scales[DomainIndex(domain)];

        public void Register(ITimeAffected target, TimeDomain domain)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            DomainIndex(domain);

            int existing = IndexOf(target);
            if (existing >= 0)
            {
                if (!entries[existing].Removed)
                    throw new InvalidOperationException("Target is already registered.");
                entries[existing].Removed = false;
                entries[existing].Domain = domain;
                return;
            }

            entries.Add(new Entry { Target = target, Domain = domain });
        }

        public void Unregister(ITimeAffected target)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            int index = IndexOf(target);
            if (index < 0 || entries[index].Removed) return;

            if (advanceDepth > 0) entries[index].Removed = true;
            else entries.RemoveAt(index);
        }

        public bool TryStop(float duration) => clock.TryStop(duration);

        public void Resume() => clock.Resume();

        public void Advance(float realDelta)
        {
            float localDelta = clock.AdvanceClock(realDelta);
            if (realDelta == 0f) return;

            advanceDepth++;
            try
            {
                int count = entries.Count;
                for (int i = 0; i < count; i++)
                {
                    Entry entry = entries[i];
                    if (entry.Removed) continue;

                    float baseDelta = StopAffects(entry.Domain) && !entry.Target.IsStopImmune
                        ? localDelta
                        : realDelta;
                    float delta = baseDelta * scales[(int)entry.Domain];
                    if (delta > 0f)
                        entry.Target.Tick(delta);
                }
            }
            finally
            {
                advanceDepth--;
                if (advanceDepth == 0) Compact();
            }
        }

        public static bool StopAffects(TimeDomain domain)
        {
            return domain == TimeDomain.Enemy
                || domain == TimeDomain.Projectile
                || domain == TimeDomain.Environment;
        }

        private static int DomainIndex(TimeDomain domain)
        {
            int index = (int)domain;
            if ((uint)index >= DomainCount)
                throw new ArgumentOutOfRangeException(nameof(domain));
            return index;
        }

        private int IndexOf(ITimeAffected target)
        {
            for (int i = 0; i < entries.Count; i++)
                if (ReferenceEquals(entries[i].Target, target)) return i;
            return -1;
        }

        private void Compact()
        {
            for (int i = entries.Count - 1; i >= 0; i--)
                if (entries[i].Removed) entries.RemoveAt(i);
        }

        private sealed class Entry
        {
            public ITimeAffected Target;
            public TimeDomain Domain;
            public bool Removed;
        }
    }
}
