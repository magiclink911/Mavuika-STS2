using System.Linq;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Mavuika.MavuikaCode;

/// <summary>
/// 全局的「本回合打出过攻击牌」记账，顺便让手里的焰舞每次降 1 费。
/// </summary>
public class AttackPlayedHandler() : CustomSingletonModel(HookType.Combat)
{
    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var played = cardPlay.Card;
        if (played.Type != CardType.Attack)
        {
            return;
        }

        var player = played.Owner;
        if (player is null)
        {
            return;
        }

        var tracker = player.Creature.GetPower<Cards.AttackTrackerPower>();
        if (tracker is null)
        {
            tracker = await PowerCmd.Apply<Cards.AttackTrackerPower>(
                choiceContext, player.Creature, 1m, player.Creature, null);
        }

        if (tracker is not null)
        {
            tracker.Count++;
        }

        // 焰舞：手里每看到一张攻击被打出就降 1 费。
        foreach (var dance in PileType.Hand.GetPile(player).Cards.OfType<Cards.FlameDance>())
        {
            dance.EnergyCost.AddThisTurn(-1, reduceOnly: true);
        }
    }
}
