import glob, os
from openpyxl import load_workbook
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side

p = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
wb = load_workbook(p); ws = wb["卡牌配置表"]

for rng in list(ws.merged_cells.ranges):
    if rng.min_row == 1 and rng.min_col != 1:
        ws.unmerge_cells(str(rng))

HEAD = ["编号","中文名","英文类名","费用","类别","稀有度","目标","关键词",
        "未升级 · 平时效果","未升级 · 夜魂加持效果","升级后 · 平时效果","升级后 · 夜魂加持效果",
        "实现备注","控制台ID","状态","多人"]
thin = Side(style="thin", color="D9D2C5")
border = Border(left=thin, right=thin, top=thin, bottom=thin)
for i, h in enumerate(HEAD, start=1):
    c = ws.cell(2, i, h)
    c.font = Font(bold=True, size=10, color="FFFFFF")
    c.fill = PatternFill("solid", fgColor="F48C06")
    c.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
    c.border = border

# 两张牌的数值
for r in range(3, ws.max_row+1):
    name = ws.cell(r,2).value
    if name == "驰轮车冲刺":
        ws.cell(r,9).value = "造成 24 点伤害；你每消耗过 1 张「燃素」，伤害 +4。"
        ws.cell(r,11).value = "造成 24 点伤害；你每消耗过 1 张「燃素」，伤害 +6。"
        print("charge updated")
    if name == "沟通地脉":
        ws.cell(r,9).value = "每当你累计获得 30 点夜魂，获得 2 点能量并抽 2 张牌。"
        ws.cell(r,11).value = "该卡牌费用 -1。"
        print("leyline updated")

wb.save(p)
print("merged:", [str(x) for x in ws.merged_cells.ranges])
