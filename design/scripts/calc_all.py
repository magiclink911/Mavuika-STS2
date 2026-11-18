# -*- coding: utf-8 -*-
"""把十张攻击牌改成 CalculatedDamageVar，让拖拽预览显示真实伤害。"""
import glob
import json
import os
import re

D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"


def replace_class(path, cls, new_text):
    s = open(path, encoding="utf-8").read()
    m = re.search(rf"/// <summary>[^\n]*</summary>\npublic class {cls}\(", s)
    if not m:
        print("!! 找不到", cls)
        return
    brace = s.index("{", s.index(f"public class {cls}(", m.start()))
    depth, i = 1, brace + 1
    while i < len(s) and depth > 0:
        if s[i] == "{":
            depth += 1
        elif s[i] == "}":
            depth -= 1
        i += 1
    s = s[:m.start()] + new_text + s[i:]
    if "using MegaCrit.Sts2.Core.Models;" not in s:
        s = s.replace("using MegaCrit.Sts2.Core.Localization.DynamicVars;",
                      "using MegaCrit.Sts2.Core.Localization.DynamicVars;\nusing MegaCrit.Sts2.Core.Models;", 1)
    if "using MegaCrit.Sts2.Core.Entities.Creatures;" not in s:
        s = s.replace("using MegaCrit.Sts2.Core.Entities.Cards;",
                      "using MegaCrit.Sts2.Core.Entities.Cards;\nusing MegaCrit.Sts2.Core.Entities.Creatures;", 1)
    open(path, "w", encoding="utf-8").write(s)
    print("rewrote", cls)


TRIO = """    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar({base}m),
        new ExtraDamageVar(1m),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(
            (CardModel card, Creature? target) => {mult})
    ];"""


def trio(base, mult):
    return TRIO.format(base=base, mult=mult)


cards = {}

cards[("StrikeMavuika.cs", "StrikeMavuika")] = f'''/// <summary>打击：5 点伤害；夜魂加持时再 +2。</summary>
public class StrikeMavuika() : MavuikaCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{{
    public const int BlessedBonus = 2;

    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

{trio(5, "card.Owner is not null && Nightsoul.IsBlessed(card.Owner) ? BlessedBonus : 0m")}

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

cards[("SideSlash.cs", "SideSlash")] = f'''/// <summary>横劈：造成伤害，夜魂加持时再 +2。</summary>
public class SideSlash() : MavuikaCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{{
    public const int BlessedBonus = 2;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

{trio(12, "card.Owner is not null && Nightsoul.IsBlessed(card.Owner) ? BlessedBonus : 0m")}

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(4m);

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

cards[("RareBatch.cs", "UnquenchedEmber")] = f'''/// <summary>不熄火种：打完回到手里。</summary>
public class UnquenchedEmber() : MavuikaCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{{
    public const int BlessedBonus = 1;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

{trio(7, "card.Owner is not null && Nightsoul.IsBlessed(card.Owner) ? BlessedBonus : 0m")}

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {{
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        await CardPileCmd.Add(this, PileType.Hand);
    }}
}}
'''

cards[("FlameBatch.cs", "TailFlame")] = f'''/// <summary>尾焰：本回合打过驰轮车牌就更疼。</summary>
public class TailFlame() : MavuikaCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{{
    public const int BonusWhenRiding = 6;

    protected override IEnumerable<CardTag> CanonicalTags => [CardTag.Flamestrider];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [.. FlamestriderHandler.TipsFor(this)];

    protected override bool ShouldGlowGoldInternal =>
        Owner.Creature.GetPower<FlamestriderRidingPower>() is not null;

{trio(16, "(card.Owner?.Creature?.GetPower<FlamestriderRidingPower>() is not null ? BonusWhenRiding : 0m)")}

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(4m);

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

cards[("BurnStreamCards.cs", "DeathbedBlaze")] = f'''/// <summary>濒死燃烧：血少的时候伤害翻倍。</summary>
public class DeathbedBlaze() : MavuikaCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{{
    protected bool IsWounded => Owner.Creature.CurrentHp * 2 < Owner.Creature.MaxHp;

