using System;

namespace Chronoblade.RewindSystem
{
    public struct RewindSample
    {
        public int ActorId;
        public int Generation;
        public int Encounter;
        public int Timeline;
        public double Time;
        public float X, Y, Z;
        public float Yaw;
        public float VelX, VelY, VelZ;
        public int Health;
        public bool Grounded;
        public bool CanRestore;

        public static RewindSample Lerp(RewindSample a, RewindSample b, float t)
        {
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            return new RewindSample
            {
                ActorId = b.ActorId,
                Generation = b.Generation,
                Encounter = b.Encounter,
                Timeline = b.Timeline,
                Time = a.Time + (b.Time - a.Time) * t,
                X = a.X + (b.X - a.X) * t,
                Y = a.Y + (b.Y - a.Y) * t,
                Z = a.Z + (b.Z - a.Z) * t,
                Yaw = LerpAngle(a.Yaw, b.Yaw, t),
                VelX = a.VelX + (b.VelX - a.VelX) * t,
                VelY = a.VelY + (b.VelY - a.VelY) * t,
                VelZ = a.VelZ + (b.VelZ - a.VelZ) * t,
                Health = t < 1f ? a.Health : b.Health,
                Grounded = t < 1f ? a.Grounded : b.Grounded,
                CanRestore = b.CanRestore
            };
        }

        private static float LerpAngle(float a, float b, float t)
        {
            float delta = b - a;
            while (delta > 180f) delta -= 360f;
            while (delta < -180f) delta += 360f;
            return a + delta * t;
        }
    }

    public interface IRewindActor
    {
        int ActorId { get; }
        int Generation { get; }
        bool CanRecord { get; }
        bool CanRestore { get; }
        void WritePose(ref RewindSample sample);
        bool ApplyRestore(RewindSample sample);
    }

    public interface ILandingCheck
    {
        bool IsSafe(RewindSample sample);
    }

    public enum RewindRefuse
    {
        None,
        Cooldown,
        Dead,
        HistoryShort,
        EncounterChanged,
        NoSafePoint,
        NotRestorable
    }

    public sealed class RewindPlan
    {
        public bool Accepted;
        public RewindRefuse Reason;
        public RewindSample Sample;
        public float Lookback;
    }
}
