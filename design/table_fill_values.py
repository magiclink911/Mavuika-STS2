import glob, os, re
from openpyxl import load_workbook

D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"
code = {}
for p in glob.glob(os.path.join(D, "*.cs")):
    s = open(p, encoding="utf-8").read()
    for m in re.finditer(r"public class (\w+)\(\)\s*:\s*MavuikaCard", s):
        cls = m.group(1)
        brace = s.index("{", m.end()); depth, i = 1, brace + 1
        while i < len(s) and depth > 0:
            if s[i] == "{": depth += 1
            elif s[i] == "}": depth -= 1
            i += 1
        code[cls] = s[brace:i]

def values_of(body):
    v = {}
    m = re.search(r"new DamageVar\(([\d.]+)m", body)
    if m: v["Damage"] = m.group(1)
    m = re.search(r"new BlockVar\(([\d.]+)m", body)
    if m: v["Block"] = m.group(1)
    m = re.search(r"new CardsVar\((\d+)\)", body)
    if m: v["Cards"] = m.group(1)
    m = re.search(r"new HealVar\(([\d.]+)m", body)
    if m: v["Heal"] = m.group(1)
    for dm in re.finditer(r'new DynamicVar\("(\w+)", ([\d.]+)m?\)', body):
        v[dm.group(1)] = dm.group(2)
    return v

tbl = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
wb = load_workbook(tbl); ws = wb["卡牌配置表"]
fixed = 0
for r in range(3, ws.max_row + 1):
    cls = ws.cell(r, 3).value
    if not cls or cls not in code:
        continue
    vals = values_of(code[cls])
    for col in (9, 10, 11, 12):
        cell = ws.cell(r, col)
        if not isinstance(cell.value, str) or "{" not in cell.value:
            continue
        def sub(m):
            name = m.group(1)
            return str(vals.get(name, "")).rstrip("0").rstrip(".") if name in vals else ""
        new = re.sub(r"\{(\w+)(?::[^}]*)?\}", sub, cell.value)
        new = new.replace("  ", " ").strip()
        cell.value = new
        fixed += 1
wb.save(tbl)
print("替换占位符单元格:", fixed)
