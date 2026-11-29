using MegaCrit.Sts2.Core.Entities.Relics;
using STS2RitsuLib.Combat.SecondaryResources;

namespace Mavuika.MavuikaCode.Relics;

/// <summary>
/// 燃烧的神之心·火（欧罗巴斯升级版初始遗物）：
/// 战斗开始时获得 10 点夜魂值；每 1 点夜魂提供的攻击增伤由 1% 提升至 1.5%。
/// </summary>
public class BurningHeartOfFire : MavuikaRelic
{
    public const int StartGain = 10;
    public const decimal BonusPerNightsoul = 0.015m;

    public override RelicRarity Rarity => RelicRarity.Starter;

    public override async Task BeforeCombatStart()
    {
        await SecondaryResourceCmd.Gain(Owner, MainFile.Nightsoul.Id, StartGain, this);
    }
}
