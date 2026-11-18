using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace Mavuika.MavuikaCode;

/// <summary>
/// 驰轮车关键词的结算：每打出一张驰轮车牌，就让手牌里费用最高的那张驰轮车牌本回合 -1 费。
/// 并列最高时随机挑一张；已经 0 费的不参与。
/// </summary>
public class FlamestriderHandler() : CustomSingletonModel(HookType.Combat)
{
    /// <summary>「漂移」给的下一张驰轮车牌减费次数。</summary>
    public static int NextCardDiscount;

    /// <summary>回合开始时清掉上一回合留下的漂移减费。</summary>
    public override Task AfterSideTurnStart(
        MegaCrit.Sts2.Core.Combat.CombatSide side,
        IReadOnlyList<MegaCrit.Sts2.Core.Entities.Creatures.Creature> participants,
        MegaCrit.Sts2.Core.Combat.ICombatState combatState)
    {
        if (side == MegaCrit.Sts2.Core.Combat.CombatSide.Player)
        {
            NextCardDiscount = 0;
        }

        return Task.CompletedTask;
    }

    /// <summary>漂移：本回合下一张驰轮车牌费用 -1。</summary>
    public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;

        // 燎原：被夜魂加持时费用变 0。
        if (card is Cards.PrairieFire prairie && prairie.Owner is { } prairieOwner
            && Nightsoul.IsBlessed(prairieOwner) && originalCost != 0m)
        {
            modifiedCost = 0m;
            return true;
        }

        if (NextCardDiscount <= 0 || originalCost <= 0m || !HasFlamestrider(card))
        {
            return false;
        }

        modifiedCost = originalCost - 1m;
        return true;
    }
    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var played = cardPlay.Card;
        if (!HasFlamestrider(played))
        {
            return;
        }

        var player = played.Owner;
        if (player is null)
        {
            return;
        }

        if (NextCardDiscount > 0)
        {
            NextCardDiscount--;
        }

        var candidates = PileType.Hand.GetPile(player).Cards
            .Where(c => HasFlamestrider(c))
            .Select(c => new { Card = c, Cost = c.EnergyCost.GetWithModifiers(CostModifiers.All) })
            .Where(x => x.Cost > 0)
            .ToList();

        if (candidates.Count == 0)
        {
            return;
        }

        var best = candidates.Max(x => x.Cost);
        var top = candidates.Where(x => x.Cost == best).ToList();
        var target = top.Count == 1 ? top[0].Card : top[Random.Shared.Next(top.Count)].Card;

        target.EnergyCost.AddThisTurn(-1, reduceOnly: true);

        // 给「尾焰」「狂飙」这类牌记账：本回合打过几张驰轮车牌。
        var rider = played.Owner!.Creature.GetPower<Cards.FlamestriderRidingPower>();
        if (rider is null)
        {
            rider = await PowerCmd.Apply<Cards.FlamestriderRidingPower>(
                choiceContext, played.Owner.Creature, 1m, played.Owner.Creature, null);
        }

        if (rider is not null)
        {
            rider.Count++;
        }

        await Task.CompletedTask;
    }

    private static bool HasFlamestrider(CardModel card) =>
        card.Keywords.Contains(MavuikaKeywords.Flamestrider);

    /// <summary>把手牌里费用最高的驰轮车牌本回合降 1 费（并列随机，0 费不选）。</summary>
    public static void DiscountBestInHand(Player player)
    {
        var candidates = PileType.Hand.GetPile(player).Cards
            .Where(HasFlamestrider)
            .Select(c => new { Card = c, Cost = c.EnergyCost.GetWithModifiers(CostModifiers.All) })
            .Where(x => x.Cost > 0)
            .ToList();

        if (candidates.Count == 0)
        {
            return;
        }

        var best = candidates.Max(x => x.Cost);
        var top = candidates.Where(x => x.Cost == best).ToList();
        var target = top.Count == 1 ? top[0].Card : top[Random.Shared.Next(top.Count)].Card;

        target.EnergyCost.AddThisTurn(-1, reduceOnly: true);
    }

    /// <summary>驰轮车的提示：官方关键词框 + 本回合已打出张数的小框。</summary>
    public static IEnumerable<MegaCrit.Sts2.Core.HoverTips.IHoverTip> TipsFor(CardModel card)
    {
        yield return MegaCrit.Sts2.Core.HoverTips.HoverTipFactory.FromKeyword(MavuikaKeywords.Flamestrider);

        var played = card.Owner?.Creature?.GetPower<Cards.FlamestriderRidingPower>()?.Count ?? 0;
        yield return MegaCrit.Sts2.Core.HoverTips.HoverTipFactory.FromPower<Cards.FlamestriderRidingPower>(
            played > 0 ? played : null);
    }
}
