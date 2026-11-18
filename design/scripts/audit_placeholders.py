import glob, os, re, json
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"
def cid(c):
    s = re.sub(r"(?<=[a-z0-9])(?=[A-Z])", "_", c)
    s = re.sub(r"(?<=[A-Z])(?=[A-Z][a-z])", "_", s)
    return s.upper()
loc = json.load(open(r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json", encoding="utf-8"))
bad = []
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
        text = loc.get(f"MAVUIKA-{cid(cls)}.description") or ""
        if "{CalculatedDamage}" in text and "CalculatedDamageVar(" not in body:
            bad.append(cls + " 描述用了 CalculatedDamage 但没定义")
        if "{Damage:diff()}" in text and "DamageVar(" not in body:
            bad.append(cls + " 描述用了 Damage 但没定义")
print("问题:", len(bad))
for b in bad: print(" ", b)
