import glob, os, re, io
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"
rows = []
for p in glob.glob(os.path.join(D, "*.cs")):
    s = open(p, encoding="utf-8").read()
    for m in re.finditer(r"public class (\w+)\([^)]*\)\s*:\s*MavuikaCard", s):
        cls = m.group(1)
        start = s.index("{", m.end()) + 1
        depth = 1; i = start
        while i < len(s) and depth > 0:
            if s[i] == "{": depth += 1
            elif s[i] == "}": depth -= 1
            i += 1
        body = s[start:i]
        uses = "Burst." in body
        kw = "MavuikaKeywords.Burst" in body
        if uses and not kw:
            rows.append((cls, os.path.basename(p)))
print("用迸发但没挂词条:", len(rows))
for r in rows: print(" ", r[0], r[1])
