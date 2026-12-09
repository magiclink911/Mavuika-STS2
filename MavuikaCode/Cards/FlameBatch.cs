using System.Linq;
using Mavuika.MavuikaCode.Extensions;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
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

/// <summary>焦土：1 费稀有能力，每回合首次自伤时使所有敌人本轮失去 4(6) 点力量。</summary>
public class ScorchedEarth() : MavuikaCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StrengthPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("StrengthLoss", 4m)];

    protected override void OnUpgrade() => DynamicVars["StrengthLoss"].UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<ScorchedEarthPower>(
            choiceContext, Owner.Creature, DynamicVars["StrengthLoss"].BaseValue, Owner.Creature, this);
    }
}

/// <summary>焦土的能力本体：每回合首次战斗内自伤时，对所有敌人施加本轮临时减力量。</summary>
public class ScorchedEarthPower : Powers.MavuikaPower
{
    private int _lastTriggeredRound = -1;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StrengthPower>()];

    protected override void AfterCloned()
    {
        base.AfterCloned();
        _lastTriggeredRound = -1;
    }

    public override async Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        if (target != Owner || dealer != Owner || result.UnblockedDamage <= 0)
        {
            return;
        }

        var combat = Owner.CombatState;
        if (combat is null || combat.CurrentSide != CombatSide.Player)
        {
            return;
        }

        var round = combat.RoundNumber;
        if (_lastTriggeredRound == round)
        {
            return;
        }

        _lastTriggeredRound = round;
        Flash();

        foreach (var enemy in combat.HittableEnemies.ToList())
        {
            await PowerCmd.Apply<ScorchedEarthDebuffPower>(
                choiceContext, enemy, Amount, Owner, null);
        }
    }
}

/// <summary>焦土的敌方临时减力量减益：对齐官方刺耳哀嚎机制，敌方回合结束后自动恢复等量力量，且受人工制品拦截。</summary>
public class ScorchedEarthDebuffPower : Powers.MavuikaPower, ITemporaryPower
{
    public override string CustomPackedIconPath => "scorched_earth_power.png".PowerImagePath();

    public override string CustomBigIconPath => "scorched_earth_power.png".BigPowerImagePath();

    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public AbstractModel OriginModel => ModelDb.Card<ScorchedEarth>();

    public PowerModel InternallyAppliedPower => ModelDb.Power<StrengthPower>();

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StrengthPower>()];

    public override async Task BeforeApplied(Creature target, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (amount <= 0m)
        {
            return;
        }

        await PowerCmd.Apply<StrengthPower>(
            new ThrowingPlayerChoiceContext(), target, -amount, applier, cardSource, silent: true);
    }

    public override async Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (amount == 0m || amount == Amount || power != this)
        {
            return;
        }

        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, -amount, applier, cardSource, silent: true);
    }

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner))
        {
            return;
        }

        var restore = Amount;
        Flash();
        await PowerCmd.Remove(this);
        if (restore > 0)
        {
            await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, restore, Owner, null);
        }
    }
}
