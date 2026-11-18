import json
p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\FlamestriderBatch2.cs"
s = open(p, encoding="utf-8").read()
s = s.replace("""        new DamageVar(36m, ValueProp.Move),
        new CalculationBaseVar(0m),
        new CalculationExtraVar(1m),
        new CalculatedVar("CalculatedPhlogiston").WithMultiplier(
            (CardModel card, Creature? _) => CountPhlogiston(card.Owner, card.IsUpgraded))""",
"""        new DamageVar(36m, ValueProp.Move),
        new DynamicVar("PerCard", PerCardBase)""")
s = s.replace("    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6m);",
"""    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(6m);
        DynamicVars["PerCard"].UpgradeValueBy(PerCardUpgraded - PerCardBase);
    }""")
open(p, "w", encoding="utf-8").write(s)
print("card patched")

pd = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json"
d = json.load(open(pd, encoding="utf-8"))
d["MAVUIKA-FLAMESTRIDER_CHARGE.description"] = "造成 {Damage:diff()} 点伤害；你每消耗过 1 张「[gold]燃素[/gold]」，伤害 +{PerCard:diff()}。"
json.dump(d, open(pd, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("loc patched")
