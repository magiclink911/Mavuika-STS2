using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Mavuika.MavuikaCode.Powers;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>
/// 娴滆桨绠ｉ崥宥忕窗閸ョ偛鎮庣紒鎾存将閺冭绱濇径婊堢搳閸婅偐娈戝☉鍫ｂ偓妤€鍣虹亸鎴欌偓?/// </summary>
public class NameOfHumanity() : MavuikaCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Reduce", 2m)];

    protected override void OnUpgrade() => DynamicVars["Reduce"].UpgradeValueBy(1m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<NameOfHumanityPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars["Reduce"].BaseValue,
            Owner.Creature,
            this);
    }
}
