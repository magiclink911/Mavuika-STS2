# -*- coding: utf-8 -*-
"""玛薇卡多人专属牌提案 v1：官方分布对照表 + 旧牌重做与新牌提案（含苦花主人批注栏）。"""
from openpyxl import Workbook, load_workbook
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
from openpyxl.utils import get_column_letter

V15_PATH = r"E:\桃乐丝1\projects\Mavuika\design\玛薇卡_卡牌配置表_v15.xlsx"
OUT_PATH = r"E:\桃乐丝1\projects\Mavuika\design\玛薇卡_多人牌提案_v1.xlsx"
ALT_PATH = r"E:\桃乐丝1\projects\Mavuika\design\玛薇卡_多人牌提案_v1_新.xlsx"

HEADER_BG = "C62828"
SUB_BG = "FFEBEE"
GRID = "E5B8B8"
NOTE_HEAD_BG = "F9A825"
NOTE_CELL_BG = "FFFDE7"

GROUP_FILL = {
    "1·旧牌重做（罕见）": "FFF3E0",
    "2·新增罕见牌": "E8F5E9",
    "3·新增稀有牌": "E3F2FD",
    "4·旧牌重做（稀有能力）": "F3E5F5",
    "5·可选替换位（攻击）": "FCE4EC",
}

thin = Side(style="thin", color=GRID)
border = Border(left=thin, right=thin, top=thin, bottom=thin)

v15_wb = load_workbook(V15_PATH, data_only=True)
v15_ws = v15_wb["卡牌配置表"]
v15_map = {}
for r in range(3, v15_ws.max_row + 1):
    cid = v15_ws.cell(r, 1).value
    if cid:
        v15_map[str(cid).strip()] = {
            "name": v15_ws.cell(r, 2).value,
            "cls": v15_ws.cell(r, 3).value,
            "cost": v15_ws.cell(r, 4).value,
            "type": v15_ws.cell(r, 5).value,
            "rarity": v15_ws.cell(r, 6).value,
            "target": v15_ws.cell(r, 7).value,
            "kw": v15_ws.cell(r, 8).value or "",
            "base": v15_ws.cell(r, 9).value or "",
            "blessed": v15_ws.cell(r, 10).value or "",
            "upg": v15_ws.cell(r, 11).value or "",
        }


def old_desc(cid: str, fallback: str) -> str:
    if cid not in v15_map:
        return fallback
    d = v15_map[cid]
    parts = [f"【{d.get('cost')}费/{d.get('rarity')}/{d.get('type')}/{d.get('kw') or '无词条'}】", f"未升级：{d.get('base')}"]
    if d.get("blessed"):
        parts.append(f"加持：{d.get('blessed')}")
    parts.append(f"升级：{d.get('upg')}")
    return "\n".join(parts)


wb = Workbook()

# =========================================================
# Sheet 1: 官方分布与设计思路
# =========================================================
ws1 = wb.active
ws1.title = "官方分布与设计思路"
ws1.merge_cells("A1:E1")
t1 = ws1["A1"]
t1.value = "玛薇卡多人专属牌提案 v1 · 官方五角色分布对照与设计目标"
t1.font = Font(bold=True, size=14, color="FFFFFF")
t1.fill = PatternFill("solid", fgColor=HEADER_BG)
t1.alignment = Alignment(horizontal="left", vertical="center", indent=1)
ws1.row_dimensions[1].height = 34

ref_headers = ["角色 / 卡池", "多人张数", "稀有度分布", "类别分布", "官方具体卡牌（费用 / 稀有度 / 类别）"]
for col_idx, h in enumerate(ref_headers, start=1):
    c = ws1.cell(row=3, column=col_idx, value=h)
    c.font = Font(bold=True, size=11, color="7F0000")
    c.fill = PatternFill("solid", fgColor=SUB_BG)
    c.border = border
    c.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
ws1.row_dimensions[3].height = 28

