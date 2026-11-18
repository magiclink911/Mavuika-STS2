import glob, os, re, io
from openpyxl import load_workbook
tbl = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v14.xlsx") if not os.path.basename(x).startswith("~$")][0]
ws = load_workbook(tbl)["卡牌配置表"]
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"
sources = {}
for p in glob.glob(os.path.join(D, "*.cs")):
    sources[p] = open(p, encoding="utf-8").read()

buf = io.StringIO()
missing = []
for r in range(4, ws.max_row+1):
    name = ws.cell(r,2).value
    if not name: continue
    en = ws.cell(r,3).value
    bless = ws.cell(r,10).value or ""
    upbless = ws.cell(r,12).value or ""
    if not (str(bless).strip() or str(upbless).strip()):
        continue
    # 找类所在文件
    found = None
    for p, s in sources.items():
        if re.search(rf"public class {re.escape(str(en))}\(", s):
            found = (p, s); break
    if not found:
        buf.write(f"[?] {name} ({en}) 找不到类\n"); continue
    p, s = found
    # 取类体
    m = re.search(rf"public class {re.escape(str(en))}\([^)]*\)[^{{]*\n\{{", s)
    start = m.end()
    depth = 1; i = start
    while i < len(s) and depth > 0:
        if s[i] == "{": depth += 1
        elif s[i] == "}": depth -= 1
        i += 1
    body = s[start:i]
    ok = "IsBlessed" in body
    buf.write(f"{'OK ' if ok else 'MISS'} {name} ({en}) 关键词={ws.cell(r,8).value} 加持={str(bless)[:20]}\n")
    if not ok:
        missing.append(name)
open(r"E:\桃乐丝1\projects\Mavuika\design\_bless_audit.txt","w",encoding="utf-8").write(buf.getvalue())
print("缺加持逻辑:", len(missing), missing)
