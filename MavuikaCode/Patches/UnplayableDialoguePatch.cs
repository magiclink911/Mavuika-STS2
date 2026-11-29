using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace Mavuika.MavuikaCode.Patches;

/// <summary>
/// 让自定义 IsPlayable 禁出条件的玛薇卡卡牌（如黑曜鼓动、夜魂熔铸）在被拖出时弹出专属中文提示气泡。
/// </summary>
[HarmonyPatch(
    typeof(CardModel),
    nameof(CardModel.CanPlay),
    [typeof(UnplayableReason), typeof(AbstractModel)],
    [ArgumentType.Out, ArgumentType.Out])]
public static class CanPlayCustomDialoguePreventerPatch
{
    private static void Postfix(CardModel __instance, bool __result, ref AbstractModel? preventer)
    {
        if (!__result
            && preventer is null
            && __instance is Cards.MavuikaCard mCard
            && mCard.GetCustomUnplayableDialogue() is not null)
        {
            preventer = mCard;
        }
    }
}

[HarmonyPatch]
public static class UnplayableReasonDialoguePatch
{
    private static MethodBase TargetMethod() =>
        AccessTools.Method(
            AccessTools.TypeByName("MegaCrit.Sts2.Core.Entities.Cards.UnplayableReasonExtensions"),
            "GetPlayerDialogueLine");

    private static void Postfix(UnplayableReason reason, AbstractModel? preventer, ref LocString? __result)
    {
        if (!reason.HasFlag(UnplayableReason.EnergyCostTooHigh)
            && !reason.HasFlag(UnplayableReason.StarCostTooHigh)
            && !reason.HasFlag(UnplayableReason.NoLivingAllies)
            && preventer is Cards.MavuikaCard mCard
            && mCard.GetCustomUnplayableDialogue() is { } customLine)
        {
            __result = customLine;
        }
    }
}
