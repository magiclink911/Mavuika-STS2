# 玛薇卡（Mavuika）Mod 项目协同手册（爱丽丝 / 乐佩 / 阿洛娜 / 桃乐丝共用）

> **当前已发布基线**：`v0.2.04`（`2026-12-10`，适用《杀戮尖塔 2》`0.111.x`）  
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

## 三、卡图美术与调色铁律（2026-12-10 v4.2 终定版）

- **全局唯一美术主规范**：开工出图、修瞳或交接定版美术原件前，务必先读全局 Skill `C:\Users\admin\.agents\skills\mavuika-card-art-studio\SKILL.md`、`design\玛薇卡卡图生产交接单.md` 与 `design\纳塔关键词考据与出图视觉参考手册.md`（乐佩联网考据＋爱丽丝核补，含六大部族、龙伙伴、14 组世界观与 35 张待画卡图/遗物出图词包；真实卡池 **105 张**：103 张常规横版 ＋ 2 张先古竖版）。
- **美术专职 vs 代码构建边界**：
  - 美术专职对话只负责先与苦花主人商定构图、本地出图预览、质检、官瞳精修，并把拍板后的无损原件归档到 `design\定版卡图\{big,small}\` 与同步账本；**不改动 C# 代码、不执行游戏调色导入、不运行 `dotnet build` 或打包**。
  - 代码/构建对话负责统一运行 `import_portraits_to_game.py` 调色写入游戏目录并离线编译打包。
- **本地出图与先定构图铁律**：
  - 所有卡图一律优先使用本机 RTX 5090 D ComfyUI（`E:\AI\ComfyUI_windows_portable`，`http://127.0.0.1:8188`），严禁默认调用云端 `image-generator`。
  - **先和苦花主人商定牌单与构图细节、获准后再进显卡生图**，禁止未对齐就擅自大批量盲画。
- **核心防坑速查（2026-12-10 v4.2 定版，旧写法全部废止）**：
  - **黄金底方**：`MOSS-Base` + `Munji 0.95` + `timestep 0.35` + `steps=36, cfg=3.5` + `cute confident anime face` + 干净呼吸感的 **3 元素七圣召唤潮漫美学**（不降 Munji、不抬 `cfg` 到 `3.8+`，既忌空黑贴纸 PPT，也忌堆砌废墟草丛杂物的脏乱写实风）。
  - **色盘 / 零墨镜 / 全指黑手套 / 炭黑头盔**：彻底封杀猩红血滴；正面严禁出现 `sunglasses` 任何字眼（写 `bare unobstructed anime face, bare forehead` 并在负面封死墨镜）；手套一律全指哑光黑皮（严禁 `fingerless`）；骑乘全车锁死**哑光炭黑封闭赛车头盔＋细红金饰条**（严禁红头盔与盔顶长发）。
  - **无武器三轴区分与单图参考边界**：常规人物牌一律放弃实体大剑，靠 **「主几何图形 ＋ 差异化主色调 ＋ 稳态多机位景别」** 拉开小图一秒辨识度；单图参考转绘（`TextEncodeMOSSImageEdit`，无 `vae`、`images.image_0`、最多 1 图）仅用于构图干净、元素 ≤ 2 的电影级近景或去骑手纯机械切片，切忌硬搬模糊 3D 实机截图。
  - **质检与 v4.2 独立官瞳引擎**：交付前必做 **100% 全景骨架一票否决＋前景手部 4× 紧裁逐指核查（1~5 编号）**；选定近中景定版前一律调用唯一独立主引擎 **`design\scripts\official_iris_v3.py`（v4.2）**（`6×/8× 5px` 精测＋100% 全虹膜无外描边连续渐变＋太阳芒后置上眼皮阴影＋`B>136` 皮肤墙与 `lum<118` 原画外框保护＋`0.20` 眼内轻融＋`8× [ORIG->RAW->FINAL]` 逐像素验伤）；旧 `35_...\eyes_official.py`、`eyes_sym.py`、`test_scheme_b_sun_pupil.py` 等已彻底废止。
  - **纯场景能力牌 / 攻击牌小图校验**：能力牌核心图腾收在中央 ~65% 圆框安全区内，接触表必须叠加能力圆框与攻击五边形小图裁切参考线。
- **定版原件与统一提亮调色入库**：
  - 定版卡图原件存放在 `design\定版卡图\`（**严禁直接修改原件**）。
  - 代码/构建线每次入库游戏目录必须运行统一无损调色脚本：
    `C:\Users\admin\.dsh\dsh-runtimes\dsh-primary-runtime\dependencies\python\python.exe "E:\桃乐丝1\projects\Mavuika\design\scripts\import_portraits_to_game.py"`
    该脚本按提亮清透档（常规 `gamma=1.06/亮度0.95/饱和0.90`；先古 `gamma=1.03/亮度0.97/饱和0.93`）无损写入 `Mavuika\images\card_portraits\` 与 `big\`，再跑 `dotnet build ... --no-restore` 打包进 `Mavuika.pck`。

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
