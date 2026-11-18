# -*- coding: utf-8 -*-
"""生成玛薇卡 mod 的卡牌配置表 v3：纯文字填写，四段效果分开。"""
import os
from openpyxl import Workbook
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
from openpyxl.worksheet.datavalidation import DataValidation
from openpyxl.formatting.rule import CellIsRule
from openpyxl.utils import get_column_letter

OUT_DIR = r"E:\桃乐丝1\projects\Mavuika\design"
os.makedirs(OUT_DIR, exist_ok=True)
OUT = os.path.join(OUT_DIR, "玛薇卡_卡牌配置表_v3.xlsx")

FIRE = "FF7A1A"
DARK = "2B2B2B"
CREAM = "FFF3E0"
EXAMPLE = "FFF8DC"
GRID = "D9D9D9"

thin = Side(style="thin", color=GRID)
border = Border(left=thin, right=thin, top=thin, bottom=thin)

headers = [
    ("编号", 8),
    ("中文名", 13),
    ("英文类名", 19),
    ("费用", 6),
    ("类别", 9),
    ("稀有度", 10),
    ("目标", 12),
    ("关键词", 15),
    ("未升级 · 平时效果", 34),
    ("未升级 · 夜魂加持效果", 34),
    ("升级后 · 平时效果", 34),
    ("升级后 · 夜魂加持效果", 34),
    ("升级改动", 16),
    ("实现备注", 28),
]

rows = [
    ["M001", "打击", "StrikeMavuika", 1, "攻击", "基础", "单体敌人", "夜魂加持",
     "造成 5 点伤害。", "造成 7 点伤害。", "造成 7 点伤害。", "造成 9 点伤害。",
     "伤害 +2，两边同加", "已实现"],
    ["M002", "防御", "DefendMavuika", 1, "技能", "基础", "自己", "夜魂加持",
     "获得 4 点格挡。", "获得 6 点格挡。", "获得 6 点格挡。", "获得 8 点格挡。",
     "格挡 +2，两边同加", "已实现"],
    ["M003", "夜巡", "NightPatrol", 1, "攻击", "基础", "单体敌人", "",
     "造成 6 点伤害，获得 6 点夜魂。", "", "造成 9 点伤害，获得 6 点夜魂。", "",
     "伤害 +3", "已实现"],
    ["M004", "献火", "FireOffering", 0, "技能", "基础", "自己", "消耗",
     "失去 4 点生命，获得 10 点夜魂。", "", "失去 3 点生命，获得 10 点夜魂。", "",
     "失去生命 -1", "已实现"],
]

wb = Workbook()

# ---------------- Sheet 1 ----------------
ws = wb.active
ws.title = "卡牌配置表"
last_col = len(headers)

ws.merge_cells(start_row=1, start_column=1, end_row=1, end_column=last_col)
c = ws.cell(row=1, column=1, value="玛薇卡 Mod · 卡牌配置表 v3　　填完把文件发给桃乐丝，人家照着写代码")
c.font = Font(bold=True, size=14, color="FFFFFF")
c.fill = PatternFill("solid", fgColor=DARK)
c.alignment = Alignment(horizontal="left", vertical="center", indent=1)
ws.row_dimensions[1].height = 30

ws.merge_cells(start_row=2, start_column=1, end_row=2, end_column=last_col)
c = ws.cell(row=2, column=1, value=(
    "只写文字，不用填数字列了。四段效果分开填：未升级平时 / 未升级加持 / 升级后平时 / 升级后加持。"
    "没有加持版本或升级不改的那几格留空。数字直接写在句子里，桃乐丝会自己读出来。"
))
c.font = Font(size=10, color="8A4B08")
c.fill = PatternFill("solid", fgColor=CREAM)
c.alignment = Alignment(horizontal="left", vertical="center", indent=1)
ws.row_dimensions[2].height = 28

for i, (name, width) in enumerate(headers, start=1):
    c = ws.cell(row=3, column=i, value=name)
    c.font = Font(bold=True, size=10, color="FFFFFF")
    c.fill = PatternFill("solid", fgColor=FIRE)
    c.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
    c.border = border
    ws.column_dimensions[get_column_letter(i)].width = width
ws.row_dimensions[3].height = 34

START, END = 4, 160
for r in range(START, END + 1):
    data = rows[r - START] if (r - START) < len(rows) else None
    for i in range(1, last_col + 1):
        cell = ws.cell(row=r, column=i, value=(data[i - 1] if data else None))
        cell.border = border
        cell.font = Font(size=10)
        if i in (9, 10, 11, 12, 13, 14):
            cell.alignment = Alignment(horizontal="left", vertical="top", wrap_text=True)
        else:
            cell.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
        if data:
            cell.fill = PatternFill("solid", fgColor=EXAMPLE)

