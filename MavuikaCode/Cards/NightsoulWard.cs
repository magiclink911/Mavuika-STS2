using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Cards.DynamicVars;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>
/// 夜魂防御：获得格挡；迸发全部夜魂，每点额外获得 1 点格挡（不设迸发上限）。
/// </summary>
public class NightsoulWard() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst), NightsoulHoverTip];

    protected override bool ShouldGlowGoldInternal => Nightsoul.Get(Owner) > 0;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(5m, ValueProp.Move),
        ModCardVars.ComputedBlock(
            "LiveBlock",
            static ctx =>
            {
                var baseBlock = ctx.GetCardBaseValueOrDefault("Block");
                if (!ctx.IsCardInCombat || ctx.Player is null)
                {
                    return baseBlock;
                }

                return baseBlock + Nightsoul.Get(ctx.Player);
            },
            baseValue: 5m)
    ];

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3m);
        DynamicVars["LiveBlock"].UpgradeValueBy(3m);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var spent = await Burst.PayAll(Owner, this);
        var amount = DynamicVars.Block.BaseValue + spent;

        await CreatureCmd.GainBlock(Owner.Creature, amount, ValueProp.Move, cardPlay);
    }
}
