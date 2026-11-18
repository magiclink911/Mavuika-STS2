import glob, os, re, io
from openpyxl import load_workbook
tbl = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v14.xlsx") if not os.path.basename(x).startswith("~$")][0]
ws = load_workbook(tbl)["卡牌配置表"]
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"
sources = {p: open(p, encoding="utf-8").read() for p in glob.glob(os.path.join(D, "*.cs"))}
buf = io.StringIO()
rows = []
for r in range(4, ws.max_row+1):
    name = ws.cell(r,2).value
    if not name: continue
    en = str(ws.cell(r,3).value)
    bless = str(ws.cell(r,10).value or "").strip()
    upbless = str(ws.cell(r,12).value or "").strip()
    if not (bless or upbless): continue
    for p, s in sources.items():
        m = re.search(rf"public class {re.escape(en)}\([^)]*\)[^{{]*\n\{{", s)
        if not m: continue
        start = m.end(); depth = 1; i = start
        while i < len(s) and depth > 0:
            if s[i] == "{": depth += 1
            elif s[i] == "}": depth -= 1
            i += 1
        body = s[start:i]
        has_logic = "IsBlessed" in body
        has_kw = "NightsoulBlessed" in body
        rows.append((name, en, ws.cell(r,8).value, has_logic, has_kw, os.path.basename(p)))
        break
for x in rows:
    mark = "OK" if (x[3] and x[4]) else "!!"
    buf.write(f"{mark} {x[0]:8} {x[1]:26} 表关键词={str(x[2]):8} 有逻辑={x[3]} 有词条/提示={x[4]}\n")
open(r"E:\桃乐丝1\projects\Mavuika\design\_bless_audit2.txt","w",encoding="utf-8").write(buf.getvalue())
print("共", len(rows), "张有加持效果；缺词条或提示的:", sum(1 for x in rows if not (x[3] and x[4])))
