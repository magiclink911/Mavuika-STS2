import re

# 1) 尾焰补回驰轮车词条
p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\FlameBatch.cs"
s = open(p, encoding="utf-8").read()
s = s.replace("""    public const int BonusWhenRiding = 6;

    protected override HashSet<CardTag> CanonicalTags => [];""",
"""    public const int BonusWhenRiding = 6;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];""")
open(p, "w", encoding="utf-8").write(s)
print("tailflame keyword restored")

# 2) 落日补夜魂加持提示
p2 = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\SurgeBatch.cs"
s2 = open(p2, encoding="utf-8").read()
s2 = s2.replace("""    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);""",
"""    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override IEnumerable<MegaCrit.Sts2.Core.HoverTips.IHoverTip> ExtraHoverTips =>
        [MegaCrit.Sts2.Core.HoverTips.HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);""")
open(p2, "w", encoding="utf-8").write(s2)
print("sunsfall blessed tip added")

# 3) 焚心改回 DamageVar
p3 = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\BraveBatch.cs"
s3 = open(p3, encoding="utf-8").read()
s3 = s3.replace("""    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Damage", 5m)];

    protected override void OnUpgrade() => DynamicVars["Damage"].UpgradeValueBy(2m);""",
"""    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(5m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);""")
s3 = s3.replace("choiceContext, Owner.Creature, DynamicVars[\"Damage\"].BaseValue, Owner.Creature, this);",
                "choiceContext, Owner.Creature, DynamicVars.Damage.BaseValue, Owner.Creature, this);")
open(p3, "w", encoding="utf-8").write(s3)
print("burning heart uses DamageVar")
