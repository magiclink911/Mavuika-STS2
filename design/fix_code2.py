p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\FlamestriderBatch2.cs"
s = open(p, encoding="utf-8").read()
s = s.replace("new DamageVar(30m, ValueProp.Move),", "new DamageVar(24m, ValueProp.Move),")
s = s.replace("""    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(6m);
        DynamicVars["PerCard"].UpgradeValueBy(PerCardUpgraded - PerCardBase);
    }""",
"""    protected override void OnUpgrade()
    {
        // 敲过只加每张燃素的加成，不加基础伤害。
        DynamicVars["PerCard"].UpgradeValueBy(PerCardUpgraded - PerCardBase);
    }""")
open(p, "w", encoding="utf-8").write(s)
print("charge code updated")

p2 = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\SurgeBatch.cs"
s2 = open(p2, encoding="utf-8").read()
s2 = s2.replace("public const int Threshold = 40;", "public const int Threshold = 30;")
s2 = s2.replace("""public class LeyLineCommunion() : MavuikaCard(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    public const int Threshold = 30;""",
"""public class LeyLineCommunion() : MavuikaCard(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    public const int Threshold = 30;

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);""")
open(p2, "w", encoding="utf-8").write(s2)
print("leyline code updated")
