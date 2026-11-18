import glob, os
from openpyxl import load_workbook
tbl = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
wb = load_workbook(tbl); ws = wb["卡牌配置表"]
for r in range(3, ws.max_row + 1):
    n = ws.cell(r, 2).value
    if n in ("漂移", "燎原", "坠日斩", "英杰巡礼"):
        print("==", n, "| 费", ws.cell(r,4).value, "| 关键词", ws.cell(r,8).value)
        print("   平时:", ws.cell(r,9).value)
        print("   加持:", ws.cell(r,10).value)
        print("   升级后:", ws.cell(r,11).value)
        print("   备注:", ws.cell(r,13).value)
