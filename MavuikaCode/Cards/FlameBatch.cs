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
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>尾焰：本回合打过驰轮车牌就更疼（使用原生 CalculatedDamageVar，保证腐化等附魔对基础与加成同步生效）。</summary>
public class TailFlame() : MavuikaCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    public const int BonusWhenRiding = 6;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [.. FlamestriderHandler.TipsFor(this)];

    protected override bool ShouldGlowGoldInternal =>
        CombatTracker.HasPlayedFlamestriderThisTurn(Owner, CombatState);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(16m),
        new ExtraDamageVar(BonusWhenRiding),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(
            static (card, _) => CombatTracker.HasPlayedFlamestriderThisTurn(card.Owner, card.CombatState) ? 1m : 0m)
    ];

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(4m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}

/// <summary>要加速了：1 费，每回合前 N 次打出其它驰轮车牌给能量（打出自身不立即触发）。</summary>
public class SpeedUp() : MavuikaCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [.. FlamestriderHandler.TipsFor(this), EnergyHoverTip];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Times", 1m),
        new EnergyVar(1)
    ];

    protected override void OnUpgrade() => DynamicVars["Times"].UpgradeValueBy(1m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<SpeedUpPower>(
            choiceContext, Owner.Creature, DynamicVars["Times"].BaseValue, Owner.Creature, this);
    }
}

/// <summary>要加速了的能力本体。</summary>
public class SpeedUpPower : Powers.MavuikaPower
{
    private int _usedThisTurn;

    protected override void AfterCloned()
    {
        base.AfterCloned();
        _usedThisTurn = 0;
    }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override Task AfterSideTurnStart(
        CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            _usedThisTurn = 0;
        }

        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is SpeedUp || _usedThisTurn >= (int)Amount)
        {
            return;
        }

        if (!cardPlay.Card.Keywords.Contains(MavuikaKeywords.Flamestrider))
        {
            return;
        }

        if (Owner.Player is not { } player || cardPlay.Card.Owner != player)
        {
            return;
        }

        _usedThisTurn++;
        Flash();
        await PlayerCmd.GainEnergy(1, player);
    }
}

/// <summary>焦土：回合结束按已失去的生命打全体。</summary>
public class ScorchedEarth() : MavuikaCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    public const int Multiplier = 2;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<ScorchedEarthPower>(
            choiceContext, Owner.Creature, Multiplier, Owner.Creature, this);
    }
}

/// <summary>焦土的能力本体。</summary>
public class ScorchedEarthPower : Powers.MavuikaPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner))
        {
            return;
        }

        var combatState = Owner.CombatState;
        if (combatState is null)
        {
            return;
        }

        var missing = Owner.MaxHp - Owner.CurrentHp;
        if (missing <= 0)
        {
            return;
        }

        Flash();

        await CreatureCmd.Damage(
            choiceContext,
            combatState.Enemies,
            missing * Amount,
            ValueProp.Unpowered | ValueProp.Move,
            Owner);
    }
}
