using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Combat.SecondaryResources;

namespace Mavuika.MavuikaCode;

/// <summary>
/// 夜魂状态判定与增减。夜魂加持不是独立 Power，而是由夜魂值是否大于 0 直接算出来的。
/// </summary>
public static class Nightsoul
{
    public static int Get(Player player) => SecondaryResourceCmd.Get(player, MainFile.Nightsoul.Id);

    public static int GetMax(Player player) =>
        SecondaryResourceCmd.GetMax(player, MainFile.Nightsoul.Id) ?? MainFile.NightsoulMax;

    public static bool IsBlessed(Player player) => Get(player) > 0;

    public static async Task Gain(Player player, int amount, AbstractModel? source = null)
    {
        if (amount <= 0)
        {
            return;
        }

        var before = Get(player);
        await SecondaryResourceCmd.Gain(player, MainFile.Nightsoul.Id, amount, source);
        var after = Get(player);
        var gained = after - before;
        await Cards.NightWardenPower.OnNightsoulTouched(player);
        if (gained > 0)
        {
            await Cards.LeyLineCommunionPower.OnGained(player, gained);
        }

        if (before == 0 && after > 0)
        {
            await OnEnteredBlessed(player);
        }
    }

    /// <summary>神之心·火回合结束自然扣减：如果掉回 0 照常触发退出夜魂加持。</summary>
    public static async Task Decay(Player player, int amount, AbstractModel? source = null)
    {
        if (amount <= 0)
        {
            return;
        }

        var before = Get(player);
        var spend = Math.Min(before, amount);
        if (spend <= 0)
        {
            return;
        }

        await SecondaryResourceCmd.Lose(player, MainFile.Nightsoul.Id, spend, source);
        var after = Get(player);
        await Cards.NightWardenPower.OnNightsoulTouched(player);
        if (before > 0 && after == 0)
        {
            await OnExitedBlessed(player);
        }
    }

    /// <summary>夜魂由 0 变为大于 0（进入夜魂加持）时统一触发。</summary>
    public static async Task OnEnteredBlessed(Player player)
    {
        var combat = player.Creature.CombatState;
        CombatTracker.RecordEnterBlessed(player, combat);
        Cards.FlameBlossom.OnTransitioned(player);
        await Powers.NameOfHumanityPower.OnEnteredBlessed(player);
        await Cards.MoltenFlamePower.OnTransitioned(player);
        await Cards.GatheringSparkPower.OnTransitioned(player);
        await Cards.RekindledFlame.OnEnteredBlessed(player);
    }

    /// <summary>夜魂由大于 0 归零（退出夜魂加持）时统一触发。</summary>
    public static async Task OnExitedBlessed(Player player)
    {
        var combat = player.Creature.CombatState;
        CombatTracker.RecordExitBlessed(player, combat);
        Cards.FlameBlossom.OnTransitioned(player);
        await Powers.NameOfHumanityPower.OnExitedBlessed(player);
        await Cards.UndyingEmbersPower.OnExitedBlessed(player);
        await Cards.MoltenFlamePower.OnTransitioned(player);
        await Cards.NightWardenPower.OnExitedBlessed(player);
        await Cards.ObsidianTomePower.OnExitedBlessed(player);
        await Cards.GatheringSparkPower.OnTransitioned(player);
    }
}

/// <summary>
/// 迸发：夜魂够就扣掉对应数量换取额外效果（持有「夜主的授记」时只要拥有夜魂也可消耗至 0 触发）。
/// </summary>
public static class Burst
{
    public static bool CanPay(Player player, int amount)
    {
        var have = Nightsoul.Get(player);
        if (have >= amount)
        {
            return true;
        }

        return have > 0 && player.Creature.GetPower<Cards.NightLordsEdictPower>() is not null;
    }

    /// <summary>扣掉指定数量（不超过当前拥有量），返回实际扣掉的数量。</summary>
    public static async Task<int> Pay(Player player, int amount, AbstractModel? source = null)
    {
        if (amount <= 0)
        {
            return 0;
        }

        var before = Nightsoul.Get(player);
        var spend = Math.Min(before, amount);
        if (spend <= 0)
        {
            return 0;
        }

        await SecondaryResourceCmd.Lose(player, MainFile.Nightsoul.Id, spend, source);
        var after = Nightsoul.Get(player);
        await Cards.NightWardenPower.OnNightsoulTouched(player);
        if (before > 0 && after == 0)
        {
            await Nightsoul.OnExitedBlessed(player);
        }

        return spend;
    }

    /// <summary>扣掉全部夜魂，返回实际扣掉的数量。</summary>
    public static Task<int> PayAll(Player player, AbstractModel? source = null) => Pay(player, Nightsoul.Get(player), source);
}