ref_rows = [
    ("铁甲战士", 5, "3 罕见 + 2 稀有", "2 攻击 + 2 技能 + 1 能力",
     "罕见：炽焰（2技）、恶魔护盾（0技）、群情激愤（0攻）\n稀有：午夜（12攻）、肉盾（1能）"),
    ("静默猎手", 5, "3 罕见 + 2 稀有", "0 攻击 + 4 技能 + 1 能力",
     "罕见：刀刃交响曲（2技）、调制（0技）、消影（0技）\n稀有：夹击（2技）、鬼祟（2能）"),
    ("故障机器人", 5, "3 罕见 + 2 稀有", "0 攻击 + 4 技能 + 1 能力",
     "罕见：能量涌动（1技）、休眠（2技）、引火（1技）\n稀有：模仿学习（1技）、一心化万（1能）"),
    ("摄政王", 5, "3 罕见 + 2 稀有", "0 攻击 + 4 技能 + 1 能力",
     "罕见：群星荟萃（0技）、慷慨捐助（0技）、筹划（1技）\n稀有：指导（1技）、锤子时间（2能）"),
    ("死灵之缚", 5, "3 罕见 + 2 稀有", "0 攻击 + 3 技能 + 2 能力",
     "罕见：骸骨军团（2技）、幽冥之界（2技）、灵魂绑定（1能）\n稀有：彼岸一瞥（1技）、不谐合曲（2能）"),
    ("（附）无色牌池", 12, "8 罕见 + 4 稀有", "4 攻击 + 7 技能 + 1 能力",
     "罕见：相信着你、协同配合、群起攻之、抱团、拦截、托举、双打组合、魔球\n稀有：希望灯塔（能）、击倒（攻）、拟态（技）、集结（技）"),
]

for idx, row in enumerate(ref_rows, start=4):
    fill = PatternFill("solid", fgColor="FFF8E1" if idx == 9 else ("FAFAFA" if idx % 2 == 0 else "FFFFFF"))
    for col_idx, val in enumerate(row, start=1):
        c = ws1.cell(row=idx, column=col_idx, value=val)
        c.border = border
        c.fill = fill
        c.font = Font(size=10, bold=(col_idx == 1))
        c.alignment = Alignment(
            horizontal="left" if col_idx == 5 else "center",
            vertical="center",
            wrap_text=True,
        )
    ws1.row_dimensions[idx].height = 42

# 下半部分：设计原则说明
ws1.merge_cells("A11:E11")
s_hdr = ws1["A11"]
s_hdr.value = "玛薇卡 5 张多人牌设计思路（严格对标官方 3 罕见 + 2 稀有）"
s_hdr.font = Font(bold=True, size=11, color="7F0000")
s_hdr.fill = PatternFill("solid", fgColor=SUB_BG)
s_hdr.alignment = Alignment(horizontal="left", vertical="center", indent=1)
ws1.row_dimensions[11].height = 28

notes_rows = [
    ("对齐官方配比", "5 角色官方多人牌清一色为【3 罕见 + 2 稀有】，0 普通牌，且每人至少 1 张【稀有能力牌】。本次主推方案按 4 技能 + 1 能力（对标静默/机器/摄政王模板）排布，并额外附 1 张可选攻击牌【并肩驰骋】备用。"),
    ("旧牌调整①：炎花献礼", "从稀有下调到罕见位：直接往每名队友手牌添加 1(2) 张「燃素」并每张反哺自身 5 点夜魂，节奏远快于旧版洗抽牌堆，队友当回合就能 0 费抽牌回血。"),
    ("旧牌调整②：领袖的觉悟", "由稀有技能重做为【稀有能力牌】（对标原神 4 命光环）：夜魂加持下全队攻击增伤 30%，队友出攻击牌帮火神充 5 夜魂，改掉旧版永久滚雪球力敏过强且不联动夜魂的问题。"),
    ("新增 3 张思路", "【焚曜之环】（后台火伤协同 + 回夜魂）、【夜魂传递】（保队友护盾 + 迸发传能抽牌）、【燃火同征】（大招战意清空全夜魂群拐，顺带触发退出夜魂加持）。"),
]
for idx, (k, v) in enumerate(notes_rows, start=12):
    ws1.merge_cells(start_row=idx, start_column=2, end_row=idx, end_column=5)
    ck = ws1.cell(row=idx, column=1, value=k)
    ck.font = Font(bold=True, size=10)
    ck.fill = PatternFill("solid", fgColor="FFF3E0")
    ck.border = border
    ck.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
    for col_idx in range(2, 6):
        cv = ws1.cell(row=idx, column=col_idx)
        cv.border = border
        cv.fill = PatternFill("solid", fgColor="FFFFFF")
    ws1.cell(row=idx, column=2, value=v).font = Font(size=10)
    ws1.cell(row=idx, column=2).alignment = Alignment(horizontal="left", vertical="center", wrap_text=True)
    ws1.row_dimensions[idx].height = 38

