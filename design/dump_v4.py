import glob, os, io
from openpyxl import load_workbook
p = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*提案_v4.xlsx") if not os.path.basename(x).startswith("~$")][0]
wb = load_workbook(p)
ws = wb["卡牌提案"]
buf = io.StringIO()
for r in range(3, ws.max_row+1):
    n = ws.cell(r,2).value
    if not n: continue
    buf.write(f"=== {ws.cell(r,1).value} | {n} | {ws.cell(r,3).value} | {ws.cell(r,4).value}费 | {ws.cell(r,5).value} | {ws.cell(r,6).value} | {ws.cell(r,7).value} | 关键词:{ws.cell(r,8).value}\n")
    buf.write(f"  平时: {ws.cell(r,9).value}\n")
    if ws.cell(r,10).value: buf.write(f"  加持: {ws.cell(r,10).value}\n")
    buf.write(f"  升级: {ws.cell(r,11).value}\n")
    if ws.cell(r,12).value: buf.write(f"  升级加持: {ws.cell(r,12).value}\n")
    if ws.cell(r,13).value: buf.write(f"  意图: {ws.cell(r,13).value}\n")
open(r"E:\桃乐丝1\projects\Mavuika\design\_prop4.txt","w",encoding="utf-8").write(buf.getvalue())
print("rows:", ws.max_row)
