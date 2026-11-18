# -*- coding: utf-8 -*-
"""把提案 v2（主人改过的 20 张）并进配置表 v12，输出 v13。"""
import glob
import os
import re

from openpyxl import load_workbook
from openpyxl.styles import Font, PatternFill, Alignment

DESIGN = r"E:\桃乐丝1\projects\Mavuika\design"
def latest(pat):
    return [p for p in glob.glob(os.path.join(DESIGN, pat)) if not os.path.basename(p).startswith("~$")][0]

SRC = latest("*卡牌配置表_v12.xlsx")
PROP = latest("*提案_v2.xlsx")
DST = os.path.join(DESIGN, "玛薇卡_卡牌配置表_v13.xlsx")

EN = {
    "黑曜之力": "ObsidianMight", "百炼之躯": "TemperedBody", "熔火": "MoltenFlame",
    "争斗之焰": "StrifeFlame", "神名解放": "GodNameRelease", "火墙": "FireWall",
    "古名解放": "AncientNameRelease", "要加速了！": "SpeedUp", "暴力摩托": "MotorViolence",
    "黑曜鼓动": "ObsidianPulse", "焦土": "ScorchedEarth",
}

def cid(n):
    s = re.sub(r"(?<=[a-z0-9])(?=[A-Z])", "_", n)
    s = re.sub(r"(?<=[A-Z])(?=[A-Z][a-z])", "_", s)
    return s.upper()

ws_p = load_workbook(PROP)["卡牌提案"]
cards = []
for r in range(3, ws_p.max_row + 1):
    n = ws_p.cell(r, 2).value
    if not n:
        continue
    cards.append({
        "流派": ws_p.cell(r, 1).value or "",
        "中文名": n,
        "英文类名": ws_p.cell(r, 3).value or EN.get(n),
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

wb = load_workbook(SRC)
ws = wb["卡牌配置表"]
COL = dict(en=3, cost=4, type=5, rar=6, target=7, kw=8, base=9, bless=10, up=11, upbless=12, note=13, cid=14)

slots = {}
for r in range(4, ws.max_row + 1):
    if ws.cell(r, 1).value and not ws.cell(r, 2).value:
        slots.setdefault(ws.cell(r, COL["rar"]).value, []).append(r)
for v in slots.values():
    v.sort()

filled, overflow = [], []
for card in cards:
    pool = slots.get(card["稀有度"])
    if not pool:
        for key, lst in slots.items():
            if lst:
                pool = lst
                break
    if not pool:
        overflow.append(card["中文名"])
        continue
    r = pool.pop(0)
    ws.cell(r, 2).value = card["中文名"]
    ws.cell(r, COL["en"]).value = card["英文类名"]
    ws.cell(r, COL["cost"]).value = card["费用"]
    ws.cell(r, COL["type"]).value = card["类别"]
    ws.cell(r, COL["rar"]).value = card["稀有度"]
    ws.cell(r, COL["target"]).value = card["目标"]
    ws.cell(r, COL["kw"]).value = card["关键词"]
    ws.cell(r, COL["base"]).value = card["平时"]
    ws.cell(r, COL["bless"]).value = card["加持"]
    ws.cell(r, COL["up"]).value = card["升级平时"]
    ws.cell(r, COL["upbless"]).value = card["升级加持"]
    ws.cell(r, COL["note"]).value = f"{card['流派']}｜{card['意图'] or ''}".strip("｜")
    ws.cell(r, COL["cid"]).value = cid(str(card["英文类名"])) if card["英文类名"] else None
    for c in range(1, ws.max_column + 1):
        cell = ws.cell(r, c)
        cell.fill = PatternFill(fill_type=None)
        cell.font = Font(size=10, name="Consolas" if c == COL["cid"] else "Calibri")
        cell.alignment = Alignment(horizontal="left" if c in (9,10,11,12,13) else "center",
                                   vertical="top" if c in (9,10,11,12,13) else "center", wrap_text=True)
    filled.append(f"{ws.cell(r,1).value} {card['中文名']}")

wb.save(DST)
print("filled:", len(filled))
print("\n".join(filled))
if overflow:
    print("overflow:", overflow)
print("saved:", DST)
