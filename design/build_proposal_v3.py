# -*- coding: utf-8 -*-
"""第三波提案（修正版）：状态牌处理 + 三流派稀有卡。粉色底。"""
import os

from openpyxl import Workbook
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
from openpyxl.utils import get_column_letter

DESIGN = r"E:\桃乐丝1\projects\Mavuika\design"
PINK = "EC407A"
SOFT = "FFF0F5"
GRID = "E7C6D3"
thin = Side(style="thin", color=GRID)
border = Border(left=thin, right=thin, top=thin, bottom=thin)

FILL = {"状态牌": "FCE4EC", "夜魂流": "F8E1EE", "驰轮车流": "FBE3EA", "烧血流": "F9D8E4"}

wb = Workbook()
ws = wb.active
ws.title = "缺口分析"

rows = [
    ("项目", "现状", "缺口", "这一波怎么补"),
    ("稀有卡", "稀缺度分布：基础4 / 普通22 / 罕见19 / 稀有10 / 先古2 / 衍生物1（共58）",
     "三个流派都还没铺稀有牌。稀有只占 10 张，离目标 26 差 16，占位里正好剩 16 个稀有位置。",
     "这一波 18 张，16 张稀有 + 2 张罕见，按流派分：夜魂 4、驰轮车 4、烧血 4、状态牌 6。"),
    ("能力牌", "攻击21 / 技能22 / 能力15",
     "官方能力牌 18~20 张，我们只有 15；占位里只剩 2 个能力位。",
     "稀有牌里给 6 张能力，另建议把 3 个占位改成能力类别。"),
    ("状态牌应对", "全卡池没有任何处理状态牌（灼伤/伤口/虚弱卡）的手段。",
     "敌人塞进牌库的杂质会一直占手牌，玛薇卡没有「把杂质烧掉换收益」的牌。",
     "补 6 张：消耗手中状态牌换格挡、换能量、换伤害，以及「抽到状态牌反而得夜魂」。"),
    ("流派收尾", "夜魂流有 1 张大招、驰轮车流没有单卡爆发、烧血流没有保命核心。",
     "三个流派都缺「这张牌抽到就赢一半」的稀有级收尾。",
     "每流派补 4 张稀有：各自的大招、核心能力、续航、以及与另一条线的交叉牌。"),
]
for i, row in enumerate(rows, start=2):
    for j, v in enumerate(row, start=1):
        c = ws.cell(row=i, column=j, value=v)
        c.border = border
        c.alignment = Alignment(horizontal="left", vertical="top", wrap_text=True)
        if i == 2:
            c.font = Font(bold=True, color="FFFFFF", size=10)
            c.fill = PatternFill("solid", fgColor=PINK)
        else:
            c.font = Font(size=10)
            c.fill = PatternFill("solid", fgColor=SOFT)
    ws.row_dimensions[i].height = 70 if i > 2 else 26

ws.merge_cells("A1:D1")
t = ws["A1"]
t.value = "第三波提案（修正）· 状态牌处理 + 三流派稀有卡（粉色底＝桃乐丝想的，共 18 张）"
t.font = Font(bold=True, size=14, color="FFFFFF")
t.fill = PatternFill("solid", fgColor=PINK)
t.alignment = Alignment(horizontal="left", vertical="center", indent=1)
ws.row_dimensions[1].height = 32
for col, w in zip("ABCD", (14, 46, 44, 44)):
    ws.column_dimensions[col].width = w

ws2 = wb.create_sheet("卡牌提案")
headers = [("分组", 11), ("中文名", 14), ("英文类名", 18), ("费用", 6), ("类别", 8), ("稀有度", 9),
           ("目标", 11), ("关键词", 10), ("未升级 · 平时效果", 38), ("未升级 · 夜魂加持效果", 24),
           ("升级后 · 平时效果", 38), ("升级后 · 夜魂加持效果", 24), ("设计意图", 26)]

