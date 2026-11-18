using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>
/// 燃素：被塞进牌库的衍生物。抽到或打到都是净赚，是驰轮车流的燃料。
/// </summary>
[Pool(typeof(TokenCardPool))]
public class Phlogiston() : MavuikaCard(0, CardType.Skill, CardRarity.Token, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("NightsoulGain", 3m),
        new CardsVar(1),
        new HealVar(1m)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars["NightsoulGain"].UpgradeValueBy(1m);
        DynamicVars.Heal.UpgradeValueBy(1m);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Nightsoul.Gain(Owner, DynamicVars["NightsoulGain"].IntValue, this);
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);
    }
}
