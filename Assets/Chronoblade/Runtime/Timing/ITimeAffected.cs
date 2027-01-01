namespace Chronoblade.Timing
{
    public interface ITimeAffected
    {
        bool IsStopImmune { get; }

        // Advance simulation only here. Frozen objects receive no tick, even with zero delta.
        void Tick(float deltaSeconds);
    }
}
