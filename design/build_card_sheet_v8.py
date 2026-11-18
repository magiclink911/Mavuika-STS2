# -*- coding: utf-8 -*-
"""v7 -> v8：加一列「控制台ID」，按英文类名自动生成。"""
import glob
import os
import re

from openpyxl import load_workbook
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
from openpyxl.utils import get_column_letter

DESIGN = r"E:\桃乐丝1\projects\Mavuika\design"
SRC = glob.glob(os.path.join(DESIGN, "*_v7.xlsx"))[0]
DST = os.path.join(DESIGN, "玛薇卡_卡牌配置表_v8.xlsx")

FIRE = "FF7A1A"
GRID = "D9D9D9"
thin = Side(style="thin", color=GRID)
border = Border(left=thin, right=thin, top=thin, bottom=thin)


def to_console_id(name: str) -> str:
    """PyroArchonForm -> PYRO_ARCHON_FORM"""
    s = re.sub(r"(?<=[a-z0-9])(?=[A-Z])", "_", name)
    s = re.sub(r"(?<=[A-Z])(?=[A-Z][a-z])", "_", s)
    return s.upper()


wb = load_workbook(SRC)
ws = wb["卡牌配置表"]

col = ws.max_column + 1  # 放在最后，不动其它列
hdr = ws.cell(row=3, column=col, value="控制台ID")
hdr.font = Font(bold=True, size=10, color="FFFFFF")
hdr.fill = PatternFill("solid", fgColor=FIRE)
hdr.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
hdr.border = border
ws.column_dimensions[get_column_letter(col)].width = 24

filled = 0
for r in range(4, 200):
    en = ws.cell(row=r, column=3).value
    cell = ws.cell(row=r, column=col)
    cell.border = border
    cell.font = Font(size=10, name="Consolas")
    cell.alignment = Alignment(horizontal="center", vertical="center")
    if en:
        cell.value = to_console_id(str(en).strip())
        filled += 1

ws.auto_filter.ref = f"A3:{get_column_letter(col)}{max(160, ws.max_row)}"

# A2 加一句说明
ws["A2"] = (
    "只写文字，不用填数字列。四段效果分开填；没有加持版本或升级不改的那几格留空。"
    "最后一列「控制台ID」是按英文类名自动生成的，游戏里用 card <ID> 直接把这张牌调到手上。"
)
ws["A2"].font = Font(size=10, color="8A4B08")
ws["A2"].alignment = Alignment(horizontal="left", vertical="center", indent=1, wrap_text=True)

# 填写规则补一行
rules = wb["填写规则"]
r = rules.max_row + 1
vals = ["控制台ID",
        "不用填，按英文类名自动生成",
        "规则：每个大写字母前加下划线再全大写。PyroArchonForm → PYRO_ARCHON_FORM。游戏里 card PYRO_ARCHON_FORM 直接上手"]
for i, v in enumerate(vals, start=1):
    c = rules.cell(row=r, column=i, value=v)
    c.border = border
    c.font = Font(size=10)
    c.alignment = Alignment(horizontal="left", vertical="top", wrap_text=True)

wb.save(DST)
print("console ids filled:", filled)
print("column:", col)
print("saved:", DST)
