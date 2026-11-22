using System.Runtime.CompilerServices;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace Mavuika.MavuikaCode;

/// <summary>
/// 驰轮车关键词与费用钩子的统一结算：
/// - 每打出一张驰轮车牌，就让手牌里费用最高的那张驰轮车牌本回合 -1 费（并列随机，0 费不选）。
/// - 「漂移」提供的下一张驰轮车牌 -1 费，按玩家独立记账、回合开始清零。
/// - 「燎原」被夜魂加持时费用变为 0。
/// 本回合打过几张驰轮车牌直接查官方 CombatHistory，不再挂载任何追踪 Power。
/// </summary>
public class FlamestriderHandler() : CustomSingletonModel(HookType.Combat)
{
    private sealed class DiscountState
    {
        public int Remaining;
    }

    private static readonly ConditionalWeakTable<Player, DiscountState> NextDiscounts = new();

    /// <summary>给指定玩家叠加「本回合下一张驰轮车牌费用 -1」。</summary>
    public static void GrantNextCardDiscount(Player player, int stacks = 1)
    {
        if (stacks <= 0)
        {
            return;
        }

        NextDiscounts.GetOrCreateValue(player).Remaining += stacks;
    }

    public override Task AfterSideTurnStart(
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side == CombatSide.Player)
        {
            foreach (var creature in participants)
            {
                if (creature.Player is { } player && NextDiscounts.TryGetValue(player, out var state))
                {
                    state.Remaining = 0;
                }
            }
        }

        return Task.CompletedTask;
    }

    public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;

        // 燎原：本回合退出过夜魂加持时费用变 0。
        if (card is Cards.PrairieFire prairie
            && prairie.Owner is { } prairieOwner
            && CombatTracker.HasExitedBlessedThisTurn(prairieOwner, prairie.CombatState)
            && originalCost != 0m)
        {
            modifiedCost = 0m;
            return true;
        }

        // 炎花：本回合进入或退出过夜魂加持时费用变 0。
        if (card is Cards.FlameBlossom blossom
            && blossom.Owner is { } blossomOwner
            && CombatTracker.HasTransitionedBlessedThisTurn(blossomOwner, blossom.CombatState)
            && originalCost != 0m)
        {
            modifiedCost = 0m;
            return true;
        }

        // 漂移：本回合下一张驰轮车牌费用叠加减少。
        if (card.Owner is { } owner
            && originalCost > 0m
            && HasFlamestrider(card)
            && NextDiscounts.TryGetValue(owner, out var state)
            && state.Remaining > 0)
        {
            modifiedCost = Math.Max(0m, originalCost - state.Remaining);
            return true;
        }

        return false;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var played = cardPlay.Card;
        if (!HasFlamestrider(played))
        {
            return Task.CompletedTask;
        }

        var player = played.Owner;
        if (player is null)
        {
            return Task.CompletedTask;
        }

        if (NextDiscounts.TryGetValue(player, out var state) && state.Remaining > 0)
        {
            state.Remaining = 0;
        }

        DiscountBestInHand(player);
        return Task.CompletedTask;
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

    /// <summary>驰轮车关键词提示。</summary>
    public static IEnumerable<IHoverTip> TipsFor(CardModel card)
    {
        yield return HoverTipFactory.FromKeyword(MavuikaKeywords.Flamestrider);
    }
}
