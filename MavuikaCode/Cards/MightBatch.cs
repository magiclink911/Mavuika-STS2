using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>黑曜之力：本回合获得力量，夜魂够时翻倍。回合结束自动消失（官方 TemporaryStrengthPower）。</summary>
public class ObsidianMight() : MavuikaCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public const int Threshold = 20;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Strength", 4m)];

    protected override void OnUpgrade() => DynamicVars["Strength"].UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var amount = DynamicVars["Strength"].BaseValue;
        if (Nightsoul.Get(Owner) >= Threshold)
        {
            amount *= 2m;
        }

        await PowerCmd.Apply<ObsidianMightPower>(
            choiceContext, Owner.Creature, amount, Owner.Creature, this);
    }
}

/// <summary>黑曜之力的临时力量本体。</summary>
public class ObsidianMightPower : TemporaryStrengthPower
{
    public override AbstractModel OriginModel => ModelDb.Card<ObsidianMight>();

    protected override bool IsPositive => true;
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

        for (var i = 0; i < 2; i++)
        {
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, cardPlay)
                .Targeting(cardPlay.Target)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);
        }
    }
}
