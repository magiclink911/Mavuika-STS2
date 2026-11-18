# 玛薇卡 Mod 更新记录

版本号写在 `Mavuika.json` 的 `version`，发布包放在 `publish/`，旧包放在 `publish/archive/`。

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
