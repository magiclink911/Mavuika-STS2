import glob, os
from openpyxl import load_workbook
p = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
wb = load_workbook(p); ws = wb["卡牌配置表"]
fix = {
 "驰轮车冲刺": ("造成 30 点伤害；你每消耗过 1 张「燃素」，伤害 +4。", "造成 36 点伤害；你每消耗过 1 张「燃素」，伤害 +6。"),
}
n = 0
for r in range(3, ws.max_row+1):
    name = ws.cell(r,2).value
    if name in fix:
        base, up = fix[name]
        ws.cell(r,9).value = base
        ws.cell(r,11).value = up
        n += 1
        print("updated", name)
wb.save(p)
print("rows:", n)
