using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Cards.DynamicVars;
using STS2RitsuLib.Combat.SecondaryResources;

namespace Mavuika.MavuikaCode;

/// <summary>
/// 基于官方 CombatHistory 与 RitsuLib 次级资源钩子的战斗内状态查询。
/// 不向角色挂任何隐藏/可见的追踪 Power，避免污染状态栏或影响其他角色。
/// </summary>
public static class CombatTracker
{
    private sealed class TransitionRecord
    {
        public int EnteredCountInCombat;
        public int ExitedCountInCombat;
        public int LastEnteredTurn = -1;
        public int LastExitedTurn = -1;
    }

    private static readonly ConditionalWeakTable<ICombatState, Dictionary<ulong, int>> NightsoulTotals = new();
    private static readonly ConditionalWeakTable<ICombatState, Dictionary<ulong, TransitionRecord>> BlessedTransitions = new();

    public static ISecondaryResourceHookListener NightsoulListener { get; } = new NightsoulLedgerListener();

    private static int CurrentTurn(Player player, ICombatState combatState) =>
        player.PlayerCombatState?.TurnNumber ?? combatState.RoundNumber;

    private static TransitionRecord GetOrCreateRecord(Player player, ICombatState combatState)
    {
        var map = BlessedTransitions.GetOrCreateValue(combatState);
        if (!map.TryGetValue(player.NetId, out var record))
        {
            record = new TransitionRecord();
            map[player.NetId] = record;
        }

        return record;
    }

    public static void RecordEnterBlessed(Player? player, ICombatState? combatState)
    {
        if (player is null || combatState is null)
        {
            return;
        }

        var record = GetOrCreateRecord(player, combatState);
        record.EnteredCountInCombat++;
        record.LastEnteredTurn = CurrentTurn(player, combatState);
    }

    public static void RecordExitBlessed(Player? player, ICombatState? combatState)
    {
        if (player is null || combatState is null)
        {
            return;
        }

        var record = GetOrCreateRecord(player, combatState);
        record.ExitedCountInCombat++;
        record.LastExitedTurn = CurrentTurn(player, combatState);
    }

    public static int EnteredBlessedInCombat(Player? player, ICombatState? combatState)
    {
        if (player is null || combatState is null)
        {
            return 0;
        }

        return BlessedTransitions.TryGetValue(combatState, out var map) && map.TryGetValue(player.NetId, out var record)
            ? record.EnteredCountInCombat
            : 0;
    }

    public static bool HasEnteredBlessedThisTurn(Player? player, ICombatState? combatState)
    {
        if (player is null || combatState is null || !CombatManager.Instance.IsInProgress)
        {
            return false;
        }

        return BlessedTransitions.TryGetValue(combatState, out var map)
            && map.TryGetValue(player.NetId, out var record)
            && record.LastEnteredTurn == CurrentTurn(player, combatState);
    }

    public static bool HasExitedBlessedThisTurn(Player? player, ICombatState? combatState)
    {
        if (player is null || combatState is null || !CombatManager.Instance.IsInProgress)
        {
            return false;
        }

        return BlessedTransitions.TryGetValue(combatState, out var map)
            && map.TryGetValue(player.NetId, out var record)
            && record.LastExitedTurn == CurrentTurn(player, combatState);
    }

    public static bool HasTransitionedBlessedThisTurn(Player? player, ICombatState? combatState) =>
        HasEnteredBlessedThisTurn(player, combatState) || HasExitedBlessedThisTurn(player, combatState);

    public static bool HasEnteredAndExitedBlessedThisTurn(Player? player, ICombatState? combatState) =>
        HasEnteredBlessedThisTurn(player, combatState) && HasExitedBlessedThisTurn(player, combatState);

    /// <summary>本回合该玩家已打出的攻击牌张数（查官方 CombatHistory）。</summary>
    public static int AttacksPlayedThisTurn(Player? player, ICombatState? combatState)
    {
        if (player is null || combatState is null || !CombatManager.Instance.IsInProgress)
        {
            return 0;
        }

        return CombatManager.Instance.History.CardPlaysFinished.Count(e =>
            e.HappenedThisTurn(combatState)
            && e.CardPlay.Player == player
            && e.CardPlay.Card.Type == CardType.Attack);
    }

