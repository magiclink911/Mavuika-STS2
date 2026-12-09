# 玛薇卡 Mod Python 平衡性模拟器 · Phase 1 MVP 权威规格书（Ground Truth）

> 本规格书由爱丽丝直接从本机 `sts2.dll`（《杀戮尖塔 2》`0.111.x`）与 `E:\桃乐丝1\projects\Mavuika\MavuikaCode\`（`v0.1.9`）逐行核对提取，供乐佩（Codex `gpt-6.2-astra` `high`）直接实现 `tools/sim/` 模拟器，**严禁偏离下列数值与触发顺序**。若个别细节需二次核实，可直接查对应源码路径。

---

## 1. 目录与运行约束

- 根目录：`E:\桃乐丝1\projects\Mavuika\tools\sim\`
- Python 解释器：`C:\Users\admin\.dsh\dsh-runtimes\dsh-primary-runtime\dependencies\python\python.exe`（Python 3.12，仅使用标准库，不额外 pip 安装第三方包）
- 绝不修改 `MavuikaCode/`、`Mavuika/`、`design/` 或任何游戏本体文件。
- 模块建议：
  - `engine.py`：核心状态机、伤害/格挡/夜魂/驰轮车/燃素/失血/能力钩子引擎
  - `cards_mavuika.py`：玛薇卡 Phase 1 MVP 全部核心牌 + 3 件遗物 + 衍生 `Phlogiston`
  - `cards_ironclad.py`：STS2 原版铁甲战士对照牌池 + 遗物 `BurningBlood`
  - `enemies.py`：真实 STS2 6 组考场（A0 基线，支持切换 A-level 参数）+ 9999 HP 木桩
  - `decks.py`：标准测试卡组定义（铁甲战士对照组 + 玛薇卡初始/四大流派，含清晰合理的 Act 1/2/3 构筑梯度，无作弊全升级）
  - `bot.py`：拟人化启发式 + 单回合束搜索（Beam Search）出牌 AI + 逐回合可读中文战报（Replay Log）
  - `run_sim.py`：CLI 入口（支持 `--games N`、`--workers W`、`--replay <deck> <encounter> <seed>`、`--out report.md`、异常连招自动捕获）
  - `tests/test_mechanics.py`：`unittest` 全面数学公式与钩子边界测试 + AI 基本理智测试

---

## 2. STS2 通用战斗规则（严格对齐引擎）

- **玩家基础**：每回合开始能量重置为 `3`（可配 `4` 测 Boss 遗物档），手牌上限 `10`，每回合抽 `5` 张（`Innate` 牌必在 T1 起始手牌），回合结束手牌全部进弃牌堆（除 `Retain` 牌保留、`Ethereal` 牌消耗）。
- **洗牌**：抽牌时若抽牌堆为空且弃牌堆非空，将弃牌堆洗入抽牌堆，并触发 `AfterShuffle` 钩子（`EndlessTrackPower`）。
- **伤害公式（Powered Attack，`ValueProp.Move` 且不含 `Unpowered`）**：
  1. `base = card_base_damage + additive_bonuses + attacker.Strength`（最低 0）
  2. 乘区按 STS2 规则相乘：
     - 攻击者 `Weak`：`× 0.75`
     - 目标 `Vulnerable`：`× 1.50`
     - 玛薇卡夜魂增伤：`× (1 + nightsoul_for_damage * bonus_per_ns)`（`0.01` 或 `BurningHeartOfFire` 的 `0.015`）
     - 目标 `SlowPower`（`BygoneEffigy`）：`× (1 + 0.1 * slow_count)`
  3. 最终结果**向下截断取整（`math.floor`，最低 0）**。
  4. **Unpowered 伤害**（`ValueProp.Unpowered` 如 `UndyingEmbersPower`、`ScorchedEarthPower`、`Burn`、`Wither`）：**不吃力量、虚弱、易伤、夜魂增伤、Slow**，直接结算数值（除非标明 `Unblockable`，否则可被格挡抵消）。
  5. **自残失血**（`ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move`）：无视格挡直接扣 HP，不吃任何增减伤。
- **格挡公式**：
  - 普通格挡（`ValueProp.Move`）：`floor(max(0, (base + additive + Dexterity) * (0.75 if Frail else 1.0)))`。
  - 无加成格挡（`ValueProp.Unpowered`，如 `NightWardenPower`）：固定值，不吃敏捷和脆弱。
  - 回合开始时清零玩家格挡（敌人回合开始时清零敌人格挡）。
- **状态/减益回合衰减**：
  - `Vulnerable` / `Weak` / `Frail` 在对应阵营回合结束时 `-1`（刚施加的若在己方回合施加给敌人，在敌人回合结束后 `-1`；敌人施加给玩家的在玩家回合结束后 `-1`）。
  - `Artifact`：阻挡 1 次 Debuff 施加并消耗 1 层。
  - `Stunned`（`StrifeFlame`）：跳过目标本回合意图。
  - `SlowPower`：每打出一张牌（结算后）`slow_count += 1`；在持有者回合开始时清零。
- **状态牌**：
  - `Dazed`：Unplayable + Ethereal（回合末在手牌则消耗）。
  - `Burn`：Unplayable；回合末仍在手牌对玩家造成 `2` 点可格挡 Unpowered 伤害（然后弃置）。
  - `Wither`：Unplayable；回合末仍在手牌对玩家造成 `3 + 3 * fake_upgrade_level` 点可格挡 Unpowered 伤害（然后弃置）。

---

## 3. 玛薇卡底层机制（100% 对齐 `MavuikaCode/*.cs`）

- **角色基础**（`Character/Mavuika.cs`）：`StartingHp = 99`，初始遗物 `HeartOfFire`。
- **遗物（3 件）**：
  1. `HeartOfFire`（神之心·火）：开战前（`BeforeCombatStart`）获得 `10` 点夜魂（计入 `TotalNightsoulGained`，开战即为加持状态，不触发战内 `OnEnteredBlessed`）。
  2. `BurningHeartOfFire`（燃烧的神之心·火）：开战前获得 `10` 点夜魂，每点夜魂攻击增伤 `1.5%`（`0.015`）。
  3. `ThousandBlazingSuns`（焚曜千阳）：开战前将 `1` 张 `Phlogiston` 洗入抽牌堆，每回合 `Phlogiston` 完整触发上限由 `9` 提升至 `18`。
- **夜魂核心（`Nightsoul.cs` + `NightsoulDamageHandler.cs`）**：
  - 基础上限 `80`；持有 `NightLordsEdictPower` 时上限 `+40`（即 `120`），所有 `Nightsoul.Gain` 获得量变为 `floor(amount * 2)`。
  - `IsBlessed` 等价于 `nightsoul > 0`。
  - **出牌快照增伤**：每次出牌开始时记录 `snapshot = current_nightsoul`；在该张牌结算攻击伤害时，使用 `max(current_nightsoul, snapshot)` 计算增伤倍率！
    - 例1：`FateWeaverStrike` 持有 10 夜魂时先迸发 5 夜魂剩 5，伤害仍按 `max(5, 10) = 10`（`×1.10`）算 → `floor(20 * 1.10) = 22`。
    - 例2：`BlazingSun` 0 夜魂打出：第一刀 `snapshot=0, cur=0` → `8`；接着 `+5` 夜魂；第二刀 `max(5, 0) = 5`（`×1.05`）→ `floor(8 * 1.05) = 8`（若有力量如 +4：`floor(12 * 1.05) = 12`）。
    - 例3：`SunfallSlash+` 80 夜魂打出：先 `PayAll` 扣 80，基础伤 `16 + 80*2 = 176`，吃快照 `×1.80` → `floor(176 * 1.80) = 316`！
  - **回合末衰减**：玩家回合结束时若 `nightsoul > 0`，`Nightsoul.Decay(5)`（最多扣至 0）；若从 `>0` 归 `0` 照常触发 `OnExitedBlessed`！（注意与 `SacredFlameArenaPower` 的回合末顺序：先触发衰减再结算 `SacredFlameArena` 或反过来？核对：在 C# 中两者的 `AfterSideTurnEnd` 均注册，若因衰减熄火也能算作退出夜魂加持；但普通玩家一般主动熄火，请在实现中保持衰减在玩家回合末结算，并在单测记录顺序）。
  - **变动钩子顺序**：
    - `Nightsoul.Gain(amount)`：先加至上限，得 `gained = after - before`（计入 `TotalNightsoulGained`），触发 `NightWardenPower.OnNightsoulTouched`，若 `gained > 0` 触发 `LeyLineCommunionPower.OnGained(gained)`；若 `before == 0 and after > 0` 触发 `OnEnteredBlessed`。
    - `Burst.CanPay(amount)`：`have >= amount` 或 (`have > 0` 且持有 `NightLordsEdictPower`)。
    - `Burst.Pay(amount)` / `Decay(amount)`：扣 `spend = min(have, amount)`，若 `spend > 0` 触发 `NightWardenPower.OnNightsoulTouched`，若 `before > 0 and after == 0` 触发 `OnExitedBlessed`。
  - **`OnEnteredBlessed`（燃火）顺序**：
    1. `CombatTracker` 记 `EnteredCountInCombat += 1`、`LastEnteredTurn = turn`
    2. `FlameBlossom.OnTransitioned`（全牌堆所有 `FlameBlossom` 本回合下次打出前费用变 `0`）
    3. `NameOfHumanityPower`（抽 `Amount` 张）
    4. `MoltenFlamePower`（+`Amount` 力量）
    5. `GatheringSparkPower`（消耗全部层数，+`Amount` 能量）
    6. `RekindledFlame.OnEnteredBlessed`（把抽/弃牌堆所有 `RekindledFlame` 加入手牌至手牌上限，并本回合打出前 `0` 费）
  - **`OnExitedBlessed`（熄火）顺序**：
    1. `CombatTracker` 记 `ExitedCountInCombat += 1`、`LastExitedTurn = turn`
    2. `FlameBlossom.OnTransitioned`（全牌堆 `FlameBlossom` 本回合下次打出前 `0` 费）
    3. `NameOfHumanityPower`（+`Amount` 能量）
    4. `UndyingEmbersPower`（全体 `Amount` 点 `Unpowered` 伤）
    5. `MoltenFlamePower`（+`Amount` 力量）
    6. `NightWardenPower.OnExitedBlessed`（+`exit_block` 点 `Unpowered` 格挡）
    7. `ObsidianTomePower` / `UpgradedObsidianTomePower`（洗 `Phlogiston` / `Phlogiston+` 入抽牌堆）
    8. `GatheringSparkPower`（消耗全部层数，+`Amount` 能量）
- **驰轮车机制（`FlamestriderHandler.cs`）**：
  - 每打出一张带 `Flamestrider` 关键词的牌，**在 `AfterCardPlayed` 时**：
    1. 若玩家有 `Drift` 留下的下一张减费额度，消耗清零（该次减费已作用于当前打出的这张牌）；
    2. 在手牌中找出除自身外、带 `Flamestrider` 且当前费用 `> 0` 的最高费牌（并列随机），使其本回合打出前费用 `-1`（`SetThisTurnOrUntilPlayed` 风格，打完或回合末失效）。
  - `CombatTracker` 计数规则：`FlamestriderPlayedThisTurn` 与 `PhlogistonPlayedThisTurn` 只统计**已经完成结算（`CardPlaysFinished`）**的牌，不含正在结算中的当前牌！
- **HP 失去监听**：
  - 凡玩家实际失去 HP（`unblocked_damage > 0`），触发：
    - `CombatTracker` 记录本战失血次数（供 `BurnOut` 减费）、本回合是否失血（供 `ObsidianPulse`）、本回合自残失血总额（仅 `dealer == player`，供 `ScorchedEarthPower`）
    - `NightLordPactPower`：+`Amount` 夜魂（默认 10）
    - `BurningHeartPower`：对全体敌人造成 `Amount` 点 **`ValueProp.Move`（吃力量与夜魂百分比！）** 伤害。

---

## 4. Phase 1 MVP 玛薇卡牌池（共 43 张 + 衍生燃素，格式：`类名 | 费用(升) | 类别 | 关键效果(升级)`）

> **所有数值均核对自 C# 源码 `OnPlay` 与 `OnUpgrade`**。

### 衍生牌
- `Phlogiston`（燃素）| `0` 技能 Exhaust | `+5` 夜魂；若本回合已完成打出的燃素数 `< limit`（默认 `9`，`ThousandBlazingSuns` 为 `18`），额外抽 `1` 张并回复 `1(2)` 血。

### 初始 4 张
1. `StrikeMavuika`（打击）| `1` 攻 单体 | `5(8)` 伤；夜魂加持 `+2` 伤（additive）。
2. `DefendMavuika`（防御）| `1` 技 | `4(7)` 挡；夜魂加持 `+2` 挡（additive）。
3. `Liberation`（解放）| `1(0)` 攻 全体 | 全体 `1` 伤，`+10` 夜魂。
4. `FateWeaverStrike`（织命重击）| `2` 攻 单体 | `12(16)` 伤；若 `Burst.CanPay(5)` 则先迸发 `5` 夜魂并改为 `20(24)` 伤（吃出牌快照增伤）。

### 流派 A · 夜魂蓄能 / 迸发（11 张）
5. `SideSlash`（横劈）| `1` 攻 单体 | 先打 `10(13)` 伤；若 `Burst.CanPay(10)` 则迸发 `10` 夜魂并 `+1(2)` 能量。
6. `BladeWard`（横刀）| `2` 技 | `13(18)` 挡，`+5(10)` 夜魂。
7. `PhlogistonCondense`（燃素凝练）| `1(0)` 技 Exhaust | 若当前夜魂 `>0`，再获得等同当前夜魂值（即翻倍，进 `Nightsoul.Gain` 吃上限与 `NightLordsEdict` 翻倍！）。
8. `GodNameRelease`（神名解放）| `1` 攻 全体 | 全体 `8(11)` 伤；若 `Burst.CanPay(10)` 则迸发 `10` 再全体 `8(11)` 伤；若以此法熄火再全体 `8(11)` 伤（3 段均吃快照）。
9. `NightsoulWard`（夜魂防御）| `1` 技 | 迸发全部夜魂得 `spent`，获得 `5(8) + spent` 普通格挡。
10. `BlazeAmbition`（焚天之志）| `1` 能 | 回合开始：若夜魂加持且能迸发 `5` 则迸发 `5` 得 `1` 能量；否则 `+5(10)` 夜魂。
11. `BurningSky`（燔天）| `2` 攻 随机 | `chunks = min(nightsoul // 5, 4)`，若有则迸发 `chunks * 5`；对随机敌人打 `1 + chunks` 次 `10(13)` 伤（吃快照）。
12. `LeyLineCommunion`（沟通地脉）| `2(1)` 能 | 每累计获得 `30` 夜魂（保留余数，可循环多次触发），获得 `2` 能量并抽 `2` 张（多层按 `stacks` 翻倍）。
13. `SunfallSlash`（坠日斩）| `2` 攻 全体 | 迸发全部夜魂得 `spent`，对全体造成 `12(16) + spent * 1(2)` 伤（吃快照）。
14. `PyroArchonForm`（火神形态）| `3(2)` 能 | 回合开始：`+10` 夜魂、`+5` 普通格挡、`+1` 力量。
15. `NightLordsEdict`（夜主的授记，先古）| `1` 能 Innate | 施加 `NightLordsEdictPower`（上限 `+40`、获得量 `×2`、有魂即可耗尽迸发），然后立即 `Nightsoul.Gain(5)`（因能力已生效故实际 `+10`！）。

### 流派 B · 夜魂熄燃开关（11 张，加上方 `GodNameRelease`/`SideSlash`/`NightsoulWard` 联动）
16. `BlazingSun`（焚曜）| `1` 攻 单体 | 先打 `8(11)` 伤，`+5` 夜魂；若由非加持变为加持（燃火），对同目标再打一次 `8(11)` 伤（第二刀吃新夜魂倍率）。
17. `FlameBlossom`（炎花）| `2` 攻 随机 | 随机敌 `13(18)` 伤，抽 `2` 张。每次燃火或熄火时，全牌堆所有 `FlameBlossom` 本回合下次打出前费用变 `0`。
18. `CrouchGuard`（蹲防）| `1` 技 | `8(11)` 挡；若未加持额外 `+5(7)` 挡（additive）并 `+5` 夜魂。
19. `GatheringSpark`（积蓄火花）| `1` 技 | `8(11)` 挡，挂 `GatheringSparkPower(1/2)`（下次燃火或熄火时移除并 `+1(2)` 能量）。
20. `EmberGathering`（火种收集）| `0` 技 | `+5(10)` 夜魂；若以此法燃火，抽 `1(2)` 张。
21. `SacredFlameArena`（圣火竞技）| `0` 能（升级加 `Innate`）| 玩家回合末若本回合既燃火过又熄火过，`+2(3)` 力量。
22. `UndyingEmbers`（余烬不熄）| `1` 能 | 每次熄火对全体造成 `8(12)` 点 `Unpowered` 伤；回合开始若未加持 `+5` 夜魂。
23. `NightWarden`（夜巡者）| `1` 能 | 每次夜魂获得或消耗 `+1(2)` 点 `Unpowered` 格挡；每次熄火额外 `+5(7)` 点 `Unpowered` 格挡。
24. `NightsoulForging`（夜魂熔铸）| `0` 技 | **仅 `Burst.CanPay(5)` 时可打出**！迸发 `5` 抽 `2(3)` 张；若以此法熄火 `+1` 能量。
25. `ObsidianTome`（黑曜秘典）| `1` 能 | 每次熄火将 `1` 张 `Phlogiston`（升级版洗 `Phlogiston+`）洗入抽牌堆。
26. `NameOfHumanity`（人之名）| `1(0)` 能 | 燃火抽 `1` 张；熄火 `+1` 能量。
27. `MoltenFlame`（熔火）| `1` 能 | 每次燃火或熄火 `+1(2)` 力量。
28. `PrairieFire`（燎原）| `2` 攻 全体 | 全体 `20(26)` 伤；本回合若熄火过则费用为 `0`。
29. `RekindledFlame`（复燃）| `1` 攻 单体 | `8(11)` 伤；每次燃火时从抽/弃牌堆加入手牌且本回合打出前 `0` 费。
30. `SoulBurst`（灵魂迸发）| `1` 攻 单体 | `8(10)` 伤，打 `1 + 本战燃火次数` 次。

### 流派 C · 驰轮车 & 燃素（10 张）
31. `EngineRoar`（引擎轰鸣）| `1` 技 `Flamestrider` | 洗 `2` 张 `Phlogiston`（升级洗 `Phlogiston+`）入抽牌堆。
32. `FlamestriderRush`（驰轮）| `1` 攻 单体 `Flamestrider` | `9(13)` 伤，放 `1` 张 `Phlogiston(+)` 到抽牌堆顶。
33. `Drift`（漂移）| `0` 技（升级加 `Retain`）| 本回合下一张驰轮车牌费用 `-1`（可叠加，回合初清零）；若 `Burst.CanPay(5)` 则迸发 `5` 并抽 `1` 张。
34. `AncientNameRelease`（古名解放）| `1` 技 `Flamestrider` | 加 `1` 张 `Phlogiston(+)` 到手牌；本回合后续每打 `1` 张驰轮车牌获得 `2(3)` 临时力量（回合末扣除）。
35. `TailFlame`（尾焰）| `2` 攻 单体 `Flamestrider` | `16(20)` 伤；本回合若打过驰轮车牌（不含自身）`+6` 伤。
36. `Accelerate`（加速）| `2` 技 `Flamestrider` | 抽 `3(4)` 张。
37. `FlamestriderCharge`（驰轮车冲刺）| `2` 攻 单体 `Flamestrider` | `16(20) + 6(8) * 本回合已打出燃素数`。
38. `Overload`（过载）| `1(0)` 技 `Flamestrider` | 自动打出抽牌堆全部 `Phlogiston`（顺序打出，计入燃素计数和上限），然后洗 `1` 张 `Phlogiston(+)` 入抽牌堆。
39. `SpeedUp`（要加速了！）| `1` 能 `Flamestrider` | 每回合前 `1(2)` 张打出的驰轮车牌（不含自身）各 `+1` 能量。
40. `FullThrottle`（狂飙）| `3` 攻 全体 `Flamestrider` | 全体 `14(18)` 伤，打 `1 + 本回合已打过驰轮车牌数` 次。
41. `MotorViolence`（暴力摩托）| `3` 技 `Flamestrider` | 洗 `3` 张 `Phlogiston(+)` 入抽牌堆；本回合每打 `1` 张 `Phlogiston` 获得 `1` 能量；若加持额外加 `1` 张 `Phlogiston(+)` 到手牌。
42. `Dragonheart`（龙族之心）| `2` 能 | 每回合前 `1(2)` 张打出的驰轮车牌（不含自身）复制 `1` 张本回合打出前 `0` 费的同卡到手牌。
43. `EndlessTrack`（无尽赛道）| `1` 能 `Flamestrider` | 每次洗牌将 `3(5)` 张 `Phlogiston` 洗入抽牌堆。

### 流派 D · 卖血自残流（12 张）
44. `BurningStrike`（燃烧猛击）| `1` 攻 单体 | 失 `3` 血（加持时失 `2` 血），造成 `15(19)` 伤。
45. `CompleteCombustion`（完全燃烧）| `0` 技 | 失 `3` 血，抽 `2(3)` 张（加持时额外抽 `1` 张）。
46. `Scarred`（留下伤口）| `1` 技 | 失 `3` 血，`17(22)` 挡。
47. `SoulBurn`（焚魂）| `1` 攻 单体 | 失 `4` 血，造成 `10(13)` 伤 `2` 次。
48. `EmberSurvival`（余烬求生）| `0` 技 | 失 `3` 血，`6(8)` 挡，**直接回到手牌**。
49. `BurnOut`（燃尽）| `3` 攻 单体 | `20(26)` 伤；本战每失去一次生命（无论敌我来源），费用 `-1`（最低 0）。
50. `NightLordPact`（夜神契约）| `2(1)` 能 | 每次失血 `+10` 夜魂。
51. `SelfImmolation`（焚身）| `1` 能 | 回合开始失 `3(2)` 血，`+1` 能量。
52. `TemperedBody`（百炼之躯）| `1` 能 | 失 `5` 血，`+4(6)` 力量。
53. `ObsidianPulse`（黑曜鼓动）| `1` 攻 单体 | **仅本回合失过血时可打出**！`12(15)` 伤 + `12(15)` 挡。
54. `DeathsThreshold`（死境）| `1` 技 Exhaust | 回 `4(5)` 血；若 `hp * 2 <= max_hp` 改回 `8(10)` 血；若加持额外 `+3` 血。
55. `CrucibleOfLife`（死生之炉）| `3(2)` 能 | 攻击牌耗能变 `0`；手动打出攻击牌结算后，失去等同置零前有效耗能的 HP（`AutoPlay` 不扣）。
56. `ScorchingSoul`（炙魂斩）| `1` 攻 单体 | 失 `6` 血，`20(24)` 伤，抽 `2(3)` 张（加持额外抽 `1` 张）。
57. `DeathbedBlaze`（濒死燃烧）| `2` 攻 单体 | `24(30)` 伤；若 `hp * 2 < max_hp` 改为 `48(60)` 伤。
58. `ScorchedEarth`（焦土）| `1(0)` 能 | 玩家回合结束时，对全体造成 `本回合自残失血总额 × 2` 点 `Unpowered` 伤。
59. `BurningHeart`（焚心）| `1` 能 | 每次失血对全体造成 `5(7)` 点 **`ValueProp.Move`（吃力量与夜魂！）** 伤害。
60. `ResurrectionPoem`（还魂诗）| `3` 能 | 本战首次 HP 降到 0 时阻止死亡，回复 `ceil(max_hp / 3)`（99血→33）并移除此能力。

---

## 5. 原版铁甲战士（Ironclad · STS2 `sts2.dll` 实测）对照组

- `StartingHp = 80`，初始遗物 `BurningBlood`（战后回 6 HP，报表单列「战后净掉血」便于公平对比）。
- 基础牌：`StrikeIronclad` (1费 6/9伤)、`DefendIronclad` (1费 5/8挡)、`Bash` (2费 8/10伤 + 2/3层易伤)。
- 标尺牌（均已核对 STS2 `sts2.dll`）：
  - `PommelStrike` (1费 9/10伤抽1/2)、`ShrugItOff` (1费 8/11挡抽1)、`TwinStrike` (1费 5/7×2)、`Anger` (0费 6/8伤加复制进弃牌)、`Inflame` (1费 +2/3力)、`Uppercut` (2费 13伤 1/2虚弱+1/2易伤)、`FlameBarrier` (2费 12/16挡+受击反伤4/6)、`Bludgeon` (3费 32/42伤)、`BattleTrance` (0费 抽3/4本回合禁再抽)、`Offering` (0费 Exhaust 失6血+2能抽3/5)、`Impervious` (2费 Exhaust 30/40挡)、`DemonForm` (3费 回合初+3/4力，**注意 STS2 是 3 力！**)、`Bloodletting` (0费 失3血+2/3能)、`Rupture` (1费 每次自残+1/2力)。

---

## 6. 真实 STS2 六大考场 + 9999 HP 木桩（全部来自 `sts2.dll` A0 数值）

1. **`act1_single` — Act 1 初期单怪 `Nibbit` (Alone)**
   - 1 只：`44` HP（范围 42~46 随机），T1 `Butt(12)` → T2 `Slice(6伤+5挡)` → T3 `Hiss(+2力)` 循环。
2. **`act1_group` — Act 1 群怪 `NibbitsNormal` (双尼比特)**
   - 2 只：前排 `42~46` HP（T1 `Slice 6+5挡` → `Hiss +2力` → `Butt 12`）；后排 `42~46` HP（T1 `Hiss +2力` → `Butt 12` → `Slice 6+5挡`）。
3. **`act1_elite` — Act 1 精英 `BygoneEffigy`（遗迹雕像）**
   - 1 只：`127` HP，自带 `SlowPower`（本回合每打 1 张牌受攻击伤 `+10%`，敌人回合初清零）。
   - 意图：T1 `Sleep(0)` → T2 `Wake(+10力)` → T3+ `Slash(13+力 = 23伤)` 循环。
4. **`act2_elite` — Act 2 精英 `Entomancer`（虫师）**
   - 1 只：`145` HP，自带 `PersonalHivePower(1)`（每次受到 Powered Attack 伤害后，往玩家抽牌堆随机洗入 `Hive层数` 张 `Dazed`！）。
   - 意图：T1 `Bees(3×7 = 21多段)` → T2 `Spear(18)` → T3 `PheromoneSpit`（若 `Hive<3` 则 `+1 Hive +1力`，否则 `+2力`）循环。
5. **`act3_elite` — Act 3 精英 `MechaKnight`（机甲骑士）**
   - 1 只：`300` HP，自带 `3 Artifact`。
   - 意图：T1 `Charge(25)` → T2 `Flamethrower(8伤 + 塞 4 张 Burn 进手牌)` → T3 `Windup(15挡 + 5力)` → T4 `HeavyCleave(35+力)` → 循环 `T2→T3→T4`。
6. **`act3_boss` — Act 3 Boss `Aeonglass`（永世沙漏）**
   - 1 只：`512` HP，自带 `3 Artifact` + `WitheringPresencePower(6)`（玩家每打出 6 张牌往手牌塞 1 张当前等级的 `Wither`）。
   - 意图：T1 `Ebb(22伤 + 33挡)` → T2 `EyeLasers(11×2)` → T3 `IncreasingIntensity`（全场现有 `Wither` 升级 +3伤，`WitherUpgradeCount += 1`，往弃牌堆塞 1 张当前等级 `Wither`，自身获得 `3 + k` 力，`k` 从 0 递增）循环。
7. **`dummy_5t` / `dummy_10t` — 极限沙袋木桩**
   - `9999` HP，0 攻击，分别限时 5 回合与 10 回合，专门测理论 DPT、峰值单回合爆发、燃素撞上限率与无限循环预警！

---

## 7. 必须严格达标的验收红线

1. **计算零误差（Unit Tests 全绿）**：覆盖第 2~4 节所有关键公式与边缘机制（快照增伤、向下取整、燃火/熄火钩子链、燃素 9/18 上限、驰轮车减费、`CrucibleOfLife` 有效费扣血、`NightWarden` 无加成格挡、`BurningHeart` 吃力吃夜魂、`ScorchedEarth` 只算自残、`ResurrectionPoem` 防死、`PersonalHive` 塞晕眩、`Aeonglass` 6 牌塞 `Wither`、`SlowPower` 递增增伤等），至少 25+ 项精准单测！
2. **出牌符合正常玩家思维（Bot 合理性校验 + 可读录像）**：
   - 必须使用单回合束搜索（Beam Search）+ 斩杀优先 + 生存/防线缺口评估 + 流派排序启发。
   - **禁止出现愚蠢 AI 行为**：不向 0 来袭伤害的回合浪费能量叠甲（如 `BygoneEffigy` T1/T2 睡觉醒来回合应当全力输出/架能力！）；绝不无脑用自残牌自杀；懂得先 `Liberation`/`EmberGathering`/`Phlogiston` 垫夜魂或先 `Drift` 再打高费驰轮车；懂得双怪优先集火残血怪降敌伤；有单回合防死循环安全阀（如上限 60 步出牌，触发即记为 `loop_alert` 并保存录像）。
   - 提供 `--replay` 导出逐回合中文出牌战报，供爱丽丝与苦花主人肉眼审核决策合理性。
3. **横向对比报表**：
   - 分 Act 1 初始对照（玛薇卡初始 vs 铁甲战士初始，打 `act1_single` / `act1_group` / `act1_elite`）、Act 2 中期流派对照（4 大流派 + 铁甲中期，3 能量，打 `act2_elite`）、Act 3 成型对照（4 大流派 + 铁甲成型，4 能量含经典 Boss 遗物节奏，打 `act3_elite` / `act3_boss` / `dummy_5t`）。
   - 同时测试「神之心·火」vs「燃烧的神之心·火」及「焚曜千阳」的影响。
   - 输出魔女牌同款 Markdown 汇总表 + 异常种子 Replay Log + 初步平衡性诊断结论。
