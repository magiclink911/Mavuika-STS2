using System.Linq;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>暴力摩托：塞三张燃素，本回合每打一张燃素额外得 1 能量；加持时再放一张到手牌。</summary>
public class MotorViolence() : MavuikaCard(3, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public const int PushCount = 3;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        .. FlamestriderHandler.TipsFor(this),
        HoverTipFactory.FromCard<Phlogiston>(IsUpgraded),
        HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed),
        EnergyHoverTip
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        CombatTracker.BlessedFlagVar(),
        new EnergyVar(1)
    ];

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PhlogistonFactory.Push(choiceContext, Owner, PushCount, IsUpgraded, topOfDeck: false);

        await PowerCmd.Apply<MotorViolencePower>(
            choiceContext, Owner.Creature, 1m, Owner.Creature, this);

        if (Nightsoul.IsBlessed(Owner))
        {
            await PhlogistonFactory.PushToHand(choiceContext, Owner, 1, IsUpgraded);
        }
    }
}

/// <summary>暴力摩托的临时能力：本回合每打一张燃素给 1 能量，回合结束消失。</summary>
public class MotorViolencePower : Powers.MavuikaPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is not Phlogiston || Owner.Player is not { } player || cardPlay.Card.Owner != player)
        {
            return;
        }

        Flash();
        await PlayerCmd.GainEnergy((int)Amount, player);
    }

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            await PowerCmd.Remove(this);
        }
    }
}
