import glob, os, re
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"
targets = {
 "GodNameRelease":"FinalBatch.cs","FireWall":"WatchBatch.cs","TwinFlame":"MightBatch.cs",
 "DeathsThreshold":"EasyBatch.cs","WhoDaresStop":"SurgeBatch.cs","ScorchingSoul":"BraveBatch.cs",
 "PrairieFire":"EasyBatch.cs","MotorViolence":"MotorViolence.cs","NightbreakFlame":"NightBatch.cs",
 "StubbornStruggle":"BraveBatch.cs","SunsFall":"SurgeBatch.cs",
}
tip = "HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)"
done = []
for cls, fn in targets.items():
    p = os.path.join(D, fn)
    s = open(p, encoding="utf-8").read()
    if f"class {cls}(" not in s:
        print("  !! class missing", cls); continue
    m = re.search(rf"public class {cls}\([^)]*\)[^{{]*\n\{{", s)
    start = m.end(); depth = 1; i = start
    while i < len(s) and depth > 0:
        if s[i] == "{": depth += 1
        elif s[i] == "}": depth -= 1
        i += 1
    body = s[start:i]
    if "NightsoulBlessed" in body:
        print("  skip", cls); continue
    if "ExtraHoverTips" in body:
        # 在已有集合里追加一项
        pm = re.search(r"(protected override IEnumerable<[^>]*IHoverTip> ExtraHoverTips\s*(?:=>|)\s*\[)([^\]]*)(\])", body)
        if pm:
            inner = pm.group(2).strip()
            new_inner = f"{inner}, {tip}" if inner else tip
            new_body = body[:pm.start()] + pm.group(1) + new_inner + pm.group(3) + body[pm.end():]
        else:
            # 写成 => [ ... ] 形式但没有方括号
            print("  !! 复杂写法", cls); continue
    else:
        new_body = f"\n    protected override IEnumerable<IHoverTip> ExtraHoverTips =>\n        [{tip}];\n" + body
    s = s[:start] + new_body + s[i:]
    if "using MegaCrit.Sts2.Core.HoverTips;" not in s:
        s = s.replace("using MegaCrit.Sts2.Core.GameActions.Multiplayer;",
                      "using MegaCrit.Sts2.Core.GameActions.Multiplayer;\nusing MegaCrit.Sts2.Core.HoverTips;", 1)
    open(p, "w", encoding="utf-8").write(s)
    done.append(cls)
print("patched:", done)
