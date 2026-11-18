import json, re

# 1) 不稳定燃烧：升级多抽一张，去掉升级回能量的旧逻辑
p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\BraveBatch.cs"
s = open(p, encoding="utf-8").read()
s = s.replace("""    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];""",
"""    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);""")
s = s.replace("""        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);

        if (IsUpgraded)
        {
            await PlayerCmd.GainEnergy(1, Owner);
        }""",
"""        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);""")
open(p, "w", encoding="utf-8").write(s)
print("不稳定燃烧 升级改为多抽一张")

# 2) 火神形态：升级减费走官方 EnergyCost.UpgradeBy
p2 = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\PyroArchonForm.cs"
s2 = open(p2, encoding="utf-8").read()
s2 = s2.replace("""    protected override int CanonicalEnergyCost => IsUpgraded ? 2 : 3;""",
"""    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);""")
open(p2, "w", encoding="utf-8").write(s2)
print("火神形态 升级改为减一费")

# 3) 焚心：状态伤害可以被力量加成（去掉 Unpowered）
p3 = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\BraveBatch.cs"
s3 = open(p3, encoding="utf-8").read()
s3 = s3.replace("""            combatState.Enemies,
            Amount,
            ValueProp.Unpowered | ValueProp.Move,
            Owner);""",
"""            combatState.Enemies,
            Amount,
            ValueProp.Move,
            Owner);""")
open(p3, "w", encoding="utf-8").write(s3)
print("焚心的灼烧伤害改为可加成")

# 4) 文本
pd = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json"
d = json.load(open(pd, encoding="utf-8"))
d["MAVUIKA-UNSTABLE_BURNING.description"] = "失去 3 点生命，然后恢复 3 点生命，抽 {Cards:diff()} 张牌。"
json.dump(d, open(pd, "w", encoding="utf-8"), ensure_ascii=False, indent=2)

pp = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\powers.json"
pw = json.load(open(pp, encoding="utf-8"))
pw["MAVUIKA-BURNING_HEART_POWER.description"] = "每当你失去生命，对所有敌人造成 {Amount} 点伤害。"
pw["MAVUIKA-BURNING_HEART_POWER.smartDescription"] = "每当你失去生命，对所有敌人造成 {Amount} 点伤害。"
json.dump(pw, open(pp, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("文本已改")
