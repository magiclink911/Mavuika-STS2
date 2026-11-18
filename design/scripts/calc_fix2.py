import re, os
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"

def replace_class(path, cls, new_text):
    s = open(path, encoding="utf-8").read()
    m = re.search(rf"public class {cls}\(", s)
    if not m:
        print("!! 找不到", cls); return
    brace = s.index("{", m.end())
    depth, i = 1, brace + 1
    while i < len(s) and depth > 0:
        if s[i] == "{": depth += 1
        elif s[i] == "}": depth -= 1
        i += 1
    # 保留类前的注释块
    head = s.rfind("/// <summary>", 0, m.start())
    start = head if head != -1 else m.start()
    s = s[:start] + new_text + s[i:]
    for u in ("using MegaCrit.Sts2.Core.Models;", "using MegaCrit.Sts2.Core.Entities.Creatures;"):
        if u not in s:
            s = s.replace("using MegaCrit.Sts2.Core.Entities.Cards;",
                          "using MegaCrit.Sts2.Core.Entities.Cards;\n" + u, 1)
    open(path, "w", encoding="utf-8").write(s)
    print("rewrote", cls)

TRIO = """    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar({base}m),
        new ExtraDamageVar(1m),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(
            (CardModel card, Creature? target) => {mult})
    ];"""

STRIKE = f'''/// <summary>打击：5 点伤害；夜魂加持时再 +2。</summary>
public class StrikeMavuika() : MavuikaCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{{
    public const int BlessedBonus = 2;

    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

{TRIO.format(base=5, mult="card.Owner is not null && Nightsoul.IsBlessed(card.Owner) ? BlessedBonus : 0m")}

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(3m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {{
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }}
}}
'''

FATE = f'''/// <summary>织命重击：迸发夜魂，伤害翻倍。</summary>
public class FateWeaverStrike() : MavuikaCard(2, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{{
    public const int BurstCost = 10;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.Get(Owner) >= BurstCost;

{TRIO.format(base=12, mult="card.Owner is not null && Burst.CanPay(card.Owner, BurstCost) ? 12m : 0m")}

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(6m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {{
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        if (Burst.CanPay(Owner, BurstCost))
        {{
            await Burst.Pay(Owner, BurstCost, this);
        }}

        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }}
}}
'''

SUNFALL = f'''/// <summary>坠日斩：对所有敌人造成伤害；迸发全部夜魂，每点提高伤害。</summary>
public class SunfallSlash() : MavuikaCard(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.Get(Owner) > 0;

{TRIO.format(base=12, mult="card.Owner is null ? 0m : Math.Min(Nightsoul.Get(card.Owner), MainFile.MaxBurstPerTrigger) * (card.IsUpgraded ? 2m : 1m)")}

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(4m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {{
        await Burst.PayAll(Owner, this);

        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this)
            .TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }}
}}
'''

replace_class(os.path.join(D, "StrikeMavuika.cs"), "StrikeMavuika", STRIKE)
replace_class(os.path.join(D, "FateWeaverStrike.cs"), "FateWeaverStrike", FATE)
replace_class(os.path.join(D, "SunfallSlash.cs"), "SunfallSlash", SUNFALL)
