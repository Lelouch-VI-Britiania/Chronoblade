using System;

namespace Chronoblade.CombatSystem
{
    public enum PullRefusal
    {
        None, NoTarget, Anchored, Airborne
    }

    // Planar snapshot used by the offline selector. Anchored covers street Anchors
    // and any later boss that must not be freely pulled.
    public struct PullCandidate
    {
        public int Id;
        public float X, Z;
        public bool Alive;
        public bool Anchored;
        public bool Boss;
        public bool Airborne;
    }

    // Lock-on wins when a live lock exists. Otherwise pick the nearest pullable
    // body in front. If nothing pullable is in front, refuse with the reason of
    // the anchored or airborne body that blocked the attempt.
    public static class PullSelect
    {
        public static PullRefusal Choose(
            float originX, float originZ, float forwardX, float forwardZ,
            PullCandidate[] candidates, int count, int lockedId,
            float range, float minDot, out int chosenId)
        {
            chosenId = -1;
            if (candidates == null || count <= 0 || range <= 0)
                return PullRefusal.NoTarget;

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

            if (lockedId >= 0)
            {
                for (int i = 0; i < count; i++)
                {
                    PullCandidate locked = candidates[i];
                    if (locked.Id != lockedId) continue;
                    return Accept(locked, originX, originZ, range, out chosenId);
                }
                return PullRefusal.NoTarget;
            }

            int bestPull = -1;
            float bestPullDist = float.MaxValue;
            bool sawAnchored = false;
            bool sawAirborne = false;
            float rangeSq = range * range;

            for (int i = 0; i < count; i++)
            {
                PullCandidate candidate = candidates[i];
                if (!candidate.Alive) continue;
                float dx = candidate.X - originX;
                float dz = candidate.Z - originZ;
                float distSq = dx * dx + dz * dz;
                if (distSq > rangeSq || distSq < 1e-8f) continue;
                float dist = (float)Math.Sqrt(distSq);
                float dot = (dx * forwardX + dz * forwardZ) / dist;
                if (dot < minDot) continue;

                if (candidate.Anchored || candidate.Boss)
                {
                    sawAnchored = true;
                    continue;
                }
                if (candidate.Airborne)
                {
                    sawAirborne = true;
                    continue;
                }
                if (dist >= bestPullDist) continue;
                bestPullDist = dist;
                bestPull = candidate.Id;
            }

            if (bestPull >= 0)
            {
                chosenId = bestPull;
                return PullRefusal.None;
            }
            if (sawAnchored) return PullRefusal.Anchored;
            if (sawAirborne) return PullRefusal.Airborne;
            return PullRefusal.NoTarget;
        }

        private static PullRefusal Accept(
            PullCandidate candidate, float originX, float originZ, float range, out int chosenId)
        {
            chosenId = -1;
            if (!candidate.Alive) return PullRefusal.NoTarget;
            float dx = candidate.X - originX;
            float dz = candidate.Z - originZ;
            if (dx * dx + dz * dz > range * range) return PullRefusal.NoTarget;
            if (candidate.Anchored || candidate.Boss) return PullRefusal.Anchored;
            if (candidate.Airborne) return PullRefusal.Airborne;
            chosenId = candidate.Id;
            return PullRefusal.None;
        }
    }
}
