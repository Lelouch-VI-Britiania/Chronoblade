# 暮桥区返工

默认入口改为 `Assets/Chronoblade/Scenes/DuskStreet.unity`。这是一段可走完的灾后街道，不是完整商业关卡。

## 怎么玩

1. 用 Unity 6.3 LTS **6000.3.31f1** 打开工程，等待导入。
2. 打开 `DuskStreet`，按 Play，点击 Game 视图。
3. WASD 移动，左键或 J 连击，右键或 K 挑空或下劈，空格追跳，Shift 闪避，Ctrl 冲刺，Q 停时，R 回溯，F 加速。中键拖动环视，滚轮拉近拉远，C 回正。手柄用左摇杆、X、Y、A、B、L3、LB、LT、RB 和右摇杆。
4. 沿主路前进。三处封锁分别在 z=16、59、107。清完当前守卫后封锁才会移走。全部清除后，走到 z=132 的光环结束。Enter 或手柄 Menu 重开。

红圈出现时可以闪避或跳出范围。金色锚定守卫不能挑空，出招时轻击不会打断它，停时期间仍会行动。普通守卫可以被挑空后在空中追打，停时会冻住它们。停时持续 2.4 秒，结束后冷却 5.5 秒；再按一次可提前解除。玩家、镜头和界面不受停时影响。

回溯按 R 或 LT：历史按未缩放时间每 0.05 秒采样，最多保留 3 秒。成功时只把主角恢复到约 2.5 秒前的位置、朝向、速度与生命，并回到可控制状态；敌人、弹道和关卡进度保持当前结果。历史不足 2.5 秒、生命已归零、跨战点或 2.0–2.5 秒内找不到安全落点时拒绝，不进冷却。金色锚定守卫带记录标记，普通守卫不记录；记录资格不等于恢复权限。加速按 F 或 RB，持续 4 秒，冷却 7 秒，从成功触发开始计。加速期间攻速与移速为 125%，配置的取消窗口提前开放，承伤为 130%。再按可提前结束。停时与加速互斥；切换失败时保留原姿态。本卡不扣时砂：当前 main 没有时砂账本，也没有合并 `cursor/time-sand-burst-c32d`。GDD 试调消耗仍是回溯 30、加速 25。

## 角色替换

`Player` 只负责胶囊、输入和判定。外观来自 `CharacterProfile.viewPrefab`。当前角色是 `Config/Characters/Rei.asset` 指向的 `Prefabs/Characters/Rei.prefab`。以后加人物时新增一份 Profile 和 View Prefab，不必改控制器。刀光挂在 Player 根上，不绑定具体骨骼。

## 场景配置

- 五个城市网格 `Avenue`、`Skyline`、`Mercantile`、`Railyard`、`Orrery` 共用 `Art/District/Faultline.mat`。
- 可行走地面是隐藏的 `Lane Floor`，两侧 `West Curb` / `East Curb` 把角色留在 x=-6..6。
- `DistrictRun` 按站点生成 `Scout` 与 `Anchor`，并用局部时间域推进敌人。Q 或 LB 切换停时。玩家、镜头和界面不受这条时间域影响。没有使用全局 `Time.timeScale`。
- `Player` 上的 `AbilityHost` 处理回溯与加速。采样、冷却和加速剩余时间走未缩放时间，加速不会加快采样、界面、世界或冷却。`Anchor` 挂 `MarkedRewindActor` 且只记录不恢复。`AbilityHost` 不读取具体角色网格，外观仍由 `CharacterProfile.viewPrefab` 决定。
- 黄昏天空是 `Art/Sky/Emberfall.mat`。线性雾从 58 m 开始，到 250 m 结束，远处时环仍应看得见。

## 验收边界

本机已安装 Unity 6000.3.31f1，但编辑器没有可用授权，批处理返回 198。因此没有跑 Play Mode、模型导入或实际渲染。离线编译和纯 C# 测试不能代替这些检查。打开工程后请确认 Console 无 Missing Script / Missing Mesh，角色能沿街道走动，三处封锁和终点都能完成。
