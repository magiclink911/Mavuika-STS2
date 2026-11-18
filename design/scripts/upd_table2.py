import glob, os, shutil
from openpyxl import load_workbook
p = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
wb = load_workbook(p); ws = wb["卡牌配置表"]
n = 0
for r in range(3, ws.max_row+1):
    if ws.cell(r,2).value == "驰轮车冲刺":
        ws.cell(r,9).value = "造成 30 点伤害；你每消耗过 1 张「燃素」，伤害 +4。"
        ws.cell(r,11).value = "造成 36 点伤害；你每消耗过 1 张「燃素」，伤害 +6。"
        n += 1
try:
    wb.save(p); print("saved in place, rows:", n)
except PermissionError:
    alt = p.replace("_v15","_v15_new")
    wb.save(alt); print("locked, saved as:", os.path.basename(alt))
