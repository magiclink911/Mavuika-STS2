using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>
/// 澶滈瓊闃插尽锛氳幏寰楁牸鎸★紱杩稿彂鍏ㄩ儴澶滈瓊锛屾瘡鐐归澶栬幏寰?1 鐐规牸鎸°€?/// </summary>
public class NightsoulWard() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.Get(Owner) > 0;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var spent = await Burst.PayAll(Owner, this);
        var amount = DynamicVars.Block.BaseValue + spent;

        await CreatureCmd.GainBlock(Owner.Creature, amount, ValueProp.Move, cardPlay);
    }
}
