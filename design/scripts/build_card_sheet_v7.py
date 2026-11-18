# -*- coding: utf-8 -*-
"""v6 -> v7：按官方分布铺满 88 张占位行，并加一张官方分布参考表。"""
import glob
import os

from openpyxl import load_workbook
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
from openpyxl.formatting.rule import CellIsRule
from openpyxl.utils import get_column_letter

DESIGN = r"E:\桃乐丝1\projects\Mavuika\design"
SRC = glob.glob(os.path.join(DESIGN, "*_v6.xlsx"))[0]
DST = os.path.join(DESIGN, "玛薇卡_卡牌配置表_v7.xlsx")

FIRE = "FF7A1A"
PLACEHOLDER = "F2F2F2"
GRID = "D9D9D9"
thin = Side(style="thin", color=GRID)
border = Border(left=thin, right=thin, top=thin, bottom=thin)

wb = load_workbook(SRC)
ws = wb["卡牌配置表"]

# 现有卡牌（读到第 19 行为止，M001-M016）
existing_last = 4
for r in range(4, ws.max_row + 1):
    if ws.cell(row=r, column=2).value:
        existing_last = r

# 目标分布（按五个官方的平均，凑满 88 张）
# 已填：基础4（攻3技1）、普通6（攻3技3）、罕见4（攻1能3）、稀有2（技1能1）
plan = []
plan += [("普通", "攻击")] * 8 + [("普通", "技能")] * 6          # 普通补 14
plan += [("罕见", "攻击")] * 10 + [("罕见", "技能")] * 16 + [("罕见", "能力")] * 6   # 罕见补 32
plan += [("稀有", "攻击")] * 7 + [("稀有", "技能")] * 8 + [("稀有", "能力")] * 9    # 稀有补 24
plan += [("先古", "攻击")] * 1 + [("先古", "能力")] * 1          # 先古 2

start = existing_last + 1
seq = 17
for i, (rarity, ctype) in enumerate(plan):
    r = start + i
    ws.cell(row=r, column=1).value = f"M{seq:03d}"
    ws.cell(row=r, column=5).value = ctype
    ws.cell(row=r, column=6).value = rarity
    seq += 1
    for c in range(1, ws.max_column + 1):
        cell = ws.cell(row=r, column=c)
        cell.border = border
        cell.font = Font(size=10)
        cell.fill = PatternFill("solid", fgColor=PLACEHOLDER)
        if c in (9, 10, 11, 12, 13, 14):
            cell.alignment = Alignment(horizontal="left", vertical="top", wrap_text=True)
        else:
            cell.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)

last_data_row = start + len(plan) - 1

# 条件格式覆盖到新行
for value, color in (("稀有", "FFD966"), ("罕见", "BDD7EE"), ("普通", "E2EFDA")):
    ws.conditional_formatting.add(
        f"F4:F{last_data_row}",
        CellIsRule(operator="equal", formula=[f'"{value}"'], fill=PatternFill("solid", fgColor=color)),
    )
ws.auto_filter.ref = f"A3:M{max(last_data_row, 160)}"

# ---------------- 官方分布表 ----------------
ws5 = wb.create_sheet("官方分布")
ws5.merge_cells("A1:J1")
c = ws5.cell(row=1, column=1, value="官方五个角色的卡池分布（从游戏本体统计）")
c.font = Font(bold=True, size=12, color="FFFFFF")
c.fill = PatternFill("solid", fgColor="2B2B2B")
c.alignment = Alignment(horizontal="left", vertical="center", indent=1)

head = ["角色", "总张数", "基础", "普通", "罕见", "稀有", "先古", "攻击", "技能", "能力"]
for i, h in enumerate(head, start=1):
    c = ws5.cell(row=2, column=i, value=h)
    c.font = Font(bold=True, color="FFFFFF")
    c.fill = PatternFill("solid", fgColor=FIRE)
    c.alignment = Alignment(horizontal="center", vertical="center")
    c.border = border

rows = [
    ["铁甲战士", 87, 3, 20, 36, 26, 2, 37, 30, 20],
    ["静默猎手", 88, 4, 20, 36, 26, 2, 27, 42, 19],
    ["摄政王", 88, 4, 20, 36, 26, 2, 32, 37, 19],
    ["死灵之缚", 88, 4, 20, 36, 26, 2, 35, 35, 18],
    ["故障机", 88, 4, 20, 36, 26, 2, 29, 39, 20],
]
for r, row in enumerate(rows, start=3):
    for i, v in enumerate(row, start=1):
        c = ws5.cell(row=r, column=i, value=v)
        c.border = border
        c.alignment = Alignment(horizontal="center", vertical="center")
        c.font = Font(size=10)

avg = ["平均", 87.8, 4, 20, 36, 26, 2, 32, 36.6, 19.2]
for i, v in enumerate(avg, start=1):
    c = ws5.cell(row=8, column=i, value=v)
    c.font = Font(bold=True, size=10)
    c.border = border
    c.alignment = Alignment(horizontal="center", vertical="center")

ws5.merge_cells("A10:J10")
c = ws5.cell(row=10, column=1, value=(
    "玛薇卡按这套平均铺的：基础 4、普通 20、罕见 36、稀有 26、先古 2，共 88 张；"
    "类别 攻击 33 / 技能 35 / 能力 20。表格里灰色行就是待填的占位。"
))
c.font = Font(size=10, color="8A4B08")
c.fill = PatternFill("solid", fgColor="FFF3E0")
c.alignment = Alignment(horizontal="left", vertical="center", indent=1, wrap_text=True)
ws5.row_dimensions[10].height = 34

for col, w in zip("ABCDEFGHIJ", (14, 10, 8, 8, 8, 8, 8, 8, 8, 8)):
    ws5.column_dimensions[col].width = w
ws5.freeze_panes = "A3"

# ---------------- 进度统计改成官方数值 ----------------
ws4 = wb["进度统计"]
plan_targets = {"基础": 4, "普通": 20, "罕见": 36, "稀有": 26, "先古": 2, "联机": 5}
for r in range(2, ws4.max_row + 1):
    name = ws4.cell(row=r, column=1).value
    if name in plan_targets:
        ws4.cell(row=r, column=2).value = plan_targets[name]

wb.save(DST)
print("placeholders:", len(plan), "last row:", last_data_row)
print("saved:", DST)
