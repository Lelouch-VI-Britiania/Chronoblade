using UnityEngine;

namespace Chronoblade.RewindSystem
{
    // Explicit record mark for key enemies and key projectiles. Restore stays
    // off unless a designer deliberately grants it; player rewind ignores this.
    public sealed class MarkedRewindActor : MonoBehaviour, IRewindActor
    {
        [SerializeField] private bool record = true;
        [SerializeField] private bool restore;
        [SerializeField] private int actorId;
        private Vector3 lastPosition;
        private Vector3 velocity;
        private int generation = 1;

        public int ActorId => actorId != 0 ? actorId : GetInstanceID();
        public int Generation => generation;
        public bool CanRecord => record && isActiveAndEnabled;
        public bool CanRestore => restore;

        private void OnEnable() => lastPosition = transform.position;

        private void LateUpdate()
        {
            float dt = Mathf.Max(Time.unscaledDeltaTime, 1e-4f);
            velocity = (transform.position - lastPosition) / dt;
            lastPosition = transform.position;
        }

        public void Configure(bool canRecord, bool canRestore, int id)
        {
            record = canRecord;
            restore = canRestore;
            actorId = id;
        }

        public void BumpGeneration() => generation++;

        public void WritePose(ref RewindSample sample)
        {
            Vector3 position = transform.position;
            sample.X = position.x;
            sample.Y = position.y;
            sample.Z = position.z;
            sample.Yaw = transform.eulerAngles.y;
            sample.VelX = velocity.x;
            sample.VelY = velocity.y;
            sample.VelZ = velocity.z;
            sample.Health = 1;
            sample.Grounded = true;
        }

        public bool ApplyRestore(RewindSample sample)
        {
            if (!restore) return false;
            transform.SetPositionAndRotation(new Vector3(sample.X, sample.Y, sample.Z),
                                             Quaternion.Euler(0f, sample.Yaw, 0f));
            return true;
        }
    }
}
