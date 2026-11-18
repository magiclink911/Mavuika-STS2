# -*- coding: utf-8 -*-
"""桃乐丝提案：三个流派共 19 张牌，粉色底。"""
import os

from openpyxl import Workbook
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
from openpyxl.utils import get_column_letter

OUT_DIR = r"E:\桃乐丝1\projects\Mavuika\design"
OUT = os.path.join(OUT_DIR, "玛薇卡_桃乐丝提案_v1.xlsx")

PINK = "FCE4EC"          # 卡片行底色
PINK_DEEP = "EC407A"     # 表头
PINK_SOFT = "FFF0F5"     # 说明区
DARK = "2B2B2B"
GRID = "E7C6D3"
thin = Side(style="thin", color=GRID)
border = Border(left=thin, right=thin, top=thin, bottom=thin)

wb = Workbook()

# ---------------- Sheet 1：总览 ----------------
ws = wb.active
ws.title = "提案总览"
ws.merge_cells("A1:D1")
c = ws["A1"]
c.value = "玛薇卡 · 三个流派卡牌提案（桃乐丝想的，粉色底）"
c.font = Font(bold=True, size=15, color="FFFFFF")
c.fill = PatternFill("solid", fgColor=PINK_DEEP)
c.alignment = Alignment(horizontal="left", vertical="center", indent=1)
ws.row_dimensions[1].height = 34

rows = [
    ("夜魂流", "保持夜魂不灭，攒到高位再一次性烧掉。",
     "火种收集 → 夜魂凝练 → 灼日／燃尽。中间靠焚天之志、余烬不熄把高位夜魂转成能量和手牌。",
     "危险在于「攒着不打」会拖节奏，所以给了两张把夜魂换成收益的牌，避免只能等爆发。"),
    ("摩托流", "往自己牌库塞「火种」，让便宜资源跨回合流进来。",
     "引擎轰鸣、驰轮塞火种 → 加速抽牌找火种 → 摩托突进／过载把火种变现。",
     "塞牌会稀释牌库，所以火种本身要是「赚的」；过载是唯一的清库手段，防止牌库被塞烂。"),
    ("烧血流", "主动掉血换强度，血越少越凶。",
     "浴血、血之代价先掉血 → 灰烬契约把掉的血转成夜魂 → 濒死燃烧吃低血红利。",
     "99 血的底子能撑，但连打三张自伤牌会很难受，所以给了伤疤这种「掉血同时给格挡」的缓冲。"),
    ("需要新增的机制", "三个新东西：火种（衍生物牌）、摩托（关键词，已规划）、献祭（关键词，待做）。",
     "火种建议做成 0 费技能，打出时获得 3 点夜魂并消耗；如果主人同意，也可以改成「抽到时」触发，更贴塞牌流。",
     "摩托关键词的减费逻辑已经有方案：本回合打出过摩托牌后，下一张摩托牌费用 -1。"),
]
ws.append([])
for i, (title, line1, line2, line3) in enumerate(rows, start=3):
    ws.cell(row=i, column=1, value=title).font = Font(bold=True, size=11, color="AD1457")
    ws.cell(row=i, column=2, value=line1)
    ws.cell(row=i, column=3, value=line2)
    ws.cell(row=i, column=4, value=line3)
    for col in range(1, 5):
        cell = ws.cell(row=i, column=col)
        cell.fill = PatternFill("solid", fgColor=PINK_SOFT)
        cell.border = border
        cell.alignment = Alignment(horizontal="left", vertical="top", wrap_text=True)
        if col > 1:
            cell.font = Font(size=10)
    ws.row_dimensions[i].height = 78

for col, w in zip("ABCD", (16, 40, 48, 48)):
    ws.column_dimensions[col].width = w

# ---------------- Sheet 2：卡牌提案 ----------------
ws2 = wb.create_sheet("卡牌提案")
headers = [
    ("流派", 10), ("中文名", 13), ("英文类名", 19), ("费用", 6), ("类别", 9),
    ("稀有度", 10), ("目标", 12), ("关键词", 14),
    ("未升级 · 平时效果", 32), ("未升级 · 夜魂加持效果", 28),
    ("升级后 · 平时效果", 32), ("升级后 · 夜魂加持效果", 28),
    ("设计意图", 30),
]

