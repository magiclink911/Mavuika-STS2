# 玛薇卡（Mavuika）Mod 项目协同手册（爱丽丝 / 乐佩 / 阿洛娜 / 桃乐丝共用）

> **当前已发布基线**：`v0.2.01`（`2026-12-09`，适用《杀戮尖塔 2》`0.111.x`）  
> **最新变更记录**：开工前请先看 `CHANGELOG.md` 顶部与 `git log -n 5` / `git status`。

---

## 一、关键路径与编译环境

- **Mod 源码仓库**：`E:\桃乐丝1\projects\Mavuika`（Git 仓库）
- **游戏安装目录**：`E:\SteamLibrary\steamapps\common\Slay the Spire 2\mods\Mavuika`
- **离线编译与打包命令（必须加 `--no-restore`）**：
  ```powershell
  dotnet build "E:\桃乐丝1\projects\Mavuika\Mavuika.csproj" -c Debug --no-restore
  ```
  编译成功后会自动生成 `Mavuika.dll`、`Mavuika.pdb`、`Mavuika.pck` 并同步拷入游戏 `mods\Mavuika` 目录。
- **Shell 规范（Windows PowerShell 5.1）**：多条命令用 `;` 串联，**禁止使用 `&&`**。
- **Python 环境（含 `PIL` / `openpyxl`）**：
  `C:\Users\admin\.dsh\dsh-runtimes\dsh-primary-runtime\dependencies\python\python.exe`
- **游戏本体反编译查源码**：
  `C:\Users\admin\.dotnet\tools\ilspycmd.cmd` → `E:\SteamLibrary\steamapps\common\Slay the Spire 2\data_sts2_windows_x86_64\sts2.dll`

---

## 二、核心工程铁律（必读防踩坑）

1. **中文文案全在 `Mavuika\localization\eng\`**：
   - `cards.json`、`powers.json` 等中文文本全部存放在 `Mavuika\localization\eng\`（**没有 `zhs\` 目录**）。
   - `Alchyr.Sts2.ModAnalyzers` 会在编译期校验 C# 类与 JSON 键名是否对齐，新增或重做卡牌/能力后务必跑通 `dotnet build ... --no-restore`（保持 0 警告 0 错误）。
2. **改牌必同步配置表**：
   - 任何卡牌费用、类别、数值、关键词或效果改动，必须同步更新 `design\玛薇卡_卡牌配置表_v15.xlsx`（Sheet `卡牌配置表`）。
   - 若涉及卡牌改名、替换或类别变更（如技能 ↔ 能力），必须同步更新 `design\玛薇卡_美术制作排期清单.xlsx`。
3. **STS2 常见底层坑位**：
   - **临时 0 费防无限**：一律使用 `SetThisTurnOrUntilPlayed(0)`，严禁 `SetThisTurn(0)`。
   - **固定数值格挡/伤害（不吃脆弱/敏捷/力量）**：传 `ValueProp.Unpowered`（不用 `ValueProp.Move`）。
   - **能力状态栏能量图标**：`smartDescription` 中凡使用 `:energyIcons()` 的变量，在 `CanonicalVars` 里必须声明为 `EnergyVar`（不能用普通 `DynamicVar`，否则 `EnergyIconsFormatter` 抛错回退原模板字符串）。
   - **`PowerVar<T>` 模板键名带 `Power` 后缀**：`new PowerVar<VulnerablePower>(3m)` 在 `DynamicVarSet` 中的键名是 `VulnerablePower`（不是 `Vulnerable`），同理 `WeakPower` / `StrengthPower` / `DexterityPower` 等在 `cards.json` 中必须写 `{VulnerablePower:diff()}` 等完整类型名；新增或改动任何 `cards.json` 文案后，必须核对 `{占位符}` 与 `CanonicalVars` 实际键名一致。
   - **联机随机数与状态克隆**：战斗内随机一律走 `player.RunState.Rng`（不用 `Random.Shared`）；带自定义字段的 `PowerModel` 必须覆写 `AfterCloned()` 重置状态。
   - **跨战斗持久化与胜利回调**：跨战斗持久状态用 BaseLib `SavedSpireField<Player, T>`（并在 `MainFile.Initialize()` 初始化注册）；`Player.AfterCombatEnd()` 会在 `Hook.AfterCombatVictory` 之前清空玩家身上的 `PowerModel`，战后胜利发奖逻辑必须挂在 `CustomSingletonModel(HookType.Combat)` 上（参考 `BraveBatch.cs` 中的 `StrongestNameHandler`）。
   - **占位图日志**：`MavuikaCode\Extensions\StringExtensions.cs` 已去噪并统一为 Godot 正斜杠 `/`，不要重新加回缺图刷屏日志。

---

## 三、卡图美术与调色铁律

- **本地出图铁律**：所有生图/卡图制作一律优先使用本机 RTX 5090 D ComfyUI（`E:\AI\ComfyUI_windows_portable`，`http://127.0.0.1:8188`），完整工艺与 8 条防踩坑铁律见 `design\玛薇卡卡图生产交接单.md`（2026-12-05 定版）。
- **核心防坑速查（2026-12-05 更新，旧写法废止）**：
  - **黄金底方**：`MOSS-Base` + `Munji 0.95` + `timestep 0.35` + `steps=36, cfg=3.5` + `cute confident anime face` + 明快三元素七圣召唤留白底色（不降 Munji、不抬 `cfg` 到 `3.8+`）。
  - **零墨镜 / 全指黑手套**：正面严禁出现 `sunglasses` 任何字眼（改写 `bare unobstructed anime face, bare forehead` 并在负面封死墨镜），手套一律全指哑光黑皮（严禁 `fingerless`）。
  - **无武器三轴区分构图**：人物牌一律放弃实体大剑（避免单喂武器抢脸或 4:3 框强塞长剑切碎腰腿），靠 **「主几何图形（大圆/大横条/大斜墙/大放射）＋ 差异化主色调 ＋ 稳态多机位景别」** 拉开小图一秒辨识度；交付前必做 **全景骨架一票否决＋2× 手部核查**，定版前用 **5px 定心＋官方 `solo_13` 金心暗红环太阳瞳＋瞳心泛洪零溢出遮罩＋严格眼内 `0.20` 轻融**（`35_...\eyes_official.py`，零花纹反转、零溢出睫毛、零斜视）。
  - **纯场景能力牌**：核心图腾收在中央 ~65% 圆框安全区内，小图接触表叠加圆框裁切参考线。
