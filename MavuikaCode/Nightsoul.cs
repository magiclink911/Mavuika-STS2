using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Combat.SecondaryResources;

namespace Mavuika.MavuikaCode;

/// <summary>
/// 夜魂状态判定。夜魂加持不是独立 Power，而是由夜魂值是否大于 0 直接算出来的。
/// </summary>
public static class Nightsoul
{
    public static int Get(Player player) => SecondaryResourceCmd.Get(player, MainFile.Nightsoul.Id);

    public static bool IsBlessed(Player player) => Get(player) > 0;

    public static async Task Gain(Player player, int amount, AbstractModel? source = null)
    {
        if (amount <= 0)
        {
            return;
        }

        await SecondaryResourceCmd.Gain(player, MainFile.Nightsoul.Id, amount, source);
        await Cards.NightWardenPower.OnNightsoulTouched(player);
        Cards.NightsoulLedgerPower.Record(player, amount);
        await Cards.LeyLineCommunionPower.OnGained(player, amount);
    }
}

/// <summary>
/// 迸发：夜魂够就扣掉对应数量换取额外效果；不够就什么都不发生，这张牌照常打出。
/// </summary>
public static class Burst
{
    public static bool CanPay(Player player, int amount) => Nightsoul.Get(player) >= amount;

    /// <summary>扣掉指定数量，返回实际扣掉的数量。单次迸发最多 40 点。</summary>
    public static async Task<int> Pay(Player player, int amount, AbstractModel? source = null)
    {
        var have = Nightsoul.Get(player);
        var want = Math.Min(amount, MainFile.MaxBurstPerTrigger);
        var spend = Math.Min(have, want);
        if (spend <= 0)
        {
            return 0;
        }

        await SecondaryResourceCmd.Lose(player, MainFile.Nightsoul.Id, spend, source);
        await Powers.CrucibleOfLifePower.OnNightsoulSpent(player, spend);
        await Cards.NightWardenPower.OnNightsoulTouched(player);
        Cards.NightsoulLedgerPower.Record(player, amount);
        await Cards.LeyLineCommunionPower.OnGained(player, amount);
        await Cards.MoltenFlamePower.OnNightsoulSpent(player, spend);
        return spend;
    }

    /// <summary>扣掉全部夜魂，不受单次迸发上限限制（坠日斩用）。</summary>
    public static async Task<int> PayAllUncapped(Player player, AbstractModel? source = null)
    {
        var spend = Nightsoul.Get(player);
        if (spend <= 0)
        {
            return 0;
        }

        await SecondaryResourceCmd.Lose(player, MainFile.Nightsoul.Id, spend, source);
        await Powers.CrucibleOfLifePower.OnNightsoulSpent(player, spend);
        await Cards.NightWardenPower.OnNightsoulTouched(player);
        Cards.NightsoulLedgerPower.Record(player, spend);
        await Cards.LeyLineCommunionPower.OnGained(player, spend);
        await Cards.MoltenFlamePower.OnNightsoulSpent(player, spend);
        return spend;
    }

    /// <summary>扣掉全部夜魂，返回实际扣掉的数量。</summary>
    public static Task<int> PayAll(Player player, AbstractModel? source = null) => Pay(player, int.MaxValue, source);
}
