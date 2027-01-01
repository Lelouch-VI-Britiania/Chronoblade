using Chronoblade.AbilitySystem;
using Chronoblade.CombatSystem;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chronoblade.LevelTimeline
{
    [RequireComponent(typeof(DistrictRun), typeof(Camera))]
    public sealed class DistrictHud : MonoBehaviour
    {
        [SerializeField] private Font font;
        private static readonly Color Paper = new Color32(243, 242, 225, 255);
        private static readonly Color Turquoise = new Color32(109, 250, 229, 255);
        private static readonly Color Gold = new Color32(255, 195, 121, 255);
        private static readonly Color Danger = new Color32(255, 96, 75, 255);
        private static readonly Color Ink = new Color32(8, 13, 23, 208);
        private DistrictRun run;
        private Camera view;
        private GUIStyle type;
        private float width, height;

        private void Awake()
        {
            run = GetComponent<DistrictRun>();
            view = GetComponent<Camera>();
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || Screen.width == 0 || Screen.height == 0) return;
            type ??= new GUIStyle { font = font };
            var matrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            width = Screen.width / scale;
            height = Screen.height / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            if (run.Route.Finished) DrawResults();
            else DrawMission();
            GUI.matrix = matrix;
        }

        private void DrawMission()
        {
            StreetRoute route = run.Route;
            var player = run.Player;
            int hp = player.Machine.Health;
            bool combat = route.Phase == RoutePhase.Combat;
            bool controller = Gamepad.current != null && Gamepad.current.lastUpdateTime >
                Mathf.Max((float)(Keyboard.current?.lastUpdateTime ?? 0), (float)(Mouse.current?.lastUpdateTime ?? 0));
            int distance = Mathf.CeilToInt(Mathf.Max(0, route.Destination - player.transform.position.z));
            string objective = combat ? $"清除守卫   /   剩余 {run.Alive}" : $"沿主路前进   /   {distance} m";

            Box(32, 28, 268, 78, Ink);
            Text(48, 37, 20, player.Character.displayName + "     /     时痕", Paper);
            Text(202, 40, 14, $"{hp} / {player.Tuning.maxHealth}", Turquoise);
            Box(49, 79, 232, 6, Color.gray);
            Box(49, 79, 232f * hp / player.Tuning.maxHealth, 6, hp < 30 ? Danger : Turquoise);

            string stopLine = run.Stopped ? $"停时中   {run.StopRemaining:0.0}" :
                run.StopWait > 0 ? $"停时冷却   {run.StopWait:0.0}" : "Q / LB   停时";
            Box(32, 116, 268, 58, Ink);
            Text(48, 120, 16, stopLine, run.Stopped ? Turquoise : Gold);
            Text(48, 142, 15, $"时砂   {run.Sand} / {run.SandCap}", run.SandShort ? Danger : Turquoise);
            Box(168, 148, 112, 6, Color.gray);
            Box(168, 148, 112f * run.Sand / run.SandCap, 6, run.SandShort ? Danger : Turquoise);
            DrawRank(32, 184);

            AbilityHost abilities = run.Abilities;
            string hasteLine = abilities == null ? "F / RB   加速" :
                abilities.HasteActive ? $"加速中   {abilities.HasteRemaining:0.0}" :
                abilities.HasteWait > 0 ? $"加速冷却   {abilities.HasteWait:0.0}" : "F / RB   加速";
            string rewindLine = abilities == null ? "R / LT   回溯" :
                abilities.RewindWait > 0 ? $"回溯冷却   {abilities.RewindWait:0.0}" : "R / LT   回溯";
            Box(32, 300, 268, 74, Ink);
            Text(48, 305, 16, hasteLine, abilities != null && abilities.HasteActive ? Turquoise : Gold);
            Text(48, 328, 16, rewindLine, Gold);
            if (abilities != null && abilities.Notice.Length > 0)
                Text(48, 350, 14, abilities.Notice, Paper);

            Box(width - 321, 28, 289, 88, Ink);
            Box(width - 321, 28, 3, 88, combat ? Danger : Gold);
            Text(width - 301, 39, 19, $"{route.Current?.district ?? "天穹出口"}    {route.Cleared} / {route.Count}", Gold);
            Text(width - 301, 74, 16, objective, Paper);

            foreach (var enemy in run.Squad)
            {
                if (enemy == null || enemy.Remaining <= 0) continue;
                Vector3 screen = view.WorldToViewportPoint(enemy.transform.position + Vector3.up * (enemy.IsStopImmune ? 2.8f : 2.15f));
                if (screen.z <= 0 || screen.z > 26) continue;
                float x = screen.x * width - 40, y = (1 - screen.y) * height;
                Box(x - 2, y - 2, 84, 9, Ink);
                Box(x, y, 80 * enemy.Fraction, 5, enemy.IsStopImmune ? Gold : Danger);
                int stacks = run.LagOn(enemy);
                if (stacks > 0) Text(x, y - 18, 14, $"时滞 {stacks}", Turquoise);
                if (enemy.Warning) Text(x - 20, y - 37, 17, "即将横扫", Danger);
                if (player.LockedTarget == enemy.transform)
                    Text(x - 8, y - 54, 15, "锁定", Turquoise);
            }
            if (run.Boss != null && run.Boss.Alive && player.LockedTarget == run.Boss.transform)
            {
                Vector3 screen = view.WorldToViewportPoint(run.Boss.transform.position + Vector3.up * 2.6f);
                if (screen.z > 0 && screen.z <= 26)
                    Text(screen.x * width, (1 - screen.y) * height - 18, 15, "锁定", Turquoise, true);
            }

            string hint = controller
                ? "左摇杆 移动   X 连击   Y 挑空/下劈   A 追跳   B 闪避   L3 冲刺   RT 拉近   LB 停时   LT 回溯   RB 加速   右摇杆 环视   R3 锁定"
                : "WASD 移动   左键/J 连击   右键/K 挑空   空格 追跳   Shift 闪避   Ctrl 冲刺   E 拉近   Q 停时   R 回溯   F 加速   鼠标环视   中键锁定   C 回正";
            if (run.Stopped)
                hint = "普通守卫已停     /     金色锚定守卫仍可行动     /     命中叠时滞     /     再按 Q 或 LB 解除";
            else if (Time.unscaledTime < run.BurstFlashUntil)
                hint = $"时爆    /    {run.LastBurstTargets} 个目标";
            else if (run.StopRefused && run.SandShort)
                hint = $"时砂不足    /    停时需要 {run.StopCost}";
            else if (run.Abilities != null && run.Abilities.HasteActive)
                hint = "加速中     /     攻速与移速提高，取消窗口提前开放，承伤提高     /     再按 F 或 RB 解除";
            else if (combat && route.Cleared > 0)
                hint = "红圈出现时闪避或跳出范围      /      金色守卫无法挑空，出招时不会被轻击打断";
            if (route.Phase == RoutePhase.Exit && run.SliceHint.Length > 0) hint = run.SliceHint;
            else if (route.Phase == RoutePhase.Exit) hint = "封锁已解除    /    前往路尽头的光环，离开暮桥区";
            if (run.LockNotice.Length > 0)
            {
                Box(width * .5f - 140, 28, 280, 34, Ink);
                Text(width * .5f, 36, 16, run.LockNotice, Turquoise, true);
            }
            if (player.HasPullNotice)
            {
                string notice = player.LastPull == PullRefusal.None ? "已拉近" :
                    player.LastPull == PullRefusal.Anchored ? "锚定目标无法拉近" :
                    player.LastPull == PullRefusal.Airborne ? "空中目标无法拉近" : "没有可拉目标";
                Box(width * .5f - 180, height - 118, 360, 36, Ink);
                Text(width * .5f, height - 110, 16, notice, player.LastPull == PullRefusal.None ? Turquoise : Gold, true);
            }
            Box(width * .5f - 505, height - 71, 1010, 44, Ink);
            Text(width * .5f, height - 62, 16, hint, Paper, true);
        }

        private void DrawResults()
        {
            Box(0, 0, width, height, Ink);
            bool clear = run.Route.Phase == RoutePhase.Complete;
            Text(width / 2, height * .5f - 108, 17, "时痕    /    暮桥区", Gold, true);
            Text(width / 2, height * .5f - 60, 42, clear ? "已穿越断城" : "行动中断", Paper, true);
            Text(width / 2, height * .5f + 20, 19,
                $"突破封锁    {run.Route.Cleared} / {run.Route.Count}          击破    {run.Kills}", Turquoise, true);
            if (run.Rank != null)
                Text(width / 2, height * .5f + 58, 19,
                    $"战痕    {run.Rank.HeldGrade}          分数    {run.Rank.Score}", Gold, true);
            Text(width / 2, height * .5f + 106, 16, "Enter  /  Menu    重新开始", Paper, true);
        }

        private void DrawRank(float x, float y)
        {
            StyleRank rank = run.Rank;
            if (rank == null) return;
            Box(x, y, 268, 108, Ink);
            Box(x, y, 3, 108, Gold);
            Text(x + 16, y + 10, 14, "战痕", Paper);
            Text(x + 78, y + 4, 32, rank.HeldGrade.ToString(), Gold);
            Text(x + 150, y + 14, 14, $"分数  {rank.Score}", Turquoise);
            Text(x + 150, y + 36, 13, $"当前  {rank.LiveGrade}     无伤  {rank.UnhurtHits}", Paper);

            float railX = x + 18, railY = y + 62, railW = 232;
            Box(railX, railY, railW, 4, Color.gray);
            Box(railX, railY, railW * rank.Score / 100f, 4, Turquoise);
            DrawFloor(railX, railY, railW, 15);
            DrawFloor(railX, railY, railW, 30);
            DrawFloor(railX, railY, railW, 50);
            DrawFloor(railX, railY, railW, 70);
            DrawFloor(railX, railY, railW, 90);
            if (Time.unscaledTime < run.RankNoteUntil)
                Text(x + 16, y + 78, 14, run.LastRankNote, run.LastRankNote == "受伤" ? Danger : Gold);
            else
                Text(x + 16, y + 78, 13, "换式加分    重复 -3    受伤打断无伤", Paper);
        }

        private void DrawFloor(float railX, float railY, float railW, int floor)
        {
            float x = railX + railW * floor / 100f;
            Box(x, railY - 4, 2, 12, Gold);
        }

        private void Text(float x, float y, int size, string message, Color color, bool center = false)
        {
            type.fontSize = size;
            type.normal.textColor = color;
            type.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            GUI.Label(new Rect(center ? x - 600 : x, y, 1200, size + 10), message, type);
        }

        private static void Box(float x, float y, float w, float h, Color color)
        {
            if (w > 0)
                GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, 0);
        }
    }
}
