# design 文件夹

| 位置 | 放什么 |
|---|---|
| `玛薇卡_卡牌配置表_v15.xlsx` | **当前卡表**（苦花主人写效果，代码照这份实现） |
| `玛薇卡_桃乐丝提案_v4.xlsx` | 历史提案表 |
| `玛薇卡卡图生产交接单.md` | **卡图美术产线交接单**（配合全局 Skill `mavuika-card-art-studio` 使用） |
| `定版卡图/` | 已拍板的无损原件（`big/`、`small/`、`备用精选/`、`00_定版清单.md`、`_00_定版总览接触表.png`），严禁直接修改原件 |
| `preview/` | 按批次编号留档的预览出图与接触表（永不删除），总索引见 `preview/00_预览批次索引.md` |
| `archive/` | 已归档的旧版卡表 v1–v14、提案 v1–v3、旧版首批分镜及废弃旧美术脚本（`archive/legacy_art_scripts/`） |
| `scripts/` | 现役工具脚本（美术现役：`official_iris_v3.py`、`gen_fate_weaver_dynamic4.py`、`gen_scheme_a_variety_v1.py`、`import_portraits_to_game.py`）与历史代码/表格脚本 |
| `scratch/` | 脚本跑出来的临时输出（`_xxx.txt`） |

以后出新版卡表或淘汰旧美术脚本/旧规范时：新的放在现役位置，旧的统一挪进 `archive/`。
