using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Cards.DynamicVars;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>
/// 炽热清算：2 费稀有攻击（消耗），基础 12 点伤害。
/// 本局游戏中，每自伤 1 次伤害 +1（升级后改为 +2，升级前与升级后的累计分开加算）。
/// </summary>
public class BlazingReckoning() : MavuikaCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public const int BaseDamage = 12;
    public const int BaseGainPerSelfDamage = 1;
    public const int UpgradedGainPerSelfDamage = 2;

    /// <summary>
    /// 挂在每张炽热清算实例上的「升级瞬间本局已自伤次数」快照（-1 表示尚未升级或尚未锁定快照）。
    /// 使用 BaseLib SavedSpireField 持久化存档并在克隆（牌组→战斗、复制、预览）时同步拷贝。
    /// </summary>
    private static readonly SavedSpireField<BlazingReckoning, int> PreUpgradeCountField = CreatePreUpgradeCountField();

    private static SavedSpireField<BlazingReckoning, int> CreatePreUpgradeCountField()
    {
        var field = new SavedSpireField<BlazingReckoning, int>(() => -1, "MavuikaBlazingPreUpgradeCount");
        field.CopyOnClone((_, dst, val) => field.Set(dst, val));
        return field;
    }

    public static void InitializeFields() => _ = PreUpgradeCountField;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    public static int TotalSelfDamageCountInRun(Player? player) =>
        BlazingReckoningHandler.GetRunSelfDamageCount(player);

    /// <summary>计算当前这张炽热清算累计的额外基础伤害（升级前按 +1/次，升级后按 +2/次分开加算）。</summary>
    public int GetAccumulatedBonus(Player? player)
    {
        var totalCount = BlazingReckoningHandler.GetRunSelfDamageCount(player);
        if (!IsUpgraded)
        {
            return totalCount * BaseGainPerSelfDamage;
        }

        var pre = PreUpgradeCountField.Get(this);
        if (pre < 0)
        {
            pre = totalCount;
        }

        pre = Math.Clamp(pre, 0, totalCount);
        var post = totalCount - pre;
        return pre * BaseGainPerSelfDamage + post * UpgradedGainPerSelfDamage;
    }

    /// <summary>若本卡已升级但尚未锁定升级前自伤次数快照，则立刻锁定为当前累计次数。</summary>
    public void SnapshotPreUpgradeCountIfNeeded(Player? explicitPlayer = null)
    {
        if (!IsUpgraded || PreUpgradeCountField.Get(this) >= 0)
        {
            return;
        }

        var owner = explicitPlayer ?? Owner;
        if (owner?.RunState is null)
        {
            return;
        }

        PreUpgradeCountField.Set(this, BlazingReckoningHandler.GetRunSelfDamageCount(owner));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["GainPerSelfDamage"].UpgradeValueBy(UpgradedGainPerSelfDamage - BaseGainPerSelfDamage);
        SnapshotPreUpgradeCountIfNeeded();
    }

    protected override void AfterDowngraded()
    {
        base.AfterDowngraded();
        PreUpgradeCountField.Set(this, -1);
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(BaseDamage),
        new ExtraDamageVar(1m),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(
            static (card, _) => card is BlazingReckoning br ? br.GetAccumulatedBonus(card.Owner) : 0m),
        new DynamicVar("GainPerSelfDamage", BaseGainPerSelfDamage),
        ModCardVars.Computed(
            "AccumulatedBonus",
            static ctx => ctx.Card is BlazingReckoning br ? br.GetAccumulatedBonus(ctx.Player) : 0m),
        ModCardVars.Computed(
            "HasRun",
            static ctx => ctx.Player?.RunState is not null ? 1m : 0m)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}

/// <summary>本局战斗内自伤次数追踪器：挂在 Player 上跨战斗、跨读档持久化保存，仅统计战斗内实际自伤次数。</summary>
public class BlazingReckoningHandler() : CustomSingletonModel(HookType.Combat)
{
    private static readonly SavedSpireField<Player, int> RunSelfDamageCountField =
        new(() => 0, "MavuikaRunSelfDamageCount");

    private static readonly PileType[] CombatPiles =
    [
        PileType.Hand,
        PileType.Draw,
        PileType.Discard,
        PileType.Exhaust,
        PileType.Play
    ];

    public static void Initialize()
    {
        _ = RunSelfDamageCountField;
        BlazingReckoning.InitializeFields();
    }

    public static int GetRunSelfDamageCount(Player? player) =>
        player is null ? 0 : Math.Max(0, RunSelfDamageCountField.Get(player));

    public static void AddRunSelfDamageCount(Player player, int delta)
    {
        if (delta <= 0)
        {
            return;
        }

        RunSelfDamageCountField.Set(player, GetRunSelfDamageCount(player) + delta);
    }

    /// <summary>在自伤次数 +1 前，替已升级但尚未落盘快照的炽热清算兜底锁定升级前次数。</summary>
    private static void EnsureUpgradedSnapshots(Player player)
    {
        foreach (var card in player.Deck.Cards)
        {
            if (card is BlazingReckoning deckCard)
            {
                deckCard.SnapshotPreUpgradeCountIfNeeded(player);
            }
        }

        if (!CombatManager.Instance.IsInProgress)
        {
            return;
        }

        foreach (var pileType in CombatPiles)
        {
            foreach (var card in pileType.GetPile(player).Cards)
            {
                if (card is BlazingReckoning combatCard)
                {
                    combatCard.SnapshotPreUpgradeCountIfNeeded(player);
                }
            }
        }
    }

    public override Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        if (target.Player is { } player && dealer == target && result.UnblockedDamage > 0)
        {
            EnsureUpgradedSnapshots(player);
            AddRunSelfDamageCount(player, 1);
            NightsoulDamageHandler.RefreshHandPreviews(player);
        }

        return Task.CompletedTask;
    }
}
