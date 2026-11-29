using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using Mavuika.MavuikaCode.Relics;

namespace Mavuika.MavuikaCode.Patches;

/// <summary>
/// 官方把「欧罗巴斯之触」的初始遗物升级表写死在遗物里，这里挂后置补丁，把神之心·火 → 燃烧的神之心·火加进去。
/// </summary>
[HarmonyPatch(typeof(TouchOfOrobas), "get_RefinementUpgrades")]
public static class TouchOfOrobasRefinementPatch
{
    private static void Postfix(ref Dictionary<ModelId, RelicModel> __result)
    {
        if (__result is null)
        {
            return;
        }

        __result[ModelDb.Relic<HeartOfFire>().Id] = ModelDb.Relic<BurningHeartOfFire>();
    }
}
