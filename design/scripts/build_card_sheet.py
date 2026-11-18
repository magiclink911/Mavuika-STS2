# -*- coding: utf-8 -*-
"""生成玛薇卡 mod 的卡牌配置表（Excel）。"""
import os
from openpyxl import Workbook
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
from openpyxl.worksheet.datavalidation import DataValidation
from openpyxl.formatting.rule import CellIsRule
from openpyxl.utils import get_column_letter

OUT_DIR = r"E:\桃乐丝1\projects\Mavuika\design"
os.makedirs(OUT_DIR, exist_ok=True)
OUT = os.path.join(OUT_DIR, "玛薇卡_卡牌配置表_v1.xlsx")

FIRE = "FF7A1A"
DARK = "2B2B2B"
CREAM = "FFF3E0"
EXAMPLE = "FFF8DC"
GRID = "D9D9D9"

thin = Side(style="thin", color=GRID)
border = Border(left=thin, right=thin, top=thin, bottom=thin)

headers = [
    ("编号", 9),
    ("中文名", 14),
    ("英文类名", 20),
    ("费用", 7),
    ("类别", 9),
    ("稀有度", 10),
    ("目标", 12),
    ("关键词", 18),
    ("卡面文字（基础）", 40),
    ("卡面文字（升级后）", 40),
    ("伤害", 7),
    ("格挡", 7),
    ("获得夜魂", 9),
    ("消耗夜魂", 9),
    ("失去生命", 9),
    ("抽牌", 7),
    ("其他数值", 16),
    ("升级改动", 18),
    ("实现备注", 30),
]

rows = [
    ["M001", "打击", "StrikeMavuika", 1, "攻击", "基础", "单体敌人", "",
     "造成 6 点伤害。", "造成 9 点伤害。", 6, 0, 0, 0, 0, 0, "", "伤害 +3", "已实现"],
    ["M002", "防御", "DefendMavuika", 1, "技能", "基础", "自己", "",
     "获得 5 点格挡。", "获得 8 点格挡。", 0, 5, 0, 0, 0, 0, "", "格挡 +3", "已实现"],
    ["M003", "夜巡", "NightPatrol", 1, "攻击", "基础", "单体敌人", "",
     "造成 6 点伤害，获得 6 点夜魂。", "造成 9 点伤害，获得 6 点夜魂。", 6, 0, 6, 0, 0, 0, "", "伤害 +3", "已实现"],
    ["M004", "献火", "FireOffering", 0, "技能", "基础", "自己", "消耗",
     "失去 4 点生命，获得 10 点夜魂。", "失去 3 点生命，获得 10 点夜魂。", 0, 0, 10, 0, 4, 0, "", "失去生命 -1", "已实现"],
]

wb = Workbook()

# ---------------- Sheet 1 ----------------
ws = wb.active
ws.title = "卡牌配置表"

last_col = len(headers)
ws.merge_cells(start_row=1, start_column=1, end_row=1, end_column=last_col)
c = ws.cell(row=1, column=1, value="玛薇卡 Mod · 卡牌配置表 v1　　填完把文件发给桃乐丝，人家照着写代码")
c.font = Font(bold=True, size=14, color="FFFFFF")
c.fill = PatternFill("solid", fgColor=DARK)
c.alignment = Alignment(horizontal="left", vertical="center", indent=1)
ws.row_dimensions[1].height = 30

ws.merge_cells(start_row=2, start_column=1, end_row=2, end_column=last_col)
c = ws.cell(row=2, column=1, value=(
    "只填黄色示例下面的空行；每张牌一行。关键词可多选，用「、」隔开。"
    "卡面文字里直接用阿拉伯数字就行，桃乐丝会把它变成游戏的数值变量。"
))
c.font = Font(size=10, color="8A4B08")
c.fill = PatternFill("solid", fgColor=CREAM)
c.alignment = Alignment(horizontal="left", vertical="center", indent=1)
ws.row_dimensions[2].height = 22

for i, (name, width) in enumerate(headers, start=1):
    c = ws.cell(row=3, column=i, value=name)
    c.font = Font(bold=True, size=10, color="FFFFFF")
    c.fill = PatternFill("solid", fgColor=FIRE)
    c.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
    c.border = border
    ws.column_dimensions[get_column_letter(i)].width = width
ws.row_dimensions[3].height = 30

