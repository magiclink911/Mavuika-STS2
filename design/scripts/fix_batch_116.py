import glob, os, re, json

D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"

# 1) 燃素凝练：改用官方 RemoveKeyword
p = os.path.join(D, "NightsoulStreamCards.cs")
s = open(p, encoding="utf-8").read()
s = s.replace("""    public override IEnumerable<CardKeyword> CanonicalKeywords =>
        IsUpgraded ? [] : [CardKeyword.Exhaust];""",
"""    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);""")
open(p, "w", encoding="utf-8").write(s)
print("PhlogistonCondense fixed")

# 2) 领袖的觉悟 同样改法
p2 = os.path.join(D, "MultiplayerCards.cs")
s2 = open(p2, encoding="utf-8").read()
s2 = s2.replace("""    public override IEnumerable<CardKeyword> CanonicalKeywords =>
        IsUpgraded ? [] : [CardKeyword.Exhaust];""",
"""    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);""")
open(p2, "w", encoding="utf-8").write(s2)
print("LeaderAwakening fixed")

# 3) 驰轮车冲刺：补回 PerCard 变量
p3 = os.path.join(D, "FlamestriderBatch2.cs")
s3 = open(p3, encoding="utf-8").read()
s3 = s3.replace("""        new CalculationBaseVar(24m),
        new ExtraDamageVar(1m),""",
"""        new CalculationBaseVar(24m),
        new DynamicVar("PerCard", PerCardBase),
        new ExtraDamageVar(1m),""")
open(p3, "w", encoding="utf-8").write(s3)
print("FlamestriderCharge PerCard restored")

# 4) 强硬奋战描述去掉 Smash
pd = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json"
d = json.load(open(pd, encoding="utf-8"))
d["MAVUIKA-STUBBORN_STRUGGLE.description"] = "造成 {CalculatedDamage} 点伤害。\n若手中有状态牌，伤害大幅提高。\n[gold]夜魂加持[/gold]：伤害再提高 4 点。"
json.dump(d, open(pd, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("StubbornStruggle desc fixed")
