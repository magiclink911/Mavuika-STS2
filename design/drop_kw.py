import glob, os
from openpyxl import load_workbook
p = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
wb = load_workbook(p); ws = wb["卡牌配置表"]
for r in range(3, ws.max_row+1):
    n = ws.cell(r,2).value
    if n in ("夜巡者", "夜魂熔铸"):
        ws.cell(r,8).value = None
        print("清空关键词:", n)
wb.save(p)
