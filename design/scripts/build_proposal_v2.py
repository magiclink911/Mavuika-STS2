# -*- coding: utf-8 -*-
"""桃乐丝第二波提案：补力量 / 加持 / 驰轮车 / 烧血。粉色底。"""
import os

from openpyxl import Workbook
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
from openpyxl.utils import get_column_letter

OUT = r"E:\桃乐丝1\projects\Mavuika\design\玛薇卡_桃乐丝提案_v2.xlsx"

PINK_DEEP = "EC407A"
PINK_SOFT = "FFF0F5"
GRID = "E7C6D3"
thin = Side(style="thin", color=GRID)
border = Border(left=thin, right=thin, top=thin, bottom=thin)

STREAM_FILL = {
    "力量": "FCE4EC",
    "夜魂加持": "F8E1EE",
    "驰轮车": "FBE3EA",
    "烧血": "FDF0F5",
}

wb = Workbook()

# ---------------- 总览 ----------------
ws = wb.active
ws.title = "缺口对照"
ws.merge_cells("A1:D1")
c = ws["A1"]
c.value = "玛薇卡 · 第二波提案（补四个缺口，粉色底＝桃乐丝想的）"
c.font = Font(bold=True, size=15, color="FFFFFF")
c.fill = PatternFill("solid", fgColor=PINK_DEEP)
c.alignment = Alignment(horizontal="left", vertical="center", indent=1)
ws.row_dimensions[1].height = 34

rows = [
    ("缺什么", "现在的问题", "这一波怎么补", "代表牌"),
    ("加力量的牌", "全卡池只有火神形态每回合给 1 点力量，力量流根本立不起来。",
     "三种给法：一次性给、条件给（夜魂高时翻倍）、按失去生命给。让烧血和力量也能挂上钩。",
     "灰烬之力、献祭仪式、熔火之躯"),
    ("夜魂加持", "目前带加持的只有 8 张，而且大多只是「数值 +2」，缺少真正改变打法的加持牌。",
     "加持不只是加数字：有的换成「不消耗」、有的换成「多打一段」、有的换成「抽牌」。",
     "夜魂熔铸、燎原、双生之火"),
    ("驰轮车", "现在只会塞燃素和按燃素加伤，节奏单一，没有过牌和费用互动。",
     "补过牌、补降费、补「本回合已经打过驰轮车牌」的条件奖励，让连招有层次。",
     "漂移、引擎过载、车队"),
    ("烧血", "只有 6 张，自伤牌之间缺少互相喂养的闭环。",
     "补「掉血换抽牌」「掉血打全体」「濒死时给能量」这些把血当资源的牌。",
     "血之鼓动、焦土、死境"),
]
for i, row in enumerate(rows, start=3):
    for j, v in enumerate(row, start=1):
        c = ws.cell(row=i, column=j, value=v)
        c.border = border
        c.alignment = Alignment(horizontal="left", vertical="top", wrap_text=True)
        if i == 3:
            c.font = Font(bold=True, color="FFFFFF", size=10)
            c.fill = PatternFill("solid", fgColor=PINK_DEEP)
        else:
            c.font = Font(size=10)
            c.fill = PatternFill("solid", fgColor=PINK_SOFT)
    ws.row_dimensions[i].height = 62 if i > 3 else 26

for col, w in zip("ABCD", (16, 44, 50, 34)):
    ws.column_dimensions[col].width = w

# ---------------- 卡牌提案 ----------------
ws2 = wb.create_sheet("卡牌提案")
headers = [
    ("流派", 9), ("中文名", 13), ("英文类名", 18), ("费用", 6), ("类别", 8),
    ("稀有度", 9), ("目标", 11), ("关键词", 12),
    ("未升级 · 平时效果", 34), ("未升级 · 夜魂加持效果", 28),
    ("升级后 · 平时效果", 34), ("升级后 · 夜魂加持效果", 28),
    ("设计意图", 28),
]

