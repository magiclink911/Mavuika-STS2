using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using Mavuika.MavuikaCode.Cards;

namespace Mavuika.MavuikaCode.Patches;

/// <summary>
/// 官方把「古老牙齿」的转换表写死在遗物里，这里挂一个后置补丁，把解放 → 称名之刻加进去。
/// </summary>
[HarmonyPatch(typeof(ArchaicTooth), "get_TranscendenceUpgrades")]
public static class ArchaicToothTranscendencePatch
{
    private static void Postfix(ref Dictionary<ModelId, CardModel> __result)
    {
        if (__result is null)
        {
            return;
        }

        __result[ModelDb.Card<Liberation>().Id] = ModelDb.Card<TheNamedMoment>();
    }
}
