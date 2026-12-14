using System.Linq;
using System.Runtime.CompilerServices;
using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode;

/// <summary>
/// 夜魂常驻核心钩子：统一管理每点夜魂增伤（1%，燃烧的神之心·火 1.5%）与回合结束自然衰减（默认 -5）。
/// 在出牌瞬间记录夜魂快照，保证需要先迸发消耗夜魂的攻击牌（如坠日斩、织命重击等）
/// 拖牌预览看到的伤害与实际打出结算的伤害完全一致；预览与结算均遵循底层默认向下截断。
/// </summary>
public class NightsoulDamageHandler() : CustomSingletonModel(HookType.Combat)
{
    public const decimal BonusPerNightsoul = 0.01m;
    public const int DefaultDecayPerTurn = 5;

    private static readonly ConditionalWeakTable<CardPlay, StrongBox<int>> PlaySnapshots = new();

    public static int GetDecayPerTurn(Player? player) => DefaultDecayPerTurn;

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player)
        {
            return;
        }

        foreach (var creature in participants)
        {
            if (creature.Player is not { } player || Nightsoul.Get(player) <= 0)
            {
                continue;
            }

            var decay = GetDecayPerTurn(player);
            if (decay > 0)
            {
                await Nightsoul.Decay(player, decay, null);
            }
        }
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Player is { } player)
        {
            PlaySnapshots.AddOrUpdate(cardPlay, new StrongBox<int>(Nightsoul.Get(player)));
        }

        return Task.CompletedTask;
    }

    public static decimal GetBonusPerNightsoul(Player? player) =>
        player is not null && player.Relics.Any(r => r is Relics.BurningHeartOfFire)
            ? Relics.BurningHeartOfFire.BonusPerNightsoul
            : BonusPerNightsoul;

    public override decimal ModifyDamageMultiplicative(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (!props.IsPoweredAttack() || dealer?.Player is not { } player)
        {
            return 1m;
        }

        var nightsoul = Nightsoul.Get(player);
        if (cardPlay is not null && PlaySnapshots.TryGetValue(cardPlay, out var snapshot))
        {
            nightsoul = Math.Max(nightsoul, snapshot.Value);
        }

        var perNightsoul = GetBonusPerNightsoul(player);
        return nightsoul > 0 ? 1m + nightsoul * perNightsoul : 1m;
    }

    /// <summary>夜魂数量变化后即时刷新本地玩家手牌预览；若变化者持有「领袖的觉悟」，也同步刷新本地队友手牌预览。</summary>
    public static void RefreshHandPreviewsForCombat(Player? changedPlayer, ICombatState? combatState)
    {
        RefreshHandPreviews(changedPlayer);
        if (changedPlayer is null || combatState is null)
        {
            return;
        }

        if (LocalContext.GetMe(combatState) is { } localPlayer
            && localPlayer != changedPlayer
            && changedPlayer.Creature.GetPower<Cards.LeaderAwakeningPower>() is not null)
        {
            RefreshHandPreviews(localPlayer);
        }
    }

    /// <summary>夜魂数量变化后即时刷新本地玩家手牌中的伤害预览数字。</summary>
    public static void RefreshHandPreviews(Player? player)
    {
        try
        {
            if (player is null
                || !LocalContext.IsMe(player)
                || !CombatManager.Instance.IsInProgress
                || NPlayerHand.Instance is not { } hand
                || !GodotObject.IsInstanceValid(hand))
            {
                return;
            }

            foreach (var holder in hand.ActiveHolders)
            {
                if (GodotObject.IsInstanceValid(holder) && holder.CardModel?.Owner == player)
                {
                    holder.UpdateCard();
                }
            }
        }
        catch
        {
            // 非战斗 UI 场景或销毁阶段安全忽略。
        }
    }
}
