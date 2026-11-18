using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>重燃战意：打出后给两张 0 费抉择牌，选一张用。</summary>
public class ReigniteWill() : MavuikaCard(2, CardType.Attack, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromCard<ReigniteWillBurnout>(IsUpgraded),
        HoverTipFactory.FromCard<ReigniteWillSoulflame>(IsUpgraded)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var combat = Owner.Creature.CombatState;
        if (combat is null)
        {
            return;
        }

        foreach (var model in new CardModel[]
                 {
                     ModelDb.Card<ReigniteWillBurnout>(),
                     ModelDb.Card<ReigniteWillSoulflame>()
                 })
        {
            var token = combat.CreateCard(model, Owner);
            if (IsUpgraded)
            {
                token.UpgradeInternal();
            }

            await CardPileCmd.AddGeneratedCardToCombat(token, PileType.Hand, Owner);
        }
    }
}

/// <summary>重燃战意·焚尽：烧掉手里所有状态牌，每张打一次。</summary>
[Pool(typeof(TokenCardPool))]
public class ReigniteWillBurnout() : MavuikaCard(0, CardType.Skill, CardRarity.Token, TargetType.RandomEnemy)
{
    public const int PerCard = 18;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("PerCard", PerCard)];

    protected override void OnUpgrade() => DynamicVars["PerCard"].UpgradeValueBy(5m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var combat = Owner.Creature.CombatState;
        if (combat is null)
        {
            return;
        }

        var statuses = PileType.Hand.GetPile(Owner).Cards
            .Where(c => c.Type == CardType.Status)
            .ToList();

        foreach (var card in statuses)
        {
            await CardCmd.Exhaust(choiceContext, card);
        }

        var per = DynamicVars["PerCard"].BaseValue;
        for (var i = 0; i < statuses.Count; i++)
        {
            await DamageCmd.Attack(per)
                .FromCard(this, cardPlay)
                .TargetingRandomOpponents(combat)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);
        }
    }
}

/// <summary>重燃战意·血祭：失血换一次重击。</summary>
[Pool(typeof(TokenCardPool))]
public class ReigniteWillSoulflame() : MavuikaCard(0, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(30m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await CreatureCmd.Damage(
            choiceContext, Owner.Creature, 3m,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}