cards = [
    # 力量
    ["力量", "灰烬之力", "AshenMight", 1, "技能", "普通", "自己", "",
     "获得 2 点力量；若夜魂不低于 20，改为获得 4 点。", "",
     "获得 3 点力量；若夜魂不低于 20，改为获得 6 点。", "",
     "力量流的地基。夜魂高时翻倍，逼玩家先攒资源。"],
    ["力量", "献祭仪式", "SacrificialRite", 0, "技能", "罕见", "自己", "",
     "失去 5 点生命，获得 3 点力量。", "",
     "失去 3 点生命，获得 4 点力量。", "",
     "把烧血直接换成力量，是两条线之间的转换器。"],
    ["力量", "熔火之躯", "MoltenBody", 2, "能力", "稀有", "自己", "",
     "每当你消耗 10 点夜魂，获得 1 点力量。", "",
     "每当你消耗 8 点夜魂，获得 1 点力量。", "",
     "给迸发牌一个长期回报，越烧越强。"],
    ["力量", "力竭之焰", "ExhaustedFlame", 1, "攻击", "罕见", "单体敌人", "",
     "造成 8 点伤害；若生命低于一半，获得 2 点力量。", "",
     "造成 12 点伤害；若生命低于一半，获得 3 点力量。", "",
     "低血时既能打又能长，接烧血流的节奏。"],

    # 夜魂加持
    ["夜魂加持", "焚天斩", "SkyCleave", 1, "攻击", "普通", "单体敌人", "夜魂加持",
     "造成 8 点伤害。", "造成 12 点伤害并抽 1 张牌。",
     "造成 11 点伤害。", "造成 16 点伤害并抽 1 张牌。", "加持版本多给一张牌，不只是数字。"],
    ["夜魂加持", "烬火壁", "EmberWall", 1, "技能", "普通", "自己", "夜魂加持",
     "获得 6 点格挡。", "获得 10 点格挡并获得 3 点夜魂。",
     "获得 9 点格挡。", "获得 14 点格挡并获得 4 点夜魂。", "防御牌也能滚雪球，加持给资源。"],
    ["夜魂加持", "夜巡者", "NightWarden", 1, "能力", "罕见", "自己", "夜魂加持",
     "回合开始时获得 2 点夜魂。", "回合开始时获得 5 点夜魂。",
     "回合开始时获得 3 点夜魂。", "回合开始时获得 7 点夜魂。", "让「保持加持」本身有收益，形成正循环。"],
    ["夜魂加持", "夜魂熔铸", "NightsoulForging", 1, "技能", "罕见", "自己", "夜魂加持",
     "消耗 5 点夜魂，抽 2 张牌。", "抽 2 张牌，不消耗夜魂。",
     "消耗 5 点夜魂，抽 3 张牌。", "抽 3 张牌，不消耗夜魂。", "加持的价值是「免单」，跟别的加持牌区别开。"],
    ["夜魂加持", "双生之火", "TwinFlame", 1, "攻击", "罕见", "单体敌人", "夜魂加持",
     "造成 5 点伤害两次。", "造成 5 点伤害三次。",
     "造成 7 点伤害两次。", "造成 7 点伤害三次。", "多段伤害吃力量加成，和力量流天然契合。"],
    ["夜魂加持", "燎原", "PrairieFire", 2, "攻击", "稀有", "全体敌人", "夜魂加持",
     "对所有敌人造成 12 点伤害。", "对所有敌人造成 12 点伤害，再额外造成等同夜魂值 1/4 的伤害。",
     "对所有敌人造成 16 点伤害。", "对所有敌人造成 16 点伤害，再额外造成等同夜魂值 1/3 的伤害。",
     "加持流的大招，逼玩家在「留着」和「烧掉」之间取舍。"],

    # 驰轮车
    ["驰轮车", "漂移", "Drift", 0, "技能", "普通", "自己", "驰轮车",
     "抽 1 张牌；本回合下一张驰轮车牌费用 -1。", "",
     "抽 2 张牌；本回合下一张驰轮车牌费用 -1。", "", "零费的连招启动器，解决卡手。"],
    ["驰轮车", "排气管", "ExhaustPipe", 1, "技能", "普通", "自己", "驰轮车",
     "将 1 张「燃素」置于抽牌堆顶；本回合下一张攻击牌伤害 +3。", "",
     "将 1 张升级后的「燃素」置于抽牌堆顶；本回合下一张攻击牌伤害 +6。", "",
     "把塞牌和当回合爆发连起来，不用等下回合。"],
    ["驰轮车", "尾焰", "TailFlame", 1, "攻击", "普通", "单体敌人", "驰轮车",
     "造成 7 点伤害；若本回合已打出过驰轮车牌，改为 12 点。", "",
     "造成 10 点伤害；若本回合已打出过驰轮车牌，改为 16 点。", "",
     "奖励「先打别的驰轮车牌」，让排序有意义。"],
    ["驰轮车", "引擎过载", "EngineOverdrive", 2, "能力", "罕见", "自己", "驰轮车",
     "每回合第一次打出驰轮车牌时，获得 1 点能量。", "",
     "每回合前两次打出驰轮车牌时，各获得 1 点能量。", "",
     "驰轮车流的续航，把连招变成费用循环。"],
    ["驰轮车", "车队", "Convoy", 2, "技能", "稀有", "自己", "驰轮车",
     "将 3 张升级后的「燃素」洗入抽牌堆；本回合每打出一张「燃素」额外获得 1 点夜魂。", "",
     "将 4 张升级后的「燃素」洗入抽牌堆；本回合每打出一张「燃素」额外获得 2 点夜魂。", "",
     "一波流：塞满牌库再当回合引爆，驰轮车流的高光时刻。"],

    # 烧血
    ["烧血", "焚魂", "SoulBurn", 1, "攻击", "普通", "单体敌人", "",
     "失去 4 点生命，造成 10 点伤害两次。", "",
     "失去 4 点生命，造成 13 点伤害两次。", "", "自伤换多段，和力量流、加持流都能接。"],
    ["烧血", "余烬求生", "EmberSurvival", 1, "技能", "普通", "自己", "",
     "失去 3 点生命，获得 10 点格挡；若生命低于一半，抽 1 张牌。", "",
     "失去 3 点生命，获得 14 点格挡；若生命低于一半，抽 1 张牌。", "",
     "自伤但给防御，让烧血流不至于被自己打死。"],
    ["烧血", "血之鼓动", "BloodPulse", 1, "能力", "罕见", "自己", "",
     "每当你失去生命，抽 1 张牌；每回合最多触发 1 次。", "",
     "每当你失去生命，抽 1 张牌；每回合最多触发 2 次。", "",
     "把自伤变成过牌引擎，烧血流的核心循环。"],
    ["烧血", "焦土", "ScorchedEarth", 2, "能力", "稀有", "自己", "",
     "回合结束时：失去 5 点生命，对所有敌人造成 8 点伤害。", "",
     "回合结束时：失去 5 点生命，对所有敌人造成 12 点伤害。", "",
     "自伤换持续的群体输出，靠格挡和回血撑着打。"],
    ["烧血", "死境", "DeathsThreshold", 0, "技能", "罕见", "自己", "",
     "若生命低于 30%，获得 2 点能量并抽 2 张牌；否则失去 3 点生命。", "",
     "若生命低于 40%，获得 2 点能量并抽 2 张牌；否则失去 3 点生命。", "",
     "低血的奖励牌，故意把自己逼到线下面。"],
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

for r, row in enumerate(cards, start=3):
    for i, v in enumerate(row, start=1):
        c = ws2.cell(row=r, column=i, value=v)
        c.border = border
        c.font = Font(size=10)
        c.fill = PatternFill("solid", fgColor=STREAM_FILL[row[0]])
        if i in (9, 10, 11, 12, 13):
            c.alignment = Alignment(horizontal="left", vertical="top", wrap_text=True)
        else:
            c.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
    ws2.row_dimensions[r].height = 54

ws2.freeze_panes = "C3"
ws2.auto_filter.ref = f"A2:M{len(cards) + 2}"

wb.save(OUT)
print("saved:", OUT, "cards:", len(cards))
