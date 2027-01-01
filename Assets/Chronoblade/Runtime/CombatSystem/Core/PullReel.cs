using System;

namespace Chronoblade.CombatSystem
{
    // Reels a pulled body toward a landing point in front of the player.
    // Already-close targets keep their spacing so the pull never shoves them away.
    public static class PullReel
    {
        public static void Landing(
            float playerX, float playerZ, float forwardX, float forwardZ,
            float targetX, float targetZ, float landDistance,
            out float x, out float z)
        {
            float length = (float)Math.Sqrt(forwardX * forwardX + forwardZ * forwardZ);
            if (length < 1e-5f)
            {
                forwardX = 0;
                forwardZ = 1;
            }
            else
            {
                forwardX /= length;
                forwardZ /= length;
            }

            float dx = targetX - playerX;
            float dz = targetZ - playerZ;
            float dist = (float)Math.Sqrt(dx * dx + dz * dz);
            float keep = dist < landDistance ? dist : landDistance;
            if (keep < 0) keep = 0;
            x = playerX + forwardX * keep;
            z = playerZ + forwardZ * keep;
        }

        public static void Step(
            float fromX, float fromZ, float toX, float toZ, float t,
            out float x, out float z)
        {
            if (t <= 0)
            {
                x = fromX;
                z = fromZ;
                return;
            }
            if (t >= 1)
            {
                x = toX;
                z = toZ;
                return;
            }
            float u = 1 - (1 - t) * (1 - t);
            x = fromX + (toX - fromX) * u;
            z = fromZ + (toZ - fromZ) * u;
        }
    }
}
