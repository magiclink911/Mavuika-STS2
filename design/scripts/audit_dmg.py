import glob, os, re, io
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"
buf = io.StringIO()
for p in glob.glob(os.path.join(D, "*.cs")):
    s = open(p, encoding="utf-8").read()
    for m in re.finditer(r"public class (\w+)\(\)\s*:\s*MavuikaCard\(([^)]*)\)", s):
        cls, args = m.group(1), m.group(2)
        if "CardType.Attack" not in args:
            continue
        st = s.index("{", m.end()) + 1
        depth = 1; i = st
        while i < len(s) and depth > 0:
            if s[i] == "{": depth += 1
            elif s[i] == "}": depth -= 1
            i += 1
        body = s[st:i]
        for am in re.finditer(r"DamageCmd\.Attack\(([^)]*)\)", body):
            arg = am.group(1).strip()
            if arg not in ("DynamicVars.Damage.BaseValue", "DynamicVars.CalculatedDamage", "amount", "per", "total"):
                buf.write(f"{cls}: 实际伤害 = {arg}\n")
open(r"E:\桃乐丝1\projects\Mavuika\design\_dmg.txt","w",encoding="utf-8").write(buf.getvalue())
print(buf.getvalue())
