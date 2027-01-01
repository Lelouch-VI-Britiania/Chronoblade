using UnityEngine;

namespace Chronoblade.Lab
{
    [RequireComponent(typeof(TimeDomainLab))]
    public sealed class LabHud : MonoBehaviour
    {
        [SerializeField] private Font font;

        private static readonly Color Ice = new Color32(100, 243, 242, 255);
        private static readonly Color Warm = new Color32(255, 198, 98, 255);
        private static readonly Color Coral = new Color32(255, 118, 112, 255);
        private static readonly Color Ink = new Color32(6, 14, 28, 222);
        private TimeDomainLab lab;
        private GUIStyle style;

        private void Awake() => lab = GetComponent<TimeDomainLab>();

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            style ??= new GUIStyle { font = font, alignment = TextAnchor.MiddleLeft };
            Matrix4x4 original = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            if (scale <= 0) return;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float w = Screen.width / scale;
            float h = Screen.height / scale;
            var clock = lab.Clock;

            Bar(36, 32, 4, 52, Ice);
            Label(56, 29, 27, "时痕   /   CHRONOBLADE", Color.white);
            Label(56, 66, 14, "01     局部时间域验证场", Ice);
            Label(w - 300, 31, 14, "实时时钟", Warm);
            Label(w - 300, 52, 26, $"{clock.RealSeconds:000.00} s", Color.white);
            Label(w - 155, 31, 14, "局部时钟", Ice);
            Label(w - 155, 52, 26, $"{clock.LocalSeconds:000.00} s", Ice);

            if (clock.IsStopped)
            {
                float left = w / 2 - 110;
                Bar(left, 32, 220, 52, Ink);
                Label(left + 28, 42, 20, $"停时   /   {clock.StopRemaining:0.00} s", Ice);
                Bar(left, 81, 220 * (float)clock.StopRemaining / lab.StopDuration, 3, Ice);
            }

            Bar(36, h - 76, 445, 46, Ink);
            Label(52, h - 65, 16, "WASD  移动       Q / E  环视", Color.white);
            Label(286, h - 65, 16, clock.IsStopped ? "SPACE  提前解除" : "SPACE  局部停时", Ice);
            Label(w - 393, h - 65, 16, "主角", Ice);
            Label(w - 315, h - 65, 16, "普通兵 / 弹道", Coral);
            Label(w - 165, h - 65, 16, "锚定兵 · 免疫", Warm);
            GUI.matrix = original;
        }

        private void Label(float x, float y, int size, string text, Color color)
        {
            style.fontSize = size;
            style.normal.textColor = color;
            GUI.Label(new Rect(x, y, 400, size + 8), text, style);
        }

        private static void Bar(float x, float y, float width, float height, Color color)
        {
            GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture,
                            ScaleMode.StretchToFill, true, 0, color, 0, 0);
        }
    }
}
