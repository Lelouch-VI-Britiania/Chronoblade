namespace Chronoblade.AbilitySystem
{
    // Street stop stays on the local enemy clock. Ability code only asks whether
    // stop is active and requests a release or a validated start.
    public interface IStopBridge
    {
        bool Stopped { get; }
        bool StopReady { get; }
        bool TryBeginStop();
        void ReleaseStop();
        int EncounterId { get; }
        int TimelineId { get; }
    }
}
