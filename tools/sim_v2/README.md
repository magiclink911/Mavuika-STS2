# MavuikaSim · Phase A

`net10.0`，对应玛薇卡 v0.2.04 加圣火竞技后置钩子。运行时只依赖 .NET 标准库。使用现有工程骨架的离线还原产物，在 `tools/sim_v2` 执行以下命令。

```powershell
dotnet build MavuikaSim.sln --no-restore -p:UseSharedCompilation=false
dotnet run --project tests/MavuikaSim.Tests --no-build --no-restore
dotnet run --project tests/MavuikaSim.Tests --no-build --no-restore -- B D
```

最后一条只跑 B、D 两组。测试进程有失败或未选中任何套件时返回非零退出码。测试项目使用 .NET 主机启动，避免受限 Windows 环境下原生 apphost 初始化失败。

## 进入战斗

```csharp
using MavuikaSim.Core.Model;
using MavuikaSim.Core.Engine;
using MavuikaSim.Core.Encounters;

var run = RunPersistentState.Starter();
var state = new CombatState(run, 42);
var game = new CombatEngine(state);
game.StartCombat(TestStubEncounters.ToadpolesWeak());
var fork = new CombatEngine(state.Clone());
var card = fork.State.Hand.Find(c => fork.CanPlay(c));
if (card != null) fork.Play(card);
fork.EndTurn();
```

- 引擎直接更新传入的跨战对象。每战使用新的考场实体。抽牌堆首项在顶，弃牌堆按进入顺序追加。
- 在两次决策间克隆，按 `InstanceId` 从分支中取牌。元数据只读共享，实体、能力、牌堆、队列、历史和全部随机流独立。克隆默认脱离遥测。嵌套自动打出在一次同步调用内结算完毕。
- 默认决策选第一个可命中目标、第一张发现牌和允许数量内靠前的弃牌。Phase B/C 可注入 `ICombatChoiceProvider`。自动打出使用单独规则。
- `Turn` 在玩家回合开始时重置，`History` 覆盖整战。额外玩家回合只推进玩家回合数。自然衰减先于圣火竞技。枯萎由遭遇调用 `IncreaseWitherLevel()` 提升全场等级。
- 考场按低进阶数值运行。双蝌蚪各取最低 21 HP，巨型刺蟾取 116 HP，荆棘及流沙从敌人首次行动生效。随机流用 Xoshiro256**，测试保证模拟器内重放一致。尚未与游戏逐帧、逐种子比对。铁甲、完整遭遇、地图经济、策略与统计属于后续阶段。

## 文件与验收范围

下表行数按当前文件物理行统计，包含空行。原工程的 CLI、SimVersion、解决方案和 Core 项目文件保持原样。

| 目录 | 文件及行数 |
| --- | --- |
| src/MavuikaSim.Core/Rng | CombatRngSet.cs 101 |
| Model | Cards.cs 74、CombatState.cs 151 |
| Engine | Choices.cs 30、CombatEngine.cs 203、Damage.cs 183、Nightsoul.cs 97、Turns.cs 202 |
| Cards/Mavuika | Catalog.cs 136、Effects.cs 252、Generation.cs 82 |
| Encounters | Moves.cs 97、TestStubEncounters.cs 15 |
| tests/MavuikaSim.Tests | Program.cs 23（修改）、Gate.cs 83、CatalogTests.cs 63、NightsoulTests.cs 127、VehicleTests.cs 193、DamageTests.cs 276、DiscoveryTests.cs 137、InteractionTests.cs 176、InvariantTests.cs 132 |
| 工程及说明 | MavuikaSim.Tests.csproj（修改）、.gitignore、README.md |

A 组含 600 个独立冒烟场景。夜魂锻造在 0 夜魂先验证拒绝，再补足夜魂执行，黑曜脉冲先制造失血条件。F 组每张牌在基础和升级、0/5/30 夜魂六种组合下逐一比较有无遥测的完整状态，包含五条随机流的 20 个状态字。每张牌记一例。另在六个考场逐回合对比搜索分支与实战重放。
