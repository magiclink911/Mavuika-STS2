import glob, os, re
from openpyxl import load_workbook
tbl = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
wb = load_workbook(tbl); ws = wb["卡牌配置表"]
n = 0
for r in range(3, ws.max_row + 1):
    for col in (9, 10, 11, 12):
        cell = ws.cell(r, col)
        if not isinstance(cell.value, str):
            continue
        v = re.sub(r"\[/?\w+\]", "", cell.value)
        v = v.replace("\n", "；").replace("  ", " ").strip()
        v = re.sub(r"；+", "；", v)
        if v != cell.value:
            cell.value = v
            n += 1
wb.save(tbl)
print("清理单元格:", n)
