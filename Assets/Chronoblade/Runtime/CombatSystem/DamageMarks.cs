using System.Collections.Generic;
using UnityEngine;

namespace Chronoblade.CombatSystem
{
    // World-space damage ticks. Presentation only; it never writes combat state.
    [RequireComponent(typeof(PlayerController)), DisallowMultipleComponent]
    public sealed class DamageMarks : MonoBehaviour
    {
        [SerializeField] private Font font;
        private static readonly Color Paper = new Color32(243, 242, 225, 255);
        private static readonly Color Gold = new Color32(255, 195, 121, 255);
        private static readonly Color Danger = new Color32(255, 96, 75, 255);
        private readonly List<Mark> marks = new List<Mark>(16);
        private PlayerController player;
        private GUIStyle type;

        private struct Mark
        {
            public Vector3 Point;
            public int Amount;
            public float Born;
            public bool Incoming;
            public bool Heavy;
        }

        private void Awake() => player = GetComponent<PlayerController>();

        private void OnEnable()
        {
            player.HitLanded += OnHit;
            player.Harmed += OnHarmed;
        }

        private void OnDisable()
        {
            player.HitLanded -= OnHit;
            player.Harmed -= OnHarmed;
        }

        private void OnHit(Vector3 point, IHitTarget target, PlayerAction action, int damage, int attackSerial)
        {
            marks.Add(new Mark
            {
                Point = point + Vector3.up * .35f,
                Amount = damage,
                Born = Time.unscaledTime,
                Heavy = action == PlayerAction.Ground3 || action == PlayerAction.Air3 ||
                        action == PlayerAction.Launcher || action == PlayerAction.Impact
            });
        }

        private void OnHarmed(int damage)
        {
            marks.Add(new Mark
            {
                Point = transform.position + Vector3.up * (player.Character != null ? player.Character.height : 1.8f),
                Amount = damage,
                Born = Time.unscaledTime,
                Incoming = true
            });
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || Camera.main == null) return;
            type ??= new GUIStyle { font = font, alignment = TextAnchor.MiddleCenter };
            float now = Time.unscaledTime;
            for (int i = marks.Count - 1; i >= 0; i--)
            {
                Mark mark = marks[i];
                float age = now - mark.Born;
                if (age > .72f)
                {
                    marks.RemoveAt(i);
                    continue;
                }

                Vector3 world = mark.Point + Vector3.up * (age * .85f);
                Vector3 screen = Camera.main.WorldToScreenPoint(world);
                if (screen.z <= 0) continue;
                float fade = 1f - age / .72f;
                Color color = mark.Incoming ? Danger : mark.Heavy ? Gold : Paper;
                color.a = fade;
                type.fontSize = mark.Heavy ? 26 : 20;
                type.normal.textColor = color;
                float x = screen.x;
                float y = Screen.height - screen.y;
                GUI.Label(new Rect(x - 40, y - 16, 80, 32), mark.Amount.ToString(), type);
                DrawTick(x - 18, y + 10, 36, color);
            }
        }

        private static void DrawTick(float x, float y, float width, Color color)
        {
            GUI.DrawTexture(new Rect(x, y, width, 2), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, 0);
            GUI.DrawTexture(new Rect(x + width * .5f - 1, y - 4, 2, 8), Texture2D.whiteTexture,
                            ScaleMode.StretchToFill, true, 0, color, 0, 0);
        }
    }
}
