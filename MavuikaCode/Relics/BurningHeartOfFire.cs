using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Mavuika.MavuikaCode.Relics;

/// <summary>
/// 燃烧的神之心·火（欧罗巴斯升级版初始遗物）：
/// 每场战斗首回合抽完起手牌后获得 10 点夜魂值（触发燃火）；每 1 点夜魂提供的攻击增伤由 1% 提升至 1.5%。
/// </summary>
public class BurningHeartOfFire : MavuikaRelic
{
    public const int StartGain = 10;
    public const decimal BonusPerNightsoul = 0.015m;

    public override RelicRarity Rarity => RelicRarity.Starter;

    public override async Task AfterPlayerTurnStartEarly(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || player.PlayerCombatState?.TurnNumber != 1)
        {
            return;
        }

        await Nightsoul.Gain(player, StartGain, this);
    }
}
