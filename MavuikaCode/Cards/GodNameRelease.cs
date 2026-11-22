using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>神名解放：对所有敌人造成伤害；迸发 10 点夜魂再打一次，若以此法退出夜魂加持额外回能。</summary>
public class GodNameRelease() : MavuikaCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    public const int BurstCost = 10;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst)];

    protected override bool ShouldGlowGoldInternal => Burst.CanPay(Owner, BurstCost);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(8m, ValueProp.Move),
        new DynamicVar("EnergyGain", 1m)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
        DynamicVars["EnergyGain"].UpgradeValueBy(1m);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        if (!Burst.CanPay(Owner, BurstCost))
        {
            return;
        }

        var wasBlessed = Nightsoul.IsBlessed(Owner);
        await Burst.Pay(Owner, BurstCost, this);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        if (wasBlessed && !Nightsoul.IsBlessed(Owner))
        {
            await PlayerCmd.GainEnergy(DynamicVars["EnergyGain"].IntValue, Owner);
        }
    }
}

/// <summary>保留空壳类以免 powers.json 分析器告警。</summary>
public class GodNameReleasePower : Powers.MavuikaPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;
}
