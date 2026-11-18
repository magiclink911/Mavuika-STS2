# -*- coding: utf-8 -*-
"""批量改卡牌：关键词不再自动追加（去掉重复），改成悬停说明 + 可触发时高亮。"""
import os
import re

DIR = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"

BLESSED = ["StrikeMavuika.cs", "DefendMavuika.cs", "SideSlash.cs",
           "FlameBlossom.cs", "CrouchGuard.cs", "GatheringSpark.cs"]
BURST_ANY = ["SunfallSlash.cs", "NightsoulWard.cs"]
BURST_TEN = ["FateWeaverStrike.cs"]

EXTRA = "using MegaCrit.Sts2.Core.HoverTips;\n"


def add_using(text):
    if "using MegaCrit.Sts2.Core.HoverTips;" in text:
        return text
    # 插在第一个 using 之前
    idx = text.index("using ")
    return text[:idx] + EXTRA + text[idx:]


def patch(fname, glow_expr, keyword_expr, keyword_field):
    p = os.path.join(DIR, fname)
    with open(p, encoding="utf-8") as f:
        text = f.read()

    old = f"    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.{keyword_field}];"
    new = (
        f"    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(MavuikaKeywords.{keyword_field})];\n"
        f"\n"
        f"    protected override bool ShouldGlowGoldInternal => {glow_expr};"
    )
    if old not in text:
        print("SKIP (pattern not found):", fname)
        return False
    text = text.replace(old, new)
    text = add_using(text)
    with open(p, "w", encoding="utf-8") as f:
        f.write(text)
    print("patched:", fname)
    return True


for f in BLESSED:
    patch(f, "Nightsoul.IsBlessed(Owner)", "NightsoulBlessed", "NightsoulBlessed")
for f in BURST_ANY:
    patch(f, "Nightsoul.Get(Owner) > 0", "Burst", "Burst")
for f in BURST_TEN:
    patch(f, "Nightsoul.Get(Owner) >= BurstCost", "Burst", "Burst")

print("done")
