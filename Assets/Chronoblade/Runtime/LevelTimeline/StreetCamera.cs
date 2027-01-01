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
        [SerializeField, Range(0, 1)] private float impactMotion = .78f;
        private PlayerController player;
        private Camera view;
        private float yaw, pitch = 9, impulse, elevation, lockBlend;

        private void OnEnable()
        {
            player = GetComponent<DistrictRun>().Player;
            view = GetComponent<Camera>();
            player.HitConfirmed += OnContact;
            player.Harmed += OnHarmed;
            view.fieldOfView = fieldOfView;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OnDisable()
        {
            if (player != null)
            {
                player.HitConfirmed -= OnContact;
                player.Harmed -= OnHarmed;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnContact(Vector3 point, PlayerAction action) =>
            impulse = impactMotion * (action == PlayerAction.Impact || action == PlayerAction.Ground3 ? 1.15f : .62f);

        private void OnHarmed(int damage) => impulse = Mathf.Max(impulse, impactMotion * .7f);

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            var pad = Gamepad.current;
            var mouse = Mouse.current;
            bool locked = player.LockedTarget != null;
            lockBlend = Mathf.MoveTowards(lockBlend, locked ? 1f : 0f, dt * 6f);
            float lookScale = locked ? .42f : 1f;
            Vector2 look = pad == null ? Vector2.zero : pad.rightStick.ReadValue() * (145 * lookScale * dt);
            if (mouse != null)
            {
                look += mouse.delta.ReadValue() * (.11f * lookScale);
                if (!locked)
                    distance = Mathf.Clamp(distance - Mathf.Clamp(mouse.scroll.y.ReadValue(), -1, 1) * .22f, 2.9f, 6);
            }
            yaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, -3, 36);
            if (Keyboard.current?.cKey.wasPressedThisFrame == true)
            {
                yaw = 0;
                pitch = 9;
                distance = 4.25f;
            }

            Vector3 feet = player.transform.position;
            elevation = Mathf.Lerp(elevation, feet.y, 1 - Mathf.Exp(-12 * dt));
            float top = player.Character.height;
            Vector3 focus = new Vector3(feet.x, top * .69f + elevation * .78f, feet.z);
            if (locked)
            {
                Vector3 mark = player.LockedTarget.position + Vector3.up * 1.15f;
                Vector3 toward = mark - focus;
                toward.y = 0;
                if (toward.sqrMagnitude > .04f)
                {
                    float wantYaw = Mathf.Atan2(toward.x, toward.z) * Mathf.Rad2Deg;
                    yaw = Mathf.LerpAngle(yaw, wantYaw, 1 - Mathf.Exp(-7.5f * dt));
                }
                focus = Vector3.Lerp(focus, Vector3.Lerp(focus, mark, .38f), lockBlend);
            }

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

            impulse = Mathf.MoveTowards(impulse, 0, dt * 5.2f);
            eye += rotation * Vector3.up * (Mathf.Sin(impulse * 28) * .09f * impulse);
            transform.SetPositionAndRotation(eye, rotation);
            bool rush = player.Machine.State == PlayerAction.Dash;
            bool cut = player.Machine.Attack != null;
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, fieldOfView + (rush ? 7 : 0) + (cut ? 1.4f : 0) - impulse * 4.2f, 1 - Mathf.Exp(-16 * dt));
        }
    }
}
