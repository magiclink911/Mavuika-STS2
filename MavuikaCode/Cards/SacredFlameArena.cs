using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using Mavuika.MavuikaCode.Powers;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>圣火竞技：本回合内既进入又退出过夜魂加持，则在回合结束时获得力量与格挡。</summary>
public class SacredFlameArena() : MavuikaCard(0, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("StrengthGain", 2m),
        new BlockVar(6m, ValueProp.Move)
    ];

    protected override void OnUpgrade()
    {
        AddKeyword(CardKeyword.Innate);
        DynamicVars["StrengthGain"].UpgradeValueBy(1m);
        DynamicVars.Block.UpgradeValueBy(2m);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var power = await PowerCmd.Apply<SacredFlameArenaPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars["StrengthGain"].BaseValue,
            Owner.Creature,
            this);

        if (power is not null)
        {
            power.BlockGain += DynamicVars.Block.IntValue;
        }
    }
}
