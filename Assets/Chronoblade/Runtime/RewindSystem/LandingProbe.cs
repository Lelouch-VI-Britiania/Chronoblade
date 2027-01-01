using UnityEngine;

namespace Chronoblade.RewindSystem
{
    public sealed class LandingProbe : ILandingCheck
    {
        private readonly Transform self;
        private readonly float radius;
        private readonly float height;
        private readonly Collider[] overlaps = new Collider[24];

        public LandingProbe(Transform self, float radius, float height)
        {
            this.self = self;
            this.radius = Mathf.Max(.1f, radius);
            this.height = Mathf.Max(this.radius * 2f, height);
        }

        public bool IsSafe(RewindSample sample)
        {
            Vector3 feet = new Vector3(sample.X, sample.Y, sample.Z);
            Vector3 bottom = feet + Vector3.up * radius;
            Vector3 top = feet + Vector3.up * (height - radius);
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius * .92f, overlaps,
                                                       ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = overlaps[i];
                if (hit == null) continue;
                if (self != null && (hit.transform == self || hit.transform.IsChildOf(self))) continue;
                if (hit.GetComponent<CharacterController>() != null) continue;
                // The walkable floor sits under the capsule; only taller blockers occupy the pose.
                if (hit.bounds.max.y <= feet.y + .12f) continue;
                return false;
            }

            if (!sample.Grounded) return true;
            return Physics.Raycast(feet + Vector3.up * .35f, Vector3.down, .7f, ~0, QueryTriggerInteraction.Ignore);
        }
    }
}
