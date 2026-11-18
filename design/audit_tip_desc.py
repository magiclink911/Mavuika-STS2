import glob, os, re, json
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"
loc = json.load(open(r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json", encoding="utf-8"))
def cid(c):
    s = re.sub(r"(?<=[a-z0-9])(?=[A-Z])", "_", c)
    s = re.sub(r"(?<=[A-Z])(?=[A-Z][a-z])", "_", s)
    return s.upper()
bad = []
for p in glob.glob(os.path.join(D, "*.cs")):
    s = open(p, encoding="utf-8").read()
    for m in re.finditer(r"public class (\w+)\(\)\s*:\s*MavuikaCard", s):
        cls = m.group(1)
        st = s.index("{", m.end()) + 1
        depth = 1; i = st
        while i < len(s) and depth > 0:
            if s[i] == "{": depth += 1
            elif s[i] == "}": depth -= 1
            i += 1
        body = s[st:i]
        if "NightsoulBlessed" not in body:
            continue
        text = loc.get(f"MAVUIKA-{cid(cls)}.description") or ""
        if "夜魂加持" not in text:
            bad.append(cls)
print("有加持提示但卡面没写加持行:", len(bad))
for b in bad: print(" ", b)
