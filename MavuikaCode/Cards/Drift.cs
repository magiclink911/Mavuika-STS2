using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>漂移：0 费普通技能，本回合下一张驰轮车牌费用 -1；迸发 5 点夜魂抽 1 张牌；升级获得保留。</summary>
public class Drift() : MavuikaCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public const int BurstCost = 5;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [.. FlamestriderHandler.TipsFor(this), HoverTipFactory.FromKeyword(MavuikaKeywords.Burst), NightsoulHoverTip, EnergyHoverTip];

    protected override bool ShouldGlowGoldInternal => Burst.CanPay(Owner, BurstCost);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(1),
        new EnergyVar(1)
    ];

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        FlamestriderHandler.GrantNextCardDiscount(Owner);

        if (Burst.CanPay(Owner, BurstCost))
        {
            await Burst.Pay(Owner, BurstCost, this);
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        }
    }
}
