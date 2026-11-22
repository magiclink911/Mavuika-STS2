using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Mavuika.MavuikaCode.Powers;

/// <summary>
/// 人之名：每当你进入夜魂加持时，抽 Amount 张牌；每当你退出夜魂加持时，获得 Amount 点能量。
/// </summary>
public class NameOfHumanityPower : MavuikaPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public static async Task OnEnteredBlessed(Player player)
    {
        if (player.Creature.GetPower<NameOfHumanityPower>() is not { } power || power.Amount <= 0)
        {
            return;
        }

        power.Flash();
        await CardPileCmd.Draw(new ThrowingPlayerChoiceContext(), power.Amount, player);
    }

    public static async Task OnExitedBlessed(Player player)
    {
        if (player.Creature.GetPower<NameOfHumanityPower>() is not { } power || power.Amount <= 0)
        {
            return;
        }

        power.Flash();
        await PlayerCmd.GainEnergy((int)power.Amount, player);
    }
}
