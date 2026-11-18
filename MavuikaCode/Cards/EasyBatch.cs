using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>百炼之躯：失去生命换永久力量。</summary>
public class TemperedBody() : MavuikaCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    public const int StrengthGain = 3;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new HpLossVar(5m)];

    protected override void OnUpgrade() => DynamicVars.HpLoss.UpgradeValueBy(-3m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.Damage(
            choiceContext, Owner.Creature, DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);

        await PowerCmd.Apply<StrengthPower>(
            choiceContext, Owner.Creature, StrengthGain, Owner.Creature, this);
    }
}

/// <summary>夜魂熔铸：迸发夜魂换抽牌。</summary>
public class NightsoulForging() : MavuikaCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.Burst)];

    public const int Cost = 5;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(2),
        new DynamicVar("NightsoulCost", Cost)
    ];

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);

    protected override bool ShouldGlowGoldInternal => Nightsoul.Get(Owner) >= Cost;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (IsUpgraded)
        {
            await Burst.Pay(Owner, Cost, this);
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
            return;
        }

        if (!Burst.CanPay(Owner, Cost))
        {
            return;
        }

        await Burst.Pay(Owner, Cost, this);
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
    }
}

/// <summary>燎原：全体伤害，夜魂加持时这张牌不消耗费用。</summary>
public class PrairieFire() : MavuikaCard(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;

        if (card != this || Owner is null || !Nightsoul.IsBlessed(Owner))
        {
            return false;
        }

        modifiedCost = 0m;
        return true;
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(20m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6m);

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}

/// <summary>死境：血少于一半就回血，夜魂加持再多回一点。</summary>
public class DeathsThreshold() : MavuikaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    public const int BlessedBonus = 4;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new HealVar(10m)];

    protected override void OnUpgrade() => DynamicVars.Heal.UpgradeValueBy(4m);

    protected override bool ShouldGlowGoldInternal =>
        Owner.Creature.CurrentHp * 2 < Owner.Creature.MaxHp;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner.Creature.CurrentHp * 2 >= Owner.Creature.MaxHp)
        {
            return;
        }

        var amount = DynamicVars.Heal.BaseValue
                     + (Nightsoul.IsBlessed(Owner) ? BlessedBonus : 0m);

        await CreatureCmd.Heal(Owner.Creature, amount);
    }
}