cards = [
    # ---------- 状态牌处理 6 ----------
    ["状态牌", "净化之火", "PurifyingFlame", 1, "技能", "稀有", "自己", "",
     "消耗手中所有状态牌，每消耗一张获得 3 点格挡并抽 1 张牌。", "",
     "消耗手中所有状态牌，每消耗一张获得 5 点格挡并抽 1 张牌。", "",
     "把敌人塞进来的杂质当场烧掉，还换回防御和牌。"],
    ["状态牌", "焚化", "Incinerate", 2, "攻击", "稀有", "随机敌人", "",
     "消耗手中所有状态牌，每张对随机敌人造成 6 点伤害。", "",
     "消耗手中所有状态牌，每张对随机敌人造成 9 点伤害。", "",
     "状态牌越多打得越疼，故意留着杂质反打。"],
    ["状态牌", "灰烬回收", "AshReclaim", 0, "技能", "稀有", "自己", "",
     "消耗手中 1 张状态牌，获得 2 点能量。", "",
     "消耗手中 1 张状态牌，获得 2 点能量并抽 1 张牌。", "",
     "零费换能量，最直接的「杂质变资源」。"],
    ["状态牌", "以毒攻毒", "TurnTheTide", 1, "攻击", "稀有", "单体敌人", "",
     "造成 8 点伤害；若手中有状态牌，改为 18 点。", "",
     "造成 12 点伤害；若手中有状态牌，改为 24 点。", "",
     "不消耗、只惩罚，逼玩家在「烧掉」和「留着」之间选。"],
    ["状态牌", "净化仪式", "CleansingRite", 2, "能力", "稀有", "自己", "",
     "回合开始时：消耗手中 1 张状态牌，抽 1 张牌。", "",
     "回合开始时：消耗手中 2 张状态牌，抽 2 张牌。", "",
     "持续净化，长线战斗里把牌库越打越干净。"],
    ["状态牌", "化灰成焰", "AshesToFlame", 1, "能力", "稀有", "自己", "",
     "每当你抽到一张状态牌，获得 2 点夜魂。", "",
     "每当你抽到一张状态牌，获得 3 点夜魂。", "",
     "唯一一张「留着杂质反而赚」的牌，和以毒攻毒成套。"],

    # ---------- 夜魂流 4 ----------
    ["夜魂流", "落日", "SunsFall", 3, "攻击", "稀有", "单体敌人", "",
     "造成 26 点伤害；消耗全部夜魂，每 5 点额外造成 5 点伤害。", "",
     "造成 32 点伤害；消耗全部夜魂，每 5 点额外造成 6 点伤害。", "",
     "夜魂流的单点终结技，和坠日斩（群体）配成一对。"],
    ["夜魂流", "永夜永恒", "EndlessNight", 2, "能力", "稀有", "自己", "",
     "夜魂上限提升 20 点；回合开始时额外获得 2 点夜魂。", "",
     "夜魂上限提升 20 点；回合开始时额外获得 4 点夜魂。", "",
     "把上限从 80 推到 100，让「攒满再爆」更爽。"],
    ["夜魂流", "灵魂洪流", "SoulTorrent", 2, "技能", "稀有", "自己", "",
     "迸发 20 点夜魂，抽 3 张牌，获得 2 点能量。", "",
     "迸发 20 点夜魂，抽 3 张牌，获得 3 点能量。", "",
     "一次性的大过牌，靠迸发把资源换成手牌。"],
    ["夜魂流", "灭世之焰", "WorldEndingFlame", 3, "攻击", "稀有", "全体敌人", "",
     "对所有敌人造成等同「当前夜魂值一半」的伤害。", "",
     "对所有敌人造成等同「当前夜魂值六成」的伤害。", "",
     "不消耗夜魂的群体输出，鼓励把夜魂攒高。"],
    ["夜魂流", "夜魂化身", "NightsoulIncarnate", 2, "能力", "罕见", "自己", "",
     "每当你的夜魂达到上限，获得 2 点能量并抽 2 张牌（每场战斗一次）。", "",
     "每当你的夜魂达到上限，获得 3 点能量并抽 2 张牌（每场战斗一次）。", "",
     "给「攒满」这件事一个明确的大奖励。"],

    # ---------- 驰轮车流 4 ----------
    ["驰轮车流", "极速狂飙", "FullThrottle", 2, "攻击", "稀有", "单体敌人", "",
     "造成 10 点伤害；本回合每打出过 1 张驰轮车牌，就再打一次（最多 3 次）。", "",
     "造成 13 点伤害；本回合每打出过 1 张驰轮车牌，就再打一次（最多 3 次）。", "",
     "驰轮车流的排序奖励，越晚打越疼。"],
    ["驰轮车流", "引擎之心", "EngineHeart", 2, "能力", "稀有", "自己", "",
     "每回合第一张打出的驰轮车牌，将其 0 费复制一份加入手牌。", "",
     "每回合前两张打出的驰轮车牌，各复制一份加入手牌。", "",
     "复制最强的连招组件，驰轮车流的核心能力。"],
    ["驰轮车流", "无尽赛道", "EndlessTrack", 1, "能力", "稀有", "自己", "",
     "每当你洗牌，将 1 张「燃素」放入手牌。", "",
     "每当你洗牌，将 2 张「燃素」放入手牌。", "",
     "把「洗牌」变成资源，配合过牌流源源不断。"],
    ["驰轮车流", "爆缸", "BlownGasket", 3, "攻击", "稀有", "全体敌人", "",
     "消耗抽牌堆与手中所有「燃素」，每张对所有敌人造成 6 点伤害。", "",
     "消耗抽牌堆与手中所有「燃素」，每张对所有敌人造成 8 点伤害。", "",
     "一次性引爆所有燃料，驰轮车流的群体收尾。"],

    # ---------- 烧血流 4 ----------
    ["烧血流", "焚心", "BurningHeart", 2, "能力", "稀有", "自己", "",
     "每当你失去生命，对所有敌人造成 3 点伤害。", "",
     "每当你失去生命，对所有敌人造成 5 点伤害。", "",
     "把自伤变成群体输出，烧血流的核心能力。"],
    ["烧血流", "血焰", "BloodFlame", 1, "攻击", "稀有", "单体敌人", "",
     "失去 5 点生命，造成 20 点伤害；若你的生命低于一半，抽 2 张牌。", "",
     "失去 3 点生命，造成 26 点伤害；若你的生命低于一半，抽 2 张牌。", "",
     "低血时既打又抽，配合濒死燃烧。"],
    ["烧血流", "不死鸟", "Phoenix", 2, "能力", "稀有", "自己", "",
     "本场战斗中第一次生命降到 0 时，改为回复 50% 生命（一次性）。", "",
     "本场战斗中第一次生命降到 0 时，改为回复 75% 生命（一次性）。", "",
     "烧血流的保命核心，让极限卖血成为可行路线。"],
    ["烧血流", "献祭之舞", "SacrificialDance", 0, "技能", "稀有", "自己", "",
     "失去 8 点生命，获得 3 点能量。", "",
     "失去 5 点生命，获得 3 点能量。", "",
     "零费换能量，烧血流最直接的爆发开关。"],
]

ws2.merge_cells(start_row=1, start_column=1, end_row=1, end_column=len(headers))
c = ws2.cell(row=1, column=1, value="卡牌提案 · 共 18 张（16 稀有 + 2 罕见；普通一张不加）")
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
    ws2.row_dimensions[r].height = 52

ws2.freeze_panes = "C3"

out = os.path.join(DESIGN, "玛薇卡_桃乐丝提案_v3.xlsx")
try:
    wb.save(out)
except PermissionError:
    out = os.path.join(DESIGN, "玛薇卡_桃乐丝提案_v3b.xlsx")
    wb.save(out)
print("saved:", out, "cards:", len(cards))
