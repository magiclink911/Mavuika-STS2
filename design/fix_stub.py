p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\BraveBatch.cs"
s = open(p, encoding="utf-8").read()
start = s.index("/// <summary>强硬奋战")
end = s.index("/// <summary>不稳定燃烧")
new = '''/// <summary>强硬奋战：手上有状态牌就打得特别疼。</summary>
public class StubbornStruggle() : MavuikaCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public const int BlessedPain = 4;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(9m, ValueProp.Move),
        new DynamicVar("Smash", 36m)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
        DynamicVars["Smash"].UpgradeValueBy(4m);
    }

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal =>
        PileType.Hand.GetPile(Owner).Cards.Any(c => c.Type == CardType.Status);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var hasStatus = PileType.Hand.GetPile(Owner).Cards.Any(c => c.Type == CardType.Status);
        var amount = (hasStatus ? DynamicVars["Smash"].BaseValue : DynamicVars.Damage.BaseValue)
                     + (Nightsoul.IsBlessed(Owner) ? BlessedPain : 0m);

        await DamageCmd.Attack(amount)
            .FromCard(this)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}

'''
s = s[:start] + new + s[end:]
open(p, "w", encoding="utf-8").write(s)
print("stubborn rewritten")

# 沟通地脉显示累计
p2 = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\SurgeBatch.cs"
s2 = open(p2, encoding="utf-8").read()
if "DisplayAmount" not in s2:
    s2 = s2.replace("    public override PowerStackType StackType => PowerStackType.Single;\n\n    public static async Task OnGained",
                    "    public override PowerStackType StackType => PowerStackType.Single;\n\n    /// <summary>图标上显示累计获得的夜魂。</summary>\n    public override int DisplayAmount => _accumulated;\n\n    public static async Task OnGained")
    open(p2, "w", encoding="utf-8").write(s2)
    print("leyline counter added")
