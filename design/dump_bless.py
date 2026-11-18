import glob, os, io
from openpyxl import load_workbook
p = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v14.xlsx") if not os.path.basename(x).startswith("~$")][0]
ws = load_workbook(p)["卡牌配置表"]
buf = io.StringIO()
for r in range(4, ws.max_row+1):
    n = ws.cell(r,2).value
    if not n: continue
    b = str(ws.cell(r,10).value or "").strip()
    ub = str(ws.cell(r,12).value or "").strip()
    if b or ub:
        buf.write(f"{ws.cell(r,3).value} | {n} | 加持: {b} | 升级加持: {ub}\n")
open(r"E:\桃乐丝1\projects\Mavuika\design\_bless.txt","w",encoding="utf-8").write(buf.getvalue())
print("ok")
