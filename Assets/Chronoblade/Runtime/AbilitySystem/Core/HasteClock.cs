using System;

namespace Chronoblade.AbilitySystem
{
    // Haste is a timed stance. Cooldown starts on a successful trigger and uses
    // unscaled time. Early release is free and does not reset the cooldown.
    public sealed class HasteClock
    {
        public float Duration { get; }
        public float Cooldown { get; }
        public float Remaining { get; private set; }
        public float Wait { get; private set; }
        public bool Active => Remaining > 0f;
        public bool Ready => !Active && Wait <= 0f;

        public HasteClock(float duration, float cooldown)
        {
            if (!(duration > 0) || float.IsInfinity(duration) || !(cooldown >= 0) || float.IsInfinity(cooldown))
                throw new ArgumentOutOfRangeException(nameof(duration));
            Duration = duration;
            Cooldown = cooldown;
        }

        public bool TryStart()
        {
            if (!Ready) return false;
            Remaining = Duration;
            Wait = Cooldown;
            return true;
        }

        public bool Release()
        {
            if (!Active) return false;
            Remaining = 0f;
            return true;
        }

        public void Advance(float realDelta)
        {
            if (realDelta < 0 || float.IsNaN(realDelta) || float.IsInfinity(realDelta))
                throw new ArgumentOutOfRangeException(nameof(realDelta));
            if (Wait > 0f) Wait = Math.Max(0f, Wait - realDelta);
            if (!Active) return;
            Remaining = Math.Max(0f, Remaining - realDelta);
        }
    }
}