w1 = [22, 12, 20, 26, 56]
for c_idx, width in enumerate(w1, start=1):
    ws1.column_dimensions[get_column_letter(c_idx)].width = width


# =========================================================
# Sheet 2: 多人牌改造与新增提案
# =========================================================
ws2 = wb.create_sheet("多人牌改造与新增提案")
ws2.merge_cells("A1:N1")
t2 = ws2["A1"]
t2.value = "玛薇卡多人专属牌 · 改造与新增提案表 v1（第 1~5 行为标准 5 张方案，第 6 行为攻击牌备选替换）"
t2.font = Font(bold=True, size=14, color="FFFFFF")
t2.fill = PatternFill("solid", fgColor=HEADER_BG)
t2.alignment = Alignment(horizontal="left", vertical="center", indent=1)
ws2.row_dimensions[1].height = 34

headers = [
    "编号",
    "分组",
    "中文名",
    "英文类名",
    "费用(调整)",
    "类别",
    "稀有度(调整)",
    "目标",
    "当前 v15 旧效果（供对比）",
    "新关键词",
    "提案 · 未升级效果",
    "提案 · 升级后效果",
    "设计意图与原神出处",
    "苦花主人批注（请在此填写）",
]
for col_idx, h in enumerate(headers, start=1):
    c = ws2.cell(row=2, column=col_idx, value=h)
    is_note_col = (col_idx == 14)
    c.font = Font(bold=True, size=10, color="3E2723" if is_note_col else "7F0000")
    c.fill = PatternFill("solid", fgColor=NOTE_HEAD_BG if is_note_col else SUB_BG)
    c.border = border
    c.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
ws2.row_dimensions[2].height = 30

widths2 = [11, 20, 13, 21, 11, 12, 14, 11, 34, 13, 38, 40, 34, 36]
for c_idx, width in enumerate(widths2, start=1):
    ws2.column_dimensions[get_column_letter(c_idx)].width = width

