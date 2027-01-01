# T2 · 主角基础控制器

在 Unity 6.3 LTS `6000.3.31f1` 中打开 `Assets/Chronoblade/Scenes/ControllerLab.unity`，按 Play，聚焦 Game 视图。主角已面朝训练靶，**第一轮不必移动**。不要在 `TimeDomainLab` 中测试连招，那里空格仍是停时键。

本卡对照后的结论：移动、跳跃、冲刺、闪避、地面三连、挑空、空中三连、下劈、0.15 秒缓冲、闪避无敌帧和可配置取消窗口已经在现有控制器里。控制器通过 `CharacterProfile` 读取动作参数和外观，不绑定某一个角色模型。下面的步骤按当前 Prefab 与配置路径书写。

## 操作

| 动作 | 键鼠 | 手柄（Xbox 布局） |
| --- | --- | --- |
| 相机相对移动 | WASD | 左摇杆 |
| 跳跃 / 挑空命中后追跳 | 空格 | A |
| 冲刺，无无敌帧 | 左 Ctrl | 按下左摇杆 |
| 定向闪避，无方向时后撤 | 左 Shift | B |
| 地面 / 空中轻击，每段单独按下 | 鼠标左键或 J | X |
| 地面挑空 / 空中下劈 | 鼠标右键或 K | Y |
| 拉近正面可拉目标 | E | RT |
| 测试受击，每次 5 点伤害 | H | 十字键下 |
| 重置练习场 | Backspace | View / Select |

最后两项仅用于验收，不是正式战斗指令。蓝色条是判定区，金色条是衔接区，白色游标是当前动作进度。看到“可衔接”再按下一招，或最多提前 0.15 秒按下；按住不自动连击。

## 手动验收

每轮用重置键恢复起始站位与统计。下面是**预期结果**，不代表已经在 Unity 实机通过。

1. **地面三连**：按左键或 J 三次，每次间隔约 0.24 秒。左下角应依次显示地面一、二、三段，右上角累计 **3 次命中、40 伤害**。长按一次则只打第一段。
2. **完整连段**：轻击 ×3 → 纵向攻击挑空 → 空格追跳 → 轻击 ×3 → 纵向攻击下劈。第三击后约 0.32 秒按纵向攻击，挑空命中后在金色区间按空格，离地后开始空连，空中第三击后约 0.28 秒再按纵向攻击。落地冲击后应为 **8 次命中、112 伤害**。手柄顺序为 X ×3 → Y → A → X ×3 → Y。挑空打空不能在收招前追跳。
3. **缓冲**：第一击后约 0.10 秒再点一次左键并松开，到 0.18 秒衔接窗口应自动接第二击。用自动测试核对 150 / 151 毫秒边界，手感判断不能替代时间戳测试。
4. **取消与免疫**：第一击命中时按左 Shift，角色应跳过剩余收招进入闪避。提示“无敌”时按 H，生命不变；结束后按 H，生命减少 5。冲刺中也应受到伤害。无方向闪避后撤，有方向则向输入方向移动。
5. **移动与落地**：试走斜线、冲到圆台边缘、跳跃后右键下劈。角色应停在边界内，下劈接触地面后才触发冲击，不会自动再挑空。
6. **拉近**：先走开再面朝训练靶按 E 或 RT。靶应被拉到身前连段距离，左下角显示拉近。靶已在近处时不应被推远。靶被挑空后按拉近，应提示空中目标无法拉近。
7. **调参回归**：停止 Play，复制 `Assets/Chronoblade/Config/Moves/PlayerDefaults.asset`，把副本赋给 `Assets/Chronoblade/Config/Characters/Rei.asset` 的 `Controller Config`。在副本的 `Tuning → Ground 1 → Dodge From` 从 0.14 改到 0.32，再在约 0.20 秒按闪避，应等到新窗口才取消。恢复 `Rei` 指向默认资产后再跑基准测试。调参只改配置资产。

## 文件与场景连接

路径相对 `Assets/Chronoblade/`：

