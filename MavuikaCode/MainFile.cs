using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Modding;
using STS2RitsuLib;
using STS2RitsuLib.Combat.SecondaryResources;
using STS2RitsuLib.Interop;

namespace Mavuika.MavuikaCode;

[ModInitializer(nameof(Initialize))]
public partial class MainFile : Node
{
    public const string ModId = "Mavuika";
    public const string ResPath = $"res://{ModId}";

    public static MegaCrit.Sts2.Core.Logging.Logger Logger { get; } = new(ModId, MegaCrit.Sts2.Core.Logging.LogType.Generic);

    /// <summary>夜魂值基础上限（夜主的授记会再 +40）。</summary>
    public const int NightsoulMax = 80;

    /// <summary>夜魂值：战斗内独立资源，回合结束由「神之心·火」扣 5。</summary>
    public static SecondaryResourceDefinition Nightsoul { get; private set; } = null!;

    public static void Initialize()
    {
        var assembly = Assembly.GetExecutingAssembly();

        // 让 RitsuLib 能发现本程序集里的注解注册。
        ModTypeDiscoveryHub.RegisterModAssembly(ModId, assembly);
        Cards.StrongestNameHandler.Initialize();
        Cards.BlazingReckoningHandler.Initialize();

        var registry = RitsuLibFramework.GetSecondaryResourceRegistry(ModId);
        Nightsoul = registry.Register("nightsoul", new SecondaryResourceDefinition(
            defaultAmount: 0,
            baseMaxAmount: NightsoulMax,
            turnStartPolicy: SecondaryResourceTurnStartPolicy.None,
            persistencePolicy: SecondaryResourcePersistencePolicy.Combat,
            locTable: "static_hover_tips",
            titleKey: "MAVUIKA_NIGHTSOUL.title",
            descriptionKey: "MAVUIKA_NIGHTSOUL.description",
            smallIconPath: "res://Mavuika/images/ui/nightsoul_small.png",
            largeIconPath: "res://Mavuika/images/ui/nightsoul_large.png")
        {
            ClampToMaxAmount = true,
        });

        // 使用 RitsuLib 官方全局钩子统计本场战斗累计获得的夜魂值（不挂 Power，不污染状态栏）。
        SecondaryResourceHook.RegisterGlobalListener(CombatTracker.NightsoulListener);

        // 夜魂显示：火苗 + 火焰色「当前/上限」数字，贴在人物右侧。
        try
        {
            BaseLib.Patches.UI.ExtraCombatUi.RegisterCombatUiElement(
                (ui, player, combat) =>
                {
                    Logger.Info($"[Mavuika] combat ui factory called, character = {player.Character?.GetType().Name}");

                    if (player.Character is not Mavuika.MavuikaCode.Character.Mavuika)
                    {
                        Logger.Info("[Mavuika] not our character, skip nightsoul display");
                        return null;
                    }

                    var display = new UI.NightsoulDisplay().Setup(player);
                    ui.AddChild(display);
                    Logger.Info("[Mavuika] nightsoul display created");
                    return display;
                },
                BaseLib.Patches.UI.ExtraCombatUi.CombatUiPositioning.None);

            // 全屏夜魂边缘彩焰光效与进入/退出加持视觉冲击。
            BaseLib.Patches.UI.ExtraCombatUi.RegisterCombatUiElement(
                (ui, player, combat) =>
                {
                    if (player.Character is not Mavuika.MavuikaCode.Character.Mavuika)
                    {
                        return null;
                    }

                    var screenVfx = new UI.NightsoulScreenVfx().Setup(player);
                    ui.AddChild(screenVfx);
                    return screenVfx;
                },
                BaseLib.Patches.UI.ExtraCombatUi.CombatUiPositioning.None);
        }
        catch (Exception e)
        {
            Logger.Info($"[Mavuika] failed to register combat ui: {e}");
        }

        Harmony harmony = new(ModId);
        harmony.PatchAll(assembly);

        // 仅保留跨卡牌全局提示（死生之炉给任意攻击牌补代价提示）和少量静态升级文案微调。
        // 所有伤害/格挡/夜魂加持数值预览已全部改走 STS2 官方 DynamicVar + ModifyDamage/Block 钩子与 SmartFormat。
        BaseLib.Patches.Localization.DescriptionOverrides.CustomizeDescriptionPost +=
            (MegaCrit.Sts2.Core.Models.CardModel card, MegaCrit.Sts2.Core.Entities.Creatures.Creature? target, ref string description) =>
            {
                try
                {
                    if (card is Cards.UnitedFront && card.IsUpgraded)
                    {
                        description = description.Replace("所有能力", "所有升级后的能力");
                    }

                    if (card is Cards.BurningHeart && card.Pile?.Type != PileType.Hand)
                    {
                        description += "\n[gold]（可以被力量影响）[/gold]";
                    }

                    if (card.Type != CardType.Attack)
                    {
                        return;
                    }

                    var owner = card.Owner;
                    if (owner is null)
                    {
                        return;
                    }

                    if (owner.Creature.GetPower<Powers.CrucibleOfLifePower>() is null)
                    {
                        return;
                    }

                    var cost = Powers.CrucibleOfLifePower.GetEffectiveHpCost(card);
                    if (cost <= 0)
                    {
                        return;
                    }

                    description += $"\n[gold]死生之炉[/gold]：打出时失去{cost}点生命。";
                }
                catch (Exception e)
                {
                    Logger.Info($"[Mavuika] description override failed: {e}");
                }
            };
    }
}
