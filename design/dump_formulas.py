import glob, os, re, io
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"
want = ["FateWeaverStrike", "SunfallSlash", "BurnOut", "DeathbedBlaze", "StubbornStruggle", "WhoDaresStop"]
buf = io.StringIO()
for p in glob.glob(os.path.join(D, "*.cs")):
    s = open(p, encoding="utf-8").read()
    for cls in want:
        m = re.search(rf"public class {cls}\(", s)
        if not m: continue
        brace = s.index("{", m.end())
        depth = 1; i = brace + 1
        while i < len(s) and depth > 0:
            if s[i] == "{": depth += 1
            elif s[i] == "}": depth -= 1
            i += 1
        buf.write(f"########## {cls} ({os.path.basename(p)})\n")
        buf.write(s[m.start():i] + "\n\n")
open(r"E:\桃乐丝1\projects\Mavuika\design\_formulas.txt","w",encoding="utf-8").write(buf.getvalue())
print("ok")
