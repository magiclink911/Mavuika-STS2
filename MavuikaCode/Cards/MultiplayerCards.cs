using System.Linq;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>炎花献礼（多人专用）：给队友的抽牌堆塞燃素。</summary>
public class BlossomOffering() : MavuikaCard(1, CardType.Skill, CardRarity.Rare, TargetType.AllAllies)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<Phlogiston>(IsUpgraded)];

    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Count", 3m)];

    protected override void OnUpgrade() => DynamicVars["Count"].UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var combat = Owner.Creature.CombatState;
        if (combat is null)
        {
            return;
        }

        var count = DynamicVars["Count"].IntValue;

        foreach (var teammate in combat.Players.Where(p => p != Owner))
        {
            await PhlogistonFactory.Push(choiceContext, teammate, count, false, topOfDeck: false);
        }
    }
}

/// <summary>领袖的觉悟（多人专用）：本回合每花 1 点能量，队友获得力量与敏捷。</summary>
public class LeaderAwakening() : MavuikaCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<LeaderAwakeningPower>(
            choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }
}

/// <summary>领袖的觉悟的本体：盯着本回合消耗的能量，转成队友的力量与敏捷。</summary>
public class LeaderAwakeningPower : Powers.MavuikaPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var spent = cardPlay.Resources.EnergySpent;
        if (spent <= 0 || Owner.Player is not { } me)
        {
            return;
        }

        var combat = Owner.CombatState;
        if (combat is null)
        {
            return;
        }

        var teammates = combat.Players.Where(p => p != me).ToList();
        if (teammates.Count == 0)
        {
            return;
        }

        Flash();

        foreach (var mate in teammates)
        {
            await PowerCmd.Apply<StrengthPower>(
                choiceContext, mate.Creature, spent, me.Creature, null);
            await PowerCmd.Apply<DexterityPower>(
                choiceContext, mate.Creature, spent, me.Creature, null);
        }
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
