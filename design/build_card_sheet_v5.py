# -*- coding: utf-8 -*-
"""v4 -> v5：重排编号、补英文类名、迸发入关键词表、迸发卡面统一写法。"""
import glob
import os

from openpyxl import load_workbook
from openpyxl.styles import Font

DESIGN = r"E:\桃乐丝1\projects\Mavuika\design"
SRC = glob.glob(os.path.join(DESIGN, "*_v4.xlsx"))[0]
DST = os.path.join(DESIGN, "玛薇卡_卡牌配置表_v5.xlsx")

# 中文名 -> 英文类名（缺的才补）
EN = {
    "解放": "Liberation",
    "织命重击": "FateWeaverStrike",
    "死生之炉": "CrucibleOfLife",
    "坠日斩": "SunfallSlash",
    "火神形态": "PyroArchonForm",
    "人之名": "NameOfHumanity",
    "圣火竞技": "SacredFlameArena",
    "焚曜": "BlazingSun",
    "横劈": "SideSlash",
    "炎花": "FlameBlossom",
    "横刀": "BladeWard",
    "蹲防": "CrouchGuard",
    "积蓄火花": "GatheringSpark",
    "夜魂防御": "NightsoulWard",
}

# 迸发卡：中文名 -> (平时文字, 升级后文字)
BURST_TEXT = {
    "织命重击": (
        "造成 12 点伤害。迸发 10 点夜魂：改为造成 28 点伤害。",
        "造成 18 点伤害。迸发 10 点夜魂：改为造成 36 点伤害。",
    ),
    "坠日斩": (
        "对所有敌人造成 12 点伤害。迸发所有夜魂：每消耗 1 点夜魂值，额外造成 2 点伤害。",
        "对所有敌人造成 16 点伤害。迸发所有夜魂：每消耗 1 点夜魂值，额外造成 3 点伤害。",
    ),
    "夜魂防御": (
        "获得 5 点格挡。迸发所有夜魂：每消耗 1 点夜魂值，额外获得 1 点格挡。",
        "获得 8 点格挡。迸发所有夜魂：每消耗 1 点夜魂值，额外获得 1 点格挡。",
    ),
}

wb = load_workbook(SRC)
ws = wb["卡牌配置表"]

seq = 0
for r in range(4, ws.max_row + 1):
    name = ws.cell(row=r, column=2).value
    if not name:
        continue
    seq += 1
    ws.cell(row=r, column=1, value=f"M{seq:03d}")

    if not ws.cell(row=r, column=3).value and name in EN:
        ws.cell(row=r, column=3, value=EN[name])

    if name in BURST_TEXT:
        base, upg = BURST_TEXT[name]
        ws.cell(row=r, column=9, value=base)
        ws.cell(row=r, column=11, value=upg)
        kw = ws.cell(row=r, column=8).value
        ws.cell(row=r, column=8, value="迸发" if not kw else f"{kw}、迸发")

print("cards:", seq)

# 清掉没有名字但残留编号的空行
for r in range(4, ws.max_row + 1):
    if not ws.cell(row=r, column=2).value and ws.cell(row=r, column=1).value:
        ws.cell(row=r, column=1).value = None
        print("cleared stale id at row", r)

# 关键词表加「迸发」
kw_ws = wb["关键词表"]
insert_at = None
for r in range(2, kw_ws.max_row + 1):
    if kw_ws.cell(row=r, column=1).value == "夜魂":
        insert_at = r  # 插在「夜魂」前面，紧跟夜魂加持
        break
if insert_at is None:
    insert_at = kw_ws.max_row + 1
kw_ws.insert_rows(insert_at)
row_vals = ["迸发", "Burst", "卡牌关键词（自定义）",
            "若有足够的夜魂值，消耗对应数量以触发额外效果；夜魂不足时这张牌照常打出，只是不触发额外效果。",
            "待做"]
for i, v in enumerate(row_vals, start=1):
    c = kw_ws.cell(row=insert_at, column=i, value=v)
    c.font = Font(size=10)
print("keyword inserted at", insert_at)

wb.save(DST)
print("saved:", DST)
