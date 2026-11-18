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
        var gained = Get(player) - before;
        await Cards.NightWardenPower.OnNightsoulTouched(player);
        if (gained > 0)
        {
            await Cards.LeyLineCommunionPower.OnGained(player, gained);
        }
    }
}

/// <summary>
/// 迸发：夜魂够就扣掉对应数量换取额外效果；不够就什么都不发生，这张牌照常打出。
/// 单次迸发不再设全局内置上限，由具体卡牌自行决定上限。
/// </summary>
public static class Burst
{
    public static bool CanPay(Player player, int amount) => Nightsoul.Get(player) >= amount;

    /// <summary>扣掉指定数量（不超过当前拥有量），返回实际扣掉的数量。</summary>
    public static async Task<int> Pay(Player player, int amount, AbstractModel? source = null)
    {
        if (amount <= 0)
        {
            return 0;
        }

        var have = Nightsoul.Get(player);
        var spend = Math.Min(have, amount);
        if (spend <= 0)
        {
            return 0;
        }

        await SecondaryResourceCmd.Lose(player, MainFile.Nightsoul.Id, spend, source);
        await Powers.CrucibleOfLifePower.OnNightsoulSpent(player, spend);
        await Cards.NightWardenPower.OnNightsoulTouched(player);
        await Cards.MoltenFlamePower.OnNightsoulSpent(player, spend);
        return spend;
    }

    /// <summary>扣掉全部夜魂，返回实际扣掉的数量。</summary>
    public static Task<int> PayAll(Player player, AbstractModel? source = null) => Pay(player, Nightsoul.Get(player), source);
}
