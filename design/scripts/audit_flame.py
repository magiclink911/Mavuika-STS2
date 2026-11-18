import glob, os, re, io
from openpyxl import load_workbook
tbl = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v14.xlsx") if not os.path.basename(x).startswith("~$")][0]
ws = load_workbook(tbl)["卡牌配置表"]
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"
sources = {p: open(p, encoding="utf-8").read() for p in glob.glob(os.path.join(D, "*.cs"))}

def body_of(en):
    for p, s in sources.items():
        m = re.search(rf"public class {re.escape(en)}\([^)]*\)[^{{]*\n\{{", s)
        if not m: continue
        start = m.end(); depth = 1; i = start
        while i < len(s) and depth > 0:
            if s[i] == "{": depth += 1
            elif s[i] == "}": depth -= 1
            i += 1
        return body_of.cache.setdefault(en, (s[start:i], os.path.basename(p)))[0] if False else (s[start:i], os.path.basename(p))
    return (None, None)
body_of.cache = {}

buf = io.StringIO()
rows = []
for r in range(4, ws.max_row+1):
    name = ws.cell(r,2).value
    if not name: continue
    en = str(ws.cell(r,3).value)
    kw = str(ws.cell(r,8).value or "")
    in_table = "驰轮车" in kw
    body, fn = body_of(en)
    if body is None:
        continue
    has_kw = "MavuikaKeywords.Flamestrider" in body
    has_tip = "TipsFor(this)" in body
    if in_table or has_kw or has_tip:
        rows.append((name, en, in_table, has_kw, has_tip, fn))
for x in rows:
    bad = []
    if x[2] and not x[3]: bad.append("缺词条声明")
    if x[2] and not x[4]: bad.append("缺提示")
    if (x[3] or x[4]) and not x[2]: bad.append("表里没标关键词")
    mark = "OK" if not bad else "!!"
    buf.write(f"{mark} {x[0]:8} {x[1]:24} 表={x[2]} 词条={x[3]} 提示={x[4]} {'、'.join(bad)}\n")
open(r"E:\桃乐丝1\projects\Mavuika\design\_flame_audit.txt","w",encoding="utf-8").write(buf.getvalue())
print("涉及驰轮车的:", len(rows), " 有问题:", sum(1 for x in rows if (x[2] and not (x[3] and x[4])) or ((x[3] or x[4]) and not x[2])))
