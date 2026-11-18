using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode.Powers;

/// <summary>
/// 火神形态：己方回合开始时，获得夜魂、格挡和力量。
/// </summary>
public class PyroArchonFormPower : MavuikaPower
{
    public const int NightsoulGain = 10;
    public const int BlockGain = 5;
    public const int StrengthGain = 1;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (!participants.Contains(Owner))
        {
            return;
        }

        Flash();

        if (Owner.Player is { } player)
        {
            await Nightsoul.Gain(player, NightsoulGain, this);
        }

        await CreatureCmd.GainBlock(Owner, BlockGain, ValueProp.Move, null);
        await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Owner, StrengthGain, Owner, null);
    }
}
