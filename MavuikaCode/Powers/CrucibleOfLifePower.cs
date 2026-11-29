using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode.Powers;

/// <summary>
/// 死生之炉：攻击牌的费用变为 0，但手动打出时失去等同于其当前有效费用的生命（直接扣血，不吃格挡）。
/// 每次消耗夜魂值时，恢复 Amount 点生命。
/// </summary>
public class CrucibleOfLifePower : MavuikaPower
{
    private Dictionary<CardModel, int> _preZeroCosts = new();
    private bool _evaluatingPreZeroCost;

    protected override void AfterCloned()
    {
        base.AfterCloned();
        _preZeroCosts = new Dictionary<CardModel, int>();
        _evaluatingPreZeroCost = false;
    }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>获取攻击牌在死生之炉置零之前的真实耗能（供卡面提示与扣血共用）。</summary>
    public static int GetEffectiveHpCost(CardModel card)
    {
        if (card.EnergyCost.CostsX)
        {
            return 0;
        }

        if (card.Owner?.Creature.GetPower<CrucibleOfLifePower>() is not { } power)
        {
            return Math.Max(0, card.EnergyCost.GetWithModifiers(CostModifiers.All));
        }

        power._evaluatingPreZeroCost = true;
        try
        {
            return Math.Max(0, card.EnergyCost.GetWithModifiers(CostModifiers.All));
        }
        finally
        {
            power._evaluatingPreZeroCost = false;
        }
    }

    public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;

        if (_evaluatingPreZeroCost || card.Type != CardType.Attack || card.Owner?.Creature != Owner)
        {
            return false;
        }

        if (card.Pile?.Type != PileType.Play)
        {
            _preZeroCosts[card] = Math.Max(0, (int)originalCost);
        }

        modifiedCost = 0m;
        return true;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.IsAutoPlay || cardPlay.Card.Type != CardType.Attack || cardPlay.Card.Owner?.Creature != Owner)
        {
            return;
        }

        var hpCost = _preZeroCosts.Remove(cardPlay.Card, out var cached)
            ? cached
            : GetEffectiveHpCost(cardPlay.Card);

        if (hpCost <= 0)
        {
            return;
        }

        Flash();

        // Unblockable：直接扣生命，不被格挡吃掉。Unpowered：不受力量之类影响。
        await CreatureCmd.Damage(
            choiceContext,
            Owner,
            hpCost,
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
