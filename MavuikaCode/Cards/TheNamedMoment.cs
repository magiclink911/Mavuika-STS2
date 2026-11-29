using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>称名之刻：解放的先古形态，对所有敌人造成 20 点伤害，获得 20 点夜魂；升级后变为 0 费。</summary>
public class TheNamedMoment() : MavuikaCard(1, CardType.Attack, CardRarity.Ancient, TargetType.AllEnemies)
{
    public const int NightsoulGain = 20;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(20m, ValueProp.Move)];

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        await Nightsoul.Gain(Owner, NightsoulGain, this);
    }
}
