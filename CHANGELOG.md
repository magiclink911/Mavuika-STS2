# 玛薇卡 Mod 更新记录

版本号写在 `Mavuika.json` 的 `version`，发布包放在 `publish/`，旧包放在 `publish/archive/`。

## v0.0.4 · 2026-11-18（游戏 0.111.x）

**核心机制与官方接口重构（解决 15 项策划与 Bug 清单）**
- **清除状态栏内部追踪污染（严重 Bug）**：删除 `AttackTrackerPower`、`WoundTrackerPower`、`FlamestriderRidingPower`、`NightsoulLedgerPower` 与多余的 `FireWallDrawPower`，新增 `CombatTracker` 全面改走官方 `CombatManager.Instance.History` 与 RitsuLib 官方全局钩子 `SecondaryResourceHook.RegisterGlobalListener`，不再往任何角色挂载追踪状态、不再影响其他角色，同时修复 `SunsFall`（落日）此前永远为 0 伤害的问题
- **彻底修复伤害/格挡实时预览与拖拽目标异常（含附魔/力量/易伤/敏捷/脆弱）**：移除硬编码字符串替换的 `BlessedText.cs` 与 `LiveDamage.cs`，全量改为 STS2 官方 `ModifyDamageAdditive` / `ModifyBlockAdditive` 钩子、RitsuLib `ModCardVars.ComputedDamage` / `ComputedBlock` 动态变量与原生 `SmartFormat` 条件语法（`{IsBlessed:cond:=1?...|...}`）
  - **打击**及其他伤害/格挡牌：战斗中附魔、力量、易伤、拖拽至敌方目标全部实时高亮准确数值
  - **毫无破绽**：打过攻击牌且处于夜魂加持时准确显示 `15` 点格挡（升级 `19`），并吃敏捷/脆弱/附魔
  - 顺带修复此前 `BlessedText` 写错「燃烧猛击」伤害与「积蓄火花」写错成夜魂的旧 Bug
- **去掉迸发全局内置上限**：移除 `MainFile.MaxBurstPerTrigger = 40`，迸发上限改由具体卡牌自行控制；同步修复 `Burst.Pay` 误将消耗量传给获得回调的潜在死循环隐患
- **右侧夜魂值显示上限**：`NightsoulDisplay` 改用 `SecondaryResourceCmd.GetMax` 显示「当前/上限」（默认 `x/80`，夜主的授记后自动显示 `x/120`）；`static_hover_tips.json` 同步由 30 更新为 80
- **燃素单回合上限与官方对话**：每回合前 9 次完整生效（加夜魂、抽牌、回血），达到上限时触发官方 `TalkCmd.Play` 角色气泡「这回合的燃素已经耗竭了……」，后续仅加夜魂；牌面实时显示 `（本回合已使用x/9张）`
- **新增玛薇卡专属遗物「焚耀千阳」**（罕见，自动进入玛薇卡遗物池）：战斗开始时洗入 1 张「燃素」到抽牌堆，每回合燃素使用上限改为 18 张
- **卡牌调整与修 Bug**：
  - **击碎绝望**：修复抽牌时机，改为额外回合（下回合）开始时 via `AfterPlayerTurnStart` 抽牌直至手牌上限（`CardPile.MaxCardsInHand`）
  - **燔天**：迸发限制最多触发 3 次（最多消耗 15 点夜魂、攻击 4 次），改用官方 `.WithHitCount` 并显示实时攻击次数
  - **解放**（基础牌）：伤害由 4(7) 略微增强至 5(8)
  - **狂飙**：改查官方 `CombatHistory` 彻底修复此前手牌无高费驰轮车牌时漏计数的问题，改用 `.WithHitCount`，牌面加入 `（本回合已打出过X张）` 计数
  - **死境**：回血条件由生命低于一半下调为 `1/3以下`（`CurrentHp * 3 <= MaxHp`）
  - **过载**：描述「牌堆」修正为「抽牌堆」
  - **火种收集**：保持 0 费，削弱改为下回合抽 1 张牌（使用官方 `DrawCardsNextTurnPower`）
  - **完全燃烧**：品质由普通调整为罕见
- **表格与本地化同步**：`cards.json`、`powers.json`、`relics.json`、`static_hover_tips.json` 文案全面向官方靠拢；`design/玛薇卡_卡牌配置表_v15.xlsx` 同步更新并新增「遗物表」工作表

## v0.0.3 · 2026-11-17（游戏 0.111.x）

**适配游戏 0.111.1**（13:20–13:30）
- RitsuLib 编译包从 `Compat.0.107.1` 换成 `Compat.0.111.0`（0.6.14）
- 修完 40 个编译错误：`AttackCommand.FromCard` 多了 `CardPlay` 参数，`CreatureCmd.Damage` 多了 cardSource/cardPlay，`LoseBlock` 换了签名
- 清单要求：min_game_version 0.111.0，BaseLib 3.4.8，RitsuLib 0.6.14
- 本机进游戏实测：能加载，启动时 0 异常

**四张卡按卡表 v15 改效果**（18:10–18:11，对应脚本 `design/scripts/fix_four_cards.py`、`fix_prairie_hook.py`、`fix_live_sunfall.py`）
- **漂移**：原来是「手牌里最贵的驰轮车牌减费」，改成「本回合下一张驰轮车牌费用 -1」。`FlamestriderHandler` 加了 `NextCardDiscount`：打出驰轮车牌时用掉一次，回合开始时清零
- **燎原**：被夜魂加持时 0 费。从 `CanonicalEnergyCost` 改成费用钩子，统一放在 `FlamestriderHandler.TryModifyEnergyCostInCombatLate` 里处理
- **坠日斩**：迸发全部夜魂，不再受单次迸发上限限制（新增 `Burst.PayAllUncapped`），手牌里显示的实时伤害（`LiveDamage`）也一起去掉了上限
- **英杰巡礼**：升级后获得「固有」，`OnPlay` 改成从角色身上取 `PilgrimPower`，更稳
- 构建产物在 18:11:38，`Mavuika_玛薇卡测试版.zip` 是 18:11:43 打的包，所以包里已经带上这四处改动

> 待确认：`EasyBatch.cs` 里的 `PrairieFire` 还保留着自己的 `TryModifyEnergyCostInCombat`，跟 Handler 里的那份重复。两份效果一样（都是加持时变 0 费），所以没动。

## v0.0.2 · 2026-11-16（游戏 0.107.x）
- 作者改成「苦花」，描述写「制作：苦花 & 桃乐丝」
- 包里加了中文安装说明
- 包名：`杀戮尖塔2玛薇卡测试版by苦花v0.02.zip`（已归档并改名为 v0.0.2）

## v0.0.1 · 2026-11-16 上午（游戏 0.107.x）
- 第一个发给朋友的测试包，选人界面介绍是「原神玛薇卡测试版by苦瓜」
- 原包名带「by苦瓜」，归档时已改成「by苦花v0.0.1」（包里面的内容没动）

> 这三个旧包里的 `Mavuika.json` 当时都写的是 `v0.0.1`。2026-11-18 补齐了版本号。
