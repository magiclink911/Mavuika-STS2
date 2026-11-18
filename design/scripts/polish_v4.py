import glob, os, re, collections
from openpyxl import load_workbook
from openpyxl.styles import Font, Alignment, PatternFill

DESIGN = r"E:\桃乐丝1\projects\Mavuika\design"
prop = [x for x in glob.glob(os.path.join(DESIGN, "*提案_v4.xlsx")) if not os.path.basename(x).startswith("~$")][0]
wb = load_workbook(prop); ws = wb["卡牌提案"]

EN = {
 "圣火相传": "SacredFlameLegacy",
 "毫无破绽": "FlawlessGuard",
 "燃素汲取": "FuelDraw",
 "决斗架势": "DuelStance",
 "焰舞": "FlameDance",
 "灰烬的代价": "AshenPrice",
 "纳塔之誓": "NatlanOath",
 "不熄火种": "UnquenchedEmber",
 "燧石突刺": "FlintStrike",
 "黑曜秘典": "ObsidianTome",
}
DESC = {
 "决斗架势": ("意图", "纯粹的大块格挡，加持时更厚，防守回合的常规选择。"),
 "灰烬的代价": ("意图", "长局的续航牌：洗回弃牌堆、回一点生命再抽一大把。"),
 "燃素汲取": ("意图", "廉价的夜魂补充，前期把资源线接起来。"),
 "黑曜秘典": ("意图", "持续往牌库塞攻击牌，牌越打越多。"),
 "焰舞": ("平时", "本回合内每打出 1 张攻击牌，这张牌的费用 -1。获得 10 点格挡与 5 点夜魂。"),
}
for r in range(3, ws.max_row+1):
    n = ws.cell(r,2).value
    if not n: continue
    if not ws.cell(r,3).value and n in EN:
        ws.cell(r,3).value = EN[n]
    if n in DESC:
        col, text = DESC[n]
        c = 13 if col == "意图" else 9
        ws.cell(r,c).value = text
wb.save(prop)
print("提案已补英文与描述")

# 写入配置表
tbl = [x for x in glob.glob(os.path.join(DESIGN, "*_v14.xlsx")) if not os.path.basename(x).startswith("~$")][0]
wb2 = load_workbook(tbl); ws2 = wb2["卡牌配置表"]

def cid(n):
    s = re.sub(r"(?<=[a-z0-9])(?=[A-Z])", "_", n)
    s = re.sub(r"(?<=[A-Z])(?=[A-Z][a-z])", "_", s)
    return s.upper()

cards = []
for r in range(3, ws.max_row+1):
    n = ws.cell(r,2).value
    if not n: continue
    cards.append(dict(name=n, en=ws.cell(r,3).value, cost=ws.cell(r,4).value, type=ws.cell(r,5).value,
                      rar=ws.cell(r,6).value, tgt=ws.cell(r,7).value, kw=ws.cell(r,8).value,
                      base=ws.cell(r,9).value, bless=ws.cell(r,10).value, up=ws.cell(r,11).value,
                      upbless=ws.cell(r,12).value, intent=ws.cell(r,13).value))

free = [r for r in range(4, ws2.max_row+1) if ws2.cell(r,1).value and not ws2.cell(r,2).value]
print("空位:", len(free), "待写:", len(cards))
placed = 0
for c in cards:
    if not free: break
    r = free.pop(0)
    ws2.cell(r,2).value = c["name"]; ws2.cell(r,3).value = c["en"]
    ws2.cell(r,4).value = c["cost"]; ws2.cell(r,5).value = c["type"]
    ws2.cell(r,6).value = c["rar"]; ws2.cell(r,7).value = c["tgt"]
    ws2.cell(r,8).value = c["kw"]; ws2.cell(r,9).value = c["base"]
    ws2.cell(r,10).value = c["bless"]; ws2.cell(r,11).value = c["up"]
    ws2.cell(r,12).value = c["upbless"]; ws2.cell(r,13).value = c["intent"]
    ws2.cell(r,14).value = cid(str(c["en"])) if c["en"] else None
    ws2.cell(r,15).value = "待做"
    for col in range(1,16):
        cell = ws2.cell(r, col)
        cell.fill = PatternFill(fill_type=None)
        cell.font = Font(size=10, name="Consolas" if col == 14 else "Calibri")
        cell.alignment = Alignment(horizontal="left" if col in (9,10,11,12,13) else "center",
                                   vertical="top" if col in (9,10,11,12,13) else "center", wrap_text=True)
    placed += 1
try:
    wb2.save(tbl); out = tbl
except PermissionError:
    out = tbl.replace("_v14", "_v15"); wb2.save(out)
print("写入", placed, "张 ->", os.path.basename(out))
