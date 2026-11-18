import glob, os
from openpyxl import load_workbook
tbl = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
wb = load_workbook(tbl); ws = wb["卡牌配置表"]
want = ["打击", "织命重击", "焚心", "不稳定燃烧", "火神形态", "落日", "强硬奋战"]
for r in range(3, ws.max_row + 1):
    if ws.cell(r, 2).value in want:
        print(ws.cell(r,2).value, "|", ws.cell(r,9).value, "|", ws.cell(r,10).value, "|", ws.cell(r,11).value)
