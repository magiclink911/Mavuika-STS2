using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Mavuika.MavuikaCode.Powers;

/// <summary>
/// 圣火竞技：本回合内若既进入过夜魂加持、又退出过夜魂加持，回合结束时获得力量。
/// 挂在 AfterSideTurnEndLate，确保排在全局 NightsoulDamageHandler.AfterSideTurnEnd 自然 -5 衰减之后，
/// 从而回合末自然衰减触发的熄火同样计入本回合圣火竞技。
/// </summary>
public class SacredFlameArenaPower : MavuikaPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterSideTurnEndLate(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player
            || !CombatManager.Instance.IsInProgress
            || Owner.IsDead
            || !participants.Contains(Owner)
            || Owner.Player is not { } player)
        {
            return;
        }

        if (!CombatTracker.HasEnteredAndExitedBlessedThisTurn(player, Owner.CombatState))
        {
            return;
        }

        Flash();
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, Amount, Owner, null);
    }
}