- `Prefabs/Actors/Player.prefab`：根节点挂 `CharacterController`、`PlayerController`、`PlayerPose` 和刀光。`PlayerController.character` 指向 `Config/Characters/Rei.asset`。可拖入有地面 Collider 的场景，根节点位于脚底，保持单位缩放，主相机标为 `MainCamera`。外观由 Profile 的 `viewPrefab` 在运行时生成，控制器不依赖某一个模型。
- `Config/Characters/Rei.asset`：当前可玩角色。`Controller Config` 指向 `PlayerDefaults`。换角色时新增 Profile 和 View Prefab，不必改 `PlayerMachine`。
- `Config/Moves/PlayerDefaults.asset`：Inspector 的 `Tuning` 下设置移动、重力、跳跃、冲刺、闪避和八个攻击段。单位为秒、米、米/秒；`Damage` 为单段伤害。`Input Buffer` 默认 0.15。
- `Settings/Chronoblade.inputactions`、`Runtime/Input/PlayerInputReader.cs`：`Gameplay` 映射按下事件和原始时间戳；持续移动独立读取。
- `Runtime/CombatSystem/Core/PlayerMachine.cs`、`PlayerTuning.cs`：不依赖 Unity 的状态机和数据。`PlayerController.cs` 桥接角色碰撞、命中查询与受击；`PlayerPose.cs` 提供原型动作和刀弧。
- `Runtime/Lab/ControllerLab.cs`、`PracticeTarget.cs`：练习场边界、窗口 HUD、受击探针、可挑空的无限耐久靶。替换靶时给对象加 Collider，在自身或父级实现 `IHitTarget`，并确保 `Hit Layers` 包含其层。

## 判定与取消规则

`Update` 只采样方向并推进输入时钟。状态机按 120 Hz 消费带时间戳的指令，每步最多执行一条。先处理合法闪避，再处理最早可执行的按下事件；过期事件不重放，取消时丢弃更早的残留输入。切回应用时重置输入时钟，不补跑失焦时间。主角不依赖世界停时倍率。

| 配置 | 约束与效果 |
| --- | --- |
| `Input Buffer` | 默认 0.15 秒。计时从实际按下开始，不从渲染帧开始。 |
| `Hit Start / End` | 有效判定区间。检查模拟步经过的整段区间；同一攻击对同一目标仅结算一次。 |
| `Chain Start / End` | 可接续区间，含起点、不含终点。地面和空中各三段；第三段可转纵向攻击，挑空命中才开放追跳。 |
| `Dodge From` | 从该时刻到动作结束允许闪避取消；不能早于本段判定结束。 |
| `Invulnerable From / Until` | 默认闪避开始后 `[0.025, 0.21)` 秒拒绝伤害。总闪避时长 0.34 秒。 |
| `Step Distance / Reach / Radius` | 出招前移距离、判定球向前偏移量和半径。`Impact` 以角色为中心，落地后单独计时。 |

配置须满足 `0 ≤ Hit Start < Hit End ≤ Chain Start ≤ Chain End ≤ Duration`，且 `Hit End ≤ Dodge From ≤ Duration`。建议可操作窗口至少保留一个模拟步（约 8.33 毫秒）。默认 `Impact` 的衔接起止相同，表示没有连招分支。

## 自动复测与边界

- Unity Test Runner → **EditMode** → `Chronoblade.Combat.Tests`：测试帧率、缓冲边界、窗口覆盖、闪避、追跳、落地与失焦。无编辑器时可使用[根目录的 Mono 复测命令](../../README.md)。
- **PlayMode** → `ControllerLabTests`：一项检查键盘和左摇杆能推动胶囊；一项向真实 Prefab 输入时间序列并断言 8 次命中；一项使用虚拟鼠标、键盘和手柄检查短按、取消、免疫与跳跃。运行时不要操作实体设备。
- 本卡使用已有静态模型和程序化姿态，不含骨骼动作、敌人 AI、时间能力、死亡流程或评分。训练靶与玩家受击探针只用于调试。离线 C# 测试不能确认 Unity 导入、渲染、物理接地和真实设备响应。
