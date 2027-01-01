# 03 · Unity 目录结构

基线：Unity 6.3 LTS `6000.3.31f1`、URP `17.3.0`、C#、Input System `1.20.2`、Test Framework `1.6.0`。工程根目录包含 `Assets/`、`Packages/`、`ProjectSettings/`。路径以工程根为起点，大小写固定。

## 目标树

`+` 表示规划新增，标记不是目录名。无标记的目录已存在。树只展开有归属意义的节点；T0 不创建空目录或移动旧资产。

```text
.
├── Assets/
│   └── Chronoblade/
│       ├── Art/                        原型 FBX、材质、色板、字体
│       ├── Audio/                   +  音效和混音资源
│       ├── Config/                  +  只读设计数据
│       │   ├── Abilities/           +  消耗、持续时间、冷却及倍率
│       │   ├── Enemies/             +  兵种、抗性、首领阶段
│       │   ├── Moves/               +  招式、判定与取消窗口
│       │   ├── Scoring/             +  档位、去重和衰减
│       │   └── Timelines/           +  双线配对、节点与共享状态 ID
│       ├── Prefabs/                 +
│       │   ├── Actors/              +  主角、敌人、首领
│       │   ├── Projectiles/         +  弹道
│       │   ├── Stage/               +  机关、锚点与切换节点
│       │   └── UI/                  +  HUD 与菜单
│       ├── Runtime/
│       │   ├── Lab/                    已有验证场专用逻辑，不作正式入口
│       │   ├── Timing/                 已有纯 C# 局部时钟和 ITimeAffected
│       │   ├── Contracts/           +  跨模块命令、事件与只读接口
│       │   ├── Bootstrap/           +  场景组装、引用注入、订阅与释放
│       │   ├── Input/               +  设备到操作意图的适配
│       │   ├── TimeManager/         +  时间域调度与 Unity 适配
│       │   ├── AbilitySystem/       +  姿态、时砂、冷却
│       │   ├── CombatSystem/        +  动作、命中、伤害、评分
│       │   ├── RewindSystem/        +  环形历史与恢复计划
│       │   ├── EnemyAI/             +  敌人决策与首领阶段
│       │   ├── LevelTimeline/       +  战点、双线与关卡状态
│       │   └── UI/                  +  HUD 和菜单的展示逻辑
│       ├── Scenes/                     验证场与四段目标场景
│       ├── Settings/                   URP 配置、后处理及未来的输入映射
│       └── Tests/
│           ├── EditMode/               纯逻辑、数据规则与边界条件
│           └── PlayMode/               场景绑定、输入、联动与物理
├── Docs/T0/                             项目规范
├── Notices/                             许可文本与来源说明
├── Packages/                            包清单
└── ProjectSettings/                     编辑器版本、渲染与构建设置
```

## 直接创建规划目录

下列命令只建目录，不创建脚本、程序集、场景或占位资产。两种方式任选一种，从工程根运行；可重复执行。实际开发按获批任务取用，不要求一次建全。

**Bash / Git Bash**

```bash
test -f ProjectSettings/ProjectVersion.txt && mkdir -p \
  Assets/Chronoblade/Audio \
  Assets/Chronoblade/Config/{Abilities,Enemies,Moves,Scoring,Timelines} \
  Assets/Chronoblade/Prefabs/{Actors,Projectiles,Stage,UI} \
  Assets/Chronoblade/Runtime/{Contracts,Bootstrap,Input,TimeManager,AbilitySystem,CombatSystem,RewindSystem,EnemyAI,LevelTimeline,UI}
```

**Windows PowerShell**

```powershell
if (!(Test-Path 'ProjectSettings/ProjectVersion.txt')) { throw 'Run from the Unity project root.' }
$folders = @(
  'Audio',
  'Config/Abilities', 'Config/Enemies', 'Config/Moves', 'Config/Scoring', 'Config/Timelines',
  'Prefabs/Actors', 'Prefabs/Projectiles', 'Prefabs/Stage', 'Prefabs/UI',
  'Runtime/Contracts', 'Runtime/Bootstrap', 'Runtime/Input', 'Runtime/TimeManager',
  'Runtime/AbilitySystem', 'Runtime/CombatSystem', 'Runtime/RewindSystem',
  'Runtime/EnemyAI', 'Runtime/LevelTimeline', 'Runtime/UI'
)
$folders | ForEach-Object { New-Item -ItemType Directory -Force -Path "Assets/Chronoblade/$_" | Out-Null }
```

Git 不跟踪空目录。首次导入由 Unity 生成 `.meta`，与对应目录和资产一起提交，不手写或重置已有 GUID。忽略 `Library/`、`Temp/`、`Logs/` 和构建输出。

## 落位规则

- 现有 `Scenes/TimeDomainLab.unity` 保留为独立回归场景。正式场景规划为 `TutorialArena.unity` → `RiftEncounter.unity` → `SplitBridge.unity` → `AnchorWarden.unity`，均在 `Assets/Chronoblade/Scenes/`。双线在同一场景内切换两组内容，不复制整张关卡。
- 现有 `Chronoblade.Timing` 维持无引擎引用；`Chronoblade.Lab` 依赖它和 `Unity.InputSystem`。既有 `Chronoblade.Timing.Tests`、`Chronoblade.Lab.Tests` 分别归 EditMode、PlayMode。正式模块不得反向引用验证场或测试程序集。
- 新模块命名空间采用 `Chronoblade.<模块名>`。目录表示职责，不强制每个目录立刻生成 `.asmdef`。将来拆程序集时按[模块依赖](04-Modules.md)单向引用；运行时不引用编辑器代码。
- C# 类型与文件同名，资产使用稳定英文 ID，中文显示名独立。配置优先用 ScriptableObject 或配置表；设计值只读，单次战斗状态放在运行时实例，不能写回共享资产。
