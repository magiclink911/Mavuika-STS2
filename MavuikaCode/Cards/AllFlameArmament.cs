using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>诸火武装：X 费，塞 2X 张燃素进牌堆，获得 3X 点夜魂。</summary>
public class AllFlameArmament() : MavuikaCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<Phlogiston>(IsUpgraded)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override bool HasEnergyCostX => true;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var x = EnergyCost.CapturedXValue;
        if (x <= 0)
        {
            return;
        }

        await PhlogistonFactory.Push(choiceContext, Owner, 2 * x, IsUpgraded, topOfDeck: false);
        await Nightsoul.Gain(Owner, 3 * x, this);
    }
}
