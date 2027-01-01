# T1 · 局部时间管理

**状态：待验收。** 本卡只补时间域调度，不改主角控制器，也不开始 T2 或 T3。

## 对照已有实现

仓库里已经有局部时钟，停时不改 `Time.timeScale`。T1 复用这些部分，只补缺口。

| T1 要求 | 已有 | 本卡补上 |
| --- | --- | --- |
| `ITimeAffected` | `Runtime/Timing/ITimeAffected.cs`，零步长不调用 `Tick` | 保持原接口 |
| 局部停时时钟 | `LocalTimeDomain`：实时钟、局部钟、跨帧解冻、免疫对象 | 增加 `AdvanceClock`，供管理器推进时钟后自行分发步长 |
| `TimeManager` | 无 | `TimeManager`：注册表、分域倍率、停时只作用于三个域 |
| `TimeDomain` | 无 | `Player`、`Enemy`、`Projectile`、`Environment`、`UI` |
| `SetDomainScale` / `Register` / `Unregister` | 验证场用序列化数组直接 `Advance` | 管理器提供这三个方法 |
| 测试场景 | `TimeDomainLab` 已有主角、普通兵、弹道、扫掠机关，停时中主角和镜头可动 | 四个探针改为向 `TimeManager` 注册；场景仍保留锚定兵，用来确认免疫对象不停 |

停时规则：

- 停时只冻结 `Enemy`、`Projectile`、`Environment`。
- `Player` 与 `UI` 继续按各自倍率推进。
- 相机和输入不进入这三个受停时域，验证场用未缩放帧长直接处理。
- 对象上的 `IsStopImmune` 仍然有效。锚定兵注册在 `Enemy`，停时中继续行动。
- `SetDomainScale` 改的是该域自己的倍率。停时不会改写已设置的倍率，解除后恢复原倍率。
- 管理器不写全局 `Time.timeScale`。

## 场景怎么摆

打开 `Assets/Chronoblade/Scenes/TimeDomainLab.unity`。

- `Main Camera` 挂 `TimeDomainLab` 和 `LabHud`。`TimeDomainLab` 持有一个 `TimeManager`，在启用时注册参与者，在停用时注销。
- `Player` 不注册。移动和环视读取 `Time.unscaledDeltaTime`。
- `Soldier`：`LabMotion`，域为 `Enemy`，不停时免疫，来回巡逻。
- `Projectile`：域为 `Projectile`，沿外圈飞行。
- `Sweep Mechanism`：域为 `Environment`，绕场地中心转动。
- `Anchored Soldier`：域为 `Enemy`，勾选 `Stop Immune`。这是原验证场留下的对照，不是 T1 最低数量之外的新系统。
- HUD 每帧用即时模式绘制实时钟、局部钟和按键提示，不注册进受停时域。

空格切换 3 秒停时，再按提前解除。WASD 移动，Q / E 环视。

## 手动验收

1. 用 Unity 6.3 LTS `6000.3.31f1` 打开工程，等待导入结束。Console 不应出现编译错误、Missing Script 或 Missing Mesh。
2. 打开 `TimeDomainLab`，按 Play，点击 Game 视图。
3. 确认普通兵、弹道和扫掠机关在动，实时钟和局部钟一起走。
4. 按一次空格。普通兵、弹道、机关和局部钟应停住。实时钟、停时倒计时和 HUD 继续更新。
5. 停时期间按 WASD 和 Q / E。主角应能移动，镜头应能转动。
6. 金色锚定兵在停时中仍应巡逻。
7. 等待自动解除，或再按一次空格。被冻住的对象从原姿态继续，不补跑停掉的时间。
8. 打开 **Project Settings → Time**，确认 **Time Scale** 仍为 1。
9. 在约 60 fps 下连续开关停时，画面不应出现由时间域切换引起的明显卡顿。

## 自动测试

EditMode 程序集 `Chronoblade.Timing.Tests` 新增 `TimeManagerTests`：停时只冻三个域、分域倍率、注册与注销、Tick 中注销、跨帧解冻，以及 30 / 60 / 144 fps 下的步长合计。

PlayMode 测试 `TimeDomainLabTests` 会加载该场景，并核对四个探针的域和注册数量。本机没有 Unity Editor 许可时，这些 Play Mode 步骤不能在此执行。
