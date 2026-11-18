import os, re
p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\GodNameRelease.cs"
s = open(p, encoding="utf-8").read()
tip = "HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)"
m = re.search(r"public class GodNameRelease\([^)]*\)[^{]*\n\{", s)
start = m.end(); depth = 1; i = start
while i < len(s) and depth > 0:
    if s[i] == "{": depth += 1
    elif s[i] == "}": depth -= 1
    i += 1
body = s[start:i]
if "NightsoulBlessed" in body:
    print("already")
else:
    new_body = f"\n    protected override IEnumerable<IHoverTip> ExtraHoverTips =>\n        [{tip}];\n" + body
    s = s[:start] + new_body + s[i:]
    if "using MegaCrit.Sts2.Core.HoverTips;" not in s:
        s = s.replace("using MegaCrit.Sts2.Core.GameActions.Multiplayer;",
                      "using MegaCrit.Sts2.Core.GameActions.Multiplayer;\nusing MegaCrit.Sts2.Core.HoverTips;", 1)
    open(p, "w", encoding="utf-8").write(s)
    print("patched GodNameRelease")
