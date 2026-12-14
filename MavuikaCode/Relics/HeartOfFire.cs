using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Mavuika.MavuikaCode.Relics;

/// <summary>
/// 神之心·火：每场战斗首回合抽完起手牌后获得 10 点夜魂值（触发燃火）。
/// （夜魂上限、增伤与回合结束 -5 衰减由夜魂常驻机制统一管理。）
/// </summary>
public class HeartOfFire : MavuikaRelic
{
    public const int StartGain = 10;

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
