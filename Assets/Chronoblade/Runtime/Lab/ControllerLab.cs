using Chronoblade.CombatSystem;
using Chronoblade.Timing;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Chronoblade.Lab
{
    [RequireComponent(typeof(Camera))]
    public sealed class ControllerLab : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private PracticeTarget target;
        [SerializeField] private Font font;

        private static readonly string[] Labels = {
            "地面", "空中", "冲刺", "闪避", "地面一段", "地面二段", "地面三段",
            "挑空", "空中一段", "空中二段", "空中三段", "下劈", "落地冲击", "拉近"
        };
        private static readonly Color Ice = new Color32(100, 243, 242, 255);
        private static readonly Color Gold = new Color32(255, 198, 98, 255);
        private readonly LocalTimeDomain clock = new LocalTimeDomain();
        private readonly StyleRank rank = new StyleRank();
        private ITimeAffected[] participants;
        private Camera view;
        private Vector3 cameraOrigin;
        private GUIStyle style;
        private string probe = "H   测试受击";

        private void OnEnable()
        {
            if (player != null) player.HitLanded += OnHitLanded;
        }

        private void OnDisable()
        {
            if (player != null) player.HitLanded -= OnHitLanded;
        }

        private void OnHitLanded(Vector3 point, IHitTarget hit, PlayerAction action, int damage, int attackSerial)
        {
            rank.NoteHit((int)action, attackSerial);
        }

        private void Awake()
        {
            participants = new ITimeAffected[] { target };
            view = GetComponent<Camera>();
            cameraOrigin = transform.position;
            rank.Reset();
            // Keep the prefab reusable: only this circular arena needs perimeter walls.
            var perimeter = new GameObject("Practice perimeter").transform;
            for (int i = 0; i < 16; i++)
            {
                var wall = new GameObject("Practice boundary").AddComponent<BoxCollider>();
                wall.transform.SetParent(perimeter);
                Quaternion rotation = Quaternion.Euler(0, i * 22.5f, 0);
                wall.transform.SetPositionAndRotation(rotation * new Vector3(0, 3, 7.3f), rotation);
                wall.size = new Vector3(3, 6, .3f);
            }
        }

        private void LateUpdate()
        {
            clock.Advance(Time.unscaledDeltaTime, participants);
            rank.Advance(Time.unscaledDeltaTime);
            Vector3 focus = Vector3.ProjectOnPlane(player.transform.position, Vector3.up);
            view.orthographicSize = Mathf.Max(3.2f, 4.35f / view.aspect);
            transform.position = cameraOrigin + focus * .83f + Vector3.up * (.42f + player.transform.position.y * .42f);

            if (Keyboard.current?.hKey.wasPressedThisFrame == true ||
                Gamepad.current?.dpad.down.wasPressedThisFrame == true)
            {
                bool damaged = player.TryHit(PlayerAction.Ground1, 5);
                if (damaged) rank.NoteHurt();
                probe = damaged ? "受击   HP -5" : player.Machine.Invulnerable ? "无敌   伤害免疫" : "HP 0";
            }
            else if (Keyboard.current?.backspaceKey.wasPressedThisFrame == true ||
                     Gamepad.current?.selectButton.wasPressedThisFrame == true)
                SceneManager.LoadScene(gameObject.scene.name);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || player.Machine == null) return;
            style ??= new GUIStyle { font = font, alignment = TextAnchor.MiddleLeft };
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            if (scale <= 0) return;
            float w = Screen.width / scale, h = Screen.height / scale;
            Matrix4x4 original = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            var m = player.Machine;
            Label(38, 26, 25, "时痕   /   CHRONOBLADE", Color.white);
            Label(38, 62, 16, $"T2   主角训练场      HP  {m.Health}      {probe}", Ice);
            Label(w - 300, 26, 24, $"命中  {target.Hits:00}     伤害  {target.Damage:000}", Gold);
            if (target.Hits > 0) Label(w - 300, 62, 16, "上次命中    " + Labels[(int)target.LastHit], Color.white);
            Label(w - 300, 92, 22, $"战痕  {rank.HeldGrade}     {rank.Score}", Ice);
            Label(w - 300, 122, 14, $"当前  {rank.LiveGrade}     无伤  {rank.UnhurtHits}", Color.white);

            string status = m.Stunned ? "受击" : m.Invulnerable ? "无敌" : m.CanChain ? "可衔接" :
                m.CanDodge ? "可闪避" : "动作中";
            Label(38, h - 134, 23, Labels[(int)m.State] + "    /    " + status, m.CanChain ? Gold : Ice);
            Label(38, h - 96, 15, $"缓冲  {m.BufferedCount}    ·    {player.Tuning.inputBuffer:0.000} s", Color.white);
            if (m.Attack != null)
            {
                AttackSpec a = m.Attack;
                float x = 264, y = h - 116, unit = 338 / a.duration;
                Bar(x, y, 338, 5, Color.gray);
                Bar(x + unit * a.hitStart, y, unit * (a.hitEnd - a.hitStart), 5, Ice);
                Bar(x + unit * a.chainStart, y, unit * (a.chainEnd - a.chainStart), 5, Gold);
                Bar(x + unit * m.Elapsed, y - 5, 3, 15, Color.white);
            }
            Label(38, h - 59, 16, "WASD  移动      空格  跳跃      Ctrl  冲刺      Shift  闪避      E / RT  拉近", Color.white);
            Label(w - 640, h - 59, 16, "左键 / J  轻击      右键 / K  挑空 / 下劈      H  受击      Backspace  重置", Ice);
            if (player.HasPullNotice)
                Label(38, h - 168, 16, PullLine(player.LastPull), player.LastPull == PullRefusal.None ? Gold : Ice);
            GUI.matrix = original;
        }

        private static string PullLine(PullRefusal refusal)
        {
            switch (refusal)
            {
                case PullRefusal.None: return "已拉近";
                case PullRefusal.Anchored: return "锚定目标无法拉近";
                case PullRefusal.Airborne: return "空中目标无法拉近";
                default: return "没有可拉目标";
            }
        }

        private void Label(float x, float y, int size, string value, Color color)
        {
            style.fontSize = size;
            style.normal.textColor = color;
            GUI.Label(new Rect(x, y, 590, size + 10), value, style);
        }

        private static void Bar(float x, float y, float width, float height, Color color)
        {
            if (width > 0)
                GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture,
                                ScaleMode.StretchToFill, true, 0, color, 0, 0);
        }
    }
}
