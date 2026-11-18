import glob, os
tbl = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
from openpyxl import load_workbook
wb = load_workbook(tbl); ws = wb["卡牌配置表"]
for c in range(1, ws.max_column + 1):
    print(c, ws.cell(1, c).value, "|", ws.cell(2, c).value, "|", ws.cell(3, c).value, "|", ws.cell(4, c).value)
