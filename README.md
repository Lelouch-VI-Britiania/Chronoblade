# 时痕 / Chronoblade

原创高速近战垂直切片。目标与边界见 [T0 项目规范](Docs/T0/README.md)。默认入口是可走完的暮桥区街道，另外保留两个练习场：

- **暮桥区**（默认构建入口）：`DuskStreet.unity`，沿废墟主路推进三处封锁并抵达终点。街边有撤离残骸、脱轨车体、碎石、植株和路灯。[路线、角色替换与验收边界](Docs/Rebuild/README.md)
- **T2 主角控制器**：`ControllerLab.unity`，用训练靶测试移动、连招和无敌帧。[按键、Prefab、参数与验收步骤](Docs/T2/README.md)
- **T3 战斗判定与风格评分**：受击体、伤害数字、硬直、完美闪避与战痕档位。[对照、规则与验收步骤](Docs/T3/README.md)
- **局部时间域验证场**：`TimeDomainLab.unity`，用巡逻体和弹道单独验证局部停时。此场景没有攻击判定，空格是停时验证开关。[T1 时间域、场景与验收步骤](Docs/T1/README.md)

## 在 Unity 中运行

1. 在 Unity Hub 安装 Unity 6.3 LTS **6000.3.31f1**，选择 **Add project from disk**，指向包含 `Assets`、`Packages` 和 `ProjectSettings` 的根目录。
2. 等待首次导入和包解析。工程使用 URP 17.3.0、Input System 1.20.2、Test Framework 1.6.0。首次导入需要访问 Unity 包源。不需要安装 Blender。
3. 在 `Assets/Chronoblade/Scenes/` 打开目标场景。按 Play，点击 Game 视图使其获得键盘焦点。建议用 16:9 窗口。
4. **DuskStreet**：WASD 移动、左键或 J 连击、右键或 K 挑空或下劈、空格追跳、Shift 闪避、Ctrl 冲刺、E 拉近、Q 停时、R 回溯、F 加速。鼠标移动环视，中键或 R3 锁定，C 回正。清完当前守卫后封锁才会打开。停时消耗时砂并冻住普通守卫，金色锚定守卫仍会行动。E 或 RT 可把正面普通守卫拉近。停时中命中冻结目标会叠时滞，解除时结算时爆。回溯恢复主角约 2.5 秒前的站位与生命；加速提高攻速、移速并提前开放取消窗口，同时提高承伤。
5. **ControllerLab**：WASD 移动、空格跳跃、左 Ctrl 冲刺、左 Shift 闪避、左键或 J 轻击、右键或 K 挑空或下劈、E 或 RT 拉近。Backspace 重置。
6. **TimeDomainLab**：WASD 移动、Q/E 环视、空格触发 3 秒停时，再按提前解除。

## 局部时间域验证场 · 手动验收

- [ ] 导入完成后 Console 无编译错误、Missing Script 或 Missing Mesh。表盘、中央指针、持刃主角、两名巡逻体和环形弹道都可见，材质不呈错误洋红色，中文没有方框。
- [ ] 初始两只时钟同步走动，红色普通兵与金色锚定兵来回巡逻，红色弹道沿外圈飞行，中央指针转动。
- [ ] 按一次空格。红色普通兵、弹道、指针和局部时钟冻结，金色锚定兵继续移动；实时时钟与停时倒计时继续。保持镜头不动更容易比较位置。
- [ ] 停时中按 WASD 和 Q/E，主角与镜头仍响应。转动镜头时冻结物体的屏幕位置会改变，可在 Inspector 比较其 Transform。
- [ ] 等待自动解除。三者从冻结姿态继续，不追赶停掉的 3 秒。两钟之差比触发前增加约 3 秒（显示精度 0.01 秒）。
- [ ] 再次触发，约 1 秒后再按空格。立即解除，两钟之差只增加实际冻结时长；长按空格不应连发。
- [ ] 全程检查 **Project Settings → Time → Time Scale** 保持为 1。

## 局部时间域验证场 · 实现与场景配置

- `Assets/Chronoblade/Runtime/Timing/` 是无引擎引用的 C# 程序集。每个 `LocalTimeDomain` 拥有独立的实时时钟、局部时钟与停时余量。`TryStop` 拒绝叠加，`Resume` 可重复调用，状态切换发出 `StopChanged`。
- `TimeManager` 按 `TimeDomain` 注册对象，并提供 `SetDomainScale`、`Register`、`Unregister`。停时只冻结 `Enemy`、`Projectile` 和 `Environment`。`Player`、`UI`、相机和输入保持实时。管理器不修改全局 `Time.timeScale`。
- `Runtime/Lab/TimeDomainLab.cs` 挂在 Main Camera。它将 `Time.unscaledDeltaTime` 交给 `TimeManager`，独立处理输入、主角和相机。`Stop Seconds`、移动速度、场地半径与环视速度在 Inspector 配置。`LabHud.cs` 显示时钟、倒计时与按键。
- `Runtime/Lab/LabMotion.cs` 实现 `ITimeAffected`，由 Main Camera 的 `Participants` 显式引用并注册。`Soldier` 属于 `Enemy`，`Projectile` 属于 `Projectile`，`Sweep Mechanism` 属于 `Environment`。`Soldier` 和 `Anchored Soldier` 使用 Patrol；`Projectile` 和 `Sweep Mechanism` 使用 Orbit，轴心为场地原点。只有 `Anchored Soldier` 勾选 `Stop Immune`。静态场地和主角不加入列表。
- `Settings/` 存放 URP 渲染器与后处理。`Art/` 包含原创低多边形 FBX、共享基础色与发光色板、URP Lit 材质和中文字体子集。首场景已在 `ProjectSettings/EditorBuildSettings.asset` 启用。

