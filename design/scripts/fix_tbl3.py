import glob, os
from openpyxl import load_workbook
p = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
wb = load_workbook(p); ws = wb["卡牌配置表"]
for rng in list(ws.merged_cells.ranges):
    if rng.min_row == 1 and rng.max_col != 16:
        ws.unmerge_cells(str(rng)); print("unmerged", rng)
wb.save(p)
print("merged:", [str(x) for x in ws.merged_cells.ranges])
