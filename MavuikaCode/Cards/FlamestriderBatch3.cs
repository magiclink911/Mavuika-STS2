using System.Linq;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>急刹：1 费罕见驰轮车防御牌，获得 10(13) 点格挡。</summary>
public class EmergencyBrake() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [.. FlamestriderHandler.TipsFor(this)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(10m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
    }
}

/// <summary>甩尾：1 费罕见驰轮车群攻，对所有敌人造成 9(11) 点伤害；手牌有其他驰轮车牌时改为 12(14) 点伤害。</summary>
public class Fishtail() : MavuikaCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    public const int HandBikeBonus = 3;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [.. FlamestriderHandler.TipsFor(this)];

    private static bool HasOtherFlamestriderInHand(CardModel self) =>
        self.Owner is { } owner
        && PileType.Hand.GetPile(owner).Cards.Any(
            c => c != self && c.Keywords.Contains(MavuikaKeywords.Flamestrider));

    protected override bool ShouldGlowGoldInternal => HasOtherFlamestriderInHand(this);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(9m),
        new ExtraDamageVar(HandBikeBonus),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(
            static (card, _) => HasOtherFlamestriderInHand(card) ? 1m : 0m)
    ];

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}

/// <summary>刀片超车：1 费罕见驰轮车攻击，造成 9(12) 点伤害，抽 1 张牌，将 1 张燃素洗入弃牌堆。</summary>
public class RazorOvertake() : MavuikaCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [MavuikaKeywords.Flamestrider];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        .. FlamestriderHandler.TipsFor(this),
        HoverTipFactory.FromCard<Phlogiston>()
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(9m, ValueProp.Move),
        new CardsVar(1)
    ];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        await PhlogistonFactory.PushToDiscard(choiceContext, Owner, 1, upgraded: false);
    }
}
