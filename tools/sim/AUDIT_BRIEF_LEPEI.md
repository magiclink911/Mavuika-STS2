# 玛薇卡 Mod（v0.1.9）路线 B 三幕实战抓牌模拟器 · 乐佩独立审校与复跑任务书

## 一、任务背景与硬性红线

1. 爱丽丝已完成路线 B「三幕迷你爬塔抓牌构筑模拟器」（覆盖全部 87 张玛薇卡单人可抓牌 + 10 张衍生牌 = 101 张，原版铁甲战士 32 张对照，真实 `sts2.dll` 掉率与三幕 Boss，98/98 单测通过），首版 2,300 局报告见 `E:\桃乐丝1\projects\Mavuika\tools\sim\RESULTS_RUN_DRAFT.md`。
2. 苦花主人现安排由乐佩（Codex `gpt-6.2-astra high`）做一轮**完全独立、铁面挑刺的全面校验、修复与重跑**。
3. 苦花主人特别提出一条关键直觉：**「我总觉得漂移（`Drift`）不弱呢」**（旧报告里 `Drift` Meta 抓取率仅 `2.5%`、打出率 `46%`、P1 `Δ通关 -2.0pp`，整个驰轮车流自然成型率仅 `1.6%`）。请把「漂移与驰轮车体系」作为头号专项深挖对象！
4. **绝对禁止触碰的工作区红线**：
   - **只能读写 `E:\桃乐丝1\projects\Mavuika\tools\sim\` 目录内的文件**。
   - `MavuikaCode/`、`Mavuika/`、`design/`、`publish/`、`.git`、项目根目录文件**一律只读，严禁任何改动**。
5. **运行环境**：
   - Python 3.12：`C:\Users\admin\.dsh\dsh-runtimes\dsh-primary-runtime\dependencies\python\python.exe`
   - STS2 游戏 DLL（如需反编译校验原版规则）：`E:\SteamLibrary\steamapps\common\Slay the Spire 2\data_sts2_windows_x86_64\sts2.dll`（反编译工具：`C:\Users\admin\.dotnet\tools\ilspycmd.cmd`）

---

## 二、必查审校清单（四条线全面挑刺）

### 线 1（头号专项）：深挖 `漂移 (Drift)` 与整套驰轮车体系
请对照 C# 源码（`MavuikaCode/Cards/Drift.cs`、`FlamestriderHandler.cs` 及全部驰轮车相关卡牌与能力），逐层排查：
1. **机制实现核对**：
   - `Drift`（0 费普通技能：本回合下一张驰轮车牌费用 -1；迸发 5 夜魂抽 1 张牌；升级获得保留）及全部 16+ 张驰轮车牌（`EngineRoar`、`FlamestriderRush`、`TailFlame`、`AncientNameRelease`、`Overload`、`Accelerate`、`FlamestriderCharge`、`AllFlameArmament`、`SpeedUp`、`FullThrottle`、`WhoDaresStop`、`NingningXiuxiu`、`MotorViolence`、`NightbreakFlame`、`Dragonheart`、`EndlessTrack`）在 `cards_mavuika.py`、`engine.py`、`analyze_cards.py` 里是否存在任何 C# 偏差？
   - 特别检查：`Drift` 自身是否带/不带驰轮车（`bike`）词条？`FlamestriderHandler` 的减费链条、保留（`Retain`）生效与结算顺序、多张 `Drift` 叠加减费、X 费与驰轮车减费交互、触发时机是否 100% 忠实于 C#？
2. **战斗 AI (`bot.py`) 核对**：
   - 为什么 `Drift` 在旧报告中打出率只有 `46%`？
   - 检查 `bot.py` 中的 `score()`（例如 `+min(1, s.drift)*0.05` vs `-s.steps*0.08` 步数惩罚）、`actions()` 剪枝、手牌无驰轮车牌但夜魂 >=5 时是否把「0 费 5 夜魂抽 1 牌」给误剪掉了？
   - 检查非 `BIKE_DOMAIN` 混搭手牌、保留牌（`Drift+`）是否会被 AI 乱打或错过最优留牌？
   - 检查驰轮车连击序列（先打 `Drift` / `EngineRoar` / `AncientNameRelease` / `SpeedUp` / `MotorViolence` 等）在 `bot.py` 中是否打得像真实老玩家？
3. **抓牌 AI (`drafter.py`) 核对**：
   - `Drift` 及驰轮车前期件是不是被 `drafter.py` 的结构标签、前提门控、或 Pass 1→Pass 2 经验反馈给「先验锁死 / 恶性循环错杀」了？
   - 特别是：`Drift` 在非驰轮车牌组里也具备「0 费消耗 5 夜魂过 1 牌」的通用润滑价值，把它硬标成纯 `bike` 家族有没有导致抓牌器无视它？
4. **独立对照实验（铁证定性）**：
   - 写一个可复现的小实验脚本或子模式，对 `Drift` 与 `Drift+` 做专门对照：
     - (A) 通用/熄燃/蓄魂牌组里加入 `Drift` / `Drift+` vs 不加（Leave-One-Out / Add-One-In 同种子对比）；
     - (B) 驰轮车牌组里加入 `Drift` / `Drift+` vs 不加（同种子对比）；
     - (C) 完整三幕抓牌模拟修前 vs 修后的抓取率、打出率、去偏置 Δ通关、均过层数对比。
   - 最终明确回答苦花主人：**「漂移到底是真弱，还是被模拟器的机制/AI/抓牌偏置错杀了？」**

### 线 2：全量 C# 机制忠实度核对（101 张玛薇卡牌 + 32 张铁甲牌 + 敌人/遗物/跨战规则）
1. 全面对照 `MavuikaCode/**/*.cs` 审校 `cards_mavuika.py`、`engine.py`、`analyze_cards.py` 中所有 87 张单人可抓牌 + 4 张基础牌 + 10 张衍生牌的：
   - 费用（未升级 / 升级）、稀有度、卡牌类型、关键词（`exhaust`、`retain`、`innate`、`ethereal`、`return`、`bike`、`X` 费等）；
   - 伤害/格挡/夜魂/燃素/力量/自残/回血/抽牌/能力触发顺序与边界条件；
   - `TrackedCombat` (`analyze_cards.py`) 与 `Combat` (`engine.py`) 是否 100% 比特级一致（`verify_parity()` 必须覆盖新加卡牌）。
2. 核对 `enemies.py`、`run_engine.py` 中的三幕敌人数值/意图、`CardRarityOdds`、营火回血、商店/宝箱/精英遗物、先古事件以及跨战状态（`BlazingReckoning` 全局失血、`StrongestName` 永久力量）。重点复核：`StrongestName` 0 永力是否确为原版卡牌设计在三幕下的真实困境，还是存在模拟 bug？

### 线 3：抓牌器 (`drafter.py`)、战斗 AI (`bot.py`) 与统计口径 (`run_engine.py`) 审校
1. 审校 Pass 1 去偏置指标（`P1去偏置Δ通关`、`P1Δ层数`）是否存在**存活者偏置 / 楼层暴露偏置**（例如：稀有卡与先古卡多在 Act 1 Boss / Act 2 / Act 3 才出现，若分母混入 Act 1 阵亡局就会扭曲 Δ 值；而单看「看到并抓 vs 看到但跳过」时，是否受「跳过通常发生在牌组已经很胖或快赢/快死」的混杂影响？必要时引入分层或更稳健的统计指标）。
2. 审校单卡效率指标（`伤/次`、`挡/次`、`资源分/次`、`综合效率/费`、0 费牌口径、多回合能力牌与衍生牌功劳归属、打出率 > 100% 的原因如回手牌 `余烬求生` / `不熄火种` 是否需要在表头或计算上清晰标注）。
3. 审校铁甲战士对照组是否公平（牌池、AI 出牌合理性、为何原版铁甲三幕 0.0% 通关——是否存在铁甲 AI 打法明显傻掉或卡池残缺导致的失真？如有，请一并修正或量化说明）。

### 线 4：直接修复、补单测并重跑完整基准
1. 凡确认属于 **模拟器机制 bug / 战斗 AI 缺陷 / 抓牌器偏置 / 统计口径缺陷** 的问题，直接在 `E:\桃乐丝1\projects\Mavuika\tools\sim\` 中修复。
2. 为每一处修复补充针对性单元测试（`tests/test_mechanics.py` 或 `tests/test_run_sim.py`），跑通全部 `unittest` 与 `TrackedCombat == Combat` 一致性检验。
3. 用修复后的模拟器**重新跑完完整三幕 2,300 局基准**（`--p1-mv 600 --p1-ic 300 --p2-mv 1000 --p2-ic 400 --workers 14`），更新 `RESULTS_RUN_DRAFT.md`，并完成上述「漂移」专项对照实验。

---

## 三、最终交付报告要求（写入 `-o` 指定的 `LEPEI_AUDIT_REPORT.md`）

请用清晰的中文写完最终审计报告，结构包含：
1. **审计总评与核心发现（TL;DR）**；
2. **「漂移 (`Drift`)」与驰轮车体系专项深挖结论**（机制核对结果 + AI/抓牌问题定位 + 专项对照实验数据 + 修前/修后变化 + 对苦花主人直觉的明确回答）；
3. **发现的全部问题与修复明细表**（分类：机制 Bug / 战斗 AI / 抓牌器 / 统计口径 / 铁甲对照，附精确文件与行号 + 对应新增单测名）；
4. **单测与一致性验证结果**（贴真实执行命令与通过数）；
5. **修复后 2,300 局三幕基准新旧对比**（三幕总览、流派自然成型占比、`炽热清算`/`最强之名`/`漂移` 与 Top/Bottom 榜单关键变动）；
6. **校验后的最终游戏平衡性结论**（哪些牌确认偏强/偏弱值得调数值，哪些问题属模拟器边界）。
