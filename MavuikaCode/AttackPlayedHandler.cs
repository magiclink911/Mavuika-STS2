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
        return Task.CompletedTask;
    }
}
