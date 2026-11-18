import re
p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\SurgeBatch.cs"
s = open(p, encoding="utf-8").read()

# 落日：改成计算伤害
old = s[s.index("/// <summary>落日"):s.index("/// <summary>记录本场战斗累计获得的夜魂值")]
new = '''/// <summary>落日：伤害等于本场战斗累计获得的夜魂值（含开局遗物那份）。</summary>
public class SunsFall() : MavuikaCard(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public const decimal BlessedRatio = 0.2m;

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(0m),
        new ExtraDamageVar(1m),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(
            (CardModel card, Creature? _) =>
            {
                if (card.Owner is not { } owner)
                {
                    return 0m;
                }

                var total = NightsoulLedgerPower.TotalOf(owner.Creature);
                return Nightsoul.IsBlessed(owner) ? Math.Floor(total * (1m + BlessedRatio)) : total;
            })
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}

'''
s = s.replace(old, new)

# 英杰之焰：改成计算伤害
i = s.index("/// <summary>英杰之焰")
j = s.index("/// <summary>血焰")
new2 = '''/// <summary>英杰之焰：伤害等于当前夜魂的一半，不消耗夜魂。</summary>
public class HeroicFlame() : MavuikaCard(1, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override bool ShouldGlowGoldInternal => Nightsoul.Get(Owner) > 0;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(0m),
        new ExtraDamageVar(1m),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(
            (CardModel card, Creature? _) =>
                card.Owner is null ? 0m : Math.Floor(Nightsoul.Get(card.Owner) / 2m))
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this)
            .TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}

'''
s = s[:i] + new2 + s[j:]
open(p, "w", encoding="utf-8").write(s)
print("sunsfall + heroicflame -> calculated damage")

# BlessedText 里这两张不再自己算数字（交给卡面变量）
p2 = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\BlessedText.cs"
s2 = open(p2, encoding="utf-8").read()
s2 = s2.replace('            Cards.SunsFall => "造成等同于本场累计获得[gold]夜魂[/gold]值 120% 的伤害。",\n', "")
open(p2, "w", encoding="utf-8").write(s2)
print("blessed text cleaned")
