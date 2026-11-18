import glob, os, io
from openpyxl import load_workbook
p = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
wb = load_workbook(p); ws = wb["卡牌配置表"]
buf = io.StringIO()
buf.write(f"max_row={ws.max_row} max_col={ws.max_column}\n")
for r in range(1, 8):
    vals = [ws.cell(r,c).value for c in range(1, 8)]
    buf.write(f"r{r}: {vals}\n")
buf.write("\n列宽: " + str({k: v.width for k, v in list(ws.column_dimensions.items())[:8]}) + "\n")
buf.write(f"merged: {ws.merged_cells.ranges}\n")
open(r"E:\桃乐丝1\projects\Mavuika\design\_head.txt","w",encoding="utf-8").write(buf.getvalue())
print("ok")
