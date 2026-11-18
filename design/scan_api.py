import glob, os, re, io
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode"
buf = io.StringIO()
for p in glob.glob(os.path.join(D, "**", "*.cs"), recursive=True):
    s = open(p, encoding="utf-8").read()
    for m in re.finditer(r"\.FromCard\(([^)]*)\)", s):
        line = s.count("\n", 0, m.start()) + 1
        buf.write(f"FromCard {os.path.basename(p)}:{line} -> ({m.group(1)})\n")
    for m in re.finditer(r"CreatureCmd\.Damage\(", s):
        line = s.count("\n", 0, m.start()) + 1
        seg = s[m.end():m.end()+220].replace("\n", " ")
        buf.write(f"Damage   {os.path.basename(p)}:{line} -> {seg[:160]}\n")
open(r"E:\桃乐丝1\projects\Mavuika\design\_api.txt","w",encoding="utf-8").write(buf.getvalue())
print(buf.getvalue().count("\n"), "处")