dvs = [
    (f"D{START}:D{END}", '"0,1,2,3,X"'),
    (f"E{START}:E{END}", '"攻击,技能,能力"'),
    (f"F{START}:F{END}", '"基础,普通,罕见,稀有,先古,联机,衍生物,状态,诅咒"'),
    (f"G{START}:G{END}", '"单体敌人,全体敌人,随机敌人,自己,无目标"'),
]
for rng, formula in dvs:
    dv = DataValidation(type="list", formula1=formula, allow_blank=True, showDropDown=False)
    ws.add_data_validation(dv)
    dv.add(rng)

for value, color in (("稀有", "FFD966"), ("罕见", "BDD7EE"), ("普通", "E2EFDA")):
    ws.conditional_formatting.add(
        f"F{START}:F{END}",
        CellIsRule(operator="equal", formula=[f'"{value}"'], fill=PatternFill("solid", fgColor=color)),
    )

ws.freeze_panes = "D4"
ws.auto_filter.ref = f"A3:{get_column_letter(last_col)}{END}"

# ---------------- Sheet 2: phrase templates ----------------
ws_t = wb.create_sheet("效果写法模板")
tmpl_headers = [("叫什么", 20), ("卡面怎么写", 50), ("说明", 54)]
tmpls = [
    ["消耗全部夜魂", "消耗全部夜魂，每点造成 1 点伤害。", "读当前夜魂、扣光、按扣掉的数量结算。"],
    ["消耗固定夜魂", "消耗 2 点夜魂，抽 1 张牌。", "不够 2 点时这张牌打不出去。"],
    ["失血换夜魂", "失去 3 点生命，获得 8 点夜魂。", "扣血会被「失去生命」相关效果联动。"],
    ["低血才强", "若你的生命低于一半，伤害 +3。", "实时判断当前血量，卡面数字跟着变。"],
    ["加持时额外", "夜魂加持时，额外获得 2 点能量。", "写进「夜魂加持效果」那一格就行。"],
    ["按夜魂层数", "造成等同于「夜魂值 ÷ 10」（向下取整）的伤害。", "动态计算，卡面显示随夜魂变化。"],
    ["叠层越打越疼", "每打出一次这张牌，本场战斗伤害 +2。", "要记录次数。"],
    ["摩托连招", "本回合每打出过 1 张摩托牌，费用 -1。", "挂「摩托」关键词的牌之间自动生效。"],
    ["回合结束扣血", "回合结束时，失去 2 点生命。", "带持续性质的牌，通常做成能力。"],
]
for i, (name, width) in enumerate(tmpl_headers, start=1):
    c = ws_t.cell(row=1, column=i, value=name)
    c.font = Font(bold=True, color="FFFFFF")
    c.fill = PatternFill("solid", fgColor=FIRE)
    c.alignment = Alignment(horizontal="center", vertical="center")
    c.border = border
    ws_t.column_dimensions[get_column_letter(i)].width = width
for r, row in enumerate(tmpls, start=2):
    for i, v in enumerate(row, start=1):
        c = ws_t.cell(row=r, column=i, value=v)
        c.border = border
        c.font = Font(size=10)
        c.alignment = Alignment(horizontal="left", vertical="top", wrap_text=True)
ws_t.freeze_panes = "A2"

# ---------------- Sheet 3: keywords ----------------
ws2 = wb.create_sheet("关键词表")
kw_headers = [("关键词", 16), ("英文/枚举名", 24), ("类型", 16), ("说明", 54), ("状态", 12)]
kw_rows = [
    ["夜魂加持", "NightsoulBlessed", "卡牌关键词（自定义）", "只要拥有夜魂值，便改为触发夜魂加持的效果。夜魂归零自动退出。", "已实现"],
    ["夜魂", "Nightsoul", "资源", "独立资源，上限 100，开战 10、每回合结束 -5。", "已实现"],
    ["消耗", "Exhaust", "卡牌关键词", "打出后本场战斗移除。", "原生"],
    ["虚无", "Ethereal", "卡牌关键词", "回合结束时若还在手牌中则被消耗。", "原生"],
    ["固有", "Innate", "卡牌关键词", "战斗开始时必定在起始手牌中。", "原生"],
    ["保留", "Retain", "卡牌关键词", "回合结束时不弃掉。", "原生"],
    ["摩托", "Motorcycle", "卡牌关键词（自定义）", "机车牌互相连招：本回合打出过摩托牌后，下一张摩托牌费用 -1。待定。", "待做"],
    ["献祭", "Sacrifice", "卡牌关键词（自定义）", "带「失去生命」的牌统一挂这个词，方便做联动。待做。", "待做"],
    ["过热", "Overheat", "状态", "层数越高伤害越高，回合结束减半。待定。", "待做"],
]
for i, (name, width) in enumerate(kw_headers, start=1):
    c = ws2.cell(row=1, column=i, value=name)
    c.font = Font(bold=True, color="FFFFFF")
    c.fill = PatternFill("solid", fgColor=FIRE)
    c.alignment = Alignment(horizontal="center", vertical="center")
    c.border = border
    ws2.column_dimensions[get_column_letter(i)].width = width
