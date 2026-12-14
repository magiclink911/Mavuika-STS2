using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Cards.DynamicVars;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>百炼之躯：失去 5 点生命换 4(6) 点永久力量。</summary>
public class TemperedBody() : MavuikaCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StrengthPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HpLossVar(5m),
        new DynamicVar("StrengthGain", 4m)
    ];

    protected override void OnUpgrade() => DynamicVars["StrengthGain"].UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.Damage(
            choiceContext, Owner.Creature, DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);

        await PowerCmd.Apply<StrengthPower>(
            choiceContext, Owner.Creature, DynamicVars["StrengthGain"].BaseValue, Owner.Creature, this);
    }
}

/// <summary>夜魂熔铸：迸发 5 点夜魂抽牌；若以此法退出夜魂加持，额外获得 1 点能量。</summary>
public class NightsoulForging() : MavuikaCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromKeyword(MavuikaKeywords.Burst),
        NightsoulHoverTip,
        HoverTipFactory.FromKeyword(MavuikaKeywords.Extinguish),
        EnergyHoverTip
    ];

    public const int Cost = 5;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(2),
        new DynamicVar("NightsoulCost", Cost),
        new EnergyVar(1)
    ];

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);

    protected override bool ShouldGlowGoldInternal => Burst.CanPay(Owner, Cost);

    protected override bool IsPlayable => Burst.CanPay(Owner, Cost);

    public override bool ShouldPlay(CardModel card, AutoPlayType _) =>
        card != this || IsPlayable;

    public override LocString? GetCustomUnplayableDialogue() =>
        IsPlayable ? null : new LocString("cards", "MAVUIKA-NIGHTSOUL_FORGING.unplayableDialogue");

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
            await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, Owner);
        }
    }
}

/// <summary>燎原：全体伤害；若本回合退出过夜魂加持，这张牌的耗能变为 0（费用钩子统一在 FlamestriderHandler 处理）。</summary>
public class PrairieFire() : MavuikaCard(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Extinguish)];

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

/// <summary>死境：回复 5(6) 点生命（半血以下改为 10(12) 点），夜魂加持时获得等同于实际回复量的格挡，消耗。</summary>
public class DeathsThreshold() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool CanBeGeneratedInCombat => false;

    public override bool GainsBlock => true;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HealVar(5m),
        new DynamicVar("LowHeal", 10m),
        CombatTracker.BlessedFlagVar()
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Heal.UpgradeValueBy(1m);
        DynamicVars["LowHeal"].UpgradeValueBy(2m);
    }

    private bool IsLowHp => Owner.Creature.CurrentHp * 2 <= Owner.Creature.MaxHp;

    protected override bool ShouldGlowGoldInternal => IsLowHp || Nightsoul.IsBlessed(Owner);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var wasLowHp = IsLowHp;
        var targetHeal = wasLowHp ? DynamicVars["LowHeal"].BaseValue : DynamicVars.Heal.BaseValue;
        var hpBefore = Owner.Creature.CurrentHp;

        await CreatureCmd.Heal(Owner.Creature, targetHeal);

        var actualHealed = Math.Max(0m, Owner.Creature.CurrentHp - hpBefore);
        if (Nightsoul.IsBlessed(Owner) && actualHealed > 0m)
        {
            await CreatureCmd.GainBlock(Owner.Creature, actualHealed, ValueProp.Unpowered, cardPlay);
        }
    }
}
