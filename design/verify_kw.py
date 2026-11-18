import glob, os, re, io
from openpyxl import load_workbook
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"
sources = {p: open(p, encoding="utf-8").read() for p in glob.glob(os.path.join(D, "*.cs"))}

def body(en):
    for p, s in sources.items():
        m = re.search(rf"public class {re.escape(en)}\([^)]*\)[^{{]*\n\{{", s)
        if not m: continue
        st = m.end(); depth = 1; i = st
        while i < len(s) and depth > 0:
            if s[i] == "{": depth += 1
            elif s[i] == "}": depth -= 1
            i += 1
        return s[st:i]
    return None

MAP = {"夜魂加持": "NightsoulBlessed", "迸发": "MavuikaKeywords.Burst", "驰轮车": "MavuikaKeywords.Flamestrider",
       "消耗": "CardKeyword.Exhaust", "固有": "CardKeyword.Innate", "虚无": "CardKeyword.Ethereal", "保留": "CardKeyword.Retain"}

tbl = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
wb = load_workbook(tbl); ws = wb["卡牌配置表"]
buf = io.StringIO()
prob = 0
for r in range(3, ws.max_row+1):
    name = ws.cell(r,2).value
    en = ws.cell(r,3).value
    if not name or not en: continue
    kw = str(ws.cell(r,8).value or "")
    b = body(en)
    if b is None:
        buf.write(f"!! {name} ({en}) 代码里没有这个类\n"); prob += 1; continue
    for cn, token in MAP.items():
        if cn in kw and token not in b:
            buf.write(f"!! {name} ({en}) 表里有「{cn}」但代码没挂\n"); prob += 1
    # 见证了 属于风味，不算词条
open(r"E:\桃乐丝1\projects\Mavuika\design\_kwcheck.txt","w",encoding="utf-8").write(buf.getvalue())
print("问题数:", prob)
