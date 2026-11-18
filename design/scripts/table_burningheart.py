import glob, os
from openpyxl import load_workbook
tbl = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
wb = load_workbook(tbl); ws = wb["卡牌配置表"]
for r in range(3, ws.max_row + 1):
    if ws.cell(r, 2).value == "焚心":
        cur = str(ws.cell(r, 9).value or "")
        if "力量" not in cur:
            ws.cell(r, 9).value = cur.rstrip("。") + "（可以被力量影响）。"
        print(ws.cell(r, 9).value)
        break
wb.save(tbl)
