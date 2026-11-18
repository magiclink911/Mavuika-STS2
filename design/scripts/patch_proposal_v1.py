# -*- coding: utf-8 -*-
"""按主人的修改整理提案表：补英文类名（按原神官方英文）、统一术语、补上限说明。"""
import glob
import os

from openpyxl import load_workbook
from openpyxl.styles import Font, PatternFill, Alignment

P = glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*提案_v1.xlsx")[0]
wb = load_workbook(P)

# 官方英文对照：夜魂=Nightsoul，夜魂加持=Nightsoul's Blessing，燃素=Phlogiston，
# 夜神=Lord of the Night，驰轮车=Flamestrider
EN = {
    "燃素凝练": "PhlogistonCondense",
    "燔天": "BurningSky",
    "驰轮": "Flamestrider",
    "驰轮车冲刺": "FlamestriderCharge",
    "宁宁，修修": "NingningXiuxiu",
    "燃烧猛击": "BurningStrike",
    "夜神契约": "NightLordPact",
    "完全燃烧": "CompleteCombustion",
    "留下伤口": "Scarred",
    "诸火武装": "AllFlameArmament",
}

ws = wb["卡牌提案"]
filled = []
for r in range(3, ws.max_row + 1):
    cn = ws.cell(row=r, column=2).value
    if not cn:
        continue
    en = ws.cell(row=r, column=3).value
    if not en and cn in EN:
        ws.cell(row=r, column=3, value=EN[cn])
        filled.append(cn)

# 统一术语（保护「摩托流」「火种收集」这两个保留写法）
protected = {"摩托流": "\u0001SYSTEM\u0001", "火种收集": "\u0002CARD\u0002"}
for sheet in wb.worksheets:
    for row in sheet.iter_rows():
        for cell in row:
            if not isinstance(cell.value, str):
                continue
            t = cell.value
            for k, v in protected.items():
                t = t.replace(k, v)
            t = t.replace("火种", "燃素").replace("摩托", "驰轮车").replace("献祭", "牺牲")
            for k, v in protected.items():
                t = t.replace(v, k)
            if t != cell.value:
                cell.value = t

# 总览页补一行上限说明
ws0 = wb["提案总览"]
row = ws0.max_row + 2
vals = ["数值上限",
        "夜魂值上限 80（贴合原著，也给设计留出空间）。",
        "单次迸发最多消耗 40 点夜魂。",
        "设计牌时按 80 为满值来配数值；单张牌的迸发成本不要超过 40。"]
for i, v in enumerate(vals, start=1):
    c = ws0.cell(row=row, column=i, value=v)
    c.fill = PatternFill("solid", fgColor="FFF0F5")
    c.alignment = Alignment(horizontal="left", vertical="top", wrap_text=True)
    c.font = Font(bold=(i == 1), size=10, color="AD1457" if i == 1 else "000000")
ws0.row_dimensions[row].height = 52

# 新增机制页：补英文
ws3 = wb["新增机制"]
en_map = {
    "燃素": "Phlogiston（衍生物）",
    "驰轮车": "Flamestrider（关键词）",
    "牺牲": "Sacrifice（关键词）",
}
for r in range(2, ws3.max_row + 1):
    name = ws3.cell(row=r, column=1).value
    if name in en_map:
        ws3.cell(row=r, column=2, value=en_map[name])

wb.save(P)
print("filled english:", filled)
print("saved:", P)
