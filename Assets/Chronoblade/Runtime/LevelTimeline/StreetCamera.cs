using Chronoblade.CombatSystem;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chronoblade.LevelTimeline
{
    [RequireComponent(typeof(Camera), typeof(DistrictRun))]
    public sealed class StreetCamera : MonoBehaviour
    {
        [SerializeField, Range(2.9f, 6)] private float distance = 4.25f;
        [SerializeField, Range(38, 65)] private float fieldOfView = 50;
        [SerializeField, Range(0, 1)] private float impactMotion = .6f;
        private PlayerController player;
        private Camera view;
        private float yaw, pitch = 9, impulse, elevation;

        private void OnEnable()
        {
            player = GetComponent<DistrictRun>().Player;
            view = GetComponent<Camera>();
            player.HitConfirmed += OnContact;
            view.fieldOfView = fieldOfView;
        }

        private void OnDisable() => player.HitConfirmed -= OnContact;

        private void OnContact(Vector3 point, PlayerAction action) =>
            impulse = impactMotion * (action == PlayerAction.Impact ? 1 : .52f);

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            var pad = Gamepad.current;
            var mouse = Mouse.current;
            Vector2 look = pad == null ? Vector2.zero : pad.rightStick.ReadValue() * (145 * dt);
            if (mouse != null)
            {
                if (mouse.middleButton.isPressed) look += mouse.delta.ReadValue() * .16f;
                distance = Mathf.Clamp(distance - Mathf.Clamp(mouse.scroll.y.ReadValue(), -1, 1) * .22f, 2.9f, 6);
            }
            yaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, -3, 36);
            if (Keyboard.current?.cKey.wasPressedThisFrame == true || pad?.rightStickButton.wasPressedThisFrame == true)
            {
                yaw = 0;
                pitch = 9;
                distance = 4.25f;
            }

            Vector3 feet = player.transform.position;
            elevation = Mathf.Lerp(elevation, feet.y, 1 - Mathf.Exp(-12 * dt));
            float top = player.Character.height;
            Vector3 focus = new Vector3(feet.x, top * .69f + elevation * .78f, feet.z);
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
            Vector3 offset = rotation * new Vector3(.37f, 0, -distance);
            Vector3 eye = focus + offset;
            // Keep the lens inside the open lane, even when orbiting against a facade.
            eye.x = Mathf.Clamp(eye.x, -6, 6);
            eye.z = Mathf.Max(-6, eye.z);
            if (Mathf.Abs(eye.x - focus.x - offset.x) > .01f)
            {
                if (Mathf.Abs(eye.z - focus.z) < 2.8f)
                    eye.z = focus.z + Mathf.Sign(eye.z - focus.z) * 2.8f;
                eye.z = Mathf.Max(-6, eye.z);
                rotation = Quaternion.LookRotation(focus - eye);
            }

            impulse = Mathf.MoveTowards(impulse, 0, dt * 4);
            eye += rotation * Vector3.up * (Mathf.Sin(impulse * 25) * .075f * impulse);
            transform.SetPositionAndRotation(eye, rotation);
            bool rush = player.Machine.State == PlayerAction.Dash;
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, fieldOfView + (rush ? 6 : 0) - impulse * 3, 1 - Mathf.Exp(-15 * dt));
        }
    }
}
