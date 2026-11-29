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
    private static readonly ConditionalWeakTable<ICombatState, Dictionary<ulong, int>> NextDiscounts = new();

    private static int GetRemainingDiscount(Player? player, ICombatState? combatState)
    {
        var combat = combatState ?? player?.Creature.CombatState;
        if (player is null || combat is null)
        {
            return 0;
        }

        return NextDiscounts.TryGetValue(combat, out var map) && map.TryGetValue(player.NetId, out var value)
            ? value
            : 0;
    }

    private static void SetRemainingDiscount(Player player, ICombatState? combatState, int value)
    {
        var combat = combatState ?? player.Creature.CombatState;
        if (combat is null)
        {
            return;
        }

        var map = NextDiscounts.GetOrCreateValue(combat);
        map[player.NetId] = Math.Max(0, value);
    }

    private static void NotifyHandFlamestriderCostChanged(Player player)
    {
        foreach (var card in PileType.Hand.GetPile(player).Cards.Where(HasFlamestrider))
        {
            card.InvokeEnergyCostChanged();
        }

        NightsoulDamageHandler.RefreshHandPreviews(player);
    }

    /// <summary>给指定玩家叠加「本回合下一张驰轮车牌费用 -1」。</summary>
    public static void GrantNextCardDiscount(Player player, int stacks = 1)
    {
        if (stacks <= 0)
        {
            return;
        }

        var combat = player.Creature.CombatState;
        var current = GetRemainingDiscount(player, combat);
        SetRemainingDiscount(player, combat, current + stacks);
        NotifyHandFlamestriderCostChanged(player);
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
                if (creature.Player is { } player && GetRemainingDiscount(player, combatState) > 0)
                {
                    SetRemainingDiscount(player, combatState, 0);
                    NotifyHandFlamestriderCostChanged(player);
                }
            }
        }

        return Task.CompletedTask;
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (delta < 0m && creature.Player is { } player)
        {
            foreach (var card in PileType.Hand.GetPile(player).Cards.OfType<Cards.BurnOut>())
            {
                card.InvokeEnergyCostChanged();
            }

            NightsoulDamageHandler.RefreshHandPreviews(player);
        }

        return Task.CompletedTask;
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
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

        // 燃尽：本场战斗每失去一次生命，费用 -1。
        if (card is Cards.BurnOut burnOut
            && burnOut.Owner is { } burnOutOwner
            && originalCost > 0m)
        {
            var losses = CombatTracker.HpLossCountInCombat(burnOutOwner, burnOut.CombatState);
            if (losses > 0)
            {
                modifiedCost = Math.Max(0m, originalCost - losses);
                return true;
            }
        }

        // 漂移：本回合下一张驰轮车牌费用叠加减少。
        if (card.Owner is { } owner
            && originalCost > 0m
            && HasFlamestrider(card))
        {
            var remaining = GetRemainingDiscount(owner, card.CombatState);
            if (remaining > 0)
            {
                modifiedCost = Math.Max(0m, originalCost - remaining);
                return true;
            }
        }

        return false;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!CombatManager.Instance.IsInProgress)
        {
            return Task.CompletedTask;
        }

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

        var combat = played.CombatState ?? player.Creature.CombatState;
        if (GetRemainingDiscount(player, combat) > 0)
        {
            SetRemainingDiscount(player, combat, 0);
            NotifyHandFlamestriderCostChanged(player);
        }

        DiscountBestInHand(player, played);
        return Task.CompletedTask;
    }

    private static bool HasFlamestrider(CardModel card) =>
        card.Keywords.Contains(MavuikaKeywords.Flamestrider);

    /// <summary>把手牌里费用最高的驰轮车牌本回合（或打出前）降 1 费（并列按官方战斗随机数挑选，0 费不选）。</summary>
    public static void DiscountBestInHand(Player player, CardModel? excludedCard = null)
    {
        var candidates = PileType.Hand.GetPile(player).Cards
            .Where(c => c != excludedCard && HasFlamestrider(c))
            .Select(c => new { Card = c, Cost = c.EnergyCost.GetWithModifiers(CostModifiers.All) })
            .Where(x => x.Cost > 0)
            .ToList();

        if (candidates.Count == 0)
        {
            return;
        }

        var best = candidates.Max(x => x.Cost);
        var top = candidates.Where(x => x.Cost == best).Select(x => x.Card).ToList();
        var target = top.Count == 1
            ? top[0]
            : (player.RunState?.Rng.CombatCardSelection.NextItem(top) ?? top[0]);

        target.EnergyCost.AddThisTurnOrUntilPlayed(-1, reduceOnly: true);
        target.InvokeEnergyCostChanged();
        NightsoulDamageHandler.RefreshHandPreviews(player);
    }

    /// <summary>驰轮车关键词提示。</summary>
    public static IEnumerable<IHoverTip> TipsFor(CardModel card)
    {
        yield return HoverTipFactory.FromKeyword(MavuikaKeywords.Flamestrider);
    }
}
