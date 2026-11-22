using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Cards.DynamicVars;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>百炼之躯：失去生命换永久力量。</summary>
public class TemperedBody() : MavuikaCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    public const int StrengthGain = 3;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new HpLossVar(5m)];

    protected override void OnUpgrade() => DynamicVars.HpLoss.UpgradeValueBy(-3m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.Damage(
            choiceContext, Owner.Creature, DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);

        await PowerCmd.Apply<StrengthPower>(
            choiceContext, Owner.Creature, StrengthGain, Owner.Creature, this);
    }
}

/// <summary>夜魂熔铸：迸发 5 点夜魂抽牌；若以此法退出夜魂加持，额外获得 1 点能量。</summary>
public class NightsoulForging() : MavuikaCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst)];

    public const int Cost = 5;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(2),
        new DynamicVar("NightsoulCost", Cost)
    ];

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);

    protected override bool ShouldGlowGoldInternal => Burst.CanPay(Owner, Cost);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!Burst.CanPay(Owner, Cost))
        {
            return;
        }

        var wasBlessed = Nightsoul.IsBlessed(Owner);
        await Burst.Pay(Owner, Cost, this);
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);

        if (wasBlessed && !Nightsoul.IsBlessed(Owner))
        {
            await PlayerCmd.GainEnergy(1, Owner);
        }
    }
}

/// <summary>燎原：全体伤害；若本回合退出过夜魂加持，这张牌的耗能变为 0（费用钩子统一在 FlamestriderHandler 处理）。</summary>
public class PrairieFire() : MavuikaCard(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(20m, ValueProp.Move)
    ];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6m);

    protected override bool ShouldGlowGoldInternal =>
        CombatTracker.HasExitedBlessedThisTurn(Owner, CombatState);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}

/// <summary>死境：回复生命（半血以下大幅提升），夜魂加持再多回 4 点，消耗。</summary>
public class DeathsThreshold() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    public const int BlessedBonus = 4;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HealVar(6m),
        new DynamicVar("LowHeal", 12m),
        ModCardVars.Computed("BlessedHeal", static ctx => ctx.GetCardBaseValueOrDefault("Heal") + BlessedBonus, baseValue: 10m),
        ModCardVars.Computed("BlessedLowHeal", static ctx => ctx.GetCardBaseValueOrDefault("LowHeal") + BlessedBonus, baseValue: 16m),
        CombatTracker.BlessedFlagVar()
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Heal.UpgradeValueBy(2m);
        DynamicVars["LowHeal"].UpgradeValueBy(4m);
    }

    private bool IsLowHp => Owner.Creature.CurrentHp * 2 <= Owner.Creature.MaxHp;

    protected override bool ShouldGlowGoldInternal => IsLowHp || Nightsoul.IsBlessed(Owner);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var baseHeal = IsLowHp ? DynamicVars["LowHeal"].BaseValue : DynamicVars.Heal.BaseValue;
        var amount = baseHeal + (Nightsoul.IsBlessed(Owner) ? BlessedBonus : 0m);

        await CreatureCmd.Heal(Owner.Creature, amount);
    }
}
