using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>诸火武装：X 费，塞 2X 张燃素进抽牌堆，获得 5X 点夜魂（升级后不再消耗）。</summary>
public class AllFlameArmament() : MavuikaCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<Phlogiston>(false)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);

    protected override bool HasEnergyCostX => true;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var x = EnergyCost.CapturedXValue;
        if (x <= 0)
        {
            return;
        }

        await PhlogistonFactory.Push(choiceContext, Owner, 2 * x, upgraded: false, topOfDeck: false);
        await Nightsoul.Gain(Owner, 5 * x, this);
    }
}
