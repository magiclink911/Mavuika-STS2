using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using Mavuika.MavuikaCode.Powers;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>火种收集：零费攒夜魂，下回合抽一张牌。</summary>
public class EmberGathering() : MavuikaCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("NightsoulGain", 6m),
        new CardsVar(1)
    ];

    protected override void OnUpgrade() => DynamicVars["NightsoulGain"].UpgradeValueBy(3m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Nightsoul.Gain(Owner, DynamicVars["NightsoulGain"].IntValue, this);
        await PowerCmd.Apply<MegaCrit.Sts2.Core.Models.Powers.DrawCardsNextTurnPower>(
            choiceContext, Owner.Creature, DynamicVars.Cards.BaseValue, Owner.Creature, this);
    }
}

/// <summary>燃素凝练：把夜魂值翻倍。</summary>
public class PhlogistonCondense() : MavuikaCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var current = Nightsoul.Get(Owner);
        if (current <= 0)
        {
            return;
        }

        await Nightsoul.Gain(Owner, current, this);
    }
}

/// <summary>焚天之志：回合开始，夜魂高就给能量，低就给夜魂。</summary>
public class BlazeAmbition() : MavuikaCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Threshold", 10m)];

    protected override void OnUpgrade() => DynamicVars["Threshold"].UpgradeValueBy(-2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var power = await PowerCmd.Apply<BlazeAmbitionPower>(
            choiceContext, Owner.Creature, DynamicVars["Threshold"].BaseValue, Owner.Creature, this);

        if (power is not null)
        {
            power.Fallback = IsUpgraded ? 4 : 3;
        }
    }
}

/// <summary>余烬不熄：回合开始，夜魂够高就抽牌。</summary>
public class UndyingEmbers() : MavuikaCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public const int Threshold = 15;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<UndyingEmbersPower>(
            choiceContext, Owner.Creature, DynamicVars.Cards.BaseValue, Owner.Creature, this);
    }
}

/// <summary>焚天之志的能力本体。</summary>
public class BlazeAmbitionPower : MavuikaPower
{
    /// <summary>夜魂不够时给的夜魂数，由卡牌按是否升级写入。</summary>
    public int Fallback = 3;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override async Task AfterSideTurnStart(
        CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (!participants.Contains(Owner) || Owner.Player is not { } player)
        {
            return;
        }

        Flash();

        if (Nightsoul.Get(player) >= (int)Amount)
        {
            await PlayerCmd.GainEnergy(1, player);
        }
        else
        {
            await Nightsoul.Gain(player, Fallback, this);
        }
    }
}

/// <summary>余烬不熄的能力本体。</summary>
public class UndyingEmbersPower : MavuikaPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterSideTurnStart(
        CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (!participants.Contains(Owner) || Owner.Player is not { } player)
        {
            return;
        }

        if (Nightsoul.Get(player) < UndyingEmbers.Threshold)
        {
            return;
        }

        Flash();
        await CardPileCmd.Draw(new ThrowingPlayerChoiceContext(), Amount, player);
    }
}
