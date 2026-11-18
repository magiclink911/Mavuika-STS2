import os, re
targets = [("NightsoulForging", "EasyBatch.cs"), ("PhlogistonSurge", "SurgeBatch.cs")]
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"
tip = "HoverTipFactory.FromKeyword(MavuikaKeywords.Burst)"
for cls, fn in targets:
    p = os.path.join(D, fn)
    s = open(p, encoding="utf-8").read()
    m = re.search(rf"public class {cls}\([^)]*\)[^{{]*\n\{{", s)
    start = m.end(); depth = 1; i = start
    while i < len(s) and depth > 0:
        if s[i] == "{": depth += 1
        elif s[i] == "}": depth -= 1
        i += 1
    body = s[start:i]
    if "MavuikaKeywords.Burst" in body:
        print("skip", cls); continue
    new_body = f"\n    protected override IEnumerable<IHoverTip> ExtraHoverTips =>\n        [{tip}];\n" + body
    s = s[:start] + new_body + s[i:]
    if "using MegaCrit.Sts2.Core.HoverTips;" not in s:
        s = s.replace("using MegaCrit.Sts2.Core.GameActions.Multiplayer;",
                      "using MegaCrit.Sts2.Core.GameActions.Multiplayer;\nusing MegaCrit.Sts2.Core.HoverTips;", 1)
    open(p, "w", encoding="utf-8").write(s)
    print("patched", cls)
