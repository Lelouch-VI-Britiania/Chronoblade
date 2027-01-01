using Chronoblade.Timing;
using UnityEngine;

namespace Chronoblade.Lab
{
    // Kinematic probes only: no Animator, physics or independent Update drives these transforms.
    public sealed class LabMotion : MonoBehaviour, ITimeAffected
    {
        private enum Path { Patrol, Orbit }

        [SerializeField] private bool stopImmune;
        [SerializeField] private TimeDomain domain = TimeDomain.Enemy;
        [SerializeField] private Path path;
        [SerializeField, Min(0.1f)] private float cycleSeconds = 4f;
        [SerializeField] private Vector3 patrolOffset;

        private Vector3 origin;
        private Quaternion facing;
        private float phase;

        public bool IsStopImmune => stopImmune;
        public TimeDomain Domain => domain;

        private void Awake()
        {
            origin = transform.localPosition;
            facing = transform.localRotation;
        }

        public void Tick(float deltaSeconds)
        {
            if (!isActiveAndEnabled) return;

            phase = Mathf.Repeat(phase + deltaSeconds / cycleSeconds, 1f);
            if (path == Path.Patrol)
            {
                transform.localPosition = origin + patrolOffset * Mathf.Sin(phase * 2f * Mathf.PI);
                return;
            }

            // The dial's pivot is at the origin; the bolt starts on its outer track.
            Quaternion turn = Quaternion.AngleAxis(phase * 360f, Vector3.up);
            transform.SetLocalPositionAndRotation(turn * origin, turn * facing);
        }
    }
}
