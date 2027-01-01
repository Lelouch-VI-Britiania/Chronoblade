using Chronoblade.CombatSystem;
using UnityEngine;

namespace Chronoblade.RewindSystem
{
    public sealed class PlayerRewindActor : IRewindActor
    {
        private readonly PlayerController player;
        public int ActorId => 1;
        public int Generation { get; private set; } = 1;
        public bool CanRecord => player != null && player.isActiveAndEnabled && player.Machine != null;
        public bool CanRestore => true;

        public PlayerRewindActor(PlayerController player)
        {
            this.player = player;
        }

        public void BumpGeneration() => Generation++;

        public void WritePose(ref RewindSample sample)
        {
            Vector3 position = player.transform.position;
            Vector3 planar = player.LastPlanarVelocity;
            sample.X = position.x;
            sample.Y = position.y;
            sample.Z = position.z;
            sample.Yaw = player.transform.eulerAngles.y;
            sample.VelX = planar.x;
            sample.VelY = player.Machine.VerticalSpeed;
            sample.VelZ = planar.z;
            sample.Health = player.Machine.Health;
            sample.Grounded = player.Machine.Grounded;
        }

        public bool ApplyRestore(RewindSample sample)
        {
            if (!CanRestore) return false;
            return player.RestorePose(new Vector3(sample.X, sample.Y, sample.Z), sample.Yaw,
                                      sample.Health, sample.VelY, sample.Grounded);
        }
    }
}
