using BaseLib.Patches.Content;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace Mavuika.MavuikaCode;

/// <summary>
/// 本 mod 的自定义卡牌关键词。
/// </summary>
public class MavuikaKeywords
{
    /// <summary>
    /// 夜魂加持：只要拥有夜魂值，带此关键词的卡牌就改为触发「夜魂加持」的效果。
    /// </summary>
    [CustomEnum(null)]
    [KeywordProperties(AutoKeywordPosition.After)]
    public static CardKeyword NightsoulBlessed;

    /// <summary>
    /// 迸发：夜魂足够时消耗对应数量以触发额外效果；不足时照常打出，只是不触发。
    /// </summary>
    [CustomEnum(null)]
    [KeywordProperties(AutoKeywordPosition.After)]
    public static CardKeyword Burst;


    /// <summary>
    /// 驰轮车：本回合打出过驰轮车牌后，手牌中费用最高的一张驰轮车牌费用 -1。
    /// </summary>
    [CustomEnum(null)]
    [KeywordProperties(AutoKeywordPosition.After)]
    public static CardKeyword Flamestrider;

    /// <summary>
    /// 燃火：夜魂值由 0 变为大于 0，进入夜魂加持状态。
    /// </summary>
    [CustomEnum(null)]
    [KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword Ignite;

    /// <summary>
    /// 熄火：夜魂值由大于 0 降为 0，退出夜魂加持状态。
    /// </summary>
    [CustomEnum(null)]
    [KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword Extinguish;
}
