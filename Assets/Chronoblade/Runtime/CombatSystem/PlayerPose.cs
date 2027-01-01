using UnityEngine;

namespace Chronoblade.CombatSystem
{
    // Presentation only. The static prototype mesh is a child, so posing never changes
    // the capsule, facing or the world-space hit query.
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerPose : MonoBehaviour
    {
        [SerializeField] private MeshRenderer model;
        private PlayerController player;
        private LineRenderer arc;
        private Vector3 previous;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            previous = transform.position;
            arc = gameObject.AddComponent<LineRenderer>();
            arc.useWorldSpace = false;
            arc.positionCount = 25;
            arc.sharedMaterial = model.sharedMaterial;
            var glow = new MaterialPropertyBlock();
            glow.SetTexture("_BaseMap", Texture2D.whiteTexture);
            glow.SetTexture("_EmissionMap", Texture2D.whiteTexture);
            glow.SetColor("_EmissionColor", new Color(.1f, 2f, 2.5f));
            arc.SetPropertyBlock(glow);
            arc.enabled = false;
        }

        private void LateUpdate()
        {
            PlayerMachine m = player.Machine;
            if (m == null) return;
            arc.enabled = false;
            Vector3 angles = Vector3.zero;
            float lift = 0;
            if (m.Attack != null)
            {
                float swing = Mathf.InverseLerp(m.Attack.hitStart, m.Attack.hitEnd, m.Elapsed);
                float reset = Mathf.InverseLerp(m.Attack.hitEnd, m.Attack.duration, m.Elapsed);
                float side = m.State == PlayerAction.Ground2 || m.State == PlayerAction.Air2 ? -1 : 1;
                angles.y = side * Mathf.Lerp(-40, 150, swing) * (1 - reset);
                angles.x = m.State == PlayerAction.Launcher ? -20 * (1 - reset) : 12 * (1 - reset);
                if (swing > 0 && reset < .55f)
                    DrawArc(m.State, side, swing, reset);
            }
            else if (m.State == PlayerAction.Dodge)
            {
                float roll = Mathf.Sin(Mathf.PI * m.Elapsed / player.Tuning.dodgeDuration);
                angles.z = 34 * roll;
                lift = .18f * roll;
            }
            else if (m.State == PlayerAction.Plunge) angles.x = 38;
            else if (m.State == PlayerAction.Dash) angles.x = 26;
            else if (m.State == PlayerAction.Airborne) angles.x = -12;
            else if ((transform.position - previous).sqrMagnitude > .00001f)
            {
                angles.x = 9;
                lift = Mathf.Abs(Mathf.Sin(m.Elapsed * 12)) * .09f;
            }
            model.transform.SetLocalPositionAndRotation(Vector3.up * lift, Quaternion.Euler(angles));
            previous = transform.position;
        }

        private void DrawArc(PlayerAction state, float side, float swing, float reset)
        {
            arc.enabled = true;
            arc.startWidth = .012f;
            arc.endWidth = .14f * (1 - reset / .55f);
            for (int i = 0; i < arc.positionCount; i++)
            {
                float fraction = i / (arc.positionCount - 1f);
                float angle = Mathf.Lerp(-1.25f, 1.25f, fraction * swing);
                Vector3 point;
                if (state == PlayerAction.Impact)
                    point = Quaternion.Euler(0, 360 * fraction, 0) * Vector3.forward *
                            (player.Machine.Attack.radius * swing) + Vector3.up * .12f;
                else if (state == PlayerAction.Launcher)
                    point = new Vector3(0, 1.2f + Mathf.Sin(angle) * 1.15f, .8f + Mathf.Cos(angle));
                else
                    point = new Vector3(side * Mathf.Sin(angle) * 2, .8f + fraction * .55f, Mathf.Cos(angle) * 2);
                arc.SetPosition(i, point);
            }
        }
    }
}
