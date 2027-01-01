# 暮桥区返工

默认入口改为 `Assets/Chronoblade/Scenes/DuskStreet.unity`。这是一段可走完的灾后街道，不是完整商业关卡。

## 怎么玩

1. 用 Unity 6.3 LTS **6000.3.31f1** 打开工程，等待导入。
2. 打开 `DuskStreet`，按 Play，点击 Game 视图。
3. WASD 移动，左键或 J 连击，右键或 K 挑空或下劈，空格追跳，Shift 闪避，Ctrl 冲刺，E 拉近，Q 停时。中键拖动环视，滚轮拉近拉远，C 回正。手柄用左摇杆、X、Y、A、B、L3、RT、LB 和右摇杆。
4. 沿主路前进。三处封锁分别在 z=16、59、107。清完当前守卫后封锁才会移走。全部清除后，走到 z=132 的光环结束。Enter 或手柄 Menu 重开。

红圈出现时可以闪避或跳出范围。金色锚定守卫不能挑空，出招时轻击不会打断它，停时期间仍会行动，也不能被拉近。普通守卫可以被拉近到连段距离，可以被挑空后在空中追打，停时会冻住它们。拉近优先锁定目标；当前没有锁定时，选择正面最近的可拉目标。没有目标、目标在身后、目标浮空或目标锚定时，界面给出提示且不移动敌人。停时持续 2.4 秒，结束后冷却 5.5 秒；再按一次可提前解除。玩家、镜头和界面不受停时影响。拉近过程中仍可用闪避取消，并在收束窗口内接轻击或挑空。

## 角色替换

`Player` 只负责胶囊、输入和判定。外观来自 `CharacterProfile.viewPrefab`。当前角色是 `Config/Characters/Rei.asset` 指向的 `Prefabs/Characters/Rei.prefab`。以后加人物时新增一份 Profile 和 View Prefab，不必改控制器。刀光和拉近刻线挂在 Player 根上，不绑定具体骨骼。可拉目标实现 `IPullable`；锚定守卫与以后的首领把 `Anchored` 或 `Boss` 标为真，拉近会拒绝。

## 场景配置

- 五个城市网格 `Avenue`、`Skyline`、`Mercantile`、`Railyard`、`Orrery` 共用 `Art/District/Faultline.mat`。
- 可行走地面是隐藏的 `Lane Floor`，两侧 `West Curb` / `East Curb` 把角色留在 x=-6..6。
- `DistrictRun` 按站点生成 `Scout` 与 `Anchor`，并用局部时间域推进敌人。Q 或 LB 切换停时。玩家、镜头和界面不受这条时间域影响。没有使用全局 `Time.timeScale`。
- 黄昏天空是 `Art/Sky/Emberfall.mat`。线性雾从 58 m 开始，到 250 m 结束，远处时环仍应看得见。

## 验收边界

本机已安装 Unity 6000.3.31f1，但编辑器没有可用授权，批处理返回 198。因此没有跑 Play Mode、模型导入或实际渲染。离线编译和纯 C# 测试不能代替这些检查。打开工程后请确认 Console 无 Missing Script / Missing Mesh，角色能沿街道走动，三处封锁和终点都能完成。
