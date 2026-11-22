using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode.Powers;

/// <summary>
/// 圣火竞技：本回合内若既进入过夜魂加持、又退出过夜魂加持，回合结束时获得力量与格挡。
/// </summary>
public class SacredFlameArenaPower : MavuikaPower
{
    public int BlockGain { get; set; }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || Owner.Player is not { } player)
        {
            return;
        }

        if (!CombatTracker.HasEnteredAndExitedBlessedThisTurn(player, Owner.CombatState))
        {
            return;
        }

        Flash();
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, Amount, Owner, null);
        if (BlockGain > 0)
        {
            await CreatureCmd.GainBlock(Owner, BlockGain, ValueProp.Move, null);
        }
    }
}
