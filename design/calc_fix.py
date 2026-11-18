import re, os
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"

# 1) BraveBatch 加 Players using
p = os.path.join(D, "BraveBatch.cs")
s = open(p, encoding="utf-8").read()
if "using MegaCrit.Sts2.Core.Entities.Players;" not in s:
    s = s.replace("using MegaCrit.Sts2.Core.Entities.Creatures;",
                  "using MegaCrit.Sts2.Core.Entities.Creatures;\nusing MegaCrit.Sts2.Core.Entities.Players;", 1)
# 2) TailFlame tags 类型
s2 = open(os.path.join(D, "FlameBatch.cs"), encoding="utf-8").read()
s2 = s2.replace("    protected override IEnumerable<CardTag> CanonicalTags => [CardTag.Flamestrider];",
                "    protected override HashSet<CardTag> CanonicalTags => [];")
open(p, "w", encoding="utf-8").write(s)
open(os.path.join(D, "FlameBatch.cs"), "w", encoding="utf-8").write(s2)
print("fixed files")
