using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>炎花：对随机敌人造成伤害并抽牌；燃火或熄火时，本回合下次打出前费用变为 0。</summary>
public class FlameBlossom() : MavuikaCard(2, CardType.Attack, CardRarity.Common, TargetType.RandomEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromKeyword(MavuikaKeywords.Ignite),
        HoverTipFactory.FromKeyword(MavuikaKeywords.Extinguish)
    ];

    protected override bool ShouldGlowGoldInternal =>
        CombatState is not null && EnergyCost.GetWithModifiers(CostModifiers.Local) == 0;

    internal static void OnTransitioned(Player player)
    {
        if (player.PlayerCombatState is null)
        {
            return;
        }

        foreach (var pile in player.PlayerCombatState.AllPiles)
        {
            foreach (var card in pile.Cards.OfType<FlameBlossom>())
            {
                card.EnergyCost.SetThisTurnOrUntilPlayed(0);
                card.InvokeEnergyCostChanged();
            }
        }
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(13m, ValueProp.Move),
        new CardsVar(2)
    ];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .TargetingRandomOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
    }
}
