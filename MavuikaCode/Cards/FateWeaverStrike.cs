using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Cards.DynamicVars;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>织命重击：迸发 10 点夜魂，伤害翻倍。</summary>
public class FateWeaverStrike() : MavuikaCard(2, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    public const int BurstCost = 10;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.Get(Owner) >= BurstCost;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(12m, ValueProp.Move),
        new DynamicVar("BurstDamage", 24m),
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
        DynamicVars.Damage.UpgradeValueBy(6m);
        DynamicVars["BurstDamage"].UpgradeValueBy(6m);
        DynamicVars["LiveDamage"].UpgradeValueBy(6m);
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
