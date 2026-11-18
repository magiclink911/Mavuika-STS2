# -*- coding: utf-8 -*-
"""v5 -> v6：夜魂上限改 30 后的数值重算。"""
import glob
import os

from openpyxl import load_workbook

DESIGN = r"E:\桃乐丝1\projects\Mavuika\design"
SRC = glob.glob(os.path.join(DESIGN, "*_v5.xlsx"))[0]
DST = os.path.join(DESIGN, "玛薇卡_卡牌配置表_v6.xlsx")

patches = {
    "织命重击": {
        9: "造成 12 点伤害。迸发 10 点夜魂：改为造成 24 点伤害。",
        11: "造成 18 点伤害。迸发 10 点夜魂：改为造成 30 点伤害。",
    },
    "坠日斩": {
        9: "对所有敌人造成 12 点伤害。迸发所有夜魂：每消耗 1 点夜魂值，额外造成 1 点伤害。",
        11: "对所有敌人造成 16 点伤害。迸发所有夜魂：每消耗 1 点夜魂值，额外造成 2 点伤害。",
    },
    "火神形态": {
        9: "回合开始时，获得 10 点夜魂值、5 点格挡和 1 点力量。",
        11: "回合开始时，获得 10 点夜魂值、5 点格挡和 1 点力量。",
        13: "升级后费用 2（效果不变）。",
    },
    "人之名": {
        9: "回合结束时，夜魂值的消耗减少 2。",
        11: "回合结束时，夜魂值的消耗减少 3。",
        13: "升级只加数值，不给固有。",
    },
}

wb = load_workbook(SRC)
ws = wb["卡牌配置表"]

hit = []
for r in range(4, ws.max_row + 1):
    name = ws.cell(row=r, column=2).value
    if name in patches:
        for col, val in patches[name].items():
            ws.cell(row=r, column=col).value = val
        hit.append(f"{ws.cell(row=r, column=1).value} {name}")

# 关键词表里的夜魂说明同步
kw = wb["关键词表"]
for r in range(2, kw.max_row + 1):
    if kw.cell(row=r, column=1).value == "夜魂":
        kw.cell(row=r, column=4).value = "独立资源，上限 30，开战 10、每回合结束 -5。"
        break

wb.save(DST)
print("patched:", hit)
print("saved:", DST)
