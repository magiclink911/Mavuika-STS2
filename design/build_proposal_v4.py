# -*- coding: utf-8 -*-
"""第四波提案：补十张罕见位（4 张一费技能 / 3 张两费技能 / 2 攻击 / 1 能力）。粉色底。"""
import os

from openpyxl import Workbook
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
from openpyxl.utils import get_column_letter

OUT = r"E:\桃乐丝1\projects\Mavuika\design\玛薇卡_桃乐丝提案_v4.xlsx"
PINK = "EC407A"
SOFT = "FFF0F5"
GRID = "E7C6D3"
thin = Side(style="thin", color=GRID)
border = Border(left=thin, right=thin, top=thin, bottom=thin)
FILL = {"一费技能": "FCE4EC", "两费技能": "F8E1EE", "攻击": "FBE3EA", "能力": "F9D8E4"}

wb = Workbook()
ws = wb.active
ws.title = "缺口分析"
ws.merge_cells("A1:D1")
t = ws["A1"]
t.value = "第四波提案 · 补满罕见位（粉色底＝桃乐丝想的，共 10 张）"
t.font = Font(bold=True, size=14, color="FFFFFF")
t.fill = PatternFill("solid", fgColor=PINK)
t.alignment = Alignment(horizontal="left", vertical="center", indent=1)
ws.row_dimensions[1].height = 32

rows = [
    ("项目", "补之前", "补之后", "说明"),
    ("卡池总数", "78（不含衍生物）", "88", "正好落在官方 87~88 的区间里"),
    ("罕见", "20", "30", "缺口最大的一档，官方是 36；这次补十张仍差六张，留给以后"),
    ("技能", "27", "37", "官方 30~42，补完进入区间中段"),
    ("能力", "23", "24", "官方 18~20，仍然偏多；这次只补一张，不再加"),
    ("攻击", "28", "30", "官方 27~37，中段"),
]
for i, row in enumerate(rows, start=3):
    for j, v in enumerate(row, start=1):
        c = ws.cell(row=i, column=j, value=v)
        c.border = border
        c.alignment = Alignment(horizontal="left", vertical="center", wrap_text=True)
        if i == 3:
            c.font = Font(bold=True, color="FFFFFF", size=10)
            c.fill = PatternFill("solid", fgColor=PINK)
        else:
            c.font = Font(size=10)
            c.fill = PatternFill("solid", fgColor=SOFT)
    ws.row_dimensions[i].height = 26
for col, w in zip("ABCD", (14, 24, 24, 56)):
    ws.column_dimensions[col].width = w

ws2 = wb.create_sheet("卡牌提案")
headers = [("分组", 11), ("中文名", 14), ("英文类名", 18), ("费用", 6), ("类别", 8), ("稀有度", 9),
           ("目标", 11), ("关键词", 10), ("未升级 · 平时效果", 38), ("未升级 · 夜魂加持效果", 26),
           ("升级后 · 平时效果", 38), ("升级后 · 夜魂加持效果", 26), ("设计意图", 28)]