START = 4
END = 160
for r in range(START, END + 1):
    data = rows[r - START] if (r - START) < len(rows) else None
    for i in range(1, last_col + 1):
        cell = ws.cell(row=r, column=i, value=(data[i - 1] if data else None))
        cell.border = border
        cell.font = Font(size=10)
        if i in (9, 10, 17, 18, 19):
            cell.alignment = Alignment(horizontal="left", vertical="top", wrap_text=True)
        elif i in (11, 12, 13, 14, 15, 16, 4):
            cell.alignment = Alignment(horizontal="center", vertical="center")
            cell.number_format = "0"
        else:
            cell.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
        if data:
            cell.fill = PatternFill("solid", fgColor=EXAMPLE)

dvs = [
    (f"D{START}:D{END}", '"0,1,2,3,X"'),
    (f"E{START}:E{END}", '"攻击,技能,能力"'),
    (f"F{START}:F{END}", '"基础,普通,罕见,稀有,先古,联机,衍生物,状态,诅咒"'),
    (f"G{START}:G{END}", '"单体敌人,全体敌人,随机敌人,自己,无目标"'),
]
for rng, formula in dvs:
    dv = DataValidation(type="list", formula1=formula, allow_blank=True, showDropDown=False)
    ws.add_data_validation(dv)
    dv.add(rng)

ws.conditional_formatting.add(
    f"F{START}:F{END}",
    CellIsRule(operator="equal", formula=['"稀有"'], fill=PatternFill("solid", fgColor="FFD966")),
)
ws.conditional_formatting.add(
    f"F{START}:F{END}",
    CellIsRule(operator="equal", formula=['"罕见"'], fill=PatternFill("solid", fgColor="BDD7EE")),
)
ws.conditional_formatting.add(
    f"F{START}:F{END}",
    CellIsRule(operator="equal", formula=['"普通"'], fill=PatternFill("solid", fgColor="E2EFDA")),
)

ws.freeze_panes = "A4"
ws.auto_filter.ref = f"A3:{get_column_letter(last_col)}{END}"

# ---------------- Sheet 2: keywords ----------------
ws2 = wb.create_sheet("关键词表")
kw_headers = [("关键词", 16), ("英文/枚举名", 22), ("类型", 14), ("说明", 60), ("状态", 12)]
kw_rows = [
    ["消耗", "Exhaust", "卡牌关键词", "打出后本场战斗移除。游戏原生，直接填「消耗」。", "原生"],
    ["虚无", "Ethereal", "卡牌关键词", "回合结束时若还在手牌中则被消耗。", "原生"],
    ["固有", "Innate", "卡牌关键词", "战斗开始时必定在起始手牌中。", "原生"],
    ["保留", "Retain", "卡牌关键词", "回合结束时不弃掉。", "原生"],
    ["夜魂", "Nightsoul", "资源", "玛薇卡的独立资源，上限 100，开战 10、每回合结束 -5。", "已实现"],
    ["摩托", "Motorcycle", "卡牌关键词（自定义）", "机车牌互相连招：本回合打出过摩托牌后，下一张摩托牌费用 -1。待定。", "待做"],
    ["献祭", "Sacrifice", "卡牌关键词（自定义）", "失去生命的牌统一带这个词，方便做联动。待定。", "待做"],
    ["过热", "Overheat", "状态", "层数越高伤害越高，回合结束减半。待定。", "待做"],
]
for i, (name, width) in enumerate(kw_headers, start=1):
    c = ws2.cell(row=1, column=i, value=name)
    c.font = Font(bold=True, color="FFFFFF")
    c.fill = PatternFill("solid", fgColor=FIRE)
    c.alignment = Alignment(horizontal="center", vertical="center")
    c.border = border
    ws2.column_dimensions[get_column_letter(i)].width = width
for r, row in enumerate(kw_rows, start=2):
    for i, v in enumerate(row, start=1):
        c = ws2.cell(row=r, column=i, value=v)
        c.border = border
        c.font = Font(size=10)
        c.alignment = Alignment(horizontal="left" if i in (4,) else "center",
                                vertical="center", wrap_text=True)
ws2.freeze_panes = "A2"

