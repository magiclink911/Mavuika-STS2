# -*- coding: utf-8 -*-
"""把 v4 里填过的卡牌与关键词表导出成文本，方便阅读。"""
import glob
import io

from openpyxl import load_workbook

p = glob.glob(r"E:\*\projects\Mavuika\design\*_v4.xlsx")[0]
wb = load_workbook(p)
out = io.StringIO()

ws = wb["卡牌配置表"]
header = [c.value for c in ws[3]]
out.write("=== 表头 ===\n")
out.write(" | ".join(str(h) for h in header) + "\n\n")

out.write("=== 已填卡牌 ===\n")
for r in range(4, ws.max_row + 1):
    vals = [ws.cell(row=r, column=i).value for i in range(1, ws.max_column + 1)]
    if not any(v not in (None, "") for v in vals[:4]):
        continue
    out.write(f"--- 第{r}行 ---\n")
    for h, v in zip(header, vals):
        if v not in (None, ""):
            out.write(f"  {h}: {v}\n")
    out.write("\n")

for name in ("关键词表", "效果写法模板"):
    ws2 = wb[name]
    out.write(f"=== {name} ===\n")
    for r in range(1, ws2.max_row + 1):
        vals = [ws2.cell(row=r, column=i).value for i in range(1, ws2.max_column + 1)]
        if any(v not in (None, "") for v in vals):
            out.write("  " + " | ".join(str(v) if v is not None else "" for v in vals) + "\n")
    out.write("\n")

text = out.getvalue()
with open(r"E:\桃乐丝1\projects\Mavuika\design\_dump.txt", "w", encoding="utf-8") as f:
    f.write(text)
print("written, chars:", len(text))
