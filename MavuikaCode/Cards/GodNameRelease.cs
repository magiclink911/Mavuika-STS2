using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Cards.DynamicVars;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>神名解放：对所有敌人造成 7(10) 点伤害；迸发 10 再攻击一次，若以此法熄火则两段伤害均 +3(4)。</summary>
public class GodNameRelease() : MavuikaCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    public const int BurstCost = 10;

    private bool? _lockedExtinguishBonus;

    protected override void AfterCloned()
    {
        base.AfterCloned();
        _lockedExtinguishBonus = null;
    }

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromKeyword(MavuikaKeywords.Burst),
        NightsoulHoverTip,
        HoverTipFactory.FromKeyword(MavuikaKeywords.Extinguish)
    ];

    protected override bool ShouldGlowGoldInternal => Burst.CanPay(Owner, BurstCost);

    /// <summary>当前若执行迸发 10 是否会正好将夜魂归零触发熄火（兼容持有「夜主的授记」时 1~10 耗尽熄火）。</summary>
    public static bool WillExtinguishOnBurst(Player? player)
    {
        if (player is null || !Burst.CanPay(player, BurstCost))
        {
            return false;
        }

        var have = Nightsoul.Get(player);
        return have > 0 && have <= BurstCost;
    }

    private static bool IsExtinguishBonusActive(CardModel? card)
    {
        if (card is null)
        {
            return false;
        }

        if (card is GodNameRelease gnr && gnr._lockedExtinguishBonus is { } locked)
        {
            return locked;
        }

        return card.Pile?.Type is PileType.Hand or PileType.Play
            && WillExtinguishOnBurst(card.Owner);
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(7m),
        new ExtraDamageVar(3m),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(
            static (card, _) => IsExtinguishBonusActive(card) ? 1m : 0m),
        ModCardVars.Computed(
            "WillExtinguish",
            static ctx => IsExtinguishBonusActive(ctx.Card) ? 1m : 0m)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(3m);
        DynamicVars.ExtraDamage.UpgradeValueBy(1m);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var canBurst = Burst.CanPay(Owner, BurstCost);
        var didExtinguish = false;

        if (canBurst)
        {
            var before = Nightsoul.Get(Owner);
            var spent = await Burst.Pay(Owner, BurstCost, this);
            didExtinguish = before > 0 && spent >= before;
        }

        if (CombatManager.Instance.IsOverOrEnding)
        {
            return;
        }

        _lockedExtinguishBonus = didExtinguish;
        try
        {
            var hits = canBurst ? 2 : 1;
            await DamageCmd.Attack(DynamicVars.CalculatedDamage)
                .WithHitCount(hits)
                .FromCard(this, cardPlay)
                .TargetingAllOpponents(CombatState!)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);
        }
        finally
        {
            _lockedExtinguishBonus = null;
        }
    }
}
