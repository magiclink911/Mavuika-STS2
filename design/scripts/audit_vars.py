import glob, os, re, json, io
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"
cards_json = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json"
loc = json.load(open(cards_json, encoding="utf-8"))

# 收集每个类定义的所有 DynamicVar 名
sources = {p: open(p, encoding="utf-8").read() for p in glob.glob(os.path.join(D, "*.cs"))}
var_of = {}
for p, s in sources.items():
    for m in re.finditer(r"public class (\w+)\(\)\s*:\s*MavuikaCard", s):
        cls = m.group(1)
        start = s.index("{", m.end()) + 1
        depth = 1; i = start
        while i < len(s) and depth > 0:
            if s[i] == "{": depth += 1
            elif s[i] == "}": depth -= 1
            i += 1
        body = s[start:i]
        names = set(re.findall(r'DynamicVar\("(\w+)"', body))
        names |= set(re.findall(r"new (DamageVar|BlockVar|HealVar|CardsVar|HpLossVar)\(", body)) and {"Damage","Block","Heal","Cards","HpLoss"}
        var_of.setdefault(cls, set()).update(names)

def cid(cls):
    s = re.sub(r"(?<=[a-z0-9])(?=[A-Z])", "_", cls)
    s = re.sub(r"(?<=[A-Z])(?=[A-Z][a-z])", "_", s)
    return s.upper()

buf = io.StringIO()
missing = 0
for cls, names in sorted(var_of.items()):
    key = f"MAVUIKA-{cid(cls)}.description"
    text = loc.get(key)
    if not text:
        continue
    used = set(re.findall(r"\{(\w+)", text))
    unknown = {u for u in used if u not in names and u not in ("Damage","Block","Heal","Cards","HpLoss")}
    if unknown:
        missing += 1
        buf.write(f"{cls}: 描述用了未定义变量 {sorted(unknown)}（已定义 {sorted(names)}）\n")
open(r"E:\桃乐丝1\projects\Mavuika\design\_vars.txt","w",encoding="utf-8").write(buf.getvalue())
print("可疑卡牌:", missing)
