using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Mavuika.MavuikaCode;

/// <summary>支持「本回合内临时失去虚无，回合结束后恢复虚无」的卡牌契约。</summary>
internal interface ITurnEtherealCard
{
    void RestoreEtherealIfSuppressed();
}

/// <summary>
/// 统一恢复本回合临时失去「虚无」的卡牌（如余烬求生、不熄火种）：
/// - 在回合末手牌结算（Flush）完成后立刻恢复，保证本回合打过的牌正常进弃牌堆而不消耗，且敌方回合查看弃牌堆已显示虚无；
/// - 在下一次己方回合开始抽牌前再次兜底恢复，覆盖「保留 / 符文金字塔」等跳过常规弃牌的场景。
/// </summary>
public class TurnEtherealHandler() : CustomSingletonModel(HookType.Combat)
{
    private static readonly PileType[] CombatPiles =
    [
        PileType.Hand,
        PileType.Draw,
        PileType.Discard,
        PileType.Exhaust,
        PileType.Play
    ];

    private static void RestoreForPlayer(Player player)
    {
        foreach (var pileType in CombatPiles)
        {
            foreach (var card in pileType.GetPile(player).Cards)
            {
                if (card is ITurnEtherealCard turnEthereal)
                {
                    turnEthereal.RestoreEtherealIfSuppressed();
                }
            }
        }
    }

    public override Task AfterFlush(
        PlayerChoiceContext choiceContext,
        Player player,
        IReadOnlyCollection<CardModel> discarded,
        IReadOnlyCollection<CardModel> exhausted)
    {
        RestoreForPlayer(player);
        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side != CombatSide.Player)
        {
            return Task.CompletedTask;
        }

        foreach (var creature in participants)
        {
            if (creature.Player is { } player)
            {
                RestoreForPlayer(player);
            }
        }

        return Task.CompletedTask;
    }
}