cards = [
    ["一费技能", "薪火相传", "KindledLegacy", 1, "技能", "罕见", "自己", "",
     "从抽牌堆中选一张牌置入手牌，本回合它的费用 -1。", "",
     "从抽牌堆中选两张牌置入手牌，本回合它们的费用 -1。", "",
     "补「检索」这一块：现在只有纯抽牌，没有从牌堆里挑想要的牌。"],
    ["一费技能", "焰之壁", "FlameBarrier", 1, "技能", "罕见", "自己", "",
     "获得 8 点格挡；若本回合打出过攻击牌，再获得 4 点。", "",
     "获得 11 点格挡；若本回合打出过攻击牌，再获得 6 点。", "",
     "奖励「先攻后防」的排序，和纯防御牌区分开。"],
    ["一费技能", "夜魂汲取", "NightsoulDraw", 1, "技能", "罕见", "自己", "夜魂加持",
     "获得 8 点夜魂，抽 1 张牌。", "获得 12 点夜魂，抽 2 张牌。",
     "获得 10 点夜魂，抽 1 张牌。", "获得 15 点夜魂，抽 2 张牌。", "",
     "夜魂流缺一张「低成本补资源」的小牌，前期不至于卡手。"],
    ["一费技能", "燃料精炼", "RefineFuel", 1, "技能", "罕见", "自己", "",
     "消耗手中 1 张「燃素」，抽 2 张牌并获得 1 点能量。", "",
     "消耗手中 1 张「燃素」，抽 3 张牌并获得 1 点能量。", "",
     "给驰轮车流一个把燃料立刻变成手牌与能量的出口。"],
    ["两费技能", "焰舞", "FlameDance", 2, "技能", "罕见", "自己", "",
     "本回合内，你打出的攻击牌伤害 +4。", "",
     "本回合内，你打出的攻击牌伤害 +6。", "",
     "小型的爆发回合牌，和力量流、多段攻击都吃得上。"],
    ["两费技能", "灰烬回环", "AshenCycle", 2, "技能", "罕见", "自己", "",
     "将弃牌堆洗回抽牌堆，然后抽 3 张牌。", "",
     "将弃牌堆洗回抽牌堆，然后抽 4 张牌。", "",
     "解决长局牌堆见底的问题，也是「洗牌」这条线的启动件。"],
    ["两费技能", "燃魂之誓", "SoulOath", 2, "技能", "罕见", "自己", "",
     "消耗 30 点夜魂：每 10 点获得 1 点能量并抽 1 张牌（最多 3 次）。", "",
     "消耗 24 点夜魂：每 8 点获得 1 点能量并抽 1 张牌（最多 3 次）。", "",
     "中段的夜魂转换器，比灵魂洪流便宜、比燃素洪流专注。"],
    ["攻击", "燎原之火", "SpreadingFlame", 1, "攻击", "罕见", "单体敌人", "",
     "造成 7 点伤害；若目标已受伤，改为 12 点。", "",
     "造成 10 点伤害；若目标已受伤，改为 16 点。", "",
     "收割牌，和群体伤害配合能打出漂亮的收尾。"],
    ["攻击", "燧石突刺", "FlintStrike", 1, "攻击", "罕见", "单体敌人", "",
     "造成 5 点伤害两次；若你有[力量]，额外多打一次。", "",
     "造成 7 点伤害两次；若你有[力量]，额外多打一次。", "",
     "多段攻击吃力量，给力量流一个低费的主力。"],
    ["能力", "余烬护佑", "EmberWard", 1, "能力", "罕见", "自己", "",
     "每当你打出攻击牌，获得 2 点格挡。", "",
     "每当你打出攻击牌，获得 3 点格挡。", "",
     "攻击即防御，让激进打法也能站住；只补一张能力，不再推高能力占比。"],
]

ws2.merge_cells(start_row=1, start_column=1, end_row=1, end_column=len(headers))
c = ws2.cell(row=1, column=1, value="卡牌提案 · 共 10 张，全部放罕见位（补满后卡池 88 张）")
c.font = Font(bold=True, size=13, color="FFFFFF")
c.fill = PatternFill("solid", fgColor=PINK)
c.alignment = Alignment(horizontal="left", vertical="center", indent=1)
ws2.row_dimensions[1].height = 30

for i, (name, width) in enumerate(headers, start=1):
    c = ws2.cell(row=2, column=i, value=name)
    c.font = Font(bold=True, size=10, color="FFFFFF")
    c.fill = PatternFill("solid", fgColor=PINK)
    c.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
    c.border = border
    ws2.column_dimensions[get_column_letter(i)].width = width
ws2.row_dimensions[2].height = 32

for r, row in enumerate(cards, start=3):
    for i, v in enumerate(row, start=1):
        c = ws2.cell(row=r, column=i, value=v)
        c.border = border
        c.font = Font(size=10)
        c.fill = PatternFill("solid", fgColor=FILL[row[0]])
        c.alignment = Alignment(horizontal="left" if i in (9, 10, 11, 12, 13) else "center",
                                vertical="top" if i in (9, 10, 11, 12, 13) else "center", wrap_text=True)
    ws2.row_dimensions[r].height = 54
ws2.freeze_panes = "C3"

wb.save(OUT)
print("saved:", OUT, "cards:", len(cards))