for r, row in enumerate(kw_rows, start=2):
    for i, v in enumerate(row, start=1):
        c = ws2.cell(row=r, column=i, value=v)
        c.border = border
        c.font = Font(size=10)
        c.alignment = Alignment(horizontal="left" if i == 4 else "center",
                                vertical="center", wrap_text=True)
ws2.freeze_panes = "A2"

# ---------------- Sheet 4: rules ----------------
ws3 = wb.create_sheet("填写规则")
rules = [
    ("列", "怎么填", "注意事项"),
    ("编号", "M001 起顺延", "不要重复；代码文件名会带它"),
    ("中文名", "卡面显示的中文名", "2-4 字，原神味道"),
    ("英文类名", "英文 PascalCase，如 FlameRider", "只有字母，不能空格下划线，不能重名"),
    ("费用", "0 / 1 / 2 / 3 / X", "下拉选"),
    ("类别", "攻击 / 技能 / 能力", "能力＝打出后留场的持续效果"),
    ("稀有度", "基础 / 普通 / 罕见 / 稀有 / 先古 / 联机 / 衍生物 / 状态 / 诅咒", "标准池 20 普通、35 罕见、25 稀有"),
    ("目标", "单体敌人 / 全体敌人 / 随机敌人 / 自己 / 无目标", "纯增益或纯资源牌填「无目标」"),
    ("关键词", "见「关键词表」，多个用「、」", "要加持版本就填「夜魂加持」"),
    ("未升级 · 平时效果", "没夜魂时玩家看到的那句", "照卡面写，数字直接写进去：造成 5 点伤害。"),
    ("未升级 · 夜魂加持效果", "有夜魂时第二行显示什么", "写成「造成 7 点伤害。」这一句；没有加持版本就留空"),
    ("升级后 · 平时效果", "升级之后卡面变成什么", "同样只写那一句，数字直接写"),
    ("升级后 · 夜魂加持效果", "升级后加持那一行", "没有就留空"),
    ("升级改动", "一句话说升级改了什么", "例：伤害 +2、费用 -1、改为全体。只是给人看的备注"),
    ("实现备注", "特殊判定、跨回合记录写这里", "用大白话，例：每打出一张摩托牌叠一层过热"),
]
for r, row in enumerate(rules, start=1):
    for i, v in enumerate(row, start=1):
        c = ws3.cell(row=r, column=i, value=v)
        c.border = border
        c.font = Font(bold=(r == 1), size=10, color="FFFFFF" if r == 1 else "000000")
        if r == 1:
            c.fill = PatternFill("solid", fgColor=FIRE)
            c.alignment = Alignment(horizontal="center", vertical="center")
        else:
            c.alignment = Alignment(horizontal="left", vertical="top", wrap_text=True)
for col, w in zip("ABC", (22, 38, 60)):
    ws3.column_dimensions[col].width = w
ws3.freeze_panes = "A2"

# ---------------- Sheet 5: progress ----------------
ws4 = wb.create_sheet("进度统计")
for i, name in enumerate(["稀有度", "目标张数", "已填张数", "还差"], start=1):
    c = ws4.cell(row=1, column=i, value=name)
    c.font = Font(bold=True, color="FFFFFF")
    c.fill = PatternFill("solid", fgColor=FIRE)
    c.alignment = Alignment(horizontal="center", vertical="center")
    c.border = border

plan = [("基础", 10), ("普通", 20), ("罕见", 35), ("稀有", 25), ("先古", 2), ("联机", 5)]
for r, (rarity, target) in enumerate(plan, start=2):
    ws4.cell(row=r, column=1, value=rarity)
    ws4.cell(row=r, column=2, value=target)
    ws4.cell(row=r, column=3, value=f"=COUNTIF('卡牌配置表'!$F${START}:$F${END},A{r})")
    ws4.cell(row=r, column=4, value=f"=B{r}-C{r}")
    for i in range(1, 5):
        cell = ws4.cell(row=r, column=i)
        cell.border = border
        cell.alignment = Alignment(horizontal="center", vertical="center")

total_row = len(plan) + 2
ws4.cell(row=total_row, column=1, value="合计")
ws4.cell(row=total_row, column=2, value=f"=SUM(B2:B{total_row-1})")
ws4.cell(row=total_row, column=3, value=f"=SUM(C2:C{total_row-1})")
ws4.cell(row=total_row, column=4, value=f"=SUM(D2:D{total_row-1})")
for i in range(1, 5):
    cell = ws4.cell(row=total_row, column=i)
    cell.font = Font(bold=True)
    cell.border = border
    cell.alignment = Alignment(horizontal="center", vertical="center")

for col, w in zip("ABCD", (14, 14, 14, 12)):
    ws4.column_dimensions[col].width = w

wb.save(OUT)
print("saved:", OUT)
print("sheets:", wb.sheetnames)
