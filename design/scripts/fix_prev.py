import glob, os, re
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"
targets = ["BlossomOffering", "NightbreakFlame", "WhoDaresStop", "EndlessTrack", "FeatherFlowerGuild"]
tip = "HoverTipFactory.FromCard<Phlogiston>(IsUpgraded)"
for p in glob.glob(os.path.join(D, "*.cs")):
    s = open(p, encoding="utf-8").read()
    changed = False
    for cls in targets:
        m = re.search(rf"public class {cls}\([^)]*\)[^{{]*\n\{{", s)
        if not m: continue
        st = m.end(); depth = 1; i = st
        while i < len(s) and depth > 0:
            if s[i] == "{": depth += 1
            elif s[i] == "}": depth -= 1
            i += 1
        body = s[st:i]
        if "FromCard<Phlogiston>" in body:
            continue
        if "ExtraHoverTips" in body:
            pm = re.search(r"(protected override IEnumerable<[^>]*IHoverTip> ExtraHoverTips\s*=>\s*\[)([^\]]*)(\])", body)
            if pm:
                inner = pm.group(2).strip()
                new_inner = f"{inner}, {tip}" if inner else tip
                nb = body[:pm.start()] + pm.group(1) + new_inner + pm.group(3) + body[pm.end():]
            else:
                print("复杂写法:", cls); continue
        else:
            nb = f"\n    protected override IEnumerable<IHoverTip> ExtraHoverTips =>\n        [{tip}];\n" + body
        s = s[:st] + nb + s[i:]
        if "using MegaCrit.Sts2.Core.HoverTips;" not in s:
            s = s.replace("using MegaCrit.Sts2.Core.GameActions.Multiplayer;",
                          "using MegaCrit.Sts2.Core.GameActions.Multiplayer;\nusing MegaCrit.Sts2.Core.HoverTips;", 1)
        changed = True
        print("patched", cls)
    if changed:
        open(p, "w", encoding="utf-8").write(s)
