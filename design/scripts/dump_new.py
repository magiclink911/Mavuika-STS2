import glob, os, io
from openpyxl import load_workbook
p = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
ws = load_workbook(p)["卡牌配置表"]
buf = io.StringIO()
for r in range(3, ws.max_row+1):
    n = ws.cell(r,2).value
    if not n: continue
    if not ws.cell(r,3).value:
        buf.write(f"r{r} 编号={ws.cell(r,1).value}\n")
        for c in range(1, 17):
            v = ws.cell(r,c).value
            if v: buf.write(f"   {ws.cell(2,c).value}: {v}\n")
        buf.write("\n")
open(r"E:\桃乐丝1\projects\Mavuika\design\_new.txt","w",encoding="utf-8").write(buf.getvalue())
print("ok")
