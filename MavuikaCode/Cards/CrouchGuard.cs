using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>蹲防：获得格挡，夜魂加持时额外 +3。</summary>
public class CrouchGuard() : MavuikaCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public const int BlessedBonus = 3;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(10m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var amount = DynamicVars.Block.BaseValue
                     + (Nightsoul.IsBlessed(Owner) ? BlessedBonus : 0m);

        await CreatureCmd.GainBlock(Owner.Creature, amount, ValueProp.Move, cardPlay);
    }
}
