using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode.Powers;

/// <summary>
/// 圣火竞技：本回合里凡是把伤害打穿格挡、落到生命上的角色，在回合结束时获得力量。
/// 自己人也一样，敌人打穿你的格挡也会变强。
/// </summary>
public class SacredFlameArenaPower : MavuikaPower
{
    private readonly HashSet<Creature> _pending = [];

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override Task AfterDamageGiven(
        PlayerChoiceContext choiceContext,
        Creature? dealer,
        DamageResult result,
        ValueProp props,
        Creature target,
        CardModel? cardSource)
    {
        // UnblockedDamage 就是「打穿格挡的那部分」；完全被挡下来时是 0。
        if (dealer is not null && result.UnblockedDamage > 0)
        {
            _pending.Add(dealer);
        }

        return Task.CompletedTask;
    }

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (_pending.Count == 0)
        {
            return;
        }

        var dealers = _pending.ToList();
        _pending.Clear();

        foreach (var dealer in dealers)
        {
            if (dealer.IsDead)
            {
                continue;
            }

            Flash();
            await PowerCmd.Apply<StrengthPower>(choiceContext, dealer, Amount, dealer, null);
        }
    }
}
