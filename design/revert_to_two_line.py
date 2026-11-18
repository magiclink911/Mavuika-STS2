# -*- coding: utf-8 -*-
"""把十张攻击牌改回「基础伤害 + 条件分支」的写法（描述与手牌显示回到原来）。"""
import os
import re

D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"


def replace_class(path, cls, new_text):
    s = open(path, encoding="utf-8").read()
    m = re.search(rf"public class {cls}\(", s)
    if not m:
        print("!! 找不到", cls)
        return
    brace = s.index("{", m.end())
    depth, i = 1, brace + 1
    while i < len(s) and depth > 0:
        if s[i] == "{":
            depth += 1
        elif s[i] == "}":
            depth -= 1
        i += 1
    head = s.rfind("/// <summary>", 0, m.start())
    start = head if head != -1 else m.start()
    s = s[:start] + new_text + s[i:]
    open(path, "w", encoding="utf-8").write(s)
    print("reverted", cls)


STRIKE = '''/// <summary>打击：5 点伤害；夜魂加持时额外 +2。</summary>
public class StrikeMavuika() : MavuikaCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    public const int BlessedBonus = 2;

    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(5m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var amount = DynamicVars.Damage.BaseValue + (Nightsoul.IsBlessed(Owner) ? BlessedBonus : 0m);

        await DamageCmd.Attack(amount)
            .FromCard(this)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}
'''

SIDE = '''/// <summary>横劈：造成伤害，夜魂加持时额外 +2。</summary>
public class SideSlash() : MavuikaCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    public const int BlessedBonus = 2;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(12m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var amount = DynamicVars.Damage.BaseValue + (Nightsoul.IsBlessed(Owner) ? BlessedBonus : 0m);

        await DamageCmd.Attack(amount)
            .FromCard(this)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}
'''

EMBER = '''/// <summary>不熄火种：打完回到手里。</summary>
public class UnquenchedEmber() : MavuikaCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public const int BlessedBonus = 1;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(7m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var amount = DynamicVars.Damage.BaseValue + (Nightsoul.IsBlessed(Owner) ? BlessedBonus : 0m);

        await DamageCmd.Attack(amount)
            .FromCard(this)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        await CardPileCmd.Add(this, PileType.Hand);
    }
}
'''

TAIL = '''/// <summary>尾焰：本回合打过驰轮车牌就更疼。</summary>
public class TailFlame() : MavuikaCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    public const int BonusWhenRiding = 6;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [.. FlamestriderHandler.TipsFor(this)];

    protected override bool ShouldGlowGoldInternal =>
        Owner.Creature.GetPower<FlamestriderRidingPower>() is not null;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(16m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var riding = Owner.Creature.GetPower<FlamestriderRidingPower>() is not null;
        var amount = DynamicVars.Damage.BaseValue + (riding ? BonusWhenRiding : 0m);

        await DamageCmd.Attack(amount)
            .FromCard(this)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}
'''

DEATH = '''/// <summary>濒死燃烧：血少的时候伤害翻倍。</summary>
public class DeathbedBlaze() : MavuikaCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(24m, ValueProp.Move),
        new DynamicVar("LowHpDamage", 48m)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(6m);
        DynamicVars["LowHpDamage"].UpgradeValueBy(12m);
    }

    protected bool IsWounded => Owner.Creature.CurrentHp * 2 < Owner.Creature.MaxHp;

    protected override bool ShouldGlowGoldInternal => IsWounded;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var amount = IsWounded ? DynamicVars["LowHpDamage"].BaseValue : DynamicVars.Damage.BaseValue;

        await DamageCmd.Attack(amount)
            .FromCard(this)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}
'''

FATE = '''/// <summary>织命重击：迸发夜魂，伤害翻倍。</summary>
public class FateWeaverStrike() : MavuikaCard(2, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    public const int BurstCost = 10;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.Get(Owner) >= BurstCost;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(12m, ValueProp.Move),
        new DynamicVar("BurstDamage", 24m)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(6m);
        DynamicVars["BurstDamage"].UpgradeValueBy(6m);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var amount = DynamicVars.Damage.BaseValue;

        if (Burst.CanPay(Owner, BurstCost))
        {
            await Burst.Pay(Owner, BurstCost, this);
            amount = DynamicVars["BurstDamage"].BaseValue;
        }

        await DamageCmd.Attack(amount)
            .FromCard(this)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}
'''