cards = [
    # 夜魂流
    ["夜魂流", "火种收集", "EmberGathering", 1, "技能", "普通", "自己", "",
     "获得 4 点夜魂；若夜魂不低于 15，再获得 4 点。", "",
     "获得 6 点夜魂；若夜魂不低于 15，再获得 6 点。", "",
     "低费的攒资源牌，夜魂高的时候收益翻倍，鼓励先蓄。"],
    ["夜魂流", "夜魂凝练", "NightsoulCondense", 1, "技能", "普通", "自己", "消耗",
     "夜魂值翻倍（不超过上限）。", "",
     "夜魂值翻倍（不超过上限），不再消耗。", "",
     "把中位夜魂直接推到高位，是夜魂流的引擎。消耗是为了不让人反复刷。"],
    ["夜魂流", "焚天之志", "BlazeAmbition", 2, "能力", "罕见", "自己", "",
     "回合开始时：若夜魂不低于 10，获得 1 点能量；否则获得 3 点夜魂。", "",
     "回合开始时：若夜魂不低于 6，获得 1 点能量；否则获得 3 点夜魂。", "",
     "把「维持夜魂」直接换成能量，是夜魂流的核心收益牌。"],
    ["夜魂流", "灼日", "ScorchingSun", 3, "攻击", "稀有", "全体敌人", "迸发",
     "对所有敌人造成 10 点伤害。迸发全部夜魂：每消耗 1 点，额外造成 1 点伤害。", "",
     "对所有敌人造成 14 点伤害。迸发全部夜魂：每消耗 1 点，额外造成 2 点伤害。", "",
     "满 30 夜魂时是 40 点全体，属于流派的招牌结算。"],
    ["夜魂流", "余烬不熄", "UndyingEmbers", 2, "能力", "罕见", "自己", "",
     "回合结束时：若夜魂不低于 20，抽 1 张牌。", "",
     "回合结束时：若夜魂不低于 15，抽 1 张牌。", "",
     "高位夜魂的第二种变现方式，抽牌比能量更稳。"],
    ["夜魂流", "燃尽", "BurnOut", 2, "攻击", "稀有", "单体敌人", "",
     "消耗全部夜魂，造成消耗量 ×3 的伤害。", "",
     "消耗全部夜魂，造成消耗量 ×4 的伤害。", "",
     "不需要加成条件也能打的爆发，适合收尾。"],

    # 摩托流
    ["摩托流", "火种", "Ember", 0, "技能", "衍生物", "自己", "消耗",
     "获得 3 点夜魂。", "", "获得 4 点夜魂。", "",
     "被塞进牌库的衍生物，抽到或打到都是净赚，是摩托流的燃料。"],
    ["摩托流", "引擎轰鸣", "EngineRoar", 1, "技能", "普通", "自己", "摩托",
     "将 2 张「火种」洗入抽牌堆。", "", "将 3 张「火种」洗入抽牌堆。", "",
     "最直接的塞牌手段，前期靠它把牌库变成资源池。"],
    ["摩托流", "驰轮", "WheelRush", 1, "攻击", "普通", "单体敌人", "摩托",
     "造成 6 点伤害；将 1 张「火种」置于抽牌堆顶。", "",
     "造成 9 点伤害；将 1 张「火种」置于抽牌堆顶。", "",
     "把火种精确放到牌堆顶，下回合立刻能吃到。"],
    ["摩托流", "加速", "Accelerate", 1, "技能", "罕见", "自己", "摩托",
     "抽 2 张牌；本回合下一张摩托牌费用 -1。", "",
     "抽 3 张牌；本回合下一张摩托牌费用 -1。", "",
     "过牌 + 连招启动，摩托流的中枢。"],
    ["摩托流", "摩托突进", "MotorRush", 2, "攻击", "罕见", "单体敌人", "摩托",
     "造成 10 点伤害；抽牌堆每有 1 张「火种」，伤害 +2。", "",
     "造成 10 点伤害；抽牌堆每有 1 张「火种」，伤害 +3。", "",
     "把塞进去的火种直接换算成伤害，塞得越多越疼。"],
    ["摩托流", "车库", "Garage", 2, "能力", "稀有", "自己", "",
     "回合开始时：将 1 张「火种」洗入抽牌堆。", "",
     "回合开始时：将 1 张「火种」置于抽牌堆顶。", "",
     "长期运营的根，越早打出越赚。"],
    ["摩托流", "过载", "Overload", 2, "技能", "稀有", "随机敌人", "",
     "消耗抽牌堆中所有「火种」，每张对随机敌人造成 6 点伤害。", "",
     "消耗抽牌堆中所有「火种」，每张对随机敌人造成 8 点伤害。", "",
     "清库爆发，也是防止牌库被塞烂的安全阀。"],

    # 烧血流
    ["烧血流", "浴血", "BatheInBlood", 1, "攻击", "普通", "单体敌人", "献祭",
     "失去 3 点生命，造成 12 点伤害。", "",
     "失去 3 点生命，造成 16 点伤害。", "",
     "最基础的自伤打手，比同费牌高一档的伤害是用血换的。"],
    ["烧血流", "灰烬契约", "AshCovenant", 2, "能力", "罕见", "自己", "",
     "每当你失去生命，获得等量夜魂。", "",
     "每当你失去生命，获得等量夜魂，并额外获得 2 点。", "",
     "把烧血和夜魂两条线接起来，是跨流派的桥。"],
    ["烧血流", "血之代价", "BloodPrice", 0, "技能", "普通", "自己", "献祭",
     "失去 5 点生命，抽 2 张牌。", "",
     "失去 5 点生命，抽 3 张牌。", "",
     "0 费的过牌，代价是血。前期凶，后期要配回血。"],
    ["烧血流", "伤疤", "Scarred", 1, "技能", "罕见", "自己", "献祭",
     "失去 4 点生命，获得 8 点格挡；若生命低于一半，改为获得 14 点。", "",
     "失去 4 点生命，获得 10 点格挡；若生命低于一半，改为获得 18 点。", "",
     "自伤的同时给防御，缓解烧血流「掉血没得挡」的问题。"],
    ["烧血流", "焚身", "SelfImmolation", 3, "能力", "稀有", "自己", "",
     "回合结束时失去 3 点生命；你造成的伤害 +3。", "",
     "回合结束时失去 3 点生命；你造成的伤害 +4。", "",
     "长期的伤害放大器，代价是每回合都在流血。"],
    ["烧血流", "濒死燃烧", "DeathbedBlaze", 2, "攻击", "稀有", "单体敌人", "",
     "若生命低于一半，造成 24 点伤害；否则造成 10 点伤害。", "",
     "若生命低于一半，造成 32 点伤害；否则造成 14 点伤害。", "",
     "低血红利，和焚身、灰烬契约组起来是流派终点。"],
]

