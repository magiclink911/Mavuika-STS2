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
        if "DamageVar(" not in body and "CalculatedDamageVar(" not in body:
            buf.write(f"{cls}\n")
open(r"E:\桃乐丝1\projects\Mavuika\design\_nodmg.txt","w",encoding="utf-8").write(buf.getvalue())
print("没有伤害变量的攻击牌:", buf.getvalue().count("\n"))
