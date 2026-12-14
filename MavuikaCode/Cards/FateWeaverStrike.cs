using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Cards.DynamicVars;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>织命重击：2 费造成 12 点伤害，迸发 5 点夜魂改为造成 20 点伤害（升级后为 16/24）。</summary>
public class FateWeaverStrike() : MavuikaCard(2, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    public const int BurstCost = 5;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst), NightsoulHoverTip];

    protected override bool ShouldGlowGoldInternal => Burst.CanPay(Owner, BurstCost);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(12m, ValueProp.Move),
        new DamageVar("BurstDamage", 20m, ValueProp.Move),
        ModCardVars.ComputedDamage(
            "LiveDamage",
            static ctx =>
            {
                var baseDmg = ctx.GetCardBaseValueOrDefault("Damage");
                if (!ctx.IsCardInCombat || ctx.Player is null)
                {
                    return baseDmg;
                }

                return Burst.CanPay(ctx.Player, BurstCost)
                    ? ctx.GetCardBaseValueOrDefault("BurstDamage")
                    : baseDmg;
            },
            baseValue: 12m),
        ModCardVars.Computed(
            "CanBurst",
            static ctx => ctx.IsCardInCombat && ctx.Player is not null && Burst.CanPay(ctx.Player, BurstCost) ? 1m : 0m)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4m);
        DynamicVars["BurstDamage"].UpgradeValueBy(4m);
        DynamicVars["LiveDamage"].UpgradeValueBy(4m);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var amount = DynamicVars.Damage.BaseValue;

        if (Burst.CanPay(Owner, BurstCost))
        {
            await Burst.Pay(Owner, BurstCost, this);
            amount = DynamicVars["BurstDamage"].BaseValue;
        }

        await DamageCmd.Attack(amount)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}