核心规则：`冻结部分 = min(停时余量, 实际帧长)`。普通对象只收到 `实际帧长 - 冻结部分`，零增量时不调用 `Tick`；免疫对象收到完整帧长。例如某帧耗时 16 ms，而停时还剩 6 ms，普通兵只前进 10 ms，锚定兵前进 16 ms。

**接入边界：** 当前仅控制显式 `Tick` 驱动的运动。以后加入 Animator、Rigidbody、独立计时器或特效时，需单独接入局部时间域；仅实现接口不会自动暂停 Unity 子系统。此场景没有音频内容，代码没有修改全局音频或时间设置。

## 自动测试

打开 **Window → General → Test Runner**，分别执行：

- **EditMode** → `Chronoblade.Timing.Tests`：局部时钟 7 项、停时冷却 2 项，以及 `TimeManager` 的分域停时、倍率、注册和注销。覆盖独立时间域、免疫、跨帧解冻、提前解除、不重复触发、无效参数以及 30/60/144 FPS 模拟。
- **EditMode** → `Chronoblade.Combat.Tests`：T2 动作状态、缓冲截止点、取消、判定窗口与受击测试，以及 T3 风格评分、硬直、拉近、停时伤害倍率、时滞叠层与时爆结算。
- **EditMode** → `Chronoblade.Ability.Tests`：时砂初始值、停时扣砂、失败不扣砂、命中与完美闪避、升档和时印返还，以及上限与战点重置。
- **EditMode** → `Chronoblade.Route.Tests`：暮桥区三处封锁不能跳过，清场后才能走向终点。
- **PlayMode** → `Chronoblade.Lab.Tests`：时间域、T2 场景，以及 DuskStreet 按住前进后仍贴地。运行时请勿操作键鼠或手柄。此测试不验证最终画面。

也可在项目根目录用 Unity 批处理运行，`UNITY` 指向编辑器可执行文件，先关闭此项目的交互式编辑器：

```sh
"$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform EditMode -testResults "$PWD/TestResults-Edit.xml" -logFile -
"$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform PlayMode -testResults "$PWD/TestResults-Play.xml" -logFile -
```

**没有 Unity 时**，Ubuntu 24.04 安装 `mono-mcs`、`nunit-console`、`libnunit-framework2.6.3-cil` 后，可在工程根目录运行两个场景的纯 C# 测试：

```sh
out=$(mktemp -d)
mcs -target:library -warnaserror -out:"$out/Core.dll" \
  Assets/Chronoblade/Runtime/Timing/*.cs Assets/Chronoblade/Runtime/CombatSystem/Core/*.cs \
  Assets/Chronoblade/Runtime/AbilitySystem/Core/*.cs \
  Assets/Chronoblade/Runtime/RewindSystem/Core/*.cs \
  Assets/Chronoblade/Runtime/LevelTimeline/Core/*.cs
mcs -target:library -warnaserror -out:"$out/Core.Tests.dll" -r:"$out/Core.dll" \
  -r:/usr/lib/cli/nunit.framework-2.6.3/nunit.framework.dll \
  Assets/Chronoblade/Tests/EditMode/*.cs Assets/Chronoblade/Tests/EditMode/Combat/*.cs \
  Assets/Chronoblade/Tests/EditMode/Ability/*.cs \
  Assets/Chronoblade/Tests/EditMode/Rewind/*.cs \
  Assets/Chronoblade/Tests/EditMode/District/*.cs
nunit-console -nologo -labels -xml="$out/results.xml" "$out/Core.Tests.dll"
```

独立测试不能代替 Unity 的包解析、模型导入、渲染与 Play Mode 验收。

## 来源

Unity 配置基于 `com.unity.template.urp-blank` 17.1.0，材质基于 URP Lit，见 [Unity 许可声明](Notices/Unity-URP-Template.md)。`LabSC.ttf` 是 Noto Sans SC 的静态字重子集，覆盖当前 HUD、暮桥区文案与基础 ASCII；增加文案时需扩充字形。见 [字体许可](Notices/NotoSansSC-OFL.txt)。