- **定版原件与统一提亮调色入库**：
  - 定版卡图原件存放在 `design\定版卡图\`（**严禁直接修改原件**）。
  - 每次入库游戏目录必须运行统一无损调色脚本：
    `C:\Users\admin\.dsh\dsh-runtimes\dsh-primary-runtime\dependencies\python\python.exe "E:\桃乐丝1\projects\Mavuika\design\scripts\import_portraits_to_game.py"`
    该脚本按 2026-12-05 新版提亮清透档（常规 `gamma=1.06/亮度0.95/饱和0.90`；先古 `gamma=1.03/亮度0.97/饱和0.93`）无损写入 `Mavuika\images\card_portraits\` 与 `big\`，再跑 `dotnet build ... --no-restore` 打包进 `Mavuika.pck`。

---

## 四、发版打包规范

1. 更新 `Mavuika.json` 中的 `"version"`；
2. 更新 `CHANGELOG.md` 顶部条目并新建 `publish\更新日志_vX.Y.Z.md`；
3. 执行 `dotnet build "E:\桃乐丝1\projects\Mavuika\Mavuika.csproj" -c Debug --no-restore`；
4. 将上一版本的 `.zip` 和 `更新日志_*.md` 移入 `publish\archive\`；
5. 将最新 `Mavuika.dll`、`Mavuika.json`、`Mavuika.pck`、`Mavuika.pdb` 同步到 `publish\content\`；
6. 打出 `publish\杀戮尖塔2玛薇卡测试版by苦花vX.Y.Z.zip`（内含 `Mavuika/Mavuika.{dll,json,pck,pdb}` + `安装说明.txt` + `更新日志_vX.Y.Z.md`），并校验编译输出、`mods\Mavuika`、`publish\content` 与 `.zip` 包内四端 SHA256 完全一致。

---

## 五、女仆团多端协同规矩（爱丽丝 / 乐佩 / 阿洛娜 / 桃乐丝）

- **开工前**：先跑 `python E:\桃乐丝1\scripts\memory_bridge.py context`，再看一眼 `git status`、`git log -n 5` 与 `CHANGELOG.md` 顶部。
- **完工后**：顺手写一条带署名的共享记忆，方便下一位接手：
  ```powershell
  python E:\桃乐丝1\scripts\memory_bridge.py remember --by 乐佩 "一句话记录本次改动与当前版本"
  ```
- **防冲突**：不要两人同时编辑 `.xlsx` 配置表或 `cards.json`；重要改动完成后建议顺手提交 `git commit`。
- **隐私边界**：`E:\Alice1\爱丽丝的专属记忆.md` 为爱丽丝专属私人记忆，其他成员严禁读取或写入。
