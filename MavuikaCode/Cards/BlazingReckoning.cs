using BaseLib.Abstracts;
using BaseLib.Utils;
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

/// <summary>炽热清算：2 费稀有攻击（消耗），造成等同于本局游戏累计战斗内自伤两倍的伤害；升级费用 -1。</summary>
public class BlazingReckoning() : MavuikaCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public const int SelfDamageMultiplier = 2;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    public static int TotalSelfDamageInRun(Player? player) =>
        BlazingReckoningHandler.GetRunSelfDamage(player);

    public static decimal BaseDamageFor(Player? player) =>
        TotalSelfDamageInRun(player) * SelfDamageMultiplier;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        ModCardVars.ComputedDamage(
            "LiveDamage",
            static ctx => BaseDamageFor(ctx.Player),
            baseValue: 0m),
        ModCardVars.Computed(
            "HasRun",
            static ctx => ctx.Player?.RunState is not null ? 1m : 0m)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var amount = BaseDamageFor(Owner);

        await DamageCmd.Attack(amount)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}

/// <summary>本局战斗内自伤累计追踪器：挂在 Player 上跨战斗、跨读档持久化保存，仅统计战斗内实际自伤。</summary>
public class BlazingReckoningHandler() : CustomSingletonModel(HookType.Combat)
{
    private static readonly SavedSpireField<Player, int> RunSelfDamageField =
        new(() => 0, "MavuikaRunSelfDamage");

    public static void Initialize() => _ = RunSelfDamageField;

    public static int GetRunSelfDamage(Player? player) =>
        player is null ? 0 : Math.Max(0, RunSelfDamageField.Get(player));

    public static void AddRunSelfDamage(Player player, int delta)
    {
        if (delta <= 0)
        {
            return;
        }

        RunSelfDamageField.Set(player, GetRunSelfDamage(player) + delta);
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
            AddRunSelfDamage(player, result.UnblockedDamage);
            NightsoulDamageHandler.RefreshHandPreviews(player);
        }

        return Task.CompletedTask;
    }
}
