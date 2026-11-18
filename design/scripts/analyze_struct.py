import glob, os, collections, io
from openpyxl import load_workbook
p = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v14.xlsx") if not os.path.basename(x).startswith("~$")][0]
ws = load_workbook(p)["卡牌配置表"]
rows = []
for r in range(4, ws.max_row+1):
    n = ws.cell(r,2).value
    if not n: continue
    rows.append((ws.cell(r,1).value, n, ws.cell(r,5).value, ws.cell(r,6).value, ws.cell(r,7).value, ws.cell(r,4).value))
buf = io.StringIO()
buf.write(f"总数 {len(rows)}\n稀有度: {dict(collections.Counter(x[3] for x in rows))}\n")
buf.write(f"类别:   {dict(collections.Counter(x[2] for x in rows))}\n")
buf.write(f"目标:   {dict(collections.Counter(x[4] for x in rows))}\n")
buf.write(f"费用:   {dict(collections.Counter(x[5] for x in rows))}\n")
pool = [x for x in rows if x[3] != "衍生物"]
buf.write(f"\n卡池内 {len(pool)} 张: {dict(collections.Counter(x[3] for x in pool))}\n")
buf.write(f"卡池内类别: {dict(collections.Counter(x[2] for x in pool))}\n")
open(os.path.join(r"E:\桃乐丝1\projects\Mavuika\design", "_struct.txt"),"w",encoding="utf-8").write(buf.getvalue())
print("ok")
