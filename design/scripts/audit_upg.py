import glob, os, io
from openpyxl import load_workbook
p = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
ws = load_workbook(p)["卡牌配置表"]
buf = io.StringIO()
same = 0
for r in range(3, ws.max_row+1):
    n = ws.cell(r,2).value
    if not n: continue
    base = str(ws.cell(r,9).value or "").strip()
    up = str(ws.cell(r,11).value or "").strip()
    if base and up and base == up:
        buf.write(f"{n} ({ws.cell(r,3).value}): 平时与升级文案完全一样\n")
        same += 1
open(r"E:\桃乐丝1\projects\Mavuika\design\_upg.txt","w",encoding="utf-8").write(buf.getvalue())
print("文案相同的:", same)