proposals = [
    (
        "M089",
        "1·旧牌重做（罕见）",
        "炎花献礼",
        "BlossomOffering",
        "1",
        "技能",
        "罕见（原稀有）",
        "所有队友",
        old_desc("M089", "（未查到旧记录）"),
        "消耗",
        "将 1 张「燃素」添加到每名队友的手牌；每添加 1 张，获得 5 点夜魂。",
        "将 2 张「燃素」添加到每名队友的手牌；每添加 1 张，获得 5 点夜魂。",
        "【原神固有天赋·炎花献礼】从稀有降到罕见槽，由慢速洗入抽牌堆改为直接塞入手牌并按人头给夜魂，队友当场 0 费过牌回血、玛薇卡立刻充能。",
    ),
    (
        "M093(新)",
        "2·新增罕见牌",
        "焚曜之环",
        "RingOfSearingRadiance",
        "1",
        "技能",
        "罕见",
        "任意队友",
        "（本次新增卡牌）",
        "无",
        "选择一名队友。本回合中，该队友每打出一张攻击牌，对所有敌人造成 6 点伤害并获得 5 点夜魂。",
        "选择一名队友。本回合中，该队友每打出一张攻击牌，对所有敌人造成 9 点伤害并获得 5 点夜魂。",
        "【原神元素战技·点按】后台协同火焰伤害！对标静默「调制」与死灵「幽冥之界」，挂给高频输出队友实现全屏追击并猛攒夜魂。",
    ),
    (
        "M094(新)",
        "2·新增罕见牌",
        "夜魂传递",
        "NightsoulTransmission",
        "1",
        "技能",
        "罕见",
        "任意队友",
        "（本次新增卡牌）",
        "迸发",
        "给予一名队友 10 点格挡。迸发 10 点夜魂：该队友获得 1 点能量并抽 2 张牌。",
        "给予一名队友 14 点格挡。迸发 10 点夜魂：该队友获得 1 点能量并抽 2 张牌。（备选：保持 10 格挡、耗能变为 0）",
        "【原神纳塔·夜魂传递】把自己的夜魂接力传给队友：保底护盾，有 10 夜魂即可触发精准接力充能抽牌（也可恰好卡 10 魂退出夜魂加持）。",
    ),
    (
        "M095(新)",
        "3·新增稀有牌",
        "燃火同征",
        "BlazingMarch",
        "1",
        "技能",
        "稀有",
        "所有队友",
        "（本次新增卡牌）",
        "消耗、迸发",
        "迸发全部夜魂：每消耗 5 点夜魂，使所有其他队友本回合获得 2 点临时力量与 3 点格挡；若消耗至少 20 点夜魂，所有其他队友额外获得 1 点能量。",
        "迸发全部夜魂：每消耗 5 点夜魂，使所有其他队友本回合获得 3 点临时力量与 4 点格挡；若消耗至少 20 点夜魂，所有其他队友额外获得 1 点能量。",
        "【原神大招·战意倾泻】消耗全部夜魂换全队集体爆发，同时触发玛薇卡自身「退出夜魂加持」熄燃联动，避免旧版永久力敏过强。",
    ),
    (
        "M090",
        "4·旧牌重做（稀有能力）",
        "领袖的觉悟",
        "LeaderAwakening",
        "2（升1）",
        "能力（原技能）",
        "稀有",
        "自己",
        old_desc("M090", "（未查到旧记录）"),
        "夜魂加持",
        "当你处于夜魂加持时，其他队友的攻击伤害提高 30%；每当其他队友打出一张攻击牌时，你获得 5 点夜魂。",
        "耗能变为 1。（备选：保持 2 费，攻击伤害提高至 40%）",
        "【原神4命·领袖的觉悟】补齐官方五角色人手一张的「稀有能力牌」定位！队友出攻击牌帮火神充夜魂 ↔ 火神保持加持为全队永续增伤。",
    ),
    (
        "备选替换",
        "5·可选替换位（攻击）",
        "并肩驰骋",
        "RideTogether",
        "1",
        "攻击",
        "罕见",
        "单体敌人",
        "（可选替换 M094 夜魂传递，组成 1攻+3技+1能）",
        "驰轮车",
        "造成 12 点伤害；本回合其他队友每打出过一张攻击牌，额外造成 3 点伤害。打出后使随机一名队友手牌中耗能最高的一张牌本回合耗能减少 1。",
        "造成 16 点伤害；本回合其他队友每打出过一张攻击牌，额外造成 4 点伤害。打出后使随机一名队友手牌中耗能最高的一张牌本回合耗能减少 1。",
        "若希望把【驰轮车】机制接入联机或对标铁甲战士保留 1 张联机攻击牌，可用此牌替换 M094 夜魂传递。",
    ),
]

for row_idx, row in enumerate(proposals, start=3):
    grp = row[1]
    fill = PatternFill("solid", fgColor=GROUP_FILL[grp])
    vals = list(row) + [""]
    for col_idx, val in enumerate(vals, start=1):
        c = ws2.cell(row=row_idx, column=col_idx, value=val)
        c.border = border
        c.fill = PatternFill("solid", fgColor=NOTE_CELL_BG) if col_idx == 14 else fill
        c.font = Font(size=10, bold=(col_idx in (1, 3)))
        is_long = col_idx in (9, 11, 12, 13, 14)
        c.alignment = Alignment(
            horizontal="left" if is_long else "center",
            vertical="top" if is_long else "center",
            wrap_text=True,
        )
    ws2.row_dimensions[row_idx].height = 88

ws2.freeze_panes = "D3"

try:
    wb.save(OUT_PATH)
    print("Saved:", OUT_PATH, "rows:", len(proposals))
except PermissionError:
    wb.save(ALT_PATH)
    print("Saved fallback (original locked):", ALT_PATH, "rows:", len(proposals))
