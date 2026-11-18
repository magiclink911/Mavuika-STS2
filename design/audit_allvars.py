import glob, os, re, json, io
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"
loc = json.load(open(r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json", encoding="utf-8"))

def cid(c):
    s = re.sub(r"(?<=[a-z0-9])(?=[A-Z])", "_", c)
    s = re.sub(r"(?<=[A-Z])(?=[A-Z][a-z])", "_", s)
    return s.upper()

buf = io.StringIO()
bad = 0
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
        vars_ = set(re.findall(r'DynamicVar\("(\w+)"', body))
        for t in ("DamageVar", "BlockVar", "HealVar", "CardsVar", "HpLossVar"):
            if t in body:
                vars_.add({"DamageVar":"Damage","BlockVar":"Block","HealVar":"Heal","CardsVar":"Cards","HpLossVar":"HpLoss"}[t])
        if "CalculatedDamageVar(" in body:
            vars_.add("CalculatedDamage")
        text = loc.get(f"MAVUIKA-{cid(cls)}.description") or ""
        used = set(re.findall(r"\{(\w+)", text))
        unknown = used - vars_
        if unknown:
            bad += 1
            buf.write(f"{cls}: 描述引用了不存在的变量 {sorted(unknown)}（已有 {sorted(vars_)}）\n")
open(r"E:\桃乐丝1\projects\Mavuika\design\_allvars.txt","w",encoding="utf-8").write(buf.getvalue())
print("有问题的牌:", bad)
