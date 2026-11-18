import json
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"

# 1) 驰轮车冲刺：36 -> 30
p = D + r"\FlamestriderBatch2.cs"
s = open(p, encoding="utf-8").read()
s = s.replace("new DamageVar(36m, ValueProp.Move),", "new DamageVar(30m, ValueProp.Move),")
open(p, "w", encoding="utf-8").write(s)
print("charge 36->30")

# 2) 毫无破绽：额外 4/5 改成变量
p = D + r"\RareBatch.cs"
s = open(p, encoding="utf-8").read()
s = s.replace("""    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(8m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3m);""",
"""    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(8m, ValueProp.Move),
        new DynamicVar("Extra", 4m)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3m);
        DynamicVars["Extra"].UpgradeValueBy(1m);
    }""")
s = s.replace("""        var block = DynamicVars.Block.BaseValue
                    + (attacks > 0 ? (IsUpgraded ? 5m : 4m) : 0m)""",
"""        var block = DynamicVars.Block.BaseValue
                    + (attacks > 0 ? DynamicVars["Extra"].BaseValue : 0m)""")
# 3) 强硬奋战：36/40 改成变量
s = s.replace("""    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(9m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);""",
"""    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(9m, ValueProp.Move),
        new DynamicVar("Smash", 36m)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
        DynamicVars["Smash"].UpgradeValueBy(4m);
    }""")
s = s.replace("""            ? BaseSmash + (IsUpgraded ? 4 : 0) + (Nightsoul.IsBlessed(Owner) ? BlessedPain : 0)""",
"""            ? DynamicVars["Smash"].BaseValue + (Nightsoul.IsBlessed(Owner) ? BlessedPain : 0)""")
# 4) 纳塔之誓：30/24 与 10/8 改成变量
s = s.replace("""public class NatlanOath() : MavuikaCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override async Task OnPlay""",
"""public class NatlanOath() : MavuikaCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("BurstCost", 30m),
        new DynamicVar("Chunk", 10m)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars["BurstCost"].UpgradeValueBy(-6m);
        DynamicVars["Chunk"].UpgradeValueBy(-2m);
    }

    protected override async Task OnPlay""")
s = s.replace("""        var per = IsUpgraded ? 8 : 10;
        var total = IsUpgraded ? 24 : 30;""",
"""        var per = DynamicVars["Chunk"].IntValue;
        var total = DynamicVars["BurstCost"].IntValue;""")
open(p, "w", encoding="utf-8").write(s)
print("three cards var-ized")

pd = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json"
d = json.load(open(pd, encoding="utf-8"))
d["MAVUIKA-FLAWLESS_GUARD.description"] = "获得 {Block:diff()} 点[gold]格挡[/gold]；若本回合打出过攻击牌，额外获得 {Extra:diff()} 点。\n[gold]夜魂加持[/gold]：额外获得 3 点[gold]格挡[/gold]。"
d["MAVUIKA-STUBBORN_STRUGGLE.description"] = "造成 {Damage:diff()} 点伤害；若手中有状态牌，改为造成 {Smash:diff()} 点伤害。\n[gold]夜魂加持[/gold]：伤害增加 4 点。"
d["MAVUIKA-NATLAN_OATH.description"] = "[gold]迸发[/gold] {BurstCost:diff()} 点[gold]夜魂[/gold]：每 {Chunk:diff()} 点获得 1 点能量与 1 点[gold]力量[/gold]。"
json.dump(d, open(pd, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("loc updated")
