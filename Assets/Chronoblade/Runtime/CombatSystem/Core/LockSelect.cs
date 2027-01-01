using System;

namespace Chronoblade.CombatSystem
{
    public struct LockCandidate
    {
        public int Id;
        public float X, Z;
        public bool Alive;
    }

    // Planar lock-on picker. Front targets win first; a close body slightly
    // behind the player can still be taken so a dodge past an enemy does not
    // drop the only nearby threat.
    public static class LockSelect
    {
        public const float Range = 16f;

        public static int Choose(
            float originX, float originZ, float forwardX, float forwardZ,
            LockCandidate[] items, int count, float range)
        {
            if (items == null || count <= 0) return -1;
            float length = (float)Math.Sqrt(forwardX * forwardX + forwardZ * forwardZ);
            if (length < 1e-5f)
            {
                forwardX = 0f;
                forwardZ = 1f;
            }
            else
            {
                forwardX /= length;
                forwardZ /= length;
            }

            int best = -1;
            float bestScore = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (!items[i].Alive) continue;
                float dx = items[i].X - originX;
                float dz = items[i].Z - originZ;
                float dist = (float)Math.Sqrt(dx * dx + dz * dz);
                if (dist > range || dist < 1e-4f) continue;
                float dot = (dx * forwardX + dz * forwardZ) / dist;
                if (dot < -.15f && dist > 3.2f) continue;
                float score = dist * (1.35f - .55f * Math.Max(0f, dot));
                if (score >= bestScore) continue;
                bestScore = score;
                best = i;
            }
            return best;
        }

        public static int Cycle(
            float originX, float originZ,
            LockCandidate[] items, int count, int current, int step)
        {
            if (items == null || count <= 0 || step == 0) return current;
            int[] order = new int[count];
            float[] angles = new float[count];
            int alive = 0;
            for (int i = 0; i < count; i++)
            {
                if (!items[i].Alive) continue;
                order[alive] = i;
                angles[alive] = (float)Math.Atan2(items[i].X - originX, items[i].Z - originZ);
                alive++;
            }
            if (alive == 0) return -1;
            if (alive == 1) return order[0];

            for (int i = 1; i < alive; i++)
            {
                int index = order[i];
                float angle = angles[i];
                int j = i;
                while (j > 0 && angles[j - 1] > angle)
                {
                    order[j] = order[j - 1];
                    angles[j] = angles[j - 1];
                    j--;
                }
                order[j] = index;
                angles[j] = angle;
            }

            int slot = 0;
            for (int i = 0; i < alive; i++)
                if (order[i] == current) { slot = i; break; }
            int next = slot + (step > 0 ? 1 : -1);
            if (next < 0) next = alive - 1;
            if (next >= alive) next = 0;
            return order[next];
        }
    }
}
