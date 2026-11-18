import glob, os, re, io
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"
buf = io.StringIO()
for p in glob.glob(os.path.join(D, "*.cs")):
    s = open(p, encoding="utf-8").read()
    m = re.search(r"public class PhlogistonCondense\(", s)
    if m:
        brace = s.index("{", m.end()); depth, i = 1, brace + 1
        while i < len(s) and depth > 0:
            if s[i] == "{": depth += 1
            elif s[i] == "}": depth -= 1
            i += 1
        buf.write(s[m.start():i])
open(r"E:\桃乐丝1\projects\Mavuika\design\_condense.txt","w",encoding="utf-8").write(buf.getvalue())
print("ok")
