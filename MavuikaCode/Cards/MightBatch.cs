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
public class ObsidianMightPower : Powers.MavuikaPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>授予本回合临时力量，并记录回合末需要扣除的层数。</summary>
    public static async Task Grant(
        PlayerChoiceContext choiceContext, Creature target, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (amount <= 0m)
        {
            return;
        }

        await PowerCmd.Apply<StrengthPower>(choiceContext, target, amount, applier, cardSource);
        await PowerCmd.Apply<ObsidianMightPower>(choiceContext, target, amount, applier, cardSource, silent: true);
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

/// <summary>双生之火：打两段，夜魂加持时多打一段。</summary>
public class TwinFlame() : MavuikaCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(6m, ValueProp.Move),
        CombatTracker.BlessedFlagVar()
    ];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var hits = Nightsoul.IsBlessed(Owner) ? 3 : 2;

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithHitCount(hits)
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
