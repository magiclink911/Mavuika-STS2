using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using Mavuika.MavuikaCode.Powers;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>圣火竞技：0 费罕见能力（升级固有），己方回合结束获得 1 点力量，敌人每两个回合结束获得 1 点力量。</summary>
public class SacredFlameArena() : MavuikaCard(0, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StrengthPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("StrengthGain", 1m),
        new DynamicVar("EnemyInterval", SacredFlameArenaPower.EnemyTriggerInterval)
    ];

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<SacredFlameArenaPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars["StrengthGain"].BaseValue,
            Owner.Creature,
            this);
    }
}