    protected override bool ShouldGlowGoldInternal => IsWounded;

{trio(24, "(card.Owner is not null && card.Owner.Creature.CurrentHp * 2 < card.Owner.Creature.MaxHp ? (card.IsUpgraded ? 30m : 24m) : 0m)")}

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(6m);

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

cards[("FateWeaverStrike.cs", "FateWeaverStrike")] = f'''/// <summary>织命重击：迸发夜魂，伤害翻倍。</summary>
public class FateWeaverStrike() : MavuikaCard(2, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{{
    public const int BurstCost = 10;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.Get(Owner) >= BurstCost;

{trio(12, "(card.Owner is not null && Burst.CanPay(card.Owner, BurstCost) ? 12m : 0m)")}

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

cards[("SunfallSlash.cs", "SunfallSlash")] = f'''/// <summary>坠日斩：迸发所有夜魂，每点额外伤害。</summary>
public class SunfallSlash() : MavuikaCard(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.Get(Owner) > 0;

{trio(12, "card.Owner is null ? 0m : Math.Min(Nightsoul.Get(card.Owner), MainFile.MaxBurstPerTrigger) * (card.IsUpgraded ? 2m : 1m)")}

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

cards[("FlamestriderBatch2.cs", "BurnOut")] = f'''/// <summary>燃尽：迸发所有夜魂，每点加伤。</summary>
public class BurnOut() : MavuikaCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.Get(Owner) > 0;

{trio(20, "card.Owner is null ? 0m : Math.Min(Nightsoul.Get(card.Owner), MainFile.MaxBurstPerTrigger)")}

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(8m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {{
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var spent = await Burst.PayAll(Owner, this);

        var command = await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        var killed = command.Results
            .SelectMany(results => results)
            .Any(result => result.WasTargetKilled);

        if (killed && spent > 0)
        {{
            await Nightsoul.Gain(Owner, spent, this);
        }}
    }}
}}
'''

cards[("BraveBatch.cs", "StubbornStruggle")] = f'''/// <summary>强硬奋战：手上有状态牌就打得特别疼。</summary>
public class StubbornStruggle() : MavuikaCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{{
    public const int BlessedPain = 4;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal =>
        PileType.Hand.GetPile(Owner).Cards.Any(c => c.Type == CardType.Status);

{trio(9, "(card.Owner is null ? 0m : (HasStatus(card.Owner) ? (card.IsUpgraded ? 28m : 27m) : 0m) + (Nightsoul.IsBlessed(card.Owner) ? BlessedPain : 0m))")}

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(3m);

    private static bool HasStatus(Player player) =>
        PileType.Hand.GetPile(player).Cards.Any(c => c.Type == CardType.Status);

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

cards[("FlamestriderBatch2.cs", "FlamestriderCharge")] = f'''/// <summary>驰轮车冲刺：每消耗过一张燃素就加伤。</summary>
public class FlamestriderCharge() : MavuikaCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

    public const int PerCardBase = 4;
    public const int PerCardUpgraded = 6;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [.. FlamestriderHandler.TipsFor(this), HoverTipFactory.FromCard<Phlogiston>(IsUpgraded)];

{trio(24, "card.Owner is null ? 0m : CountPhlogiston(card.Owner) * (card.IsUpgraded ? PerCardUpgraded : PerCardBase)")}

    protected override void OnUpgrade() => DynamicVars["PerCard"].UpgradeValueBy(PerCardUpgraded - PerCardBase);

    private static int CountPhlogiston(Player player) =>
        PileType.Exhaust.GetPile(player).Cards.Count(card => card is Phlogiston);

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

for (fn, cls), text in cards.items():
    replace_class(os.path.join(D, fn), cls, text)

# 描述占位符换成 {CalculatedDamage}
pd = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json"
d = json.load(open(pd, encoding="utf-8"))
for key in list(d):
    if not key.endswith(".description"):
        continue
    v = d[key]
    if "{Damage:diff()}" in v:
        d[key] = v.replace("{Damage:diff()}", "{CalculatedDamage}")
json.dump(d, open(pd, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("descriptions updated")
