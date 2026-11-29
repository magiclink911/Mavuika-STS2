using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Mavuika.MavuikaCode.Powers;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>
/// 鐏褰㈡€侊細姣忓洖鍚堝紑濮嬫椂鑾峰緱澶滈瓊銆佹牸鎸′笌鍔涢噺銆傚崌绾у彧闄嶈垂鐢ㄣ€?/// </summary>
public class PyroArchonForm() : MavuikaCard(3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var power = await PowerCmd.Apply<PyroArchonFormPower>(
            choiceContext,
            Owner.Creature,
            1m,
            Owner.Creature,
            this);
        power?.SyncVars();
    }
}
