# 🔥 玛薇卡（Mavuika）— 《杀戮尖塔 2》同人角色模组 / Slay the Spire 2 Character Mod

<p align="center">
  <img src="publish/workshop_promo/Mavuika_v1.0.0_Steam.jpg" alt="玛薇卡 Mavuika Mod 宣传封面" width="49%" />
  <img src="publish/workshop_promo/Mavuika_EN_Steam.jpg" alt="Mavuika Mod English Promo Cover" width="49%" />
</p>

> 「基扬戈兹」的玛薇卡，纳塔人当之无愧的领袖。肩负「最强战士」之名，携不熄烈阳与驰轮车驰骋高塔。  
> *Mavuika of "Kiongozi", the Pyro Archon of Natlan. Bearing the Name of the Strongest, she rides the Flamestrider into the Spire.*

- **Steam 创意工坊 / Steam Workshop**: https://steamcommunity.com/sharedfiles/filedetails/?id=3856075156
- **当前版本 / Current Version**: `v1.0.0`（适配游戏版本 / Game Version: `0.111.x`）
- **语言支持 / Languages**: 简体中文 (`zhs`) & English (`eng`，含其他语言全局兜底)
- **作者 / Author**: 苦花（Nigahana）

---

## ⚠️ 必装前置模组 / Required Dependencies

| 前置模组 / Dependency | 最低版本 / Min Version | Steam 创意工坊 / Workshop |
|---|---:|---|
| **BaseLib** | `≥ 3.4.8` | [3737335127](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127) |
| **STS2-RitsuLib** | `≥ 0.6.14` | [3747602295](https://steamcommunity.com/sharedfiles/filedetails/?id=3747602295) |

---

## ✨ 模组特色 / Key Features

### 中文简介
- **核心资源「夜魂值」**：战斗内独立资源（基础上限 80），每 1 点夜魂提高 1% 攻击伤害、回合末自然衰减 5 点；围绕「夜魂加持」「燃火」「熄火」「迸发」构筑高节奏联动。
- **105 张完整卡池 & 四大流派**：夜魂燃熄流、驰轮车（燃素）流、炙魂自伤流、纳塔六部族巡礼（集齐六部族唤醒终极奖励「众志成城」），另含 2 张先古牌与 5 张联机专属协同卡牌（支持非玛薇卡队友打出燃素时浮现临时夜魂条彩蛋）。
- **全套正式版视听配置**：
  - `105 / 105` 全精绘卡图、`3 / 3` 专属遗物（外加专属「美味饼干」彩蛋）、`32 / 32` 能力图腾图标；
  - `14 / 14` 套双形态高帧战斗序列帧动画（含后台异步预热消除首战卡顿）；
  - 1080p 海风无缝循环动态选人背景（覆盖选人界面与多人续档等候大厅）、驰轮疾焰转场、彩焰出牌拖尾、旋转太阳能量球；
  - `4 / 4` 角色专属 48kHz 音效与 `4 / 4` 联机互动手势手臂；
  - 全部 9 位先古神明专属对话、事件选项与海玻璃彩蛋。
- **隐藏调试与日志打包台**：默认完全隐藏零遮挡，游戏内按 `F9` 可呼出快捷测试与一键打包日志工具。

### English Overview
- **Unique Combat Resource — Nightsoul**: Base cap 80. Each point grants +1% Attack damage and decays by 5 at the end of turn, driving **Nightsoul's Blessing**, **Ignite**, **Extinguish**, and **Burst** synergies.
- **105 Custom Cards Across 4 Archetypes**: Nightsoul Ignite/Extinguish, Flamestrider & Phlogiston combos, Self-Damage Burn, and the Natlan Six-Tribe Pilgrimage (witness all 6 tribes to awaken **United Front**), plus 2 Ancient cards and 5 Co-op Multiplayer cards (with a dynamic temporary Nightsoul bar easter egg for non-Mavuika teammates).
- **Complete Presentation**: `105/105` custom card portraits, `3` character relics (+ custom Yummy Cookie), `32` power icons, `14` dual-form combat animations with async preloading, 1080p animated character select & multiplayer load lobby background, custom flame transition & card trails, `4` custom SFX sets, `4` co-op hand gestures, and custom dialogue for all `9` Ancients.
- **Full Official Bilingual Support**: Complete Simplified Chinese (`zhs`) and English (`eng`) localization (414 keys) switching automatically with your game language.
- **Built-in Bug Report Tool**: Hidden by default; press `F9` anytime in-game to toggle the debug & log-export console.

---

## 🛠️ 本地构建 / Building from Source

```powershell
# 1. 确保已安装 .NET 9 SDK 及《杀戮尖塔 2》（含 BaseLib 与 STS2-RitsuLib）
# 2. 在仓库根目录执行构建（自动编译 DLL、打包 PCK 并同步至游戏 mods/Mavuika/）：
dotnet build Mavuika.csproj -c Debug
```

详细版本演变见 [CHANGELOG.md](CHANGELOG.md)，玩家版发布说明见 [publish/更新日志To_player_v1.0.0.md](publish/更新日志To_player_v1.0.0.md)。

---

## 📜 免责声明 / Disclaimer

本模组为免费非官方同人二创作品，不用于任何商业用途，与米哈游（HoYoverse）及 Mega Crit 官方均无关联。「玛薇卡」「原神」相关名称与设定版权归米哈游所有。  
*This is a free, unofficial fan-made mod by Nigahana, not affiliated with HoYoverse or Mega Crit. Mavuika and Genshin Impact are trademarks of HoYoverse.*
