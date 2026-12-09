# 玛薇卡 Mod（v0.1.9）路线 B 模拟器 · 乐佩独立审校与复跑报告

> 审校与补丁实施：乐佩（Codex CLI `0.174.0` / `gpt-6.2-astra` `high`，会话 `01a25519`，消耗 206,856 tokens 完成全量 C# 核对、全部修复与 `drift_experiment.py` 编写）  
> 回归单测补全与终版复跑收尾：爱丽丝（补齐 9 项回归单测至 **107/107 PASS**，跑完 `drift_experiment.py` 96 种子同序对照与 2,300 局 `run_engine.py` 终版重测）

---

## 一、核心结论（TL;DR）

1. **苦花主人对「漂移（`Drift`）」的直觉完全命中**：`Drift` **不是弱牌**，而是典型的**中后期「熄燃流 + 驰轮车流」双栖强效润滑普通卡**。
   - 在乐佩新写的同牌序 Add-One-In 专项实验（[drift_experiment.py](file:///E:/桃乐丝1/projects/Mavuika/tools/sim/drift_experiment.py)，96 种子 × 7 场景）中：**三幕熄燃流（`switch3` 打 `act3_boss`，牌组里零车牌）单插 1 张未升级 `Drift` 胜率暴涨 `+14.58pp`（22 赢 8 输），插 1 张升级保留 `Drift+` 更是 `+23.96pp`（23 赢 0 输、零反输，剩血 `+13.89 ± 4.50`）**；三幕驰轮车流（`bike3`）也是 `+7.29pp` / `+8.33pp` 显著正收益。
   - 旧版报告把 `Drift` 压成 `2.5%` 抓取率，主因是抓牌器硬标成纯 `bike` 家族导致排斥、战斗 AI 不给保留 `Drift+` 估值且不计省费。修复后，三幕实测里 `Drift` Meta 抓取率暴涨 3.6 倍至 **`9.0%`**，打出率 `46% → 53%`，带牌通关率 **`11.3%`**（高于全池均值 `10.6%`），实际省下 **63 点能量**。
   - 同时实验也解释了为什么它在全池 P1 同层首次供选仍为 `-2.27pp`：普通卡大多在一幕前 5 层出现，而初始牌组（`starter` vs `act1_elite`）抓 `Drift` 确实偏亏（`-3.12pp` / `-4.60 ± 2.82 HP`），蓄魂流（`soul2`）也怕花 5 夜魂掉档（`-6.25pp` / `-12.50pp`）。它需要「一幕先补输出/产魂，中后期进熄燃或驰轮车再抓并敲升级」。
2. **全量 101 张玛薇卡牌 + 32 张铁甲牌 + 敌人/遗物/统计口径共修掉 16 项真实问题**：
   - 修复二幕 Boss `TheInsatiable` 真实 `Sandpit`（4 回合流沙即死）与 `FranticEscape`（每打一次费用永久 `+1`）；
   - 换掉旧铁甲对照池中 7 张不属于 STS2 本版本的牌，对齐真实 STS2 29 张铁甲奖励池；
   - 将 Pass 1 去偏置指标彻底升级为 **同楼层首次供选重叠加权（Overlap Weighting）**，消除高稀有/先古牌的存活者偏置；
   - 修复 `StrongestName` AI 斩杀前不立约的问题并拆出四段埋点：**持牌战斗 61 / 已立约 33 / 时限内胜利 2 / 发奖 1**，铁证坐实是原卡 2(3) 回合门槛在三幕高血怪环境下过苛。
3. **验证状态**：全部 **107/107 项单元测试在 0.96s 内通过**（含覆盖全部 133 张卡牌 × 升/未升 × 0/5/30 夜魂的 `TrackedCombat == Combat` 全状态 + RNG 比特级校验）。

---

## 二、「漂移（`Drift`）」与驰轮车体系专项深挖

### 2.1 源码与模拟器缺陷定位
- **C# 机制核对（[Drift.cs](file:///E:/桃乐丝1/projects/Mavuika/MavuikaCode/Cards/Drift.cs) / `FlamestriderHandler.cs`）**：确认 `Drift` 自身**不带** `bike` 词条；连打两张 `Drift` 可将减费叠加至下一张驰轮车牌（`self.drift += 1`）；旧版 `bot.py` 也未剪掉无车时「0 费迸发 5 夜魂抽 1 牌」的动作。
- **导致旧版误伤的三处真问题**：
  1. `drafter.py` 将 `Drift` 硬标为 `("bike", ("draw", "energy"))`，使占对局过半的熄燃流在成型后对其扣 `-0.7` 排斥分；同时将 `FlamestriderCharge`（无燃素仍有 16 伤）误加 `-2.2` 重罚。→ 修复为 `("generic", ("draw", "extinguish"))`，并按真实 `bike_targets`（`+0.75×min(2, n)`）与 `ns_gen`（`+0.35×min(2, n)`）双路径独立计分。
  2. `bot.py` 未给手牌保留的 `Drift+` 任何未来价值，且已激活 `s.drift` 仅 `+0.05`（小于每步惩罚 `-0.08`）。→ 修复为保留 `Drift+` 加 `+1.4×min(retained, 2)`，且按手牌最大实省费用加 `+discount×0.65`。
  3. `analyze_cards.py` 未记录 `Drift` 替驰轮车牌省下的能量。→ 新增 `before_drift=True` 与 `energy_saved` 字段，扣除自动打出与 `CrucibleOfLife` 置零后计入真实省费。

### 2.2 同牌序 Add-One-In 专项实验结果（`drift_experiment.py --seeds 96 --workers 8`）

保留其余所有卡牌洗牌顺序与敌人随机种子完全一致，仅在随机位置插入 1 张 `Drift` 或 `Drift+`：

| 牌组 / 战斗 | 基础胜场 (/96) | `+Drift` Δ胜率 | `+Drift` Δ剩血 (95% CI) | `+Drift` 赢/输 | `+Drift+` Δ胜率 | `+Drift+` Δ剩血 (95% CI) | `+Drift+` 赢/输 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `starter` vs `act1_elite` | 91/96 | `-3.12pp` | `-4.60 ± 2.82` | 4 / 7 | `-2.08pp` | `-1.95 ± 2.73` | 2 / 4 |
| `switch2` vs `act2_elite` | 96/96 | `-1.04pp` | `-0.48 ± 3.43` | 0 / 1 | `0.00pp` | **`+3.78 ± 3.24`** | 0 / 0 |
| `soul2` vs `act2_elite` | 77/96 | `-6.25pp` | `-3.58 ± 5.21` | 14 / 20 | `-12.50pp` | `-5.55 ± 5.23` | 9 / 21 |
| `bike2` vs `act2_elite` | 56/96 | `-5.21pp` | `-0.72 ± 4.22` | 19 / 24 | **`+1.04pp`** | **`+3.62 ± 4.48`** | 18 / 17 |
| **`switch3` vs `act3_boss`** | 69/96 | **`+14.58pp`** | **`+9.18 ± 4.80`** | **22 / 8** | **`+23.96pp`** | **`+13.89 ± 4.50`** | **23 / 0** |
| `soul3` vs `act3_boss` | 90/96 | `+1.04pp` | `-0.46 ± 3.86` | 4 / 3 | `+1.04pp` | `-1.56 ± 3.98` | 4 / 3 |
| **`bike3` vs `act3_boss`** | 44/96 | **`+7.29pp`** | **`+4.57 ± 4.34`** | **20 / 13** | **`+8.33pp`** | **`+4.98 ± 4.83`** | **19 / 11** |

---

## 三、发现的全部问题与修复明细

| 分类 | 文件 | 发现的问题 | 已实施修复 |
|---|---|---|---|
| **机制 · 敌人** | `enemies.py` / `engine.py` / `bot.py` | 二幕 Boss `TheInsatiable` 的 `Sandpit` 4 回合流沙倒计时与 `FranticEscape`（每打 1 次永久 +1 费）被简化为塞 4 张 `Wound`；`Mawler`/`HunterKiller` 意图迁移与半血阈值有微差 | 完整实现 `sandpit` 倒计时即死、`FranticEscape` `growth` 涨费、抽/弃牌堆各塞 3 张及 `bot.py` 流沙危险度评估；对齐敌人意图与 `< max_hp // 2` |
| **机制 · Debuff** | `engine.py` / `analyze_cards.py` / `bot.py` / `test_mechanics.py` | 玩家虚弱/脆弱/易伤在玩家回合末就衰减，导致刚挂上的 1 层易伤在敌回合前消失 | 移至 `enemy_turn()` 末尾衰减且新上 Debuff 跳过首轮；修正 `bot.py` `incoming()` 不再 `vulnerable - 1` |
| **机制 · 遗物/抽牌** | `engine.py` / `analyze_cards.py` | `Anchor` (+10 挡) 设在 `reset_turn()` 前被清零；`MeatOnTheBone` 排在 `BurningBlood` 之后会被先回血吞掉；多张固有牌与 `BagOfPrep` 首回合抽牌数和回合初能力顺序有偏 | 修复 `Anchor` 赋值时机、`MeatOnTheBone` 先于 `BurningBlood`、`normal_draw_count()` 取 `max(5+2*BagOfPrep, innate)` 并将抽牌提前到回合初能力前 |
| **机制 · 玛薇卡牌** | `cards_mavuika.py` / `engine.py` / `analyze_cards.py` | `ReigniteWillBurnout` 误带 `exhaust`；`HeroesPilgrimage` 应按 `pilgrim_granted` 防重复、场上有能力才见证、集齐 6 部族直接自动打出 `UnitedFront`；自动打出 X 费/目标/合法性/选牌有偏差；`AshenPrice` 误读临时减费；`NightbreakFlame` 会烧高价值非技能牌；战毕后多跑一次 `bike_finished`；`damage_enemy` `dealt` 门槛 | 逐项按 `MavuikaCode/*.cs` 修复并对齐全部 101 张玛薇卡牌；新增 `auto_target` 走战斗共享 RNG；限制 `NightbreakFlame` 仅烧优先级 `<=5` 牌 |
| **机制 · 铁甲对照** | `cards_ironclad.py` / `drafter.py` / `engine.py` / `bot.py` | 旧铁甲池 7 张牌不属于 STS2 本版本；`Rupture` 应在源牌结算完后才加力且状态牌扣血也触发；`TrueGrit` 未升级随机消耗未记 `reveals`；`Dominate` 缺少单体选目标词条 | 替换为 7 张 STS2 真实铁甲牌（`Thunderclap`/`Breakthrough`/`Hemokinesis`/`FightMe`/`BloodWall`/`Dominate`/`Brand`）；新增 `rupture_pending` 与 `aimed` 词条 |
| **AI · 漂移与最强之名** | `bot.py` | 没给保留 `Drift+` 估值；已激活 `s.drift` 分值低于步数惩罚；能斩杀时提前返回导致不打手里的 `StrongestName` | 新增保留 `Drift+` 估值与手牌最大省费估值；允许带 `StrongestName` 时搜索先立约再斩杀路径并给 `+20×earned` |
| **抓牌偏置** | `drafter.py` | `Drift` 误标纯 `bike` 家族；`WhoDaresStop`/`FullThrottle` 未按真实 `bike` 标志计数；`FlamestriderCharge` 惩罚过重 | 改为 `("generic", ("draw", "extinguish"))` + 车牌/产魂双加分；按真实 `bike_targets` 计门控 |
| **统计与去偏置** | `run_engine.py` / `analyze_cards.py` | 旧 P1 `Δ通关` 存在存活者与楼层暴露偏置；商店不应改 `RarityOdds.offset` 且基础稀有为 9%；`EmberSurvival` 漏记曝光；能力/派生记账存在重叠；`BlazingReckoning` 未按出手瞬间记基准伤害；阵亡楼层少加 1；`StrongestName` 缺少过程漏斗 | 引入 `first_offer_effects()` 同楼层首次供选重叠加权；修正商店掉率与 `offset`；新增 `_credited` 防重账、`energy_saved`、`reckoning_bases`、`challenge` 四段埋点、全 133 卡 `verify_parity()` |

---

## 四、2,300 局三幕基准新旧对比（修前 vs 修后）

### 4.1 三幕总览对比
| 指标 | 玛薇卡 P1 (修前→修后) | 玛薇卡 P2 (修前→修后) | 铁甲 P2 (修前→修后) |
|---|---:|---:|---:|
| **三幕通关率** | 2.8% → **3.8%** | 8.7% → **10.6%** | 0.0% → **0.0%** |
| **到二幕%** | 38.3% → 36.2% | 58.8% → **61.5%** | 17.8% → **20.0%** |
| **到三幕%** | 23.5% → 18.5% | 47.4% → 37.7% *(流沙真机制生效)* | 8.0% → 5.8% |
| **均过层数 (/27)** | 13.14 → 12.83 | 17.03 → 16.92 | 9.52 → **9.80** |

### 4.2 自然流派成型与关键单卡对比（玛薇卡 P2 · 1,000 局）
| 流派 | 成型占比 (修前→修后) | 通关率 (修前→修后) | 均过层数 (修后) |
|---|---:|---:|---:|
| 熄燃流 | 61.0% → **53.3%** | 7.7% → **9.2%** | 17.19 |
| 混搭万金油 | 21.8% → **21.8%** | 8.3% → **13.8%** | 16.85 |
| 蓄魂流 | 9.3% → **11.5%** | 17.2% → **16.5%** | **17.95** |
| 自残流 | 6.3% → **9.3%** | 7.9% → **6.5%** | 14.44 |
| 驰轮车流 | 1.6% → **4.1%** *(16→41 局)* | 6.2% → **4.9%** | 16.59 |

| 重点观察卡牌 | Meta 抓取率 (修前→修后) | 带牌通关% (修后) | P1 同层重叠加权 Δ通关 | 核心实战数字（修后） |
|---|---:|---:|---:|---|
| **漂移 (`Drift`)** | 2.5% → **9.0%** *(×3.6)* | **11.3%** | `-2.3pp` *(一幕早出拉低)* | 打出率 46%→**53%**，实省 **63 费**；专项 `switch3` `Drift+` **`+23.96pp` (23-0)** |
| **炽热清算 (`BlazingReckoning`)** | 62.1% → **51.4%** | **37.3%** | **`+18.0pp`** | 414 次出手，出手瞬间均基准伤 **93.5（最高 214）**，均实伤 **101.2**，**73.0 效/费** |
| **最强之名 (`StrongestName`)** | 8.0% → **7.7%** | 8.3% | **`-12.6pp`** | 12 局 61 战 / 立约 33 / 时限胜 **2** / 发奖 **1**（均永力 **+0.17**） |
| **归火圣夜巡礼 (`HeroesPilgrimage`)** | 4.2% → **26.4%** | **33.3%** | **`+65.1pp`** | 修复自动打出 `UnitedFront` 后起飞，P1 均多爬 **`+6.33` 层** |
| **落日 (`SunsFall`)** | 45.5% → **58.0%** | **39.5%** | **`+39.6pp`** | 56.6 伤/次，三幕核心斩杀大锤 |

---

## 五、校验后的平衡性最终判断

- **经得起同层去偏置检验的偏强/核心大腿**：`余烬不熄`（83.1% 抓 / +5.22 层）、`火神形态`（74.1% 抓 / 26.5% 通关 / 58.5 效/费）、`落日`（58.0% 抓 / 39.5% 通关 / +39.6pp）、`炽热清算`（51.4% 抓 / 37.3% 通关 / +18.0pp / 73.0 效/费）、`归火圣夜巡礼`（+65.1pp）、`燔天`（48.6% 抓 / +7.2pp）、`纳塔之誓`（32.9% 通关 / 109.5 效/费）、`熔火`（118.3 效/费）、`称名之刻`（+12.8pp）。
- **驰轮车体系真相**：修完偏置后中后期大件（`龙族之心` +26.3pp、`宁宁修修` +9.5pp/+4.43 层、`无尽赛道` 85.9 效/费、`过载` +3.2pp、`驰轮` 34% 抓）明显回暖，但前期单卡（`引擎轰鸣` 3.6%、`加速` 7.6%、`狂飙` 8.1%、`谁要阻拦` 12.3%）依然偏重寄生、难以支撑一幕过渡，导致自然成型率仍仅 **4.1%**。
- **确认真实偏弱 / 机制过苛的卡牌**（已排除模拟器误杀）：`击碎绝望`（0.0% 抓 / -34.7pp）、`最强之名`（61 战仅发奖 1 次 / -12.6pp / -5.53 层）、`圣火相传`（3.7% 抓 / 0% 通关 / 8.0 效/费）、`破夜的焰光`（4.0% 抓 / -12.6pp）、`不熄火种`（8.3% 抓 / 7.9 效/费）。
- **模拟器已知边界**：无药水、无常规随机回血事件、仅 6 件中性遗物、单回合视野 AI，因此原版铁甲在无药水高压一幕 Boss `Vantom` + 二幕流沙下仍为 0% 通关，比较绝对胜率时需结合此尺度看待。

---

## 六、单测与复现命令

```powershell
# 全部 107 项单测（含 133 卡比特级 TrackedCombat == Combat 一致性校验，实测 0.96s OK）
Set-Location "E:\桃乐丝1\projects\Mavuika\tools\sim"
& "C:\Users\admin\.dsh\dsh-runtimes\dsh-primary-runtime\dependencies\python\python.exe" -m unittest discover -s tests -q

# 漂移同牌序 Add-One-In 专项实验（96 种子 × 7 场景）
& "C:\Users\admin\.dsh\dsh-runtimes\dsh-primary-runtime\dependencies\python\python.exe" drift_experiment.py --seeds 96 --workers 8

# 完整 2,300 局三幕抓牌基准（实测 113.8s）
& "C:\Users\admin\.dsh\dsh-runtimes\dsh-primary-runtime\dependencies\python\python.exe" run_engine.py --p1-mv 600 --p1-ic 300 --p2-mv 1000 --p2-ic 400 --workers 14
```