    public static bool HasPlayedAttackThisTurn(Player? player, ICombatState? combatState) =>
        AttacksPlayedThisTurn(player, combatState) > 0;

    /// <summary>本场战斗该玩家实际失去过生命的次数（穿透格挡或自伤）。</summary>
    public static int HpLossCountInCombat(Player? player, ICombatState? combatState)
    {
        if (player is null || combatState is null || !CombatManager.Instance.IsInProgress)
        {
            return 0;
        }

        var creature = player.Creature;
        return CombatManager.Instance.History.Entries
            .OfType<DamageReceivedEntry>()
            .Count(e => e.Receiver == creature && e.Result.UnblockedDamage > 0);
    }

    /// <summary>本回合该玩家是否实际失去过生命（穿透格挡或自伤）。</summary>
    public static bool HasLostHpThisTurn(Player? player, ICombatState? combatState)
    {
        if (player is null || combatState is null || !CombatManager.Instance.IsInProgress)
        {
            return false;
        }

        var creature = player.Creature;
        return CombatManager.Instance.History.Entries
            .OfType<DamageReceivedEntry>()
            .Any(e => e.HappenedThisTurn(combatState)
                      && e.Receiver == creature
                      && e.Result.UnblockedDamage > 0);
    }

    /// <summary>本回合该玩家已打出的驰轮车牌张数。</summary>
    public static int FlamestriderPlayedThisTurn(Player? player, ICombatState? combatState)
    {
        if (player is null || combatState is null || !CombatManager.Instance.IsInProgress)
        {
            return 0;
        }

        return CombatManager.Instance.History.CardPlaysFinished.Count(e =>
            e.HappenedThisTurn(combatState)
            && e.CardPlay.Player == player
            && e.CardPlay.Card.Keywords.Contains(MavuikaKeywords.Flamestrider));
    }

    public static bool HasPlayedFlamestriderThisTurn(Player? player, ICombatState? combatState) =>
        FlamestriderPlayedThisTurn(player, combatState) > 0;

    /// <summary>本回合该玩家已打出的「燃素」张数。</summary>
    public static int PhlogistonPlayedThisTurn(Player? player, ICombatState? combatState)
    {
        if (player is null || combatState is null || !CombatManager.Instance.IsInProgress)
        {
            return 0;
        }

        return CombatManager.Instance.History.CardPlaysFinished.Count(e =>
            e.HappenedThisTurn(combatState)
            && e.CardPlay.Player == player
            && e.CardPlay.Card is Cards.Phlogiston);
    }

    /// <summary>本场战斗该玩家累计获得的夜魂值总量。</summary>
    public static int TotalNightsoulGained(Player? player, ICombatState? combatState)
    {
        if (player is null || combatState is null)
        {
            return 0;
        }

        if (!NightsoulTotals.TryGetValue(combatState, out var map))
        {
            return 0;
        }

        return map.TryGetValue(player.NetId, out var total) ? total : 0;
    }

    /// <summary>卡牌当前是否处于手牌/打出状态且持有者拥有夜魂加持（用于牌面条件文本切换）。</summary>
    public static bool IsHandBlessed(CardModel? card) =>
        card is not null
        && card.Pile?.Type is PileType.Hand or PileType.Play
        && card.Owner is { } owner
        && Nightsoul.IsBlessed(owner);

    /// <summary>供本地化 SmartFormat {IsBlessed:cond:=1?...|...} 使用的通用计算变量。</summary>
    public static ComputedDynamicVar BlessedFlagVar() =>
        ModCardVars.Computed(
            "IsBlessed",
            static ctx => IsHandBlessed(ctx.Card) ? 1m : 0m);

    private sealed class NightsoulLedgerListener : ISecondaryResourceHookListener
    {
        public Task AfterSecondaryResourceChanged(SecondaryResourceChangeContext context)
        {
            if (context.Definition.Id != MainFile.Nightsoul.Id)
            {
                return Task.CompletedTask;
            }

            if (context.Delta > 0)
            {
                var map = NightsoulTotals.GetOrCreateValue(context.CombatState);
                map.TryGetValue(context.Player.NetId, out var current);
                map[context.Player.NetId] = current + context.Delta;
            }

            if (context.Delta != 0)
            {
                NightsoulDamageHandler.RefreshHandPreviewsForCombat(context.Player, context.CombatState);
            }

            return Task.CompletedTask;
        }
    }
}
