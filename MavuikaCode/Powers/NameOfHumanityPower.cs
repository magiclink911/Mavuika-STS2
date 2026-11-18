using MegaCrit.Sts2.Core.Entities.Powers;

namespace Mavuika.MavuikaCode.Powers;

/// <summary>
/// 人之名：己方回合结束时，夜魂值的消耗减少 Amount 点。
/// </summary>
public class NameOfHumanityPower : MavuikaPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;
}