ws2.merge_cells(start_row=1, start_column=1, end_row=1, end_column=len(headers))
c = ws2.cell(row=1, column=1, value="卡牌提案 · 共 19 张（粉色底＝桃乐丝想的，主人挑完人家再写代码）")
c.font = Font(bold=True, size=13, color="FFFFFF")
c.fill = PatternFill("solid", fgColor=PINK_DEEP)
c.alignment = Alignment(horizontal="left", vertical="center", indent=1)
ws2.row_dimensions[1].height = 30

for i, (name, width) in enumerate(headers, start=1):
    c = ws2.cell(row=2, column=i, value=name)
    c.font = Font(bold=True, size=10, color="FFFFFF")
    c.fill = PatternFill("solid", fgColor=PINK_DEEP)
    c.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
    c.border = border
    ws2.column_dimensions[get_column_letter(i)].width = width
ws2.row_dimensions[2].height = 32

stream_fill = {
    "夜魂流": "FCE4EC",
    "摩托流": "F8E1EE",
    "烧血流": "FBE3EA",
}

for r, row in enumerate(cards, start=3):
    for i, v in enumerate(row, start=1):
        c = ws2.cell(row=r, column=i, value=v)
        c.border = border
        c.font = Font(size=10)
        c.fill = PatternFill("solid", fgColor=stream_fill[row[0]])
        if i in (9, 10, 11, 12, 13):
            c.alignment = Alignment(horizontal="left", vertical="top", wrap_text=True)
        else:
            c.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
    ws2.row_dimensions[r].height = 52

ws2.freeze_panes = "C3"
ws2.auto_filter.ref = f"A2:M{len(cards) + 2}"

# ---------------- Sheet 3：新增机制 ----------------
ws3 = wb.create_sheet("新增机制")
ws3.merge_cells("A1:C1")
c = ws3["A1"]
c.value = "这三个流派要用到的新东西"
c.font = Font(bold=True, size=13, color="FFFFFF")
c.fill = PatternFill("solid", fgColor=PINK_DEEP)
c.alignment = Alignment(horizontal="left", vertical="center", indent=1)

mech = [
    ("名称", "类型", "说明"),
    ("火种", "衍生物卡牌", "0 费技能，打出获得 3 点夜魂并消耗。可改成「抽到时自动触发」，更像塞牌流，但要多写一个抽牌钩子。"),
    ("摩托", "卡牌关键词", "本回合打出过摩托牌后，下一张摩托牌费用 -1。牌面显示关键词，悬停有说明。"),
    ("献祭", "卡牌关键词", "标记所有「失去生命」的牌，方便以后做「献祭联动」的卡。目前只是标记，没有机制。"),
]
for r, row in enumerate(mech, start=2):
    for i, v in enumerate(row, start=1):
        c = ws3.cell(row=r, column=i, value=v)
        c.border = border
        c.font = Font(bold=(r == 2), size=10)
        c.fill = PatternFill("solid", fgColor=PINK_SOFT if r > 2 else PINK_DEEP)
        if r == 2:
            c.font = Font(bold=True, color="FFFFFF", size=10)
        c.alignment = Alignment(horizontal="left", vertical="top", wrap_text=True)
    ws3.row_dimensions[r].height = 46

for col, w in zip("ABC", (14, 18, 76)):
    ws3.column_dimensions[col].width = w

wb.save(OUT)
print("saved:", OUT)
print("cards:", len(cards))
