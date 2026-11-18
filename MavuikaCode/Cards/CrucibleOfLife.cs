using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Mavuika.MavuikaCode.Powers;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>
/// 姝荤敓涔嬬倝锛氭敾鍑荤墝璐圭敤鍙?0锛屼唬浠锋槸鎵撳嚭鏃跺け鍘荤瓑閲忕敓鍛斤紱娑堣€楀榄傛椂鍥炶銆?/// </summary>
public class CrucibleOfLife() : MavuikaCard(3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Heal", 1m)];

    protected override void OnUpgrade() => DynamicVars["Heal"].UpgradeValueBy(1m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<CrucibleOfLifePower>(
            choiceContext,
            Owner.Creature,
            DynamicVars["Heal"].BaseValue,
            Owner.Creature,
            this);
    }
}
