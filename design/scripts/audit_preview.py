import glob, os, re, json, io
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"
loc = json.load(open(r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json", encoding="utf-8"))
def cid(c):
    s = re.sub(r"(?<=[a-z0-9])(?=[A-Z])", "_", c)
    s = re.sub(r"(?<=[A-Z])(?=[A-Z][a-z])", "_", s)
    return s.upper()
buf = io.StringIO()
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
        text = loc.get(f"MAVUIKA-{cid(cls)}.description") or ""
        if "燃素" in text and "FromCard<Phlogiston>" not in body and cls != "Phlogiston":
            buf.write(f"{cls}: 描述提到燃素，但没有卡片预览\n")
        if ("焚尽" in text or "炙魂祭" in text) and "FromCard<ReigniteWill" not in body and "ReigniteWill" not in cls:
            buf.write(f"{cls}: 描述提到衍生牌，但没有预览\n")
open(r"E:\桃乐丝1\projects\Mavuika\design\_prev.txt","w",encoding="utf-8").write(buf.getvalue())
print("可疑:", buf.getvalue().count("\n"))
