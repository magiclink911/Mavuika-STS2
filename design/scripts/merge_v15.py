import glob, os
from openpyxl import load_workbook
DESIGN = r"E:\桃乐丝1\projects\Mavuika\design"
main = [x for x in glob.glob(os.path.join(DESIGN, "*_v15.xlsx")) if not os.path.basename(x).startswith("~$")][0]
new = [x for x in glob.glob(os.path.join(DESIGN, "*_v15_new.xlsx")) if not os.path.basename(x).startswith("~$")]
wb = load_workbook(main); ws = wb["卡牌配置表"]
n = 0
for r in range(3, ws.max_row+1):
    if ws.cell(r,2).value == "驰轮车冲刺":
        ws.cell(r,9).value = "造成 30 点伤害；你每消耗过 1 张「燃素」，伤害 +4。"
        ws.cell(r,11).value = "造成 36 点伤害；你每消耗过 1 张「燃素」，伤害 +6。"
        n += 1
try:
    wb.save(main)
    print("saved:", os.path.basename(main), "rows:", n)
    for f in new:
        os.remove(f); print("removed:", os.path.basename(f))
except PermissionError:
    print("still locked")
