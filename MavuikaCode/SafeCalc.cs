using System;

namespace Mavuika.MavuikaCode;

/// <summary>伤害预览用的安全壳：非战斗场合（牌库/奖励）取不到数据时返回 0，不抛异常。</summary>
public static class SafeCalc
{
    public static decimal Run(Func<decimal> body)
    {
        try
        {
            return body();
        }
        catch
        {
            return 0m;
        }
    }
}