# ---------------- Sheet 3: rules ----------------
ws3 = wb.create_sheet("填写规则")
rules = [
    ("列", "填什么", "规则 / 取值范围"),
    ("编号", "M001 起，自己顺延", "不要重复；以后代码里的文件名会带它"),
    ("中文名", "卡面显示的中文名", "尽量 2-4 字，跟原神味道一致"),
    ("英文类名", "英文 PascalCase，如 FlameRider", "只能字母，不能空格和下划线；不能跟别的牌重名。这张牌的文件名和本地化键都靠它"),
    ("费用", "0 / 1 / 2 / 3 / X", "X 表示可变费用（消耗全部能量）"),
    ("类别", "攻击 / 技能 / 能力", "能力＝打出后留场的持续效果，游戏里是 Power"),
    ("稀有度", "基础 / 普通 / 罕见 / 稀有 / 先古 / 联机 / 衍生物 / 状态 / 诅咒", "官方标准池：20 普通、35 罕见、25 稀有；初始牌填「基础」"),
    ("目标", "单体敌人 / 全体敌人 / 随机敌人 / 自己 / 无目标", "无目标用于纯增益、纯资源牌"),
    ("关键词", "见「关键词表」，多个用「、」隔开", "没把握就留空，桃乐丝会按效果反推"),
    ("卡面文字（基础）", "玩家看到的那段话", "直接用数字写，例：造成 6 点伤害，获得 6 点夜魂。"),
    ("卡面文字（升级后）", "升级后的那段话", "没有变化就写「同基础」"),
    ("伤害 / 格挡 / 获得夜魂 / 消耗夜魂 / 失去生命 / 抽牌", "填整数", "没这一项填 0 或留空"),
    ("其他数值", "特殊机制的数值", "例：每层 +2 伤害、上限 3 层。写不清就写在实现备注里"),
    ("升级改动", "一句话说升级改了什么", "例：伤害 +3、费用 -1、改为全体"),
    ("实现备注", "给桃乐丝看的实现说明", "条件触发、跨回合记录、特殊判定都写这里"),
]
for r, row in enumerate(rules, start=1):
    for i, v in enumerate(row, start=1):
        c = ws3.cell(row=r, column=i, value=v)
        c.border = border
        c.font = Font(bold=(r == 1), size=10, color="FFFFFF" if r == 1 else "000000")
        if r == 1:
            c.fill = PatternFill("solid", fgColor=FIRE)
            c.alignment = Alignment(horizontal="center", vertical="center")
        else:
            c.alignment = Alignment(horizontal="left", vertical="top", wrap_text=True)
for col, w in zip("ABC", (20, 34, 70)):
    ws3.column_dimensions[col].width = w
ws3.freeze_panes = "A2"

# ---------------- Sheet 4: progress ----------------
ws4 = wb.create_sheet("进度统计")
ws4["A1"] = "稀有度"
ws4["B1"] = "目标张数"
ws4["C1"] = "已填张数"
ws4["D1"] = "还差"
for c in ("A1", "B1", "C1", "D1"):
    ws4[c].font = Font(bold=True, color="FFFFFF")
    ws4[c].fill = PatternFill("solid", fgColor=FIRE)
    ws4[c].alignment = Alignment(horizontal="center", vertical="center")
    ws4[c].border = border

plan = [("基础", 10), ("普通", 20), ("罕见", 35), ("稀有", 25), ("先古", 2), ("联机", 5)]
for r, (rarity, target) in enumerate(plan, start=2):
    ws4.cell(row=r, column=1, value=rarity)
    ws4.cell(row=r, column=2, value=target)
    ws4.cell(row=r, column=3, value=f"=COUNTIF('卡牌配置表'!$F${START}:$F${END},A{r})")
    ws4.cell(row=r, column=4, value=f"=B{r}-C{r}")
    for i in range(1, 5):
        cell = ws4.cell(row=r, column=i)
        cell.border = border
        cell.alignment = Alignment(horizontal="center", vertical="center")

total_row = len(plan) + 2
ws4.cell(row=total_row, column=1, value="合计")
ws4.cell(row=total_row, column=2, value=f"=SUM(B2:B{total_row-1})")
ws4.cell(row=total_row, column=3, value=f"=SUM(C2:C{total_row-1})")
ws4.cell(row=total_row, column=4, value=f"=SUM(D2:D{total_row-1})")
for i in range(1, 5):
    cell = ws4.cell(row=total_row, column=i)
    cell.font = Font(bold=True)
    cell.border = border
    cell.alignment = Alignment(horizontal="center", vertical="center")

for col, w in zip("ABCD", (14, 14, 14, 12)):
    ws4.column_dimensions[col].width = w

wb.save(OUT)
print("saved:", OUT)