SUNFALL = '''/// <summary>坠日斩：对所有敌人造成伤害；迸发全部夜魂，每点提高伤害。</summary>
public class SunfallSlash() : MavuikaCard(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.Get(Owner) > 0;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(12m, ValueProp.Move),
        new DynamicVar("PerNightsoul", 1m)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4m);
        DynamicVars["PerNightsoul"].UpgradeValueBy(1m);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var spent = await Burst.PayAll(Owner, this);
        var amount = DynamicVars.Damage.BaseValue + spent * DynamicVars["PerNightsoul"].BaseValue;

        await DamageCmd.Attack(amount)
            .FromCard(this)
            .TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}
'''

BURNOUT = '''/// <summary>燃尽：迸发所有夜魂，每点加伤。</summary>
public class BurnOut() : MavuikaCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(20m, ValueProp.Move),
        new DynamicVar("PerNightsoul", 1m)
    ];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(8m);

    protected override bool ShouldGlowGoldInternal => Nightsoul.Get(Owner) > 0;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var spent = await Burst.PayAll(Owner, this);
        var amount = DynamicVars.Damage.BaseValue + spent * DynamicVars["PerNightsoul"].BaseValue;

        var command = await DamageCmd.Attack(amount)
            .FromCard(this)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        var killed = command.Results
            .SelectMany(results => results)
            .Any(result => result.WasTargetKilled);

        if (killed && spent > 0)
        {
            await Nightsoul.Gain(Owner, spent, this);
        }
    }
}
'''

STUBBORN = '''/// <summary>强硬奋战：手上有状态牌就打得特别疼。</summary>
public class StubbornStruggle() : MavuikaCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public const int BlessedPain = 4;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal =>
        PileType.Hand.GetPile(Owner).Cards.Any(c => c.Type == CardType.Status);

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

CHARGE = '''/// <summary>驰轮车冲刺：每消耗过一张燃素就加伤。</summary>
public class FlamestriderCharge() : MavuikaCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

    public const int PerCardBase = 4;
    public const int PerCardUpgraded = 6;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [.. FlamestriderHandler.TipsFor(this), HoverTipFactory.FromCard<Phlogiston>(IsUpgraded)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(24m, ValueProp.Move),
        new DynamicVar("PerCard", PerCardBase)
    ];

    protected override void OnUpgrade() => DynamicVars["PerCard"].UpgradeValueBy(PerCardUpgraded - PerCardBase);

    private static int CountPhlogiston(Player player) =>
        PileType.Exhaust.GetPile(player).Cards.Count(card => card is Phlogiston);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var per = IsUpgraded ? PerCardUpgraded : PerCardBase;
        var amount = DynamicVars.Damage.BaseValue + CountPhlogiston(Owner) * per;

        await DamageCmd.Attack(amount)
            .FromCard(this)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}
'''

replace_class(os.path.join(D, "StrikeMavuika.cs"), "StrikeMavuika", STRIKE)
replace_class(os.path.join(D, "SideSlash.cs"), "SideSlash", SIDE)
replace_class(os.path.join(D, "RareBatch.cs"), "UnquenchedEmber", EMBER)
replace_class(os.path.join(D, "FlameBatch.cs"), "TailFlame", TAIL)
replace_class(os.path.join(D, "BurnStreamCards.cs"), "DeathbedBlaze", DEATH)
replace_class(os.path.join(D, "FateWeaverStrike.cs"), "FateWeaverStrike", FATE)
replace_class(os.path.join(D, "SunfallSlash.cs"), "SunfallSlash", SUNFALL)
replace_class(os.path.join(D, "FlamestriderBatch2.cs"), "BurnOut", BURNOUT)
replace_class(os.path.join(D, "BraveBatch.cs"), "StubbornStruggle", STUBBORN)
replace_class(os.path.join(D, "FlamestriderBatch2.cs"), "FlamestriderCharge", CHARGE)
