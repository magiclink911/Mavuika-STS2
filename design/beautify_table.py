# -*- coding: utf-8 -*-
"""配置表美化：按稀有度排序、上色、冻结表头、加筛选，并整理多人行。"""
import glob
import os
import re

from openpyxl import load_workbook
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
from openpyxl.utils import get_column_letter

DESIGN = r"E:\桃乐丝1\projects\Mavuika\design"
src = [x for x in glob.glob(os.path.join(DESIGN, "*_v14.xlsx")) if not os.path.basename(x).startswith("~$")][0]
dst = os.path.join(DESIGN, "玛薇卡_卡牌配置表_v15.xlsx")

wb = load_workbook(src)
ws = wb["卡牌配置表"]

hdr = [ws.cell(3, c).value for c in range(1, ws.max_column + 1)]
rows = []
for r in range(4, ws.max_row + 1):
    vals = [ws.cell(r, c).value for c in range(1, ws.max_column + 1)]
    if not vals[0] and not vals[1]:
        continue
    rows.append(vals)

# 去掉多余的空行，只保留两行多人位（其余空格丢弃）
def num(v):
    if not isinstance(v, str):
        return (9, 9999)
    if v.startswith("M"):
        return (0, int(v[1:]))
    if v.startswith("T"):
        return (1, int(v[1:]))
    return (9, 9999)

filled = [x for x in rows if x[1]]
blanks = [x for x in rows if not x[1]]
order = {"基础": 0, "普通": 1, "罕见": 2, "稀有": 3, "先古": 4, "衍生物": 5, "None": 6}
filled.sort(key=lambda x: (order.get(x[5], 6), num(x[0])))

# 多人位两行
mp = []
mx = max(int(v[0][1:]) for v in filled if isinstance(v[0], str) and v[0].startswith("M"))
for i in range(2):
    row = [None] * len(hdr)
    row[0] = f"M{mx + 1 + i:03d}"
    row[4] = "技能"
    row[5] = "稀有"
    row[14] = "待做"
    row[15] = "是"
    mp.append(row)

# 清空重写
ws.delete_rows(1, ws.max_row)
ws.merge_cells(start_row=1, start_column=1, end_row=1, end_column=len(hdr))
title = ws.cell(1, 1, "玛薇卡 · 卡牌配置表 v15（按稀有度排序；衍生牌在最后；末两行为多人牌位）")
title.font = Font(bold=True, size=14, color="FFFFFF")
title.fill = PatternFill("solid", fgColor="E85D04")
title.alignment = Alignment(horizontal="left", vertical="center", indent=1)
ws.row_dimensions[1].height = 30

thin = Side(style="thin", color="D9D2C5")
border = Border(left=thin, right=thin, top=thin, bottom=thin)
HEAD_FILL = PatternFill("solid", fgColor="F48C06")

for i, h in enumerate(hdr, start=1):
    c = ws.cell(2, i, h)
    c.font = Font(bold=True, size=10, color="FFFFFF")
    c.fill = HEAD_FILL
    c.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
    c.border = border
ws.row_dimensions[2].height = 34

RARITY_FILL = {
    "基础": "EDEDED", "普通": "F2F2F2", "罕见": "E3F2FD",
    "稀有": "FFF3E0", "先古": "FCE4EC", "衍生物": "E8F5E9",
}
STATUS_FILL = {"已实现": "C8E6C9", "待做": "FFE0B2"}

all_rows = filled + mp
for idx, row in enumerate(all_rows, start=3):
    rarity = row[5] or "普通"
    base_fill = PatternFill("solid", fgColor=RARITY_FILL.get(rarity, "FFFFFF"))
    for i, v in enumerate(row, start=1):
        c = ws.cell(idx, i, v)
        c.border = border
        c.font = Font(size=10, name="Consolas" if i == 14 else "Calibri")
        text_cols = i in (9, 10, 11, 12, 13)
        c.alignment = Alignment(horizontal="left" if text_cols else "center",
                                vertical="top" if text_cols else "center", wrap_text=True)
        if i == 15 and v in STATUS_FILL:
            c.fill = PatternFill("solid", fgColor=STATUS_FILL[v])
        elif i == 6:
            c.fill = base_fill
            c.font = Font(size=10, bold=True)
        else:
            c.fill = base_fill if idx % 2 == 0 else PatternFill("solid", fgColor="FFFFFF")
    ws.row_dimensions[idx].height = 44

widths = {"A": 8, "B": 14, "C": 22, "D": 6, "E": 8, "F": 9, "G": 10, "H": 10,
          "I": 40, "J": 28, "K": 40, "L": 28, "M": 34, "N": 22, "O": 10, "P": 7}
for col, w in widths.items():
    ws.column_dimensions[col].width = w

last = len(all_rows) + 2
ws.freeze_panes = "C3"
ws.auto_filter.ref = f"A2:P{last}"

try:
    wb.save(dst)
    out = dst
except PermissionError:
    out = dst.replace("_v15", "_v15b")
    wb.save(out)
print("saved:", os.path.basename(out), "行数:", len(all_rows))
