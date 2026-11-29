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

/// <summary>重燃战意：3 费稀有技能（消耗），将「焚尽」与「炙魂祭」加入手牌。</summary>
public class ReigniteWill() : MavuikaCard(3, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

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

/// <summary>重燃战意·焚尽：0 费技能，消耗抽牌堆、手牌和弃牌堆中所有状态牌，每消耗 1 张获得 12(16) 点格挡。</summary>
[Pool(typeof(TokenCardPool))]
public class ReigniteWillBurnout() : MavuikaCard(0, CardType.Skill, CardRarity.Token, TargetType.Self)
{
    public override bool GainsBlock => true;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(CardKeyword.Exhaust)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(12m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var statuses = PileType.Draw.GetPile(Owner).Cards
            .Concat(PileType.Hand.GetPile(Owner).Cards)
            .Concat(PileType.Discard.GetPile(Owner).Cards)
            .Where(c => c.Type == CardType.Status && c != this)
            .ToList();

        foreach (var card in statuses)
        {
            await CardCmd.Exhaust(choiceContext, card);
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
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
