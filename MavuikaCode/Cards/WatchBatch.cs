using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>夜巡者：每次获得或消耗夜魂时获得 1(2) 点格挡；退出夜魂加持时额外获得 5(7) 点格挡。</summary>
public class NightWarden() : MavuikaCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Extinguish)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("BlockGain", 1m),
        new DynamicVar("ExitBlock", 5m)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars["BlockGain"].UpgradeValueBy(1m);
        DynamicVars["ExitBlock"].UpgradeValueBy(2m);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<NightWardenPower>(
            choiceContext, Owner.Creature, DynamicVars["BlockGain"].BaseValue, Owner.Creature, this);
        if (Owner.Creature.GetPower<NightWardenPower>() is { } power)
        {
            power.AddExitBlock(DynamicVars["ExitBlock"].BaseValue);
        }
    }
}

/// <summary>夜巡者的能力本体：由 Nightsoul.Gain、Burst.Pay 与 OnExitedBlessed 统一回调。</summary>
public class NightWardenPower : Powers.MavuikaPower
{
    private decimal _exitBlock;

    protected override void AfterCloned()
    {
        base.AfterCloned();
        _exitBlock = 0m;
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("ExitBlock", 0m)];

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public void AddExitBlock(decimal delta)
    {
        _exitBlock += delta;
        DynamicVars["ExitBlock"].BaseValue = _exitBlock;
        InvokeDisplayAmountChanged();
    }

    /// <summary>夜魂一有进出就给的格挡。</summary>
    public static async Task OnNightsoulTouched(Player player)
    {
        if (player.Creature.GetPower<NightWardenPower>() is not { } power || power.Amount <= 0)
        {
            return;
        }

        power.Flash();
        await CreatureCmd.GainBlock(player.Creature, power.Amount, ValueProp.Unpowered, null);
    }

    /// <summary>退出夜魂加持时额外获得 5(7) 点格挡（按打出张数累计）。</summary>
    public static async Task OnExitedBlessed(Player player)
    {
        if (player.Creature.GetPower<NightWardenPower>() is not { } power || power.Amount <= 0)
        {
            return;
        }

        power.Flash();
        var bonus = power._exitBlock > 0m ? power._exitBlock : power.Amount * 5m;
        await CreatureCmd.GainBlock(player.Creature, bonus, ValueProp.Unpowered, null);
    }
}

/// <summary>熔火：每当你燃火或熄火时获得力量。</summary>
public class MoltenFlame() : MavuikaCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromKeyword(MavuikaKeywords.Ignite),
        HoverTipFactory.FromKeyword(MavuikaKeywords.Extinguish)
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("StrengthGain", 1m)];

    protected override void OnUpgrade() => DynamicVars["StrengthGain"].UpgradeValueBy(1m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<MoltenFlamePower>(
            choiceContext, Owner.Creature, DynamicVars["StrengthGain"].BaseValue, Owner.Creature, this);
    }
}

/// <summary>熔火的能力本体：每当进入或退出夜魂加持时获得 Amount 点力量。</summary>
public class MoltenFlamePower : Powers.MavuikaPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public static async Task OnTransitioned(Player player)
    {
        if (player.Creature.GetPower<MoltenFlamePower>() is not { } power || power.Amount <= 0)
        {
            return;
        }

        power.Flash();
        await PowerCmd.Apply<StrengthPower>(
            new ThrowingPlayerChoiceContext(), player.Creature, power.Amount, player.Creature, null);
    }
}

/// <summary>火墙：获得格挡，下回合开始抽牌（使用官方 DrawCardsNextTurnPower 与 ModifyBlockAdditive）。</summary>
public class FireWall() : MavuikaCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    public const int BlessedBonus = 3;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(7m, ValueProp.Move),
        new CardsVar(2),
        CombatTracker.BlessedFlagVar()
    ];

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3m);

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    public override decimal ModifyBlockAdditive(
        Creature target, decimal block, ValueProp props, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (cardSource != this || Owner is null || target != Owner.Creature || !Nightsoul.IsBlessed(Owner))
        {
            return 0m;
        }

        return BlessedBonus;
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);

        await PowerCmd.Apply<DrawCardsNextTurnPower>(
            choiceContext, Owner.Creature, DynamicVars.Cards.BaseValue, Owner.Creature, this);
    }
}
