using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using STS2RitsuLib;
using STS2RitsuLib.Combat.SecondaryResources;
using STS2RitsuLib.Interop;

using MegaCrit.Sts2.Core.Entities.Cards;

namespace Mavuika.MavuikaCode;

[ModInitializer(nameof(Initialize))]
public partial class MainFile : Node
{
    public const string ModId = "Mavuika";
    public const string ResPath = $"res://{ModId}";

    public static MegaCrit.Sts2.Core.Logging.Logger Logger { get; } = new(ModId, MegaCrit.Sts2.Core.Logging.LogType.Generic);

    /// <summary>夜魂值上限。</summary>
    public const int NightsoulMax = 80;

    /// <summary>单次迸发最多消耗的夜魂值。</summary>
    public const int MaxBurstPerTrigger = 40;

    /// <summary>夜魂值：战斗内独立资源，回合结束由「神之心·火」扣 5。</summary>
    public static SecondaryResourceDefinition Nightsoul { get; private set; } = null!;

    public static void Initialize()
    {
        var assembly = Assembly.GetExecutingAssembly();

        // 让 RitsuLib 能发现本程序集里的注解注册。
        ModTypeDiscoveryHub.RegisterModAssembly(ModId, assembly);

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

        // 夜魂显示：自己挂一个「火苗 + 火焰色数字」，放在能量球外围（和储君的星辉同一个位置）。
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
        }
        catch (Exception e)
        {
            Logger.Info($"[Mavuika] failed to register combat ui: {e}");
        }

        Harmony harmony = new(ModId);
        harmony.PatchAll(assembly);

        // 手牌里把「夜魂加持」换成当前数值；顺便给死生之炉期间的攻击牌补一行代价提示。
        BaseLib.Patches.Localization.DescriptionOverrides.CustomizeDescriptionPost +=
            (MegaCrit.Sts2.Core.Models.CardModel card, MegaCrit.Sts2.Core.Entities.Creatures.Creature? target, ref string description) =>
            {
                try
                {
                    if (card is Cards.MavuikaCard mavuika && mavuika.Owner is not null)
                    {
                        var pile = card.Pile?.Type;
                        var blessed = Mavuika.MavuikaCode.Nightsoul.IsBlessed(mavuika.Owner);

                        if (pile == MegaCrit.Sts2.Core.Entities.Cards.PileType.Hand)
                        {
                            description = BlessedText.Apply(card, description, blessed);
                        }

                        if (DescLog.Add(card.Id.Entry + ":" + pile))
                        {
                            Logger.Info($"[Mavuika] desc {card.Id.Entry} pile={pile} blessed={blessed}");
                        }
                    }

                    if (card is Cards.UnitedFront && card.IsUpgraded)
                    {
                        description = description.Replace("所有能力", "所有升级后的能力");
                    }

                    if (card is Cards.BurningHeart
                        && card.Pile?.Type != MegaCrit.Sts2.Core.Entities.Cards.PileType.Hand)
                    {
                        description += "\n[gold]（可以被力量影响）[/gold]";
                    }

                    if (card.Pile?.Type == MegaCrit.Sts2.Core.Entities.Cards.PileType.Hand
                        && LiveDamage.For(card) is { } live)
                    {
                        if (card is Cards.FateWeaverStrike)
                        {
                            description = System.Text.RegularExpressions.Regex.Replace(
                                description,
                                @"改为造成.*$",
                                $"改为造成 {live} 点伤害。",
                                System.Text.RegularExpressions.RegexOptions.Singleline);
                        }
                        else
                        {
                            description += $"\n[gold]当前造成[/gold] {live} 点伤害。";
                        }
                    }

                    if (card is Cards.WhoDaresStop who
                        && card.Pile?.Type == MegaCrit.Sts2.Core.Entities.Cards.PileType.Hand
                        && who.Owner is { } whoOwner)
                    {
                        var count = MegaCrit.Sts2.Core.Entities.Cards.PileType.Draw.GetPile(whoOwner).Cards
                                        .Count(c => c is Cards.Phlogiston)
                                    + MegaCrit.Sts2.Core.Entities.Cards.PileType.Hand.GetPile(whoOwner).Cards
                                        .Count(c => c is Cards.Phlogiston);
                        var per = who.DynamicVars.Damage.BaseValue
                                  + (Mavuika.MavuikaCode.Nightsoul.IsBlessed(whoOwner)
                                      ? Cards.WhoDaresStop.BlessedBonus
                                      : 0m);
                        description += $"\n[gold]当前造成[/gold] {per * count} 点伤害（{count} 张燃素）。";
                    }

                    if (card is Cards.EngineRoar && card.IsUpgraded)
                    {
                        description = description.Replace("「[gold]燃素[/gold]」", "升级后的「[gold]燃素[/gold]」");
                    }

                    if (card.Type != MegaCrit.Sts2.Core.Entities.Cards.CardType.Attack)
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

                    var cost = card.EnergyCost.Canonical;
                    if (cost <= 0)
                    {
                        return;
                    }

                    description += $"\n[gold]死生之炉[/gold]：打出时失去 {cost} 点生命。";
                }
                catch (Exception e)
                {
                    Logger.Info($"[Mavuika] description override failed: {e}");
                }
            };
    }

    private static readonly HashSet<string> DescLog = new();
}
