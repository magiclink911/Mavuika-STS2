using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode.Powers;

/// <summary>
/// 死生之炉：攻击牌的费用变为 0，但打出时失去等同于其费用的生命（直接扣血，不吃格挡）。
/// 每次消耗夜魂值时，恢复 Amount 点生命。
/// </summary>
public class CrucibleOfLifePower : MavuikaPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;

        if (card.Type != CardType.Attack)
        {
            return false;
        }

        if (card.Owner?.Creature != Owner)
        {
            return false;
        }

        modifiedCost = 0m;
        return true;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        MainFile.Logger.Info($"[Mavuika] crucible AfterCardPlayed: card={cardPlay.Card.Id.Entry}, type={cardPlay.Card.Type}, ownerNull={cardPlay.Card.Owner is null}");

        if (cardPlay.Card.Type != CardType.Attack)
        {
            return;
        }

        if (cardPlay.Card.Owner?.Creature != Owner)
        {
            MainFile.Logger.Info("[Mavuika] crucible: owner mismatch, skip");
            return;
        }

        // 按卡牌印刷费用扣血，而不是已经变成 0 的当前费用。
        var printedCost = cardPlay.Card.EnergyCost.Canonical;
        MainFile.Logger.Info($"[Mavuika] crucible: printedCost={printedCost}");

        if (printedCost <= 0)
        {
            return;
        }

        Flash();

        // Unblockable：直接扣生命，不被格挡吃掉。Unpowered：不受力量之类影响。
        await CreatureCmd.Damage(
            choiceContext,
            Owner,
            printedCost,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move,
            Owner);
    }

    /// <summary>消耗夜魂值之后的回血。由 Burst 统一调用。</summary>
    public static async Task OnNightsoulSpent(Player player, int spent)
    {
        if (spent <= 0)
        {
            return;
        }

        if (player.Creature.GetPower<CrucibleOfLifePower>() is not { } power)
        {
            return;
        }

        // 每次迸发只恢复一次，不按消耗的点数乘算。
        var heal = (int)power.Amount;
        if (heal <= 0)
        {
            return;
        }

        power.Flash();
        await CreatureCmd.Heal(player.Creature, heal);
    }
}
