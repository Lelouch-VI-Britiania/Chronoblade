using Chronoblade.Timing;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chronoblade.Lab
{
    [RequireComponent(typeof(Camera))]
    public sealed class TimeDomainLab : MonoBehaviour
    {
        [SerializeField] private LabMotion[] participants;
        [SerializeField] private Transform player;
        [SerializeField, Min(0.1f)] private float stopSeconds = 3f;
        [SerializeField] private float moveSpeed = 5.5f;
        [SerializeField] private float arenaRadius = 6.3f;
        [SerializeField] private float orbitSpeed = 95f;

        private Camera view;
        private Color clearColor;
        private float yaw;
        private float pitch;

        public TimeManager Manager { get; } = new TimeManager();
        public LocalTimeDomain Clock => Manager.Clock;
        public float StopDuration => stopSeconds;

        private void Awake()
        {
            view = GetComponent<Camera>();
            clearColor = view.backgroundColor;
            pitch = transform.eulerAngles.x;
        }

        private void OnEnable()
        {
            Clock.StopChanged += ShowStop;
            if (participants == null) return;
            for (int i = 0; i < participants.Length; i++)
            {
                LabMotion participant = participants[i];
                if (participant != null)
                    Manager.Register(participant, participant.Domain);
            }
        }

        private void OnDisable()
        {
            Clock.StopChanged -= ShowStop;
            if (participants != null)
            {
                for (int i = 0; i < participants.Length; i++)
                {
                    LabMotion participant = participants[i];
                    if (participant != null)
                        Manager.Unregister(participant);
                }
            }
            view.backgroundColor = clearColor;
        }

        private void ShowStop(bool stopped)
        {
            view.backgroundColor = stopped ? new Color(0.025f, 0.14f, 0.21f) : clearColor;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            Manager.Advance(dt);

            // Input changes the state at the end of the elapsed interval, never retroactively.
            Keyboard keys = Keyboard.current;
            if (keys == null) return;
            if (keys.spaceKey.wasPressedThisFrame)
            {
                if (Manager.IsStopped) Manager.Resume();
                else Manager.TryStop(stopSeconds);
            }

            yaw += (keys.eKey.ReadValue() - keys.qKey.ReadValue()) * orbitSpeed * dt;
            Vector3 input = new Vector3(keys.dKey.ReadValue() - keys.aKey.ReadValue(), 0,
                                        keys.wKey.ReadValue() - keys.sKey.ReadValue());
            if (input.sqrMagnitude > 0)
            {
                Vector3 direction = Quaternion.Euler(0, yaw, 0) * input.normalized;
                Vector3 next = player.position + direction * (moveSpeed * dt);
                player.SetPositionAndRotation(Vector3.ClampMagnitude(next, arenaRadius),
                                              Quaternion.LookRotation(direction));
            }
        }

        private void LateUpdate()
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
            Vector3 focus = player.position * 0.12f;
            transform.SetPositionAndRotation(focus + rotation * (Vector3.back * 20f), rotation);
            view.orthographicSize = Mathf.Max(6.8f, 9f / view.aspect);
        }
    }
}
