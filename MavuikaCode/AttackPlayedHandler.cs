using System.Linq;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Mavuika.MavuikaCode;

/// <summary>
/// 攻击牌打出后，让手里的「焰舞」费用降 1。
/// 本回合攻击牌次数直接查询官方 CombatHistory，不再挂载任何状态 Power。
/// </summary>
public class AttackPlayedHandler() : CustomSingletonModel(HookType.Combat)
{
    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var played = cardPlay.Card;
        if (played.Type != CardType.Attack)
        {
            return Task.CompletedTask;
        }

        var player = played.Owner;
        if (player is null)
        {
            return Task.CompletedTask;
        }

        // 焰舞：手里每看到一张攻击被打出就降 1 费（仅影响持有焰舞的玩家）。
        foreach (var dance in PileType.Hand.GetPile(player).Cards.OfType<Cards.FlameDance>())
        {
            dance.EnergyCost.AddThisTurn(-1, reduceOnly: true);
        }

        return Task.CompletedTask;
    }
}
