import os, re
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"
targets = {"AncientNameRelease":"FinalBatch.cs","TailFlame":"FlameBatch.cs","Overload":"FlamestriderBatch2.cs",
 "SpeedUp":"FlameBatch.cs","EndlessTrack":"SurgeBatch.cs","Accelerate":"FlamestriderBatch2.cs",
 "FlamestriderCharge":"FlamestriderBatch2.cs"}
KW = "    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];\n"
TIP = "    protected override IEnumerable<IHoverTip> ExtraHoverTips => [.. FlamestriderHandler.TipsFor(this)];\n"
for cls, fn in targets.items():
    p = os.path.join(D, fn)
    s = open(p, encoding="utf-8").read()
    m = re.search(rf"public class {cls}\([^)]*\)[^{{]*\n\{{", s)
    if not m:
        print("!! missing", cls); continue
    start = m.end(); depth = 1; i = start
    while i < len(s) and depth > 0:
        if s[i] == "{": depth += 1
        elif s[i] == "}": depth -= 1
        i += 1
    body = s[start:i]
    new = body
    changed = []
    if "MavuikaKeywords.Flamestrider" not in new:
        new = "\n" + KW + new; changed.append("词条")
    if "TipsFor(this)" not in new:
        if "HoverTipFactory.FromKeyword(MavuikaKeywords.Flamestrider)" in new:
            new = new.replace("HoverTipFactory.FromKeyword(MavuikaKeywords.Flamestrider)", ".. FlamestriderHandler.TipsFor(this)")
            changed.append("提示(替换)")
        elif "ExtraHoverTips" in new:
            new = re.sub(r"(protected override IEnumerable<IHoverTip> ExtraHoverTips =>\s*\[)", r"\1.. FlamestriderHandler.TipsFor(this), ", new, count=1)
            changed.append("提示(追加)")
        else:
            new = "\n" + TIP + new; changed.append("提示(新增)")
    if new == body:
        print("skip", cls); continue
    s = s[:start] + new + s[i:]
    if "using MegaCrit.Sts2.Core.HoverTips;" not in s:
        s = s.replace("using MegaCrit.Sts2.Core.GameActions.Multiplayer;",
                      "using MegaCrit.Sts2.Core.GameActions.Multiplayer;\nusing MegaCrit.Sts2.Core.HoverTips;", 1)
    open(p, "w", encoding="utf-8").write(s)
    print(cls, "->", changed)
