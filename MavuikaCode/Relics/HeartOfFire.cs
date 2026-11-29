using MegaCrit.Sts2.Core.Entities.Relics;
using STS2RitsuLib.Combat.SecondaryResources;

namespace Mavuika.MavuikaCode.Relics;

/// <summary>
/// 神之心·火：战斗开始时获得 10 点夜魂值。
/// （夜魂上限、增伤与回合结束 -5 衰减由夜魂常驻机制统一管理。）
/// </summary>
public class HeartOfFire : MavuikaRelic
{
    public const int StartGain = 10;

    public override RelicRarity Rarity => RelicRarity.Starter;

    public override async Task BeforeCombatStart()
    {
        await SecondaryResourceCmd.Gain(Owner, MainFile.Nightsoul.Id, StartGain, this);
    }
}
