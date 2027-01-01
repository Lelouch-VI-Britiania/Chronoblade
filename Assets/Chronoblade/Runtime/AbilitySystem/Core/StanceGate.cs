using System;

namespace Chronoblade.AbilitySystem
{
    public enum Stance { None, Stop, Haste }

    // Stop and haste are mutually exclusive. Validate the new stance first; a
    // refused switch keeps the current stance. Rewind is a one-shot and does
    // not replace stop or haste.
    public sealed class StanceGate
    {
        public HasteClock Haste { get; }
        public RewindClock Rewind { get; }
        public bool StopActive { get; private set; }
        public Stance Current => StopActive ? Stance.Stop : Haste.Active ? Stance.Haste : Stance.None;

        public StanceGate(HasteClock haste, RewindClock rewind)
        {
            Haste = haste ?? throw new ArgumentNullException(nameof(haste));
            Rewind = rewind ?? throw new ArgumentNullException(nameof(rewind));
        }

        public void SyncStop(bool stopped) => StopActive = stopped;

        public bool TryToggleHaste(Action releaseStop)
        {
            if (Haste.Active) return Haste.Release();
            if (!Haste.Ready) return false;
            if (StopActive)
            {
                if (releaseStop == null) return false;
                releaseStop();
                StopActive = false;
            }
            return Haste.TryStart();
        }

        public bool TryBeginStop(Func<bool> canStartStop, Func<bool> beginStop)
        {
            if (canStartStop == null) throw new ArgumentNullException(nameof(canStartStop));
            if (beginStop == null) throw new ArgumentNullException(nameof(beginStop));
            if (StopActive) return false;
            if (!canStartStop()) return false;
            if (!beginStop())
            {
                StopActive = false;
                return false;
            }
            if (Haste.Active) Haste.Release();
            StopActive = true;
            return true;
        }

        public void Advance(float realDelta)
        {
            Haste.Advance(realDelta);
            Rewind.Advance(realDelta);
        }
    }
}
