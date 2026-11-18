import glob, os, io
from openpyxl import load_workbook
p = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
ws = load_workbook(p)["卡牌配置表"]
buf = io.StringIO()
for r in range(3, ws.max_row+1):
    n = ws.cell(r,2).value
    if not n: continue
    kw = ws.cell(r,8).value
    en = ws.cell(r,3).value or "(无英文名)"
    if kw:
        buf.write(f"{str(en):24} {str(n):8} -> {kw}\n")
open(r"E:\桃乐丝1\projects\Mavuika\design\_kw.txt","w",encoding="utf-8").write(buf.getvalue())
print("done")
