using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Mavuika.MavuikaCode;

/// <summary>
/// 手牌里的「夜魂加持」行改写：有加持就把这一行换成当前实际数值，没有就把这一行藏起来。
/// 看牌库与预览时照旧显示完整条件描述。
/// </summary>
public static class BlessedText
{
    public const string Marker = "[gold]夜魂加持[/gold]";

    /// <summary>把手牌里的描述改成「当前状态」。</summary>
    public static string Apply(CardModel card, string description, bool blessed)
    {
        var idx = description.IndexOf(Marker, StringComparison.Ordinal);
        if (idx < 0)
        {
            return description;
        }

        if (!blessed)
        {
            return description[..idx].TrimEnd('\n');
        }

        // 有加持：整张牌只显示这一行（当前实际生效的效果）。
        var body = SafeResolve(card);
        return body is null ? description : Marker + "：" + body;
    }

    /// <summary>当前加持下这条效果实际是多少；返回 null 表示不改写。</summary>
    private static string? Resolve(CardModel card)
    {
        var v = card.DynamicVars;
        var up = card.IsUpgraded;

        return card switch
        {
            Cards.StrikeMavuika => $"造成 {v.Damage.BaseValue + 2} 点伤害。",
            Cards.DefendMavuika => $"获得 {v.Block.BaseValue + 2} 点[gold]格挡[/gold]。",
            Cards.SideSlash => $"造成 {v.Damage.BaseValue + 2} 点伤害。",
            Cards.CrouchGuard => $"获得 {v.Block.BaseValue + 3} 点[gold]格挡[/gold]。",
            Cards.FlameBlossom => $"造成 {v.Damage.BaseValue} 点伤害，抽 {v.Cards.BaseValue + 1} 张牌。",
            Cards.GatheringSpark => $"获得 {v.Block.BaseValue} 点[gold]格挡[/gold]，下回合开始获得 1 点[gold]夜魂[/gold]。",
            Cards.BurningStrike => $"失去 {v.HpLoss.BaseValue} 点生命，造成 {v.Damage.BaseValue + 4} 点伤害。",
            Cards.CompleteCombustion => $"失去 {v.HpLoss.BaseValue} 点生命，抽 {v.Cards.BaseValue + 1} 张牌。",
            Cards.GodNameRelease => $"对所有敌人造成 {v.Damage.BaseValue + Cards.GodNameRelease.BlessedBonus} 点伤害。",
            Cards.FireWall => $"获得 {v.Block.BaseValue + Cards.FireWall.BlessedBonus} 点[gold]格挡[/gold]，下回合抽 {v.Cards.BaseValue} 张牌。",
            Cards.TwinFlame => $"造成 {v.Damage.BaseValue} 点伤害三次。",
            Cards.DeathsThreshold => $"恢复 {v.Heal.BaseValue + Cards.DeathsThreshold.BlessedBonus} 点生命。",
            Cards.WhoDaresStop => $"消耗所有「[gold]燃素[/gold]」，每张造成 {v.Damage.BaseValue + Cards.WhoDaresStop.BlessedBonus} 点伤害。",
            Cards.ScorchingSoul => $"失去 {v.HpLoss.BaseValue} 点生命，造成 {v.Damage.BaseValue} 点伤害，抽 {v.Cards.BaseValue + 1} 张牌。",
            Cards.FlawlessGuard => $"获得 {v.Block.BaseValue + Cards.FlawlessGuard.BlessedBonus} 点[gold]格挡[/gold]。",
            Cards.DuelStance => $"获得 {v.Block.BaseValue + Cards.DuelStance.BlessedBonus} 点[gold]格挡[/gold]。",
            Cards.AshenPrice => $"将弃牌堆洗回抽牌堆，恢复 {v.Heal.BaseValue + 1} 点生命，然后抽 5 张牌。",
            Cards.UnquenchedEmber => $"造成 {v.Damage.BaseValue + Cards.UnquenchedEmber.BlessedBonus} 点伤害。",
            Cards.PrairieFire => $"对所有敌人造成 {v.Damage.BaseValue} 点伤害，且这张牌不消耗费用。",
            Cards.StubbornStruggle => $"造成 {v.Damage.BaseValue + Cards.StubbornStruggle.BlessedPain} 点伤害；若手中有状态牌，改为 40 点。",
            Cards.MotorViolence => $"将 3 张「[gold]燃素[/gold]」洗入抽牌堆；本回合每打出 1 张「[gold]燃素[/gold]」获得 1 点能量；并将 1 张「[gold]燃素[/gold]」放入手牌。",
            Cards.NightbreakFlame => $"消耗手中最多 {v["Count"].IntValue} 张任意类别的牌，每消耗 1 张将 1 张「[gold]燃素[/gold]」置入手牌。",
            _ => null
        };
    }

    /// <summary>描述渲染绝不能抛异常，否则整个界面会卡住。</summary>
    private static string? SafeResolve(CardModel card)
    {
        try
        {
            return Resolve(card);
        }
        catch
        {
            return null;
        }
    }
}
