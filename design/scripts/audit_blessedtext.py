import glob, os, re, io
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"
sources = {p: open(p, encoding="utf-8").read() for p in glob.glob(os.path.join(D, "*.cs"))}
def vars_of(cls):
    for s in sources.values():
        m = re.search(rf"public class {cls}\(", s)
        if not m: continue
        brace = s.index("{", m.end()); depth, i = 1, brace + 1
        while i < len(s) and depth > 0:
            if s[i] == "{": depth += 1
            elif s[i] == "}": depth -= 1
            i += 1
        body = s[brace:i]
        v = set(re.findall(r'DynamicVar\("(\w+)"', body))
        for t, n in (("DamageVar","Damage"),("BlockVar","Block"),("HealVar","Heal"),("CardsVar","Cards"),("HpLossVar","HpLoss")):
            if t in body: v.add(n)
        if "CalculatedDamageVar(" in body: v.add("CalculatedDamage")
        return v
    return set()

bt = open(r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\BlessedText.cs", encoding="utf-8").read()
buf = io.StringIO()
for m in re.finditer(r"Cards\.(\w+) => (.*?),\n", bt, re.S):
    cls, expr = m.group(1), m.group(2)
    used = set(re.findall(r"v(?:\.(\w+)|\[\"(\w+)\"\])", expr))
    used = {a or b for a, b in used}
    have = vars_of(cls)
    missing = used - have
    if missing:
        buf.write(f"{cls}: BlessedText 里用了不存在的变量 {sorted(missing)}（实际有 {sorted(have)}）\n")
open(r"E:\桃乐丝1\projects\Mavuika\design\_bt.txt","w",encoding="utf-8").write(buf.getvalue())
print(buf.getvalue() or "BlessedText 全对")
