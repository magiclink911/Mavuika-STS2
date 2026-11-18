import glob, os, re, json
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"
def cid(c):
    s = re.sub(r"(?<=[a-z0-9])(?=[A-Z])", "_", c)
    s = re.sub(r"(?<=[A-Z])(?=[A-Z][a-z])", "_", s)
    return s.upper()
pd = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json"
loc = json.load(open(pd, encoding="utf-8"))
calc = set(); dmg = set()
for p in glob.glob(os.path.join(D, "*.cs")):
    s = open(p, encoding="utf-8").read()
    for m in re.finditer(r"public class (\w+)\(\)\s*:\s*MavuikaCard", s):
        cls = m.group(1)
        brace = s.index("{", m.end()); depth, i = 1, brace + 1
        while i < len(s) and depth > 0:
            if s[i] == "{": depth += 1
            elif s[i] == "}": depth -= 1
            i += 1
        body = s[brace:i]
        if "CalculatedDamageVar(" in body: calc.add(cls)
        elif "DamageVar(" in body: dmg.add(cls)
n = 0
for cls in calc | dmg:
    key = f"MAVUIKA-{cid(cls)}.description"
    if key not in loc: continue
    v = loc[key]
    want = "{CalculatedDamage}" if cls in calc else "{Damage:diff()}"
    other = "{Damage:diff()}" if cls in calc else "{CalculatedDamage}"
    if other in v:
        loc[key] = v.replace(other, want); n += 1; print("fixed", cls, "->", want)
json.dump(loc, open(pd, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("修正", n)
