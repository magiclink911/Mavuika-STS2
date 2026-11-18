using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Mavuika.MavuikaCode.Powers;
using STS2RitsuLib.Combat.SecondaryResources;

namespace Mavuika.MavuikaCode.Relics;

/// <summary>
/// 神之心·火：战斗开始时获得 10 点夜魂值；己方回合结束时失去 5 点夜魂值。
/// 「人之名」会把这次消耗减掉若干点。
/// </summary>
public class HeartOfFire : MavuikaRelic
{
    public const int StartGain = 10;
    public const int DecayPerTurn = 5;

    public override RelicRarity Rarity => RelicRarity.Starter;

    public override async Task BeforeCombatStart()
    {
        await SecondaryResourceCmd.Gain(Owner, MainFile.Nightsoul.Id, StartGain, this);

        // 记录「本回合是否失去过生命」，给黑曜鼓动这类牌用。
        await MegaCrit.Sts2.Core.Commands.PowerCmd.Apply<Cards.WoundTrackerPower>(
            new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext(),
            Owner.Creature, 1m, Owner.Creature, null);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player)
        {
            return;
        }

        var reduce = Owner.Creature.GetPower<NameOfHumanityPower>() is { } humanity
            ? (int)humanity.Amount
            : 0;

        var loss = DecayPerTurn - reduce;
        if (loss <= 0)
        {
            return;
        }

        await SecondaryResourceCmd.Lose(Owner, MainFile.Nightsoul.Id, loss, this);
    }
}
