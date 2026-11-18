import glob, os, io, re
from openpyxl import load_workbook
p = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v14.xlsx") if not os.path.basename(x).startswith("~$")][0]
wb = load_workbook(p); ws = wb["卡牌配置表"]
buf = io.StringIO()
buf.write(f"max_row {ws.max_row} max_col {ws.max_column}\n")
hdr = [ws.cell(3,c).value for c in range(1, ws.max_column+1)]
buf.write(f"表头: {hdr}\n\n衍生物行:\n")
for r in range(4, ws.max_row+1):
    if ws.cell(r,6).value == "衍生物":
        buf.write(f"  r{r} {ws.cell(r,1).value} {ws.cell(r,2).value} ({ws.cell(r,3).value}) 费用={ws.cell(r,4).value} 类别={ws.cell(r,5).value}\n")
buf.write("\n最后 6 行:\n")
for r in range(ws.max_row-5, ws.max_row+1):
    buf.write(f"  r{r}: {[ws.cell(r,c).value for c in range(1,8)]}\n")
open(r"E:\桃乐丝1\projects\Mavuika\design\_tbl.txt","w",encoding="utf-8").write(buf.getvalue())
print("ok")
