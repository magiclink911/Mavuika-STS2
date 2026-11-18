# -*- coding: utf-8 -*-
"""把提案里的 20 张牌填进配置表 v9 的占位行，输出 v10。"""
import glob
import os
import re

from openpyxl import load_workbook
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side

DESIGN = r"E:\桃乐丝1\projects\Mavuika\design"
SRC = glob.glob(os.path.join(DESIGN, "*卡牌配置表_v9.xlsx"))[0]
PROP = glob.glob(os.path.join(DESIGN, "*提案_v1.xlsx"))[0]
DST = os.path.join(DESIGN, "玛薇卡_卡牌配置表_v10.xlsx")


def to_cid(name: str) -> str:
    s = re.sub(r"(?<=[a-z0-9])(?=[A-Z])", "_", name)
    s = re.sub(r"(?<=[A-Z])(?=[A-Z][a-z])", "_", s)
    return s.upper()


# 1. 读提案
wb_p = load_workbook(PROP)
ws_p = wb_p["卡牌提案"]
cards = []
for r in range(3, ws_p.max_row + 1):
    cn = ws_p.cell(r, 2).value
    if not cn:
        continue
    cards.append({
        "流派": ws_p.cell(r, 1).value,
        "中文名": cn,
        "英文类名": ws_p.cell(r, 3).value,
        "费用": ws_p.cell(r, 4).value,
        "类别": ws_p.cell(r, 5).value,
        "稀有度": ws_p.cell(r, 6).value,
        "目标": ws_p.cell(r, 7).value,
        "关键词": ws_p.cell(r, 8).value,
        "平时": ws_p.cell(r, 9).value,
        "加持": ws_p.cell(r, 10).value,
        "升级平时": ws_p.cell(r, 11).value,
        "升级加持": ws_p.cell(r, 12).value,
        "意图": ws_p.cell(r, 13).value,
    })
print("proposal cards:", len(cards))

# 2. 读配置表
wb = load_workbook(SRC)
ws = wb["卡牌配置表"]
COL_EN, COL_COST, COL_TYPE, COL_RAR, COL_TARGET, COL_KW = 3, 4, 5, 6, 7, 8
COL_BASE, COL_BLESS, COL_UP, COL_UPBLESS, COL_NOTE, COL_CID = 9, 10, 11, 12, 13, 14

placeholders = {r: ws.cell(r, COL_RAR).value for r in range(4, ws.max_row + 1)
                if ws.cell(r, 1).value and not ws.cell(r, 2).value}
by_rarity = {}
for r, rar in placeholders.items():
    by_rarity.setdefault(rar, []).append(r)
for v in by_rarity.values():
    v.sort()

tokens = [c for c in cards if c["稀有度"] == "衍生物"]
pool_cards = [c for c in cards if c["稀有度"] != "衍生物"]

order = {"普通": 0, "罕见": 1, "稀有": 2, "先古": 3}
pool_cards.sort(key=lambda c: order.get(c["稀有度"], 9))

used, failed = [], []
for card in pool_cards:
    slots = by_rarity.get(card["稀有度"], [])
    if not slots:
        failed.append(card["中文名"])
        continue
    r = slots.pop(0)
    ws.cell(r, 2).value = card["中文名"]
    ws.cell(r, COL_EN).value = card["英文类名"]
    ws.cell(r, COL_COST).value = card["费用"]
    ws.cell(r, COL_TYPE).value = card["类别"]
    ws.cell(r, COL_RAR).value = card["稀有度"]
    ws.cell(r, COL_TARGET).value = card["目标"]
    ws.cell(r, COL_KW).value = card["关键词"]
    ws.cell(r, COL_BASE).value = card["平时"]
    ws.cell(r, COL_BLESS).value = card["加持"]
    ws.cell(r, COL_UP).value = card["升级平时"]
    ws.cell(r, COL_UPBLESS).value = card["升级加持"]
    ws.cell(r, COL_NOTE).value = f"{card['流派']}｜{card['意图'] or ''}".strip("｜")
    ws.cell(r, COL_CID).value = to_cid(str(card["英文类名"])) if card["英文类名"] else None
    for c in range(1, ws.max_column + 1):
        cell = ws.cell(r, c)
        cell.fill = PatternFill(fill_type=None)
        cell.font = Font(size=10, name="Consolas" if c == COL_CID else "Calibri")
        if c in (9, 10, 11, 12, 13):
            cell.alignment = Alignment(horizontal="left", vertical="top", wrap_text=True)
        else:
            cell.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
    used.append(card["中文名"])

# 3. 衍生物单独追加
row = max(placeholders) + 1 if placeholders else ws.max_row + 1
for card in tokens:
    thin = Side(style="thin", color="D9D9D9")
    edge = Border(left=thin, right=thin, top=thin, bottom=thin)
    for c in range(1, ws.max_column + 1):
        cell = ws.cell(row, c)
        cell.border = edge
        cell.font = Font(size=10, name="Consolas" if c == COL_CID else "Calibri")
    ws.cell(row, 1).value = "T001"
    ws.cell(row, 2).value = card["中文名"]
    ws.cell(row, COL_EN).value = card["英文类名"]
    ws.cell(row, COL_COST).value = card["费用"]
    ws.cell(row, COL_TYPE).value = card["类别"]
    ws.cell(row, COL_RAR).value = "衍生物"
    ws.cell(row, COL_TARGET).value = card["目标"]
    ws.cell(row, COL_KW).value = card["关键词"]
    ws.cell(row, COL_BASE).value = card["平时"]
    ws.cell(row, COL_BLESS).value = card["加持"]
    ws.cell(row, COL_UP).value = card["升级平时"]
    ws.cell(row, COL_UPBLESS).value = card["升级加持"]
    ws.cell(row, COL_NOTE).value = f"{card['流派']}｜{card['意图'] or ''}".strip("｜")
    ws.cell(row, COL_CID).value = to_cid(str(card["英文类名"])) if card["英文类名"] else None
    row += 1
    used.append(card["中文名"])

wb.save(DST)
print("filled:", len(used))
print("failed:", failed)
print("saved:", DST)
