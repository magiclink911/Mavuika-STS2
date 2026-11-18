import re

def replace_class(path, cls, new_text):
    s = open(path, encoding="utf-8").read()
    m = re.search(rf"/// <summary>[^\n]*</summary>\npublic class {cls}\(", s)
    if not m:
        print("找不到类", cls); return
    start = m.start()
    brace = s.index("{", s.index(f"public class {cls}(", start))
    depth = 1; i = brace + 1
    while i < len(s) and depth > 0:
        if s[i] == "{": depth += 1
        elif s[i] == "}": depth -= 1
        i += 1
    s = s[:start] + new_text + s[i:]
    open(path, "w", encoding="utf-8").write(s)
    print("replaced", cls)

SUNS = '''/// <summary>落日：伤害等于本场战斗累计获得的夜魂值（含开局遗物那份）。</summary>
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

HERO = '''/// <summary>英杰之焰：伤害等于当前夜魂的一半，不消耗夜魂。</summary>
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
replace_class(r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\SurgeBatch.cs", "SunsFall", SUNS)
replace_class(r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\BraveBatch.cs", "HeroicFlame", HERO)
