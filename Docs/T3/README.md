# T3 · 战斗判定与风格评分

默认入口仍是 `Assets/Chronoblade/Scenes/DuskStreet.unity`。训练判定可在 `ControllerLab.unity` 对照。设计数值以 [GDD 风格评分](../T0/01-GDD.md) 为准，本节试调值可在 `Assets/Chronoblade/Config/Scoring/StyleDefaults.asset` 与 `PlayerDefaults.asset` 调整。

本卡先对照现有战斗，再只补缺口。没有重写已经可用的攻击窗口、伤害和挑空。

## 对照

| T3 要求 | 本卡开始前 | 本卡处理 |
| --- | --- | --- |
| 攻击窗口 | `PlayerMachine` 按招式 `Hit Start / End` 检查模拟步经过的整段区间；同一攻击对同一目标只结算一次 | 保持 |
| 伤害 | `AttackSpec.damage` 经 `IHitTarget.TryHit` 扣生命 | 保持 |
| 挑空 / 击飞 | 训练靶与普通守卫：挑空上升，空中轻击维持浮空，落地冲击下砸。锚定守卫不能挑空 | 保持 |
| 受击体 | 攻击球体重叠任意碰撞体，再向父级查找 `IHitTarget`。主角受击是距离判断 | 补上显式 `Hurtbox`。有受击体的对象只通过该体积受击 |
| 伤害数字 | 无 | 命中点显示伤害数字，主角受伤显示另一色数字 |
| 硬直 | 普通守卫被击后短暂停顿，锚定守卫只后仰。主角扣血但不中断动作 | 招式带 `hitstun`。普通守卫按硬直停步；锚定守卫仍不被轻击打断。主角受击进入硬直，闪避无敌帧仍免疫 |
| 完美闪避 | 闪避无敌帧可免疫伤害，没有单独事件 | 无敌帧吃掉一次打击记为完美闪避 |
| 风格评分 | 主分支无评分 | 按 GDD 计 D/C/B/A/S/SSS |
| 实时档位 UI | 无 | 暮桥区左侧战痕刻度，训练场右上角同步显示 |

## 评分规则

每个战点从 D、0 分开始。分数限制在 0–100。界面上的大号字母是本战点已达到的最高档，分数下降不会掉档。

| 档位 | D | C | B | A | S | SSS |
| --- | --- | --- | --- | --- | --- | --- |
| 最低分 | 0 | 15 | 30 | 50 | 70 | 90 |

- 有效命中按招式 ID 计分，每次出招只计一次。地面/空中三连各段是独立 ID。
- 最近 4 次有效出招中未出现的招式 +6；出现过但不连续 +2；连续重复同招 −3。
- 每连续 5 次有效出招未受伤 +5。受伤 −15 并打断无伤计数。
- 完美闪避 +8。
- 战点内首次成功停时 +4。回溯与加速尚未在主分支，接口已留 `NoteStance`。
- 一次停时成功引爆至少一个目标 +8。`StyleRank.NoteBurst` 已实现，但主分支没有时滞与时爆。时爆要等 `cursor/time-sand-burst-c32d` 上的砂与时滞结算；本卡不合并该分支。
- 连续 3 秒没有有效命中、完美闪避或时爆后，每秒衰减 5 分。

控制器仍只通过 `CharacterProfile` 读取角色，不绑定某一个模型。停时继续使用局部时间域，不改全局 `Time.timeScale`。

## 操作

暮桥区沿用现有操作：WASD 移动，左键或 J 连击，右键或 K 挑空或下劈，空格追跳，Shift 闪避，Ctrl 冲刺，Q 停时。训练场用 H 测试受击。

左侧战痕显示最高档、当前分数、当前档、无伤计数和 0–100 刻度。刻度上的金线对应 C/B/A/S/SSS 下限。

## 手动验收

下面是预期结果，不代表已经在 Unity 实机通过。本机编辑器没有可用授权。

1. 打开 `DuskStreet`。左侧应出现战痕 D、分数 0。走近第一处封锁后开始战斗。
2. 用不同段的轻击、挑空命中普通守卫。每次出招只加一次分；伤害数字出现在命中点。连续两次打出同一段（例如两次独立的地面一段）应看到“重复”，分数下降。
3. 普通守卫被击后应短暂停步。金色锚定守卫被轻击后仍可行动，也不能被挑空。
4. 红圈收束时用 Shift 闪避且无敌帧吃掉打击，应出现“闪避得手”，分数 +8。跳出范围但没有吃到打击，不计这次闪避得分。
5. 被守卫打中后主角应短暂硬直，战痕扣 15 分，无伤计数清零。最高档字母保持。
6. 按 Q 停时，本战点第一次成功停时应 +4。再停一次不加。解除停时目前不会时爆，也不会因时爆加分。
7. 停手超过 3 秒后分数开始下降，最高档不掉。清场进入下一战点后战痕回到 D。
8. 打开 `ControllerLab`，对训练靶打出连段。右上角战痕应随换招上升；按 H 受伤后下降。训练靶仍可被挑空，八次命中仍是 112 伤害。
9. 检查 **Project Settings → Time → Time Scale** 保持为 1。

## 自动复测

无编辑器时，在工程根目录运行：

```sh
out=$(mktemp -d)
mcs -target:library -warnaserror -out:"$out/Core.dll" \
  Assets/Chronoblade/Runtime/Timing/*.cs Assets/Chronoblade/Runtime/CombatSystem/Core/*.cs \
  Assets/Chronoblade/Runtime/LevelTimeline/Core/*.cs
mcs -target:library -warnaserror -out:"$out/Core.Tests.dll" -r:"$out/Core.dll" \
  -r:/usr/lib/cli/nunit.framework-2.6.3/nunit.framework.dll \
  Assets/Chronoblade/Tests/EditMode/*.cs Assets/Chronoblade/Tests/EditMode/Combat/*.cs \
  Assets/Chronoblade/Tests/EditMode/District/*.cs
nunit-console -nologo -labels -xml="$out/results.xml" "$out/Core.Tests.dll"
```

`Chronoblade.Combat.Tests` 覆盖换招、重复扣分、同一次出招去重、无伤、受伤、停时、完美闪避、时爆接口、衰减、分数上下限，以及主角硬直与闪避免疫。

## 文件

- `Runtime/CombatSystem/Core/StyleRank.cs`、`StyleTuning.cs`：无引擎评分。
- `Runtime/CombatSystem/Hurtbox.cs`、`DamageMarks.cs`、`StyleConfig.cs`：受击体、伤害数字、评分资产。
- `PlayerController` 改为优先命中受击体，并送出 `HitLanded` / `Harmed`。
- `StreetEnemy`：硬直、受击体、完美闪避。
- `DistrictRun` / `DistrictHud`：战点评分与实时 UI。
- `ControllerLab`：训练场战痕。
- 主角、守卫 Prefab 与训练靶补上 `Hurtbox`。主角另有触发受击胶囊，不替换 `CharacterController`。

## 未验证

- Unity 导入、编辑器编译、Play Mode、实际渲染与 HUD 字形。
- 受击体与红圈打击的实际手感。
- 时爆加分：主分支没有时爆事件。
