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
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>黑曜之力：本回合获得力量，夜魂够时翻倍。回合结束自动扣除临时力量。</summary>
public class ObsidianMight() : MavuikaCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public const int Threshold = 20;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StrengthPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Strength", 4m)];

    protected override void OnUpgrade() => DynamicVars["Strength"].UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var amount = DynamicVars["Strength"].BaseValue;
        if (Nightsoul.Get(Owner) >= Threshold)
        {
            amount *= 2m;
        }

        await ObsidianMightPower.Grant(
            choiceContext, Owner.Creature, amount, Owner.Creature, this);
    }
}

/// <summary>本回合临时力量追踪：立刻赋予力量，回合结束时自动扣除等量力量并移除自身。</summary>
public class ObsidianMightPower : Powers.MavuikaPower, ITemporaryPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public AbstractModel OriginModel => ModelDb.Card<ObsidianMight>();

    public PowerModel InternallyAppliedPower => ModelDb.Power<StrengthPower>();

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StrengthPower>()];

    /// <summary>授予本回合临时力量，并按实际生效的力量增量记录回合末需要扣除的层数。</summary>
    public static async Task Grant(
        PlayerChoiceContext choiceContext, Creature target, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (amount <= 0m || target.IsDead)
        {
            return;
        }

        var before = target.GetPowerAmount<StrengthPower>();
        await PowerCmd.Apply<StrengthPower>(choiceContext, target, amount, applier, cardSource);
        var actualGain = target.GetPowerAmount<StrengthPower>() - before;
        if (actualGain > 0 && target.IsAlive)
        {
            await PowerCmd.Apply<ObsidianMightPower>(choiceContext, target, actualGain, applier, cardSource, silent: true);
        }
    }

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner))
        {
            return;
        }

        var lose = Amount;
        Flash();
        await PowerCmd.Remove(this);
        if (lose > 0)
        {
            await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, -lose, Owner, null);
        }
    }
}

/// <summary>双生之火：1 费普通攻击，造成两次 7(8) 点伤害；夜魂加持时每次伤害 +1（8(9) × 2）。</summary>
public class TwinFlame() : MavuikaCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    public const int BlessedBonus = 1;
    public const int HitCount = 2;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(7m),
        new ExtraDamageVar(BlessedBonus),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(
            static (card, _) => Nightsoul.IsBlessed(card.Owner) ? 1m : 0m),
        CombatTracker.BlessedFlagVar()
    ];

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(1m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .WithHitCount(HitCount)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}

/// <summary>焚魂：失去生命，打两段。</summary>
public class SoulBurn() : MavuikaCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(10m, ValueProp.Move),
        new HpLossVar(4m)
    ];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await CreatureCmd.Damage(
            choiceContext, Owner.Creature, DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithHitCount(2)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}
