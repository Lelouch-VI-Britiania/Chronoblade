using System;

namespace Chronoblade.AbilitySystem
{
    // Rewind is a one-shot action. A refused request does not start cooldown.
    public sealed class RewindClock
    {
        public float Cooldown { get; }
        public float Wait { get; private set; }
        public bool Ready => Wait <= 0f;

        public RewindClock(float cooldown)
        {
            if (!(cooldown >= 0) || float.IsInfinity(cooldown))
                throw new ArgumentOutOfRangeException(nameof(cooldown));
            Cooldown = cooldown;
        }

        public void CommitSuccess()
        {
            Wait = Cooldown;
        }

        public void Advance(float realDelta)
        {
            if (realDelta < 0 || float.IsNaN(realDelta) || float.IsInfinity(realDelta))
                throw new ArgumentOutOfRangeException(nameof(realDelta));
            if (Wait > 0f) Wait = Math.Max(0f, Wait - realDelta);
        }
    }
}
